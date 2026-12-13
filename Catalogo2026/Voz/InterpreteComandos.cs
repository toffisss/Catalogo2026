using System.Globalization;
using System.Text;
using Catalogo2026.Modelos;

namespace Catalogo2026.Voz
{
    public enum TipoComando { Buscar, Agregar, VerCarrito, MostrarTodo, Ayuda, Desconocido }

    /// <summary>Resultado de interpretar una frase.</summary>
    /// <param name="Tipo">Qué quiere hacer el usuario.</param>
    /// <param name="Juego">Juego al que se refiere (si se ha reconocido alguno).</param>
    /// <param name="Busqueda">Texto libre a buscar cuando no coincide ningún juego.</param>
    public record Comando(TipoComando Tipo, JuegoCatalogo? Juego = null, string Busqueda = "");

    /// <summary>
    /// Traduce una frase (dicha o escrita) a un comando del catálogo.
    /// No depende del micrófono: el reconocedor de voz y el cuadro de texto
    /// usan exactamente la misma lógica, así se puede probar sin hablar.
    /// </summary>
    public class InterpreteComandos
    {
        private static readonly string[] VerbosBuscar = { "buscar", "busca", "encuentra", "encontrar" };
        private static readonly string[] VerbosAgregar = { "anadir", "anade", "agregar", "agrega", "comprar", "compra", "meter", "mete" };
        private static readonly string[] FrasesCarrito = { "ver carrito", "ver el carrito", "abrir carrito", "abre el carrito", "mostrar carrito", "carrito" };
        private static readonly string[] FrasesTodo = { "mostrar todo", "ver todo", "mostrar todos", "todos los juegos", "limpiar busqueda", "quitar filtro" };

        // alias hablado (normalizado) -> juego
        private readonly Dictionary<string, JuegoCatalogo> alias = new();

        public InterpreteComandos(IEnumerable<JuegoCatalogo> juegos)
        {
            foreach (var juego in juegos)
                alias[AliasHablado(juego.Titulo)] = juego;
        }

        /// <summary>Formas habladas de los títulos (para la gramática del reconocedor).</summary>
        public IEnumerable<string> Alias => alias.Keys;

        /// <summary>Todas las frases que entiende el reconocedor de voz.</summary>
        public List<string> FrasesGramatica()
        {
            var frases = new List<string> { "ver carrito", "abrir carrito", "mostrar todo", "ayuda" };
            foreach (string titulo in alias.Keys)
            {
                frases.Add($"buscar {titulo}");
                frases.Add($"añadir {titulo}");
                frases.Add($"añadir {titulo} al carrito");
                frases.Add($"comprar {titulo}");
            }
            return frases;
        }

        public Comando Interpretar(string frase)
        {
            string texto = Normalizar(frase);
            if (texto.Length == 0) return new Comando(TipoComando.Desconocido);

            if (texto == "ayuda" || texto.StartsWith("que puedo decir"))
                return new Comando(TipoComando.Ayuda);
            if (FrasesTodo.Contains(texto))
                return new Comando(TipoComando.MostrarTodo);
            if (FrasesCarrito.Contains(texto))
                return new Comando(TipoComando.VerCarrito);

            if (EmpiezaPor(texto, VerbosAgregar, out string resto))
            {
                resto = QuitarFinal(resto, "al carrito", "a la cesta");
                var juego = BuscarJuego(resto);
                return juego == null
                    ? new Comando(TipoComando.Desconocido, Busqueda: resto)
                    : new Comando(TipoComando.Agregar, juego);
            }

            if (EmpiezaPor(texto, VerbosBuscar, out resto))
                return new Comando(TipoComando.Buscar, BuscarJuego(resto), resto);

            // Solo el nombre de un juego: se interpreta como búsqueda
            var soloJuego = BuscarJuego(texto);
            return soloJuego != null
                ? new Comando(TipoComando.Buscar, soloJuego, texto)
                : new Comando(TipoComando.Desconocido, Busqueda: texto);
        }

