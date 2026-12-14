using System.Text.Json;
using System.Windows;
using Catalogo2026.Datos;
using Catalogo2026.Modelos;
using Catalogo2026.Voz;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using MySql.Data.MySqlClient;

namespace Catalogo2026
{
    /// <summary>
    /// Interfaz natural por GESTOS (Práctica 4 · UD2).
    /// Una página web con MediaPipe (Gestos/gestos.html) se ejecuta dentro de un
    /// WebView2, reconoce el gesto de la mano en la webcam y lo manda aquí con
    /// postMessage. Esta clase traduce cada gesto a una acción del catálogo.
    /// </summary>
    public partial class MainWindow
    {
        private WebView2? webGestos;
        private int indiceSeleccionado = -1;
        private bool carritoAbierto;
        private bool iniciandoGestos;

        // Mensaje que llega desde JavaScript: { tipo: "gesto"|"estado"|"error", gesto, confianza, texto }
        private sealed record MensajeGesto(string tipo, string? gesto, double confianza, string? texto);

        private async void BtnGestos_Click(object sender, RoutedEventArgs e)
        {
            if (panelGestos.Visibility == Visibility.Visible)
            {
                ApagarGestos();
                return;
            }

            // La webcam no se comparte bien entre dos páginas: se apaga la mirada
            if (webMirada != null || panelMirada.Visibility == Visibility.Visible) ApagarMirada();

            MostrarSeccion("Tienda");
            panelGestos.Visibility = Visibility.Visible;
            btnGestos.Content = "✋ Apagar gestos";
            if (indiceSeleccionado < 0) SeleccionarJuego(0);

            if (webGestos != null || iniciandoGestos) return;   // ya existe o se está creando
            iniciandoGestos = true;
            try
            {
                txtGestoEstado.Text = "Iniciando el navegador interno…";
                var web = await NavegadorIntegrado.CrearAsync(hostGestos, "Gestos/gestos.html", WebGestos_MensajeRecibido);
                if (panelGestos.Visibility != Visibility.Visible)
                {
                    web.Dispose();            // se cerró el panel mientras arrancaba
                    hostGestos.Child = null;
                    return;
                }
                webGestos = web;
            }
            catch (WebView2RuntimeNotFoundException)
            {
                txtGestoEstado.Text = "Falta el runtime de Microsoft Edge WebView2 en este equipo.";
            }
            catch (Exception ex)
            {
                txtGestoEstado.Text = "No se ha podido iniciar el control por gestos: " + ex.Message;
            }
            finally
            {
                iniciandoGestos = false;
            }
        }

        private void CerrarGestos_Click(object sender, RoutedEventArgs e) => ApagarGestos();

        /// <summary>Cierra el panel y libera la cámara (se destruye el WebView2).</summary>
        private void ApagarGestos()
        {
            panelGestos.Visibility = Visibility.Collapsed;
            btnGestos.Content = "✋ Gestos";
            hostGestos.Child = null;
            webGestos?.Dispose();
            webGestos = null;
            SeleccionarJuego(-1);
        }

        private void WebGestos_MensajeRecibido(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            MensajeGesto? mensaje;
            try
            {
                mensaje = JsonSerializer.Deserialize<MensajeGesto>(e.TryGetWebMessageAsString());
            }
            catch (JsonException)
            {
                return;   // mensaje mal formado: se ignora
            }
            if (mensaje == null) return;

            switch (mensaje.tipo)
            {
                case "gesto" when mensaje.gesto != null:
                    EjecutarGesto(mensaje.gesto, mensaje.confianza);
                    break;
                case "estado":
                case "error":
                    txtGestoEstado.Text = (mensaje.tipo == "error" ? "⚠ " : "") + mensaje.texto;
                    break;
            }
        }

