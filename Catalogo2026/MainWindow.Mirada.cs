using System.Text.Json;
using System.Windows;
using System.Windows.Media.Animation;
using Catalogo2026.Modelos;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Catalogo2026
{
    /// <summary>
    /// Interfaz natural por MIRADA (control ocular con la webcam).
    /// Igual que los gestos: una página web con MediaPipe Face Landmarker
    /// (Mirada/mirada.html) se ejecuta en un WebView2, detecta hacia dónde mira
    /// el usuario y manda la acción aquí con postMessage.
    /// Pensada también como medida de accesibilidad (UD4): se puede usar el
    /// catálogo sin teclado, sin ratón y sin manos.
    /// </summary>
    public partial class MainWindow
    {
        private WebView2? webMirada;
        private bool iniciandoMirada;

        // Mensaje de JavaScript: { tipo: "mirada"|"estado"|"error", accion, texto }
        private sealed record MensajeMirada(string tipo, string? accion, string? texto, string? paso);

        private async void BtnMirada_Click(object sender, RoutedEventArgs e)
        {
            if (panelMirada.Visibility == Visibility.Visible)
            {
                ApagarMirada();
                return;
            }

            // La webcam no se comparte bien entre dos páginas: se apagan los gestos
            if (webGestos != null || panelGestos.Visibility == Visibility.Visible) ApagarGestos();

            MostrarSeccion("Tienda");
            panelMirada.Visibility = Visibility.Visible;
            btnMirada.Content = "👁 Apagar mirada";
            if (indiceSeleccionado < 0) SeleccionarJuego(0);

            if (webMirada != null || iniciandoMirada) return;
            iniciandoMirada = true;
            try
            {
                txtMiradaEstado.Text = "Iniciando el navegador interno…";
                var web = await NavegadorIntegrado.CrearAsync(hostMirada, "Mirada/mirada.html", WebMirada_MensajeRecibido);
                if (panelMirada.Visibility != Visibility.Visible)
                {
                    web.Dispose();            // se cerró el panel mientras arrancaba
                    hostMirada.Child = null;
                    return;
                }
                webMirada = web;
            }
            catch (WebView2RuntimeNotFoundException)
            {
                txtMiradaEstado.Text = "Falta el runtime de Microsoft Edge WebView2 en este equipo.";
            }
            catch (Exception ex)
            {
                txtMiradaEstado.Text = "No se ha podido iniciar el control por mirada: " + ex.Message;
            }
            finally
            {
                iniciandoMirada = false;
            }
        }

        private void CerrarMirada_Click(object sender, RoutedEventArgs e) => ApagarMirada();

        private void RecalibrarMirada_Click(object sender, RoutedEventArgs e) =>
            webMirada?.CoreWebView2?.PostWebMessageAsJson("{\"tipo\":\"recalibrar\"}");

        /// <summary>Cierra el panel y libera la cámara (se destruye el WebView2).</summary>
        private void ApagarMirada()
        {
            MostrarMarcaCalibracion(null);
            panelMirada.Visibility = Visibility.Collapsed;
            btnMirada.Content = "👁 Mirada";
            hostMirada.Child = null;
            webMirada?.Dispose();
            webMirada = null;
            SeleccionarJuego(-1);
        }

        private void WebMirada_MensajeRecibido(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            MensajeMirada? mensaje;
            try
            {
                mensaje = JsonSerializer.Deserialize<MensajeMirada>(e.TryGetWebMessageAsString());
            }
            catch (JsonException)
            {
                return;
            }
            if (mensaje == null) return;

            switch (mensaje.tipo)
            {
                case "mirada" when mensaje.accion != null:
                    EjecutarMirada(mensaje.accion);
                    break;
                case "calibracion":
                    MostrarMarcaCalibracion(mensaje.paso);
                    break;
                case "estado":
                case "error":
                    txtMiradaEstado.Text = (mensaje.tipo == "error" ? "⚠ " : "") + mensaje.texto;
                    break;
            }
        }

        /// <summary>
        /// Número de tarjetas por fila en la Tienda (depende del ancho de la ventana):
        /// se cuentan las que están a la misma altura que la primera.
        /// </summary>
        private int ColumnasTienda()
        {
            var visibles = JuegosVisibles();
            if (visibles.Count == 0) return 1;
            var primera = BuscarTarjeta(visibles[0]);
            if (primera == null) return 1;
            double y0 = primera.TranslatePoint(new Point(0, 0), icTienda).Y;
            int columnas = 0;
            foreach (var juego in visibles)
            {
                var tarjeta = BuscarTarjeta(juego);
                if (tarjeta == null || Math.Abs(tarjeta.TranslatePoint(new Point(0, 0), icTienda).Y - y0) > 5) break;
                columnas++;
            }
            return Math.Max(1, columnas);
        }

        /// <summary>
        /// Punto rojo que indica dónde mirar en cada paso de la calibración:
        /// centro de la ventana, borde derecho (por encima del panel) y cabecera.
        /// </summary>
        private void MostrarMarcaCalibracion(string? paso)
        {
            if (paso is not ("centro" or "derecha" or "izquierda" or "arriba" or "abajo"))
            {
                marcaCalibracion.Visibility = Visibility.Collapsed;
                escalaHalo.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, null);
                escalaHalo.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, null);
                return;
            }

            switch (paso)
            {
                case "centro":
                    marcaCalibracion.HorizontalAlignment = HorizontalAlignment.Center;
                    marcaCalibracion.VerticalAlignment = VerticalAlignment.Center;
                    marcaCalibracion.Margin = new Thickness(0);
                    txtMarcaCalibracion.Text = "1/5 · Mira aquí (centro)";
                    break;
                case "derecha":
                    marcaCalibracion.HorizontalAlignment = HorizontalAlignment.Right;
                    marcaCalibracion.VerticalAlignment = VerticalAlignment.Top;
                    marcaCalibracion.Margin = new Thickness(0, ActualHeight * 0.25, 12, 0);   // por encima del panel
                    txtMarcaCalibracion.Text = "2/5 · Gira hacia aquí (tu derecha)";
                    break;
                case "izquierda":
                    marcaCalibracion.HorizontalAlignment = HorizontalAlignment.Left;
                    marcaCalibracion.VerticalAlignment = VerticalAlignment.Top;
                    marcaCalibracion.Margin = new Thickness(12, ActualHeight * 0.25, 0, 0);
                    txtMarcaCalibracion.Text = "3/5 · Gira hacia aquí (tu izquierda)";
                    break;
                case "arriba":
                    marcaCalibracion.HorizontalAlignment = HorizontalAlignment.Center;
                    marcaCalibracion.VerticalAlignment = VerticalAlignment.Top;
                    marcaCalibracion.Margin = new Thickness(0, 4, 0, 0);
                    txtMarcaCalibracion.Text = "4/5 · Mira aquí (arriba)";
                    break;
                case "abajo":
                    marcaCalibracion.HorizontalAlignment = HorizontalAlignment.Center;
                    marcaCalibracion.VerticalAlignment = VerticalAlignment.Bottom;
                    marcaCalibracion.Margin = new Thickness(0, 0, 0, 30);   // encima de la barra de estado
                    txtMarcaCalibracion.Text = "5/5 · Mira aquí (abajo)";
                    break;
            }
            marcaCalibracion.Visibility = Visibility.Visible;

            // Halo que late para atraer la mirada
            var latido = new DoubleAnimation(0.7, 1.4, TimeSpan.FromMilliseconds(700))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            escalaHalo.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, latido);
            escalaHalo.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, latido);
        }

        /// <summary>Traduce una acción de la mirada a una acción del catálogo (las mismas que gestos y voz).</summary>
        private void EjecutarMirada(string accion)
        {
            if (carritoAbierto) return;
            MostrarSeccion("Tienda");

            // Si no hay ninguno seleccionado, la primera acción solo selecciona el primero
            // (así un parpadeo "a ciegas" nunca añade un juego que el usuario no ve marcado)
            if (JuegoSeleccionado() == null)
            {
                SeleccionarJuego(0);
                string aviso = $"Seleccionado: {JuegoSeleccionado()?.Titulo}. Mira a los lados para cambiar.";
                txtMiradaEstado.Text = aviso;
                txtEstado.Text = aviso;
                return;
            }

            JuegoCatalogo? actual = JuegoSeleccionado();
            string respuesta;
            switch (accion)
            {
                case "derecha":
                    SeleccionarJuego(indiceSeleccionado + 1);
                    respuesta = $"➡ Siguiente: {JuegoSeleccionado()?.Titulo}";
                    break;
                case "izquierda":
                    SeleccionarJuego(indiceSeleccionado - 1);
                    respuesta = $"⬅ Anterior: {JuegoSeleccionado()?.Titulo}";
                    break;
                case "arriba":
                    SeleccionarJuego(Math.Max(0, indiceSeleccionado - ColumnasTienda()));
                    respuesta = $"⬆ Fila anterior: {JuegoSeleccionado()?.Titulo}";
                    break;
                case "abajo":
                    SeleccionarJuego(Math.Min(JuegosVisibles().Count - 1, indiceSeleccionado + ColumnasTienda()));
                    respuesta = $"⬇ Fila siguiente: {JuegoSeleccionado()?.Titulo}";
                    break;
                case "parpadeo":
                    // Ojos cerrados 1 s: añade el juego; si ya estaba en el carrito, lo quita
                    respuesta = actual == null ? "No hay ningún juego seleccionado."
                              : "😑 " + (actual.EnCarrito ? QuitarDelCarrito(actual) : AgregarPorOrden(actual));
                    break;
                default:
                    return;
            }

            txtMiradaEstado.Text = respuesta;
            txtEstado.Text = respuesta;
        }
    }
}
