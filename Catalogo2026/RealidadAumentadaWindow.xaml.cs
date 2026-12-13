using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using Catalogo2026.Modelos;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Catalogo2026
{
    /// <summary>
    /// Interfaz natural de REALIDAD AUMENTADA (Práctica 4 · UD2).
    /// Muestra RA/realidad.html (A-Frame + AR.js) en un WebView2: al enseñar el
    /// marcador Hiro a la webcam aparece la caja del juego en 3D y se puede
    /// añadir al carrito desde la propia escena.
    /// </summary>
    public partial class RealidadAumentadaWindow : Window
    {
        private readonly IReadOnlyList<JuegoCatalogo> juegos;
        private readonly int indiceInicial;
        private readonly Func<JuegoCatalogo, string> agregarAlCarrito;
        private WebView2? web;

        // Mensaje que llega desde JavaScript
        private sealed record MensajeRA(string tipo, int id, bool visible, string? texto);

        // Constructor sin parámetros para el diseñador de Visual Studio
        public RealidadAumentadaWindow() : this(Array.Empty<JuegoCatalogo>(), 0, j => "") { }

        /// <param name="juegos">Juegos que se pueden recorrer en la escena.</param>
        /// <param name="indiceInicial">Juego que se muestra primero.</param>
        /// <param name="agregarAlCarrito">Lo aporta la Home: añade al carrito y devuelve el mensaje.</param>
        public RealidadAumentadaWindow(IReadOnlyList<JuegoCatalogo> juegos, int indiceInicial,
                                       Func<JuegoCatalogo, string> agregarAlCarrito)
        {
            InitializeComponent();
            this.juegos = juegos;
            this.indiceInicial = indiceInicial;
            this.agregarAlCarrito = agregarAlCarrito;
            Loaded += async (s, e) => await IniciarAsync();
            Closed += (s, e) => web?.Dispose();   // libera la cámara
        }

        private async Task IniciarAsync()
        {
            try
            {
                web = await NavegadorIntegrado.CrearAsync(host, "RA/realidad.html", Web_MensajeRecibido);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                txtEstado.Text = "Falta el runtime de Microsoft Edge WebView2 en este equipo.";
            }
            catch (Exception ex)
            {
                txtEstado.Text = "No se ha podido iniciar la realidad aumentada: " + ex.Message;
            }
        }

        private void Web_MensajeRecibido(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            MensajeRA? mensaje;
            try
            {
                mensaje = JsonSerializer.Deserialize<MensajeRA>(e.TryGetWebMessageAsString());
            }
            catch (JsonException)
            {
                return;
            }
            if (mensaje == null) return;

            switch (mensaje.tipo)
            {
                case "listo":
                    EnviarJuegos();
                    txtEstado.Text = "Enseña el marcador Hiro a la webcam (en el móvil o impreso). ◀ ▶ para cambiar de juego.";
                    break;

                case "marcador":
                    txtEstado.Text = mensaje.visible ? "✓ Marcador Hiro detectado." : "Buscando el marcador Hiro…";
                    break;

                case "agregar":
                    var juego = juegos.FirstOrDefault(j => j.Id == mensaje.id);
                    if (juego == null) return;
                    string texto = agregarAlCarrito(juego);
                    txtEstado.Text = texto;
                    Enviar(new { tipo = "resultado", id = juego.Id, mensaje = texto, enCarrito = juego.EnCarrito });
                    break;

                case "error":
                    txtEstado.Text = "⚠ " + mensaje.texto;
                    break;
            }
        }

        // Manda a la página la lista de juegos (solo los datos que necesita)
        private void EnviarJuegos()
        {
            var datos = juegos.Select(j => new
            {
                id = j.Id,
                titulo = j.Titulo,
                plataforma = j.Plataforma,
                genero = j.Genero,
                precio = j.Precio,
                imagen = j.Imagen,
                enCarrito = j.EnCarrito
            });
            Enviar(new { tipo = "juegos", indice = indiceInicial, juegos = datos });
        }

        private void Enviar(object mensaje) =>
            web?.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(mensaje));

        private void AbrirMarcador_Click(object sender, RoutedEventArgs e)
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, "RA", "hiro.png");
            if (File.Exists(ruta))
                Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });   // visor de imágenes de Windows
            else
                txtEstado.Text = "No se encuentra RA/hiro.png junto al programa.";
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();
    }
}