        /// <summary>Traduce un gesto de MediaPipe a una acción del catálogo.</summary>
        private void EjecutarGesto(string gesto, double confianza)
        {
            if (carritoAbierto) return;   // con la ventana del carrito abierta no se actúa sobre la tienda
            MostrarSeccion("Tienda");

            JuegoCatalogo? actual = JuegoSeleccionado();
            string respuesta;
            switch (gesto)
            {
                case "Open_Palm":
                    SeleccionarJuego(indiceSeleccionado + 1);
                    respuesta = $"Siguiente: {JuegoSeleccionado()?.Titulo}";
                    break;

                case "Pointing_Up":
                    SeleccionarJuego(indiceSeleccionado - 1);
                    respuesta = $"Anterior: {JuegoSeleccionado()?.Titulo}";
                    break;

                case "Thumb_Up":
                    respuesta = actual == null ? "No hay ningún juego seleccionado." : AgregarPorOrden(actual);
                    break;

                case "Thumb_Down":
                    respuesta = actual == null ? "No hay ningún juego seleccionado." : QuitarDelCarrito(actual);
                    break;

                case "Victory":
                    txtGestoEstado.Text = "✌ Abriendo el carrito…";
                    AbrirCarrito();
                    return;

                case "Closed_Fist":
                    MostrarTodosLosJuegos();
                    SeleccionarJuego(Math.Max(indiceSeleccionado, 0));
                    respuesta = $"Mostrando los {catalogo.Count} juegos.";
                    break;

                case "ILoveYou":
                    respuesta = actual == null ? "No hay ningún juego seleccionado." : DescribirEnVoz(actual);
                    break;

                default:
                    return;
            }

            txtGestoEstado.Text = $"{Emoji(gesto)} {respuesta} ({confianza:P0})";
            txtEstado.Text = respuesta;
        }

        /// <summary>
        /// Marca como seleccionado el juego en la posición indicada de la vista
        /// actual (respeta el filtro de búsqueda) y lo desplaza a la vista. Da la vuelta.
        /// </summary>
        private void SeleccionarJuego(int indice)
        {
            foreach (var j in catalogo) j.Seleccionado = false;

            var visibles = JuegosVisibles();
            if (indice < 0 || visibles.Count == 0)
            {
                indiceSeleccionado = -1;
                return;
            }

            indiceSeleccionado = ((indice % visibles.Count) + visibles.Count) % visibles.Count;
            var juego = visibles[indiceSeleccionado];
            juego.Seleccionado = true;
            BuscarTarjeta(juego)?.BringIntoView();
        }

        private JuegoCatalogo? JuegoSeleccionado() => catalogo.FirstOrDefault(j => j.Seleccionado);

        private List<JuegoCatalogo> JuegosVisibles() =>
            vistaCatalogo?.Cast<JuegoCatalogo>().ToList() ?? new List<JuegoCatalogo>();

        private string QuitarDelCarrito(JuegoCatalogo juego)
        {
            if (!juego.EnCarrito) return $"{juego.Titulo} no está en el carrito.";
            try
            {
                CarritoRepositorio.Quitar(usuarioId, juego.Id);
                juego.EnCarrito = false;
                ActualizarContadorCarrito();
                return $"«{juego.Titulo}» quitado del carrito.";
            }
            catch (MySqlException)
            {
                return "No se puede conectar con la base de datos.";
            }
        }

        // Combina gestos y voz: la app "lee" la ficha del juego seleccionado
        private string DescribirEnVoz(JuegoCatalogo juego)
        {
            if (voz == null)
            {
                voz = CrearAsistenteVoz();
            }
            string precio = juego.Precio == 0 ? "gratis" : $"{juego.Precio:0.00} euros";
            voz.Hablar($"{juego.Titulo}. {juego.Genero} para {juego.Plataforma}. {precio}. {juego.Descripcion}");
            return $"Leyendo la ficha de {juego.Titulo}.";
        }

        private static string Emoji(string gesto) => gesto switch
        {
            "Open_Palm" => "✋", "Pointing_Up" => "☝", "Thumb_Up" => "👍", "Thumb_Down" => "👎",
            "Victory" => "✌", "Closed_Fist" => "✊", "ILoveYou" => "🤟", _ => "•"
        };
    }
}
