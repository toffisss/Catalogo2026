using Catalogo2026.Modelos;
using MySql.Data.MySqlClient;

namespace Catalogo2026.Datos
{
    /// <summary>
    /// Acceso a la tabla Carrito (relación usuario-juego) y al volcado a Pedidos.
    /// Todas las consultas son parametrizadas.
    /// </summary>
    public static class CarritoRepositorio
    {
        // Código de MySQL cuando se viola la clave primaria (juego ya en el carrito)
        private const int ErrorClaveDuplicada = 1062;

        /// <summary>
        /// Añade un juego al carrito del usuario.
        /// Devuelve false si ya estaba (la PK compuesta lo impide).
        /// </summary>
        public static bool Agregar(int usuarioId, int juegoId)
        {
            try
            {
                using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
                using var comando = new MySqlCommand(
                    "INSERT INTO Carrito (usuario_id, juego_id) VALUES (@usuario, @juego)", conexion);
                comando.Parameters.AddWithValue("@usuario", usuarioId);
                comando.Parameters.AddWithValue("@juego", juegoId);
                comando.ExecuteNonQuery();
                return true;
            }
            catch (MySqlException ex) when (ex.Number == ErrorClaveDuplicada)
            {
                return false;
            }
        }

        /// <summary>Quita un juego del carrito del usuario.</summary>
        public static void Quitar(int usuarioId, int juegoId)
        {
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using var comando = new MySqlCommand(
                "DELETE FROM Carrito WHERE usuario_id = @usuario AND juego_id = @juego", conexion);
            comando.Parameters.AddWithValue("@usuario", usuarioId);
            comando.Parameters.AddWithValue("@juego", juegoId);
            comando.ExecuteNonQuery();
        }

        /// <summary>Vacía el carrito del usuario.</summary>
        public static void Vaciar(int usuarioId)
        {
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using var comando = new MySqlCommand("DELETE FROM Carrito WHERE usuario_id = @usuario", conexion);
            comando.Parameters.AddWithValue("@usuario", usuarioId);
            comando.ExecuteNonQuery();
        }

        /// <summary>Contenido del carrito: JOIN Carrito-Juegos, lo último añadido primero.</summary>
        public static List<LineaCarrito> ObtenerLineas(int usuarioId)
        {
            const string sql =
                "SELECT j.id, j.titulo, j.plataforma, j.genero, j.precio, j.imagen, j.descripcion, c.fecha_alta " +
                "FROM Carrito c JOIN Juegos j ON j.id = c.juego_id " +
                "WHERE c.usuario_id = @usuario ORDER BY c.fecha_alta DESC, j.titulo";

            var lineas = new List<LineaCarrito>();
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using var comando = new MySqlCommand(sql, conexion);
            comando.Parameters.AddWithValue("@usuario", usuarioId);
            using MySqlDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                var juego = JuegoRepositorio.Leer(lector);
                juego.EnCarrito = true;
                lineas.Add(new LineaCarrito { Juego = juego, FechaAlta = lector.GetDateTime(7) });
            }
            return lineas;
        }

        /// <summary>Ids de los juegos que el usuario tiene en el carrito.</summary>
        public static HashSet<int> ObtenerIds(int usuarioId)
        {
            var ids = new HashSet<int>();
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using var comando = new MySqlCommand("SELECT juego_id FROM Carrito WHERE usuario_id = @usuario", conexion);
            comando.Parameters.AddWithValue("@usuario", usuarioId);
            using MySqlDataReader lector = comando.ExecuteReader();
            while (lector.Read())
                ids.Add(lector.GetInt32(0));
            return ids;
        }

        /// <summary>
        /// Finaliza la compra (simulada, sin pasarela de pago): en UNA transacción
        /// crea el pedido, copia las líneas con el precio actual y vacía el carrito.
        /// Si algo falla, no se guarda nada (rollback). Devuelve el id del pedido.
        /// </summary>
        public static int FinalizarCompra(int usuarioId)
        {
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using MySqlTransaction transaccion = conexion.BeginTransaction();
            try
            {
                using var total = new MySqlCommand(
                    "SELECT COALESCE(SUM(j.precio), 0) FROM Carrito c JOIN Juegos j ON j.id = c.juego_id " +
                    "WHERE c.usuario_id = @usuario", conexion, transaccion);
                total.Parameters.AddWithValue("@usuario", usuarioId);
                decimal importe = Convert.ToDecimal(total.ExecuteScalar());

                using var pedido = new MySqlCommand(
                    "INSERT INTO Pedidos (usuario_id, total) VALUES (@usuario, @total)", conexion, transaccion);
                pedido.Parameters.AddWithValue("@usuario", usuarioId);
                pedido.Parameters.AddWithValue("@total", importe);
                pedido.ExecuteNonQuery();
                int pedidoId = (int)pedido.LastInsertedId;

                using var lineas = new MySqlCommand(
                    "INSERT INTO Pedido_Lineas (pedido_id, juego_id, precio_unitario) " +
                    "SELECT @pedido, j.id, j.precio FROM Carrito c JOIN Juegos j ON j.id = c.juego_id " +
                    "WHERE c.usuario_id = @usuario", conexion, transaccion);
                lineas.Parameters.AddWithValue("@pedido", pedidoId);
                lineas.Parameters.AddWithValue("@usuario", usuarioId);
                if (lineas.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("El carrito está vacío.");

                using var vaciar = new MySqlCommand("DELETE FROM Carrito WHERE usuario_id = @usuario", conexion, transaccion);
                vaciar.Parameters.AddWithValue("@usuario", usuarioId);
                vaciar.ExecuteNonQuery();

                transaccion.Commit();
                return pedidoId;
            }
            catch
            {
                transaccion.Rollback();
                throw;
            }
        }
    }
}
