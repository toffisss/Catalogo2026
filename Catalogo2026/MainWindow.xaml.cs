using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using Catalogo.Componentes;
using Catalogo2026.Datos;
using Catalogo2026.Modelos;
using Catalogo2026.Voz;
using MySql.Data.MySqlClient;

namespace Catalogo2026
{
    public partial class MainWindow : Window
    {
        private readonly string usuario;
        private int articulosCarrito = 0;

        // Práctica 4: tienda desde MySQL, carrito por usuario e interfaz por voz
        private int usuarioId = -1;
        private readonly ObservableCollection<JuegoCatalogo> catalogo = new ObservableCollection<JuegoCatalogo>();
        private ICollectionView? vistaCatalogo;
        private InterpreteComandos interprete = new InterpreteComandos(Array.Empty<JuegoCatalogo>());
        private AsistenteVoz? voz;

        private readonly List<Juego> misJuegos = new List<Juego>();
        private readonly ObservableCollection<Publicacion> publicaciones = new ObservableCollection<Publicacion>();

        // Carrusel de la portada
        private readonly List<string> imagenesCarrusel = new List<string>();
        private readonly DispatcherTimer temporizadorCarrusel = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        private readonly Random azar = new Random();
        private int imagenActual = -1;

        // Paneles de contenido y botones de navegación, por nombre de sección
        private readonly Dictionary<string, FrameworkElement> paneles;
        private readonly Dictionary<string, Button> botonesNav;

        // Constructor sin parámetros (lo usa el diseñador de Visual Studio)
        public MainWindow() : this("invitado") { }

        // Constructor que recibe el usuario que ha iniciado sesión
        public MainWindow(string usuario)
        {
            InitializeComponent();
            this.usuario = usuario;

            paneles = new Dictionary<string, FrameworkElement>
            {
                ["Destacados"] = panelDestacados,
                ["MisJuegos"] = panelMisJuegos,
                ["Configuracion"] = panelConfiguracion,
                ["Tienda"] = panelTienda,
                ["Comunidad"] = panelComunidad,
                ["Soporte"] = panelSoporte,
                ["Perfil"] = panelPerfil
            };

            botonesNav = new Dictionary<string, Button>
            {
                ["Destacados"] = btnDestacados,
                ["MisJuegos"] = btnMisJuegos,
                ["Configuracion"] = btnConfiguracion,
                ["Tienda"] = btnTienda,
                ["Comunidad"] = btnComunidad,
                ["Soporte"] = btnSoporte,
                ["Perfil"] = btnPerfil
            };

            btnPerfil.Content = $"👤 {usuario}";
            CargarDatos();
            CargarPerfil();
            chkTemaOscuro.IsChecked = true;   // tema oscuro por defecto

            MostrarSeccion("Destacados");
            txtEstado.Text = $"Bienvenido, {usuario}.";

            IniciarCarrusel();
            CargarTienda();
            Closed += (s, e) =>
            {
                temporizadorCarrusel.Stop();   // al cerrar la ventana, se para
                voz?.Dispose();                // y se suelta el micrófono
                webGestos?.Dispose();          // y la cámara
                webMirada?.Dispose();
            };
        }

        // ================= CARRUSEL =================

        // Busca TODAS las imágenes que hay en la carpeta Imagenes del proyecto
        // (las que están incluidas como "Resource"). Si añades más, salen solas.
        private void IniciarCarrusel()
        {
            var ensamblado = Assembly.GetExecutingAssembly();
            var recursos = new ResourceManager(ensamblado.GetName().Name + ".g", ensamblado);
            var conjunto = recursos.GetResourceSet(CultureInfo.CurrentUICulture, true, true);

            if (conjunto != null)
            {
                foreach (DictionaryEntry recurso in conjunto)
                {
                    string ruta = recurso.Key.ToString() ?? "";          // p. ej. "imagenes/juego1.jpg"
                    string extension = Path.GetExtension(ruta);
                    if (ruta.StartsWith("imagenes/") &&
                        (extension == ".jpg" || extension == ".jpeg" || extension == ".png"))
                    {
                        imagenesCarrusel.Add(ruta);
                    }
                }
            }

            if (imagenesCarrusel.Count == 0) return;

            MostrarImagen(azar.Next(imagenesCarrusel.Count));
            temporizadorCarrusel.Tick += (s, e) => MostrarImagenAleatoria();
            temporizadorCarrusel.Start();
        }