        /// <summary>
        /// Coincidencia exacta; si no, el alias que contiene lo dicho (o al revés);
        /// si no, el que más palabras comparte. Null si no hay ninguna palabra en común.
        /// </summary>
        public JuegoCatalogo? BuscarJuego(string consulta)
        {
            string q = Normalizar(consulta);
            if (q.Length == 0) return null;
            if (alias.TryGetValue(q, out var exacto)) return exacto;

            var contiene = alias.Where(a => a.Key.Contains(q) || q.Contains(a.Key))
                                .OrderBy(a => Math.Abs(a.Key.Length - q.Length)).FirstOrDefault();
            if (contiene.Value != null) return contiene.Value;

            var palabras = q.Split(' ').Where(p => p.Length > 2).ToHashSet();
            var mejor = alias.Select(a => (juego: a.Value, comunes: a.Key.Split(' ').Count(palabras.Contains)))
                             .Where(x => x.comunes > 0)
                             .OrderByDescending(x => x.comunes).FirstOrDefault();
            return mejor.juego;
        }

        // ----------------------------------------------------------------- utilidades

        private static bool EmpiezaPor(string texto, string[] verbos, out string resto)
        {
            foreach (string verbo in verbos)
            {
                if (texto == verbo || texto.StartsWith(verbo + " "))
                {
                    resto = texto.Substring(verbo.Length).Trim();
                    return true;
                }
            }
            resto = "";
            return false;
        }

        private static string QuitarFinal(string texto, params string[] finales)
        {
            foreach (string final in finales)
                if (texto.EndsWith(" " + final)) return texto[..^(final.Length + 1)].Trim();
            return texto;
        }

        /// <summary>
        /// Cómo se pronuncia un título: "Baldur's Gate 3" -> "baldurs gate tres",
        /// "Hades II" -> "hades dos". Es la forma que se mete en la gramática.
        /// </summary>
        public static string AliasHablado(string titulo) => Normalizar(titulo);

        /// <summary>
        /// Minúsculas, sin tildes ni signos, números romanos (II, III, IV) y cifras
        /// pasadas a palabras y espacios simples. Se aplica a lo dicho y a los títulos.
        /// </summary>
        public static string Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";

            string sinTildes = new string(texto.Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray()).Normalize(NormalizationForm.FormC).ToLowerInvariant();

            var limpio = new StringBuilder();
            foreach (char c in sinTildes)
            {
                if (c == '\'') continue;                          // baldur's -> baldurs
                limpio.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }

            var palabras = limpio.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(p => p switch
                                 {
                                     "ii" => "dos",
                                     "iii" => "tres",
                                     "iv" => "cuatro",
                                     _ when p.All(char.IsDigit) && p.Length <= 4 => NumeroEnLetras(int.Parse(p)),
                                     _ => p
                                 });
            return string.Join(' ', palabras);
        }

        private static readonly string[] Unidades =
        {
            "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez",
            "once", "doce", "trece", "catorce", "quince", "dieciseis", "diecisiete", "dieciocho", "diecinueve", "veinte",
            "veintiuno", "veintidos", "veintitres", "veinticuatro", "veinticinco", "veintiseis", "veintisiete", "veintiocho", "veintinueve"
        };
        private static readonly string[] Decenas = { "", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa" };
        private static readonly string[] Centenas = { "", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos" };

        /// <summary>0..9999 en palabras, sin tildes: 2077 -> "dos mil setenta y siete".</summary>
        public static string NumeroEnLetras(int n)
        {
            if (n < 30) return Unidades[n];
            if (n < 100) return Decenas[n / 10] + (n % 10 == 0 ? "" : " y " + Unidades[n % 10]);
            if (n == 100) return "cien";
            if (n < 1000) return Centenas[n / 100] + (n % 100 == 0 ? "" : " " + NumeroEnLetras(n % 100));
            string miles = n / 1000 == 1 ? "mil" : NumeroEnLetras(n / 1000) + " mil";
            return n % 1000 == 0 ? miles : miles + " " + NumeroEnLetras(n % 1000);
        }
    }
}
