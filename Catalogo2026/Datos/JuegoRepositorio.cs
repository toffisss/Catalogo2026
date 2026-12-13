using Catalogo2026.Modelos;
using MySql.Data.MySqlClient;

namespace Catalogo2026.Datos
{
    /// <summary>Consultas sobre la tabla Juegos.</summary>
    public static class JuegoRepositorio
    {
        /// <summary>Devuelve todos los juegos ordenados por título.</summary>
        public static List<JuegoCatalogo> ObtenerTodos()
        {
            const string sql =
                "SELECT id, titulo, plataforma, genero, precio, imagen, descripcion " +
                "FROM Juegos ORDER BY titulo";

            var juegos = new List<JuegoCatalogo>();
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using var comando = new MySqlCommand(sql, conexion);
            using MySqlDataReader lector = comando.ExecuteReader();
            while (lector.Read())
                juegos.Add(Leer(lector));
            return juegos;
        }

        // Convierte la fila actual del lector en un objeto (columnas en el orden del SELECT)
        internal static JuegoCatalogo Leer(MySqlDataReader lector) => new JuegoCatalogo
        {
            Id = lector.GetInt32(0),
            Titulo = lector.GetString(1),
            Plataforma = lector.GetString(2),
            Genero = lector.GetString(3),
            Precio = lector.GetDecimal(4),
            Imagen = lector.IsDBNull(5) ? null : lector.GetString(5),
            Descripcion = lector.IsDBNull(6) ? null : lector.GetString(6)
        };
    }
}