        private void MostrarImagenAleatoria()
        {
            if (imagenesCarrusel.Count < 2) return;
            int nueva;
            do { nueva = azar.Next(imagenesCarrusel.Count); } while (nueva == imagenActual);   // nunca repite la misma
            MostrarImagen(nueva);
        }

        private void MostrarImagen(int indice)
        {
            imagenActual = indice;
            string ruta = imagenesCarrusel[indice];

            imgCarrusel.Source = new BitmapImage(new Uri($"pack://application:,,,/{ruta}"));
            txtCarruselTitulo.Text = TituloDeImagen(ruta);
            txtCarruselPosicion.Text = $"{indice + 1} / {imagenesCarrusel.Count}";

            // Pequeña animación de aparición (fundido)
            imgCarrusel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(600)));
        }

        // Títulos "bonitos" de las imágenes conocidas (nombre de archivo -> título)
        private static readonly Dictionary<string, string> TitulosConocidos = new Dictionary<string, string>
        {
            ["juego1"] = "Anime Fighters",
            ["juego2"] = "Minecraft",
            ["juego3"] = "Super Mario Bros. Wonder",
            ["hollow_knight"] = "Hollow Knight",
            ["stardew_valley"] = "Stardew Valley",
            ["hades_ii"] = "Hades II",
            ["elden_ring"] = "Elden Ring",
            ["baldurs_gate_3"] = "Baldur's Gate 3",
            ["cyberpunk_2077"] = "Cyberpunk 2077",
            ["it_takes_two"] = "It Takes Two",
            ["rocket_league"] = "Rocket League",
            ["celeste"] = "Celeste",
            ["portal_2"] = "Portal 2"
        };

        // Título a mostrar según el nombre del archivo
        private static string TituloDeImagen(string ruta)
        {
            string nombre = Path.GetFileNameWithoutExtension(ruta);
            if (TitulosConocidos.TryGetValue(nombre, out string? titulo))
                return titulo;

            // Si no está en la lista: "mi_juego_nuevo" -> "Mi Juego Nuevo"
            var palabras = nombre.Replace('-', '_').Split('_', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(p => char.ToUpper(p[0]) + p.Substring(1));
            return string.Join(" ", palabras);
        }

        private void CarruselAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (imagenesCarrusel.Count == 0) return;
            MostrarImagen((imagenActual - 1 + imagenesCarrusel.Count) % imagenesCarrusel.Count);
            temporizadorCarrusel.Stop(); temporizadorCarrusel.Start();   // reinicia la cuenta de 4 s
        }

        private void CarruselSiguiente_Click(object sender, RoutedEventArgs e)
        {
            if (imagenesCarrusel.Count == 0) return;
            MostrarImagen((imagenActual + 1) % imagenesCarrusel.Count);
            temporizadorCarrusel.Stop(); temporizadorCarrusel.Start();
        }

        // ================= DATOS DE EJEMPLO =================
        // (títulos y precios de ejemplo para la maqueta)

        private static ImageSource Portada(string archivo) =>
            new BitmapImage(new Uri($"pack://application:,,,/Imagenes/{archivo}"));

        private static Brush Pincel(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

        private void CargarDatos()
        {
            icDestacados.ItemsSource = new List<Juego>
            {
                new Juego("Anime Fighters", "Lucha", "29,99 €", "#C0392B", "Ver ficha", Portada("juego1.jpg")),
                new Juego("Minecraft", "Sandbox · Supervivencia", "26,95 €", "#27AE60", "Ver ficha", Portada("juego2.jpg")),
                new Juego("Super Mario Bros. Wonder", "Plataformas", "59,99 €", "#E67E22", "Ver ficha", Portada("juego3.jpg")),
                new Juego("Hollow Knight", "Metroidvania", "14,99 €", "#34495E", "Ver ficha"),
                new Juego("Stardew Valley", "Simulación · Granja", "13,99 €", "#16A085", "Ver ficha")
            };

            misJuegos.AddRange(new[]
            {
                new Juego("Minecraft", "Sandbox", "", "#27AE60", "", Portada("juego2.jpg")) { Horas = "124 h jugadas" },
                new Juego("The Legend of Zelda: Tears of the Kingdom", "Aventura", "", "#2980B9", "") { Horas = "87 h jugadas" },
                new Juego("Rocket League", "Deportes", "", "#8E44AD", "") { Horas = "45 h jugadas" },
                new Juego("Celeste", "Plataformas", "", "#D35400", "") { Horas = "12 h jugadas" },
                new Juego("Portal 2", "Puzles", "", "#7F8C8D", "") { Horas = "9 h jugadas" }
            });
            icMisJuegos.ItemsSource = misJuegos;
            txtResumenBiblioteca.Text = $"Tienes {misJuegos.Count} juegos en tu biblioteca.";

            // La Tienda ya no usa datos de ejemplo: se carga de MySQL en CargarTienda()

            publicaciones.Add(new Publicacion("profesor", "Recordad: la Práctica 4 se entrega el domingo 13 a las 23:59.", "hace 1 h"));
            publicaciones.Add(new Publicacion("alumno", "¿Alguien para una partida de Rocket League esta noche?", "hace 3 h"));
            publicaciones.Add(new Publicacion("admin", "Este fin de semana hay torneo de la comunidad. ¡Apuntaos!", "ayer"));
            icPublicaciones.ItemsSource = publicaciones;
        }

        private void CargarPerfil()
        {
            txtPerfilNombre.Text = usuario;
            txtPerfilInicial.Text = usuario.Length > 0 ? usuario.Substring(0, 1).ToUpper() : "?";
            var es = new CultureInfo("es-ES");
            txtPerfilMiembro.Text = $"Miembro desde {DateTime.Now.ToString("MMMM 'de' yyyy", es)}";
            txtStatJuegos.Text = misJuegos.Count.ToString();
            txtStatHoras.Text = misJuegos.Sum(j => int.Parse(j.Horas.Split(' ')[0])).ToString();
        }

        // ================= TIENDA (Práctica 4) =================

        /// <summary>
        /// Carga los juegos de la tabla Juegos y marca los que ya están en el carrito
        /// del usuario. Si MySQL no responde, la Home sigue funcionando y se avisa.
        /// </summary>
        private void CargarTienda()
        {
            try
            {
                usuarioId = UsuarioRepositorio.ObtenerId(usuario);
                var juegos = JuegoRepositorio.ObtenerTodos();
                var enCarrito = usuarioId > 0 ? CarritoRepositorio.ObtenerIds(usuarioId) : new HashSet<int>();

                catalogo.Clear();
                foreach (var juego in juegos)
                {
                    juego.EnCarrito = enCarrito.Contains(juego.Id);
                    catalogo.Add(juego);
                }

                icTienda.ItemsSource = catalogo;
                vistaCatalogo = CollectionViewSource.GetDefaultView(catalogo);
                interprete = new InterpreteComandos(catalogo);
                txtTiendaAviso.Visibility = Visibility.Collapsed;
                ActualizarContadorCarrito();
            }
            catch (MySqlException)
            {
                txtTiendaAviso.Text = "No se puede conectar con la base de datos: la Tienda y el carrito no están disponibles. " +
                                      "Compruebe que MySQL está en marcha y que se ha ejecutado BaseDatos/database.sql.";
                txtTiendaAviso.Visibility = Visibility.Visible;
            }
        }

        private void ActualizarContadorCarrito()
        {
            articulosCarrito = catalogo.Count(j => j.EnCarrito);
            decimal total = catalogo.Where(j => j.EnCarrito).Sum(j => j.Precio);
            txtCarrito.Text = $"🛒 {articulosCarrito} · {total:0.00} €";
        }

        // Vuelve a leer qué juegos hay en el carrito (p. ej. tras cerrar la ventana del carrito)
        private void SincronizarCarrito()
        {
            try
            {
                var ids = CarritoRepositorio.ObtenerIds(usuarioId);
                foreach (var juego in catalogo)
                    juego.EnCarrito = ids.Contains(juego.Id);
                ActualizarContadorCarrito();
            }
            catch (MySqlException)
            {
                txtEstado.Text = "No se puede conectar con la base de datos.";
            }
        }

        // Evento enrutado del componente: llega aquí desde CUALQUIER TarjetaJuego
        private void Tarjeta_AgregadoAlCarrito(object sender, CarritoEventArgs e)
        {
            var juego = catalogo.FirstOrDefault(j => j.Id == e.JuegoId);
            if (juego != null) AgregarAlCarrito(juego);
        }

        /// <summary>Inserta en la tabla Carrito y devuelve el mensaje para el usuario.</summary>
        private string AgregarAlCarrito(JuegoCatalogo juego)
        {
            string mensaje;
            if (usuarioId <= 0)
            {
                mensaje = "Inicia sesión con un usuario registrado para usar el carrito.";
            }
            else
            {
                try
                {
                    if (CarritoRepositorio.Agregar(usuarioId, juego.Id))
                        mensaje = $"«{juego.Titulo}» añadido al carrito.";
                    else
                        mensaje = $"«{juego.Titulo}» ya estaba en el carrito.";
                    juego.EnCarrito = true;
                    ActualizarContadorCarrito();
                }
                catch (MySqlException)
                {
                    mensaje = "No se puede conectar con la base de datos. El juego no se ha añadido.";
                }
            }
            txtEstado.Text = mensaje;
            return mensaje;
        }

        private void Tarjeta_VerDetalle(object sender, CarritoEventArgs e)
        {
            var juego = catalogo.FirstOrDefault(j => j.Id == e.JuegoId);
            if (juego == null) return;
            string precio = juego.Precio == 0 ? "Gratis" : $"{juego.Precio:0.00} €";
            string estado = juego.EnCarrito ? "\n\n✓ Está en tu carrito." : "";
            MessageBox.Show(this, $"{juego.Titulo}\n\nPlataforma: {juego.Plataforma}\nGénero: {juego.Genero}\nPrecio: {precio}\n\n{juego.Descripcion}{estado}",
                            "Ficha del juego", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AbrirCarrito_Click(object sender, RoutedEventArgs e) => AbrirCarrito();

        private void AbrirCarrito()
        {
            if (usuarioId <= 0)
            {
                txtEstado.Text = "El carrito necesita conexión con la base de datos y un usuario registrado.";
                return;
            }

            var ventana = new CarritoWindow(usuarioId, usuario) { Owner = this };
            // La ventana del carrito usa los mismos colores que el tema activo
            foreach (string clave in new[] { "FondoBrush", "PanelBrush", "TarjetaBrush", "TextoBrush",
                                             "TextoSuaveBrush", "BordeBrush", "AcentoBrush", "HoverBrush" })
                ventana.Resources[clave] = Resources[clave];

            carritoAbierto = true;          // los gestos se ignoran mientras está abierta
            ventana.ShowDialog();
            carritoAbierto = false;
            if (ventana.HayCambios) SincronizarCarrito();
        }

        // ================= INTERFAZ NATURAL: VOZ (Práctica 4 · UD2) =================

        private void BtnMicro_Click(object sender, RoutedEventArgs e)
        {
            // Se crea la primera vez que se pulsa (así la app no pide el micrófono al arrancar)
            voz ??= CrearAsistenteVoz();

            if (!voz.Disponible)
            {
                txtVozEstado.Text = "⚠ " + voz.Estado;
                return;
            }

            if (voz.Escuchando)
            {
                voz.Desactivar();
                btnMicro.Content = "🎤 Activar voz";
                txtVozEstado.Text = "Voz desactivada.";
            }
            else
            {
                voz.Activar();
                btnMicro.Content = "⏹ Desactivar voz";
                txtVozEstado.Text = "🎤 Escuchando… " + voz.Estado + " Prueba: «buscar celeste», «añadir hades dos», «ver carrito».";
                voz.Hablar("Te escucho");
            }
        }

        private AsistenteVoz CrearAsistenteVoz()
        {
            var asistente = new AsistenteVoz();
            asistente.FraseReconocida += (frase, confianza) =>
                Dispatcher.BeginInvoke(() => EjecutarOrden(frase, porVoz: true, confianza));
            asistente.FraseRechazada += frase =>
                Dispatcher.BeginInvoke(() => InteraccionNoReconocida(frase));
            asistente.Iniciar(interprete.FrasesGramatica());
            return asistente;
        }

        // Lo que no encaja con ninguna orden: se avisa y no se hace nada más
        private void InteraccionNoReconocida(string frase)
        {
            string oido = string.IsNullOrWhiteSpace(frase) ? "" : $" («{frase}»)";
            txtVozEstado.Text = $"⚠ Interacción no reconocida{oido}. Di «ayuda» para ver las órdenes.";
            txtEstado.Text = "Interacción no reconocida.";
            voz?.Hablar("Interacción no reconocida");
        }

        // Prueba de la voz sin micrófono: la orden escrita se convierte en audio
        // y ese audio pasa por el mismo reconocedor que el micrófono
        private async void DecirOrden_Click(object sender, RoutedEventArgs e)
        {
            string frase = txtOrden.Text.Trim();
            if (frase.Length == 0)
            {
                txtVozEstado.Text = "Escribe primero la orden que quieres decir (por ejemplo «buscar celeste»).";
                return;
            }

            voz ??= CrearAsistenteVoz();
            if (!voz.HayReconocedor)
            {
                txtVozEstado.Text = "⚠ " + voz.Estado;
                return;
            }

            txtVozEstado.Text = $"🔊 Diciendo «{frase}» y reconociendo el audio…";
            btnDecir.IsEnabled = false;
            try
            {
                await Task.Run(() => voz.ProbarConAudio(frase));   // no bloquea la ventana
            }
            catch (Exception ex)
            {
                txtVozEstado.Text = "⚠ No se ha podido hacer la prueba de voz: " + ex.Message;
            }
            finally
            {
                btnDecir.IsEnabled = true;
            }
        }

        private void EjecutarOrden_Click(object sender, RoutedEventArgs e) => EjecutarOrdenEscrita();

        private void TxtOrden_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) EjecutarOrdenEscrita();
        }

        private void EjecutarOrdenEscrita()
        {
            string texto = txtOrden.Text.Trim();
            if (texto.Length == 0)
            {
                MostrarTodosLosJuegos();
                txtVozEstado.Text = "Mostrando todos los juegos.";
                return;
            }
            EjecutarOrden(texto, porVoz: false);
        }

        /// <summary>
        /// Punto único para las órdenes, vengan del micrófono o del teclado.
        /// </summary>
        private void EjecutarOrden(string frase, bool porVoz, float confianza = 1f)
        {
            Comando comando = interprete.Interpretar(frase);
            string respuesta;

            switch (comando.Tipo)
            {
                case TipoComando.Buscar:
                    respuesta = Buscar(comando);
                    break;

                case TipoComando.Agregar when comando.Juego != null:
                    respuesta = AgregarPorOrden(comando.Juego);
                    break;

                case TipoComando.VerCarrito:
                    respuesta = "Abriendo el carrito.";
                    Responder(frase, respuesta, porVoz, confianza);
                    AbrirCarrito();
                    return;

                case TipoComando.MostrarTodo:
                    MostrarTodosLosJuegos();
                    respuesta = $"Mostrando los {catalogo.Count} juegos.";
                    break;

                case TipoComando.Ayuda:
                    respuesta = "Puedes decir: buscar y un juego, añadir y un juego, ver carrito o mostrar todo.";
                    break;

                default:
                    if (porVoz)
                    {
                        InteraccionNoReconocida(frase);
                        return;
                    }
                    // Texto escrito que no es una orden: se usa como búsqueda libre (título, género o plataforma)
                    respuesta = Buscar(new Comando(TipoComando.Buscar, null, comando.Busqueda));
                    break;
            }

            Responder(frase, respuesta, porVoz, confianza);
        }

        private void Responder(string frase, string respuesta, bool porVoz, float confianza)
        {
            string origen = porVoz ? $"🎤 «{frase}» ({confianza:P0})" : $"⌨ «{frase}»";
            txtVozEstado.Text = $"{origen} → {respuesta}";
            if (porVoz || voz?.Escuchando == true) voz?.Hablar(respuesta);
        }

        private string Buscar(Comando comando)
        {
            MostrarSeccion("Tienda");
            if (vistaCatalogo == null) return "La tienda no está disponible.";

            if (comando.Juego != null)
            {
                int id = comando.Juego.Id;
                vistaCatalogo.Filter = o => ((JuegoCatalogo)o).Id == id;
                return $"Aquí tienes {comando.Juego.Titulo}.";
            }

            string consulta = InterpreteComandos.Normalizar(comando.Busqueda);
            vistaCatalogo.Filter = o =>
            {
                var j = (JuegoCatalogo)o;
                return InterpreteComandos.Normalizar($"{j.Titulo} {j.Genero} {j.Plataforma}").Contains(consulta);
            };
            int encontrados = catalogo.Count(j => vistaCatalogo.Filter(j));
            return encontrados switch
            {
                0 => $"No hay juegos que coincidan con «{comando.Busqueda}».",
                1 => "He encontrado un juego.",
                _ => $"He encontrado {encontrados} juegos."
            };
        }

        private void MostrarTodosLosJuegos()
        {
            if (vistaCatalogo != null) vistaCatalogo.Filter = null;
            txtOrden.Clear();
        }

        /// <summary>
        /// Añadir por orden (voz o texto): se localiza la TarjetaJuego en pantalla y se
        /// le pide que lance su evento, de modo que el flujo es idéntico al del botón.
        /// </summary>
        private string AgregarPorOrden(JuegoCatalogo juego)
        {
            MostrarSeccion("Tienda");
            if (juego.EnCarrito) return $"{juego.Titulo} ya está en tu carrito.";

            // Si el juego está oculto por una búsqueda, se enseña solo ese
            if (vistaCatalogo != null && vistaCatalogo.Filter != null && !vistaCatalogo.Filter(juego))
                vistaCatalogo.Filter = o => ((JuegoCatalogo)o).Id == juego.Id;

            var tarjeta = BuscarTarjeta(juego);
            if (tarjeta != null)
            {
                tarjeta.BringIntoView();
                tarjeta.SolicitarAgregar();          // -> Tarjeta_AgregadoAlCarrito -> AgregarAlCarrito
                return txtEstado.Text;
            }
            return AgregarAlCarrito(juego);          // plan B: sin tarjeta visible
        }

        // Devuelve el componente que pinta un juego dentro del ItemsControl
        private TarjetaJuego? BuscarTarjeta(JuegoCatalogo juego)
        {
            icTienda.UpdateLayout();
            if (icTienda.ItemContainerGenerator.ContainerFromItem(juego) is ContentPresenter contenedor)
            {
                contenedor.ApplyTemplate();
                if (VisualTreeHelper.GetChildrenCount(contenedor) > 0)
                    return VisualTreeHelper.GetChild(contenedor, 0) as TarjetaJuego;
            }
            return null;
        }

        // ================= NAVEGACIÓN =================

        // Todos los botones de menú llaman aquí; su Tag dice qué sección abrir
        private void Navegar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button boton && boton.Tag is string seccion)
            {
                if (seccion == "Tienda") CargarTienda();   // vuelve a leer la tabla Juegos (altas nuevas)
                MostrarSeccion(seccion);
            }
        }

        private void MostrarSeccion(string seccion)
        {
            foreach (var panel in paneles.Values)
                panel.Visibility = Visibility.Collapsed;
            paneles[seccion].Visibility = Visibility.Visible;

            // Resalta el botón de la sección activa
            foreach (var boton in botonesNav.Values)
                boton.ClearValue(BackgroundProperty);
            botonesNav[seccion].Background = (Brush)FindResource("HoverBrush");
        }

        // ================= ACCIONES =================

        // Botón "Ver ficha" de las tarjetas de Destacados
        // (la Tienda usa el componente TarjetaJuego y su evento AgregadoAlCarrito)
        private void TarjetaBoton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: Juego juego }) return;
            MessageBox.Show($"{juego.Titulo}\n\nGénero: {juego.Genero}\nPrecio: {juego.Precio}",
                            "Ficha del juego", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Jugar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: Juego juego })
                txtEstado.Text = $"▶ Iniciando «{juego.Titulo}»…";
        }

        private void TemaOscuro_Changed(object sender, RoutedEventArgs e)
        {
            bool oscuro = chkTemaOscuro.IsChecked == true;
            Resources["FondoBrush"]      = Pincel(oscuro ? "#171A21" : "#F3F4F6");
            Resources["PanelBrush"]      = Pincel(oscuro ? "#1B2838" : "#FFFFFF");
            Resources["TarjetaBrush"]    = Pincel(oscuro ? "#22344A" : "#E9EDF2");
            Resources["TextoBrush"]      = Pincel(oscuro ? "#E6EDF3" : "#111827");
            Resources["TextoSuaveBrush"] = Pincel(oscuro ? "#8F98A0" : "#6B7280");
            Resources["BordeBrush"]      = Pincel(oscuro ? "#2A3F5A" : "#D1D5DB");
            Resources["AcentoBrush"]     = Pincel(oscuro ? "#1A9FFF" : "#2563EB");
            Resources["HoverBrush"]      = Pincel(oscuro ? "#2A475E" : "#DCE3EC");

            // Vuelve a resaltar la sección activa con el color del nuevo tema
            var activa = paneles?.FirstOrDefault(p => p.Value.Visibility == Visibility.Visible).Key;
            if (activa != null) MostrarSeccion(activa);
        }

        private void GuardarConfiguracion_Click(object sender, RoutedEventArgs e)
        {
            string idioma = (cbIdioma.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Español";
            string avisos = chkNotificaciones.IsChecked == true ? "sí" : "no";
            txtEstado.Text = $"✔ Configuración guardada · Idioma: {idioma} · Notificaciones: {avisos} · Volumen: {sldVolumen.Value:0} %";
        }

        private void Publicar_Click(object sender, RoutedEventArgs e)
        {
            string texto = txtNuevaPublicacion.Text.Trim();
            if (texto.Length == 0)
            {
                txtEstado.Text = "Escribe algo antes de publicar.";
                return;
            }
            publicaciones.Insert(0, new Publicacion(usuario, texto, "ahora mismo"));
            txtNuevaPublicacion.Clear();
            txtEstado.Text = "Publicación compartida con la comunidad.";
        }

        private void EnviarSoporte_Click(object sender, RoutedEventArgs e)
        {
            if (cbAsunto.SelectedIndex < 0 || txtMensajeSoporte.Text.Trim().Length == 0)
            {
                txtSoporteResultado.Foreground = Brushes.IndianRed;
                txtSoporteResultado.Text = "Elige un asunto y escribe tu mensaje.";
                return;
            }
            int ticket = new Random().Next(1000, 9999);
            txtSoporteResultado.Foreground = Brushes.MediumSeaGreen;
            txtSoporteResultado.Text = $"Consulta enviada. Nº de ticket: #{ticket}";
            txtMensajeSoporte.Clear();
            cbAsunto.SelectedIndex = -1;
        }

        private void EditarPerfil_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("La edición del perfil estará disponible próximamente.",
                            "Mi perfil", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Cerrar sesión: vuelve al login (prueba de regresión TC 02)
        private void BtnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }
    }

    // Un juego del catálogo
    public class Juego
    {
        public string Titulo { get; }
        public string Genero { get; }
        public string Precio { get; }
        public Brush ColorFondo { get; }
        public string TextoBoton { get; }
        public ImageSource? Imagen { get; }
        public string Horas { get; set; } = "0 h jugadas";
        public string Inicial => Titulo.Substring(0, 1);

        public Juego(string titulo, string genero, string precio, string colorHex,
                     string textoBoton, ImageSource? imagen = null)
        {
            Titulo = titulo;
            Genero = genero;
            Precio = precio;
            ColorFondo = (SolidColorBrush)new BrushConverter().ConvertFromString(colorHex)!;
            TextoBoton = textoBoton;
            Imagen = imagen;
        }
    }

    // Una publicación de la comunidad
    public class Publicacion
    {
        public string Autor { get; }
        public string Texto { get; }
        public string Hace { get; }

        public Publicacion(string autor, string texto, string hace)
        {
            Autor = autor;
            Texto = texto;
            Hace = hace;
        }
    }
}
