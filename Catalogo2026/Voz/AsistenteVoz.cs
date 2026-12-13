using System.Globalization;
using System.IO;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace Catalogo2026.Voz
{
    /// <summary>
    /// Interfaz natural por voz (UD2): reconoce órdenes con una gramática cerrada
    /// (System.Speech, motor de Windows) y responde hablando.
    /// La gramática cerrada (solo las frases que el catálogo entiende) es mucho
    /// más fiable que el dictado libre y funciona sin conexión.
    /// </summary>
    public sealed class AsistenteVoz : IDisposable
    {
        /// <summary>Confianza mínima (0-1) para aceptar una frase.</summary>
        public const float ConfianzaMinima = 0.55f;

        private SpeechRecognitionEngine? reconocedor;
        private RecognizerInfo? infoReconocedor;
        private string[] frasesGramatica = Array.Empty<string>();
        private SpeechSynthesizer? sintetizador;

        /// <summary>True si hay reconocedor y micrófono listos.</summary>
        public bool Disponible { get; private set; }

        /// <summary>True mientras está escuchando.</summary>
        public bool Escuchando { get; private set; }

        /// <summary>Explicación para el usuario si no está disponible.</summary>
        public string Estado { get; private set; } = "Sin iniciar";

        /// <summary>Frase reconocida con confianza suficiente (texto, confianza).</summary>
        public event Action<string, float>? FraseReconocida;

        /// <summary>Se ha oído algo que no encaja (o con poca confianza).</summary>
        public event Action<string>? FraseRechazada;

        /// <summary>
        /// Crea el reconocedor (preferencia: es-ES, luego cualquier español, luego el primero)
        /// y carga la gramática. No lanza excepciones: si algo falla, Disponible = false.
        /// </summary>
        public void Iniciar(IEnumerable<string> frases)
        {
            try
            {
                var instalados = SpeechRecognitionEngine.InstalledRecognizers();
                RecognizerInfo? info =
                    instalados.FirstOrDefault(r => r.Culture.Name == "es-ES") ??
                    instalados.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es") ??
                    instalados.FirstOrDefault();

                if (info == null)
                {
                    Estado = "No hay ningún reconocedor de voz instalado en Windows. Usa el cuadro de órdenes escritas.";
                    return;
                }

                infoReconocedor = info;
                frasesGramatica = frases.Distinct().ToArray();
                reconocedor = new SpeechRecognitionEngine(info);
                reconocedor.LoadGrammar(CrearGramatica());
                reconocedor.SpeechRecognized += (s, e) =>
                {
                    if (e.Result.Confidence >= ConfianzaMinima)
                        FraseReconocida?.Invoke(e.Result.Text, e.Result.Confidence);
                    else
                        FraseRechazada?.Invoke(e.Result.Text);
                };
                reconocedor.SpeechRecognitionRejected += (s, e) => FraseRechazada?.Invoke(e.Result?.Text ?? "");

                reconocedor.SetInputToDefaultAudioDevice();   // lanza excepción si no hay micrófono
                Disponible = true;
                Estado = info.Culture.TwoLetterISOLanguageName == "es"
                    ? $"Voz lista ({info.Culture.Name})."
                    : $"Voz lista, pero el reconocedor es {info.Culture.Name}: instala el paquete de voz en español para mejores resultados.";
            }
            catch (Exception ex)   // sin micrófono, sin reconocedor, gramática no válida...
            {
                Disponible = false;
                Estado = "No se ha podido usar el micrófono: " + ex.Message;
            }

            IniciarSintetizador();
        }

        // Gramática cerrada: solo las frases que entiende el catálogo
        private Grammar CrearGramatica()
        {
            var constructor = new GrammarBuilder(new Choices(frasesGramatica))
            {
                Culture = infoReconocedor!.Culture   // la gramática debe tener la misma cultura que el motor
            };
            return new Grammar(constructor) { Name = "Catalogo" };
        }

        /// <summary>
        /// Prueba de voz SIN micrófono: la frase se convierte en audio con la síntesis
        /// de voz de Windows, se reproduce por los altavoces y ese mismo audio se pasa
        /// por el reconocedor (mismo motor y misma gramática que con el micrófono).
        /// Lanza FraseReconocida o FraseRechazada igual que si se hubiera hablado.
        /// </summary>
        public void ProbarConAudio(string frase)
        {
            if (infoReconocedor == null)
            {
                FraseRechazada?.Invoke(frase);
                return;
            }

            using var audio = new MemoryStream();
            using (var generador = new SpeechSynthesizer())
            {
                var voz = generador.GetInstalledVoices(infoReconocedor.Culture).FirstOrDefault(v => v.Enabled);
                if (voz != null) generador.SelectVoice(voz.VoiceInfo.Name);
                generador.SetOutputToWaveStream(audio);
                generador.Speak(frase);
            }

            // Se oye la frase (útil para el vídeo de la prueba)
            audio.Position = 0;
            try { new System.Media.SoundPlayer(audio).PlaySync(); } catch (Exception) { /* sin altavoces */ }

            audio.Position = 0;
            using var motor = new SpeechRecognitionEngine(infoReconocedor);
            motor.LoadGrammar(CrearGramatica());
            motor.SetInputToWaveStream(audio);
            RecognitionResult? resultado = motor.Recognize();

            if (resultado != null && resultado.Confidence >= ConfianzaMinima)
                FraseReconocida?.Invoke(resultado.Text, resultado.Confidence);
            else
                FraseRechazada?.Invoke(resultado?.Text ?? frase);
        }

        /// <summary>True si hay reconocedor instalado (aunque no haya micrófono).</summary>
        public bool HayReconocedor => infoReconocedor != null;

        private void IniciarSintetizador()
        {
            try
            {
                sintetizador = new SpeechSynthesizer();
                var voz = sintetizador.GetInstalledVoices(new CultureInfo("es-ES")).FirstOrDefault(v => v.Enabled)
                          ?? sintetizador.GetInstalledVoices().FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "es");
                if (voz != null) sintetizador.SelectVoice(voz.VoiceInfo.Name);
                sintetizador.SetOutputToDefaultAudioDevice();
                sintetizador.Rate = 1;
            }
            catch (Exception)
            {
                sintetizador = null;   // sin voz de salida: la app sigue funcionando en silencio
            }
        }

        /// <summary>Empieza a escuchar de forma continua.</summary>
        public void Activar()
        {
            if (!Disponible || Escuchando || reconocedor == null) return;
            reconocedor.RecognizeAsync(RecognizeMode.Multiple);
            Escuchando = true;
        }

        /// <summary>Deja de escuchar.</summary>
        public void Desactivar()
        {
            if (!Escuchando || reconocedor == null) return;
            reconocedor.RecognizeAsyncCancel();
            Escuchando = false;
        }

        /// <summary>Respuesta hablada (no bloquea la interfaz).</summary>
        public void Hablar(string texto)
        {
            try
            {
                sintetizador?.SpeakAsyncCancelAll();
                sintetizador?.SpeakAsync(texto);
            }
            catch (Exception)
            {
                // Si falla el audio de salida no se interrumpe la aplicación
            }
        }

        public void Dispose()
        {
            Desactivar();
            reconocedor?.Dispose();
            sintetizador?.Dispose();
        }
    }
}
