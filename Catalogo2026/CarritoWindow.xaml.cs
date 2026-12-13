using System.Windows;
using System.Windows.Controls;
using Catalogo2026.Datos;
using Catalogo2026.Modelos;
using MySql.Data.MySqlClient;

namespace Catalogo2026
{
    /// <summary>
    /// Ventana del carrito (Práctica 4): muestra la tabla Carrito del usuario,
    /// permite quitar juegos, vaciarlo y finalizar una compra simulada.
    /// </summary>
    public partial class CarritoWindow : Window
    {
        private readonly int usuarioId;
        private List<LineaCarrito> lineas = new();

        /// <summary>True si el contenido ha cambiado (la Home debe refrescar las tarjetas).</summary>
        public bool HayCambios { get; private set; }

        // Constructor sin parámetros para el diseñador de Visual Studio
        public CarritoWindow() : this(-1, "invitado") { }

        public CarritoWindow(int usuarioId, string usuario)
        {
            InitializeComponent();
            this.usuarioId = usuarioId;
            Title = $"Carrito de {usuario}";
            Loaded += (s, e) => Recargar();
        }

        /// <summary>Lee el carrito de MySQL y repinta la lista y el total.</summary>
        private void Recargar()
        {
            try
            {
                lineas = usuarioId > 0 ? CarritoRepositorio.ObtenerLineas(usuarioId) : new List<LineaCarrito>();
            }
            catch (MySqlException)
            {
                MostrarErrorConexion();
                lineas = new List<LineaCarrito>();
            }

            icLineas.ItemsSource = lineas;
            decimal total = lineas.Sum(l => l.Precio);
            txtTotal.Text = $"{total:0.00} €";
            txtResumen.Text = lineas.Count switch
            {
                0 => "No tienes juegos en el carrito.",
                1 => "1 juego en el carrito.",
                _ => $"{lineas.Count} juegos en el carrito."
            };

            bool vacio = lineas.Count == 0;
            txtVacio.Visibility = vacio ? Visibility.Visible : Visibility.Collapsed;
            btnFinalizar.IsEnabled = !vacio;
            btnVaciar.IsEnabled = !vacio;
        }

        private void Quitar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: LineaCarrito linea }) return;
            try
            {
                CarritoRepositorio.Quitar(usuarioId, linea.Juego.Id);
                HayCambios = true;
                Recargar();
            }
            catch (MySqlException) { MostrarErrorConexion(); }
        }

        private void Vaciar_Click(object sender, RoutedEventArgs e)
        {
            var respuesta = MessageBox.Show(this, "¿Seguro que quieres quitar todos los juegos del carrito?",
                                            "Vaciar carrito", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (respuesta != MessageBoxResult.Yes) return;
            try
            {
                CarritoRepositorio.Vaciar(usuarioId);
                HayCambios = true;
                Recargar();
            }
            catch (MySqlException) { MostrarErrorConexion(); }
        }

        // Compra SIMULADA: no hay pasarela de pago. Se guarda el pedido (histórico)
        // y se vacía el carrito (temporal) en una sola transacción.
        private void Finalizar_Click(object sender, RoutedEventArgs e)
        {
            decimal total = lineas.Sum(l => l.Precio);
            var respuesta = MessageBox.Show(this,
                $"Vas a comprar {lineas.Count} juego(s) por {total:0.00} €.\n\n(Compra simulada: no se realiza ningún cobro.)",
                "Finalizar compra", MessageBoxButton.OKCancel, MessageBoxImage.Question);
            if (respuesta != MessageBoxResult.OK) return;

            try
            {
                int pedido = CarritoRepositorio.FinalizarCompra(usuarioId);
                HayCambios = true;
                MessageBox.Show(this, $"¡Compra realizada!\n\nPedido nº {pedido} · Total {total:0.00} €",
                                "Pedido confirmado", MessageBoxButton.OK, MessageBoxImage.Information);
                Recargar();
            }
            catch (MySqlException) { MostrarErrorConexion(); }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "Finalizar compra", MessageBoxButton.OK, MessageBoxImage.Warning);
                Recargar();
            }
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();

        private void MostrarErrorConexion() =>
            MessageBox.Show(this, "No se puede conectar con la base de datos. Compruebe que MySQL está en marcha e inténtelo de nuevo.",
                            "Carrito", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
