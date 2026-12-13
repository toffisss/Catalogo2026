using System.Windows;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Datos que viajan con los eventos de <see cref="TarjetaJuego"/>
    /// (AgregadoAlCarrito y VerDetalle): qué juego ha pulsado el usuario.
    /// Hereda de RoutedEventArgs porque los eventos son enrutados (burbujean
    /// hasta la ventana), así un único manejador sirve para todas las tarjetas.
    /// </summary>
    public class CarritoEventArgs : RoutedEventArgs
    {
        /// <summary>Clave primaria del juego en la tabla Juegos.</summary>
        public int JuegoId { get; }

        /// <summary>Título del juego.</summary>
        public string Titulo { get; }

        /// <summary>Plataforma del juego (PC, PS5, Switch…).</summary>
        public string Plataforma { get; }

        /// <summary>Precio en euros en el momento de pulsar.</summary>
        public decimal Precio { get; }

        public CarritoEventArgs(RoutedEvent evento, object origen,
                                int juegoId, string titulo, string plataforma, decimal precio)
            : base(evento, origen)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
        }
    }
}
