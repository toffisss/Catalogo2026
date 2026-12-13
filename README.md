# Catalogo2026

**Autor:** Ever Osmar Toffoletti Allende

Catálogo de videojuegos en WPF (.NET 10) con MySQL. Prácticas de Desarrollo de Interfaces (2º DAM, IES Barajas).

- **Práctica 3:** login contra MySQL.
- **Práctica 4:** componente `TarjetaJuego` (biblioteca de controles), tienda desde MySQL, carrito por usuario e interfaces naturales por voz, gestos y realidad aumentada (marcador Hiro).

## Requisitos

- Visual Studio 2026 con la carga de trabajo «Desarrollo de escritorio de .NET»
- MySQL Server en localhost:3306
- Para la voz: micrófono y el reconocedor de voz de Windows (mejor en español)
- Para los gestos y la RA: webcam, el runtime de WebView2 (viene con Windows 10/11) e Internet la primera vez (MediaPipe, A-Frame y AR.js se descargan de jsDelivr; el modelo de gestos, de Google)

## Puesta en marcha

1. Ejecutar `BaseDatos/database.sql` en MySQL Workbench. Crea la BD, las tablas `Usuarios`, `Juegos`, `Carrito`, `Pedidos` y `Pedido_Lineas`, los datos de prueba y el usuario `catalogo_app`.
2. Abrir `Catalogo2026.slnx`, dejar `Catalogo2026` como proyecto de inicio y ejecutar. Los paquetes NuGet se restauran solos.

## Usuarios de prueba

admin / 1234 · alumno / dam2026 · profesor / prof123

## Funcionalidad

### Práctica 3
- Login contra la tabla `Usuarios`, alta de usuarios con control de duplicados.
- Bloqueo temporal tras 3 intentos fallidos y control de errores de conexión.
- Home con secciones (Destacados con carrusel, Mis juegos, Tienda, Comunidad, Soporte, Perfil, Configuración con tema oscuro/claro).

### Práctica 4
- **Componente `TarjetaJuego`** en el proyecto `Catalogo.Componentes` (aparece en el Cuadro de herramientas):
  - Propiedades `JuegoId`, `Titulo`, `Plataforma`, `Genero`, `Precio`, `Caratula`, `EnCarrito`, `TextoBoton`, `ColorAcento`, `Fondo`, `ColorTexto` (DependencyProperty con valor por defecto, `[Category]` y `[Description]`).
  - Eventos enrutados `AgregadoAlCarrito` y `VerDetalle` con `CarritoEventArgs` (id, título, plataforma y precio del juego).
  - Efecto al pasar el ratón: la tarjeta se acerca (escala) y la sombra se intensifica.
- **Tienda** cargada desde la tabla `Juegos`, con una tarjeta por juego.
- **Carrito** guardado en la tabla `Carrito` (relación N:M usuario-juego). Tiene su propia ventana con quitar, vaciar y **finalizar compra simulada**: en una transacción se crea el pedido en `Pedidos`/`Pedido_Lineas` y se vacía el carrito.
- **Interfaz natural por voz** (`System.Speech`) con gramática cerrada y respuesta hablada:
  - «buscar *juego*», «añadir *juego*» / «comprar *juego*», «ver carrito», «mostrar todo», «ayuda».
  - Las mismas órdenes se pueden escribir en el cuadro de la Tienda, que sirve para probar sin micrófono. Un texto que no es una orden se usa como búsqueda por título, género o plataforma.

- **Interfaz natural por gestos** (MediaPipe Gesture Recognizer en un `WebView2`, botón «✋ Gestos»). La página `Gestos/gestos.html` detecta la mano en la webcam y avisa a C# con `postMessage` cuando un gesto se mantiene estable:

  | Gesto | Acción |
  |---|---|
  | ✋ mano abierta | siguiente juego (la tarjeta se resalta) |
  | ☝ índice arriba | juego anterior |
  | 👍 pulgar arriba | añadir el juego seleccionado al carrito |
  | 👎 pulgar abajo | quitarlo del carrito |
  | ✌ victoria | abrir el carrito |
  | ✊ puño | mostrar todos los juegos |
  | 🤟 «te quiero» | leer la ficha del juego en voz alta |

- **Realidad aumentada con el marcador Hiro**, mediante A-Frame 1.6 y AR.js 3.4. Se abre con el botón «🕶 RA Hiro» de la Tienda.
  - Al enseñar el marcador `RA/hiro.png` a la webcam (en el móvil o impreso), aparece encima la caja del juego en 3D, con su carátula.
  - Con ◀ ▶ se cambia de juego, y con «Añadir al carrito» el juego se guarda en MySQL a través de la Home.
  - Los parámetros de cámara y el patrón Hiro están en local (`RA/camera_para.dat`, `RA/patt.hiro`).

## Estructura

- `BaseDatos/database.sql` – script completo de la BD
- `Catalogo.Componentes/TarjetaJuego.xaml(.cs)` – componente visual
- `Catalogo.Componentes/CarritoEventArgs.cs` – datos de los eventos del componente
- `Catalogo2026/DatabaseHelper.cs` – cadena de conexión
- `Catalogo2026/Datos/` – repositorios (`JuegoRepositorio`, `CarritoRepositorio`, `UsuarioRepositorio`)
- `Catalogo2026/Modelos/` – `JuegoCatalogo`, `LineaCarrito`
- `Catalogo2026/Voz/` – `AsistenteVoz` (micrófono y síntesis) e `InterpreteComandos` (frase → orden)
- `Catalogo2026/Gestos/gestos.html` y `MainWindow.Gestos.cs` – control por gestos
- `Catalogo2026/RA/` y `RealidadAumentadaWindow` – realidad aumentada con el marcador Hiro
- `Catalogo2026/NavegadorIntegrado.cs` – crea el WebView2 (cámara, host virtual `https://catalogo.local/`)
- `Catalogo2026/LoginWindow`, `MainWindow`, `CarritoWindow` – ventanas
- `Catalogo2026/Imagenes/` – carátulas

## Seguridad

- Todas las consultas son parametrizadas.
- El usuario MySQL `catalogo_app` tiene privilegios mínimos por tabla (por ejemplo, `Juegos` es solo lectura).
- La clave primaria compuesta de `Carrito` impide duplicados. Las claves ajenas usan `ON DELETE CASCADE`.
- Timeout de conexión de 5 s y mensajes controlados si MySQL no está disponible.

## Limitaciones

- Las contraseñas se guardan en texto plano. En producción se usaría hash con sal, por ejemplo BCrypt.
- La cadena de conexión está en el código. En producción iría en un archivo de configuración o en variables de entorno.
- La compra es simulada: no hay pasarela de pago.
- `System.Speech` solo funciona en Windows. Si no hay reconocedor o micrófono, la app lo indica y se pueden escribir las órdenes.
- Los gestos y la RA necesitan Internet para descargar las librerías (después quedan en la caché de WebView2).
