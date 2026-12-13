using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Catalogo2026.Modelos
{
    /// <summary>
    /// Un juego tal y como viene de la tabla Juegos. Es lo que se enlaza
    /// (Binding) con las propiedades del componente TarjetaJuego.
    /// </summary>
    public class JuegoCatalogo : System.ComponentModel.INotifyPropertyChanged
    {
        public int Id { get; init; }
        public string Titulo { get; init; } = "";
        public string Plataforma { get; init; } = "";
        public string Genero { get; init; } = "";
        public decimal Precio { get; init; }
        public string? Imagen { get; init; }
        public string? Descripcion { get; init; }

        private bool enCarrito;
        /// <summary>True si está en el carrito del usuario (la tarjeta lo refleja).</summary>
        public bool EnCarrito
        {
            get => enCarrito;
            set
            {
                if (enCarrito == value) return;
                enCarrito = value;
                PropertyChanged?.Invoke(this, new(nameof(EnCarrito)));
            }
        }

        private bool seleccionado;
        /// <summary>True si es el juego activo al navegar con gestos.</summary>
        public bool Seleccionado
        {
            get => seleccionado;
            set
            {
                if (seleccionado == value) return;
                seleccionado = value;
                PropertyChanged?.Invoke(this, new(nameof(Seleccionado)));
            }
        }

        private ImageSource? caratula;
        /// <summary>Carátula cargada desde la carpeta Imagenes (null si no existe).</summary>
        public ImageSource? Caratula => caratula ??= CargarCaratula(Imagen);

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        private static ImageSource? CargarCaratula(string? archivo)
        {
            if (string.IsNullOrWhiteSpace(archivo)) return null;
            try
            {
                var imagen = new BitmapImage();
                imagen.BeginInit();
                imagen.UriSource = new Uri($"pack://application:,,,/Imagenes/{archivo}");
                imagen.DecodePixelWidth = 360;               // no hace falta la imagen a tamaño completo
                imagen.CacheOption = BitmapCacheOption.OnLoad;
                imagen.EndInit();
                imagen.Freeze();
                return imagen;
            }
            catch (Exception)
            {
                return null;   // si falta el archivo, la tarjeta muestra la inicial
            }
        }
    }
}
