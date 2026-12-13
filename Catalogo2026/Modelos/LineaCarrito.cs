namespace Catalogo2026.Modelos
{
    /// <summary>Una fila de la ventana del carrito (JOIN de Carrito con Juegos).</summary>
    public class LineaCarrito
    {
        public JuegoCatalogo Juego { get; init; } = new();
        public DateTime FechaAlta { get; init; }

        public string Titulo => Juego.Titulo;
        public string Plataforma => Juego.Plataforma;
        public decimal Precio => Juego.Precio;
        public string PrecioTexto => Precio == 0 ? "Gratis" : $"{Precio:0.00} €";
        public string FechaTexto => $"Añadido el {FechaAlta:dd/MM/yyyy HH:mm}";
    }
}
