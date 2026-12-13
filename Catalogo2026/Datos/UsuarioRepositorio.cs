using MySql.Data.MySqlClient;

namespace Catalogo2026.Datos
{
    /// <summary>Consultas sobre la tabla Usuarios que necesita la Home.</summary>
    public static class UsuarioRepositorio
    {
        /// <summary>Id del usuario a partir de su nombre (UNIQUE). -1 si no existe.</summary>
        public static int ObtenerId(string nombreUsuario)
        {
            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            using var comando = new MySqlCommand(
                "SELECT id FROM Usuarios WHERE nombre_usuario = @usuario", conexion);
            comando.Parameters.AddWithValue("@usuario", nombreUsuario);
            object? resultado = comando.ExecuteScalar();
            return resultado == null ? -1 : Convert.ToInt32(resultado);
        }
    }
}
