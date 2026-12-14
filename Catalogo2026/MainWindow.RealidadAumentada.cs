using System.Windows;

namespace Catalogo2026
{
    /// <summary>Apertura de la ventana de realidad aumentada (marcador Hiro).</summary>
    public partial class MainWindow
    {
        private void BtnRealidadAumentada_Click(object sender, RoutedEventArgs e)
        {
            var visibles = JuegosVisibles();
            if (visibles.Count == 0)
            {
                txtEstado.Text = "No hay juegos que mostrar en realidad aumentada.";
                return;
            }

            // Empieza por el juego seleccionado con gestos (si lo hay)
            var seleccionado = JuegoSeleccionado();
            int indice = seleccionado != null ? Math.Max(0, visibles.IndexOf(seleccionado)) : 0;

            // La webcam no se comparte bien entre dos páginas: se apagan los gestos
            if (webGestos != null) ApagarGestos();
            if (webMirada != null) ApagarMirada();

            var ventana = new RealidadAumentadaWindow(visibles, indice, AgregarAlCarrito) { Owner = this };
            carritoAbierto = true;   // mientras tanto no se procesan gestos
            ventana.ShowDialog();
            carritoAbierto = false;
        }
    }
}
