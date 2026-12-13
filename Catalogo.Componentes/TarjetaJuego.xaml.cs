using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Componente visual que representa un juego del catálogo:
    /// carátula, título, plataforma, género, precio y botón «Añadir al carrito».
    /// <para>No sabe nada de MySQL ni del carrito: solo muestra datos (propiedades)
    /// y avisa de lo que hace el usuario (eventos). Quien lo usa decide qué hacer.</para>
    /// </summary>
    [DefaultEvent(nameof(AgregadoAlCarrito))]
    [DefaultProperty(nameof(Titulo))]
    public partial class TarjetaJuego : UserControl
    {
        private const string Categoria = "Juego";
        private const string CategoriaAspecto = "Aspecto del juego";

        public TarjetaJuego()
        {
            InitializeComponent();
            ActualizarVista();
            // Doble clic en cualquier parte de la tarjeta = ver la ficha
            marco.MouseLeftButtonDown += Marco_MouseLeftButtonDown;
        }

        // =====================================================================
        //  PROPIEDADES (DependencyProperty: admiten Binding, estilos y animación)
        //  El valor por defecto REAL lo da PropertyMetadata; [DefaultValue] solo
        //  informa al diseñador (no pone negrita / permite "Restablecer").
        // =====================================================================

        public static readonly DependencyProperty JuegoIdProperty =
            DependencyProperty.Register(nameof(JuegoId), typeof(int), typeof(TarjetaJuego),
                new PropertyMetadata(0));

        [Category(Categoria), Description("Clave primaria del juego en la tabla Juegos."), DefaultValue(0)]
        public int JuegoId
        {
            get => (int)GetValue(JuegoIdProperty);
            set => SetValue(JuegoIdProperty, value);
        }

        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(nameof(Titulo), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("Sin título", AlCambiarVista));

        [Category(Categoria), Description("Título del juego."), DefaultValue("Sin título")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        public static readonly DependencyProperty PlataformaProperty =
            DependencyProperty.Register(nameof(Plataforma), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("PC"));

        [Category(Categoria), Description("Plataforma: PC, PS5, Xbox, Switch…"), DefaultValue("PC")]
        public string Plataforma
        {
            get => (string)GetValue(PlataformaProperty);
            set => SetValue(PlataformaProperty, value);
        }

        public static readonly DependencyProperty GeneroProperty =
            DependencyProperty.Register(nameof(Genero), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(string.Empty));

        [Category(Categoria), Description("Género del juego (Rol, Plataformas…)."), DefaultValue("")]
        public string Genero
        {
            get => (string)GetValue(GeneroProperty);
            set => SetValue(GeneroProperty, value);
        }

        public static readonly DependencyProperty PrecioProperty =
            DependencyProperty.Register(nameof(Precio), typeof(decimal), typeof(TarjetaJuego),
                new PropertyMetadata(0m, AlCambiarVista, ForzarPrecioValido));

        [Category(Categoria), Description("Precio en euros. Nunca negativo (se corrige a 0).")]
        public decimal Precio
        {
            get => (decimal)GetValue(PrecioProperty);
            set => SetValue(PrecioProperty, value);
        }

        public static readonly DependencyProperty CaratulaProperty =
            DependencyProperty.Register(nameof(Caratula), typeof(ImageSource), typeof(TarjetaJuego),
                new PropertyMetadata(null));

        [Category(Categoria), Description("Imagen de portada. Si es null se muestra la inicial del título.")]
        public ImageSource? Caratula
        {
            get => (ImageSource?)GetValue(CaratulaProperty);
            set => SetValue(CaratulaProperty, value);
        }

        public static readonly DependencyProperty EnCarritoProperty =
            DependencyProperty.Register(nameof(EnCarrito), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false, AlCambiarVista));

        [Category(Categoria), Description("True si el juego ya está en el carrito del usuario: el botón se desactiva."), DefaultValue(false)]
        public bool EnCarrito
        {
            get => (bool)GetValue(EnCarritoProperty);
            set => SetValue(EnCarritoProperty, value);
        }

        public static readonly DependencyProperty SeleccionadaProperty =
            DependencyProperty.Register(nameof(Seleccionada), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false, AlCambiarVista));

        [Category(Categoria), Description("True si es la tarjeta activa al navegar con gestos: se resalta con el color de acento."), DefaultValue(false)]
        public bool Seleccionada
        {
            get => (bool)GetValue(SeleccionadaProperty);
            set => SetValue(SeleccionadaProperty, value);
        }

        public static readonly DependencyProperty TextoBotonProperty =
            DependencyProperty.Register(nameof(TextoBoton), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("Añadir al carrito", AlCambiarVista));

        [Category(CategoriaAspecto), Description("Texto del botón de compra."), DefaultValue("Añadir al carrito")]
        public string TextoBoton
        {
            get => (string)GetValue(TextoBotonProperty);
            set => SetValue(TextoBotonProperty, value);
        }

        public static readonly DependencyProperty ColorAcentoProperty =
            DependencyProperty.Register(nameof(ColorAcento), typeof(Brush), typeof(TarjetaJuego),
                new PropertyMetadata(PincelFijo(0x1A, 0x9F, 0xFF), AlCambiarVista));

        [Category(CategoriaAspecto), Description("Color del precio y del botón.")]
        public Brush ColorAcento
        {
            get => (Brush)GetValue(ColorAcentoProperty);
            set => SetValue(ColorAcentoProperty, value);
        }

        public static readonly DependencyProperty FondoProperty =
            DependencyProperty.Register(nameof(Fondo), typeof(Brush), typeof(TarjetaJuego),
                new PropertyMetadata(PincelFijo(0x22, 0x34, 0x4A)));

        [Category(CategoriaAspecto), Description("Color de fondo de la tarjeta.")]
        public Brush Fondo
        {
            get => (Brush)GetValue(FondoProperty);
            set => SetValue(FondoProperty, value);
        }

        public static readonly DependencyProperty ColorTextoProperty =
            DependencyProperty.Register(nameof(ColorTexto), typeof(Brush), typeof(TarjetaJuego),
                new PropertyMetadata(Brushes.White));

        [Category(CategoriaAspecto), Description("Color del título.")]
        public Brush ColorTexto
        {
            get => (Brush)GetValue(ColorTextoProperty);
            set => SetValue(ColorTextoProperty, value);
        }

        // Los valores por defecto se comparten entre todas las tarjetas: deben estar congelados
        private static SolidColorBrush PincelFijo(byte r, byte g, byte b)
        {
            var pincel = new SolidColorBrush(Color.FromRgb(r, g, b));
            pincel.Freeze();
            return pincel;
        }

        private static readonly SolidColorBrush VerdeEnCarrito = PincelFijo(0x2E, 0x7D, 0x32);

        // Callback de validación/corrección: un precio negativo no tiene sentido
        private static object ForzarPrecioValido(DependencyObject d, object valor) =>
            (decimal)valor < 0 ? 0m : valor;

        private static void AlCambiarVista(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((TarjetaJuego)d).ActualizarVista();

        // Refresca lo que no se puede enlazar directamente (texto calculado)
        private void ActualizarVista()
        {
            if (txtInicial == null) return;   // aún no se ha ejecutado InitializeComponent
            txtInicial.Text = string.IsNullOrWhiteSpace(Titulo) ? "?" : Titulo.Trim()[0].ToString().ToUpper();
            txtPrecio.Text = Precio == 0 ? "Gratis" : Precio.ToString("0.00", Language.GetSpecificCulture()) + " €";
            btnAgregar.Content = EnCarrito ? "✓ En el carrito" : TextoBoton;
            btnAgregar.IsEnabled = !EnCarrito;
            // Borde: acento si está seleccionada (gestos), verde si ya está en el carrito
            marco.BorderBrush = Seleccionada ? ColorAcento : VerdeEnCarrito;
            marco.BorderThickness = Seleccionada ? new Thickness(3) : EnCarrito ? new Thickness(2) : new Thickness(0);
        }

        // =====================================================================
        //  EVENTOS ENRUTADOS (burbujean: la ventana puede escucharlos una sola
        //  vez en el contenedor en lugar de suscribirse a cada tarjeta)
        // =====================================================================

        public static readonly RoutedEvent AgregadoAlCarritoEvent =
            EventManager.RegisterRoutedEvent(nameof(AgregadoAlCarrito), RoutingStrategy.Bubble,
                typeof(EventHandler<CarritoEventArgs>), typeof(TarjetaJuego));

        /// <summary>Se produce cuando el usuario pide añadir este juego al carrito.</summary>
        [Category(Categoria), Description("El usuario ha pulsado «Añadir al carrito».")]
        public event EventHandler<CarritoEventArgs> AgregadoAlCarrito
        {
            add => AddHandler(AgregadoAlCarritoEvent, value);
            remove => RemoveHandler(AgregadoAlCarritoEvent, value);
        }

        public static readonly RoutedEvent VerDetalleEvent =
            EventManager.RegisterRoutedEvent(nameof(VerDetalle), RoutingStrategy.Bubble,
                typeof(EventHandler<CarritoEventArgs>), typeof(TarjetaJuego));

        /// <summary>Se produce al hacer doble clic en la tarjeta.</summary>
        [Category(Categoria), Description("El usuario quiere ver la ficha del juego (doble clic).")]
        public event EventHandler<CarritoEventArgs> VerDetalle
        {
            add => AddHandler(VerDetalleEvent, value);
            remove => RemoveHandler(VerDetalleEvent, value);
        }

        /// <summary>
        /// Lanza AgregadoAlCarrito. Es protected virtual para que una clase hija
        /// pueda añadir comportamiento (p. ej. una animación) sin tocar este código.
        /// </summary>
        protected virtual void OnAgregadoAlCarrito()
        {
            RaiseEvent(CrearArgs(AgregadoAlCarritoEvent));
        }

        protected virtual void OnVerDetalle()
        {
            RaiseEvent(CrearArgs(VerDetalleEvent));
        }

        /// <summary>
        /// Pide añadir el juego al carrito desde código (lo usa el control por voz):
        /// produce exactamente el mismo evento que pulsar el botón.
        /// </summary>
        public void SolicitarAgregar()
        {
            if (!EnCarrito) OnAgregadoAlCarrito();
        }

        private CarritoEventArgs CrearArgs(RoutedEvent evento) =>
            new CarritoEventArgs(evento, this, JuegoId, Titulo, Plataforma, Precio);

        private void BtnAgregar_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;          // el Click del botón no sigue subiendo
            OnAgregadoAlCarrito();
        }

        private void Marco_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) OnVerDetalle();
        }
    }
}
