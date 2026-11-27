using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Conserva la configuración de la práctica entre escenas (configuración → auditorio → resultados).
    /// La última configuración también se guarda en PlayerPrefs para precargar el formulario.
    /// </summary>
    public static class PracticeSessionStore
    {
        private const string LastConfigKey = "hearme.practice.lastConfig";

        /// <summary>Configuración de la sesión actual; null si aún no se ha configurado.</summary>
        public static PracticeConfig CurrentConfig { get; private set; }

        public static bool HasConfig => CurrentConfig != null;

        /// <summary>Resultado de la última sesión finalizada; null si aún no hay ninguna.</summary>
        public static PracticeResult LastResult { get; private set; }

        public static void SetResult(PracticeResult result)
        {
            LastResult = result;
            LastRecording = null; // Se asigna después si hubo grabación de voz.
            LastTranscription = null;
            LastAnalysis = null;
            CurrentRecordId = null;
            LastQuestions = null;
            IsDemo = false;
        }

        /// <summary>True cuando la sesión actual muestra datos de DEMOSTRACIÓN (no generados por Gemini ni por la voz del estudiante).</summary>
        public static bool IsDemo { get; set; }

        /// <summary>Audio de la última sesión (solo en memoria; se descarta al cerrar HearMe o al practicar de nuevo).</summary>
        public static HearMe.Audio.VoiceRecording LastRecording { get; private set; }

        public static void SetRecording(HearMe.Audio.VoiceRecording recording)
        {
            LastRecording = recording;
        }

        /// <summary>Transcripción de la última sesión (texto devuelto por Gemini); null si no se pidió.</summary>
        public static HearMe.AI.TranscriptionResponse LastTranscription { get; private set; }

        public static void SetTranscription(HearMe.AI.TranscriptionResponse transcription)
        {
            LastTranscription = transcription;
            LastAnalysis = null;
            LastQuestions = null;
        }

        /// <summary>Identificador de la práctica actual en el historial (null hasta que se guarda).</summary>
        public static string CurrentRecordId { get; set; }

        /// <summary>Análisis con IA de la última sesión; null si no se pidió o falló.</summary>
        public static HearMe.AI.AnalysisResponse LastAnalysis { get; private set; }

        public static void SetAnalysis(HearMe.AI.AnalysisResponse analysis)
        {
            LastAnalysis = analysis;
        }

        /// <summary>Preguntas del público de la última sesión con las respuestas y evaluaciones; null si no se pidieron.</summary>
        public static HearMe.AI.QuestionAnswer[] LastQuestions { get; set; }

        private static PracticeConfig fallbackConfig;

        /// <summary>
        /// Configuración a usar en el auditorio. Si se abrió la escena directamente (sin pasar por
        /// la configuración), usa la última guardada o valores por defecto, sin modificar CurrentConfig.
        /// </summary>
        public static PracticeConfig ActiveConfig
        {
            get
            {
                if (CurrentConfig != null)
                {
                    return CurrentConfig;
                }

                return fallbackConfig ?? (fallbackConfig = GetConfigForEditing());
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CurrentConfig = null;
            fallbackConfig = null;
            LastResult = null;
            LastRecording = null;
            LastTranscription = null;
            LastAnalysis = null;
            LastQuestions = null;
            IsDemo = false;
        }

        public static void SetConfig(PracticeConfig config)
        {
            CurrentConfig = config.Clone();
            CurrentConfig.topic = CurrentConfig.topic.Trim();
            PlayerPrefs.SetString(LastConfigKey, JsonUtility.ToJson(CurrentConfig));
            PlayerPrefs.Save();
        }

        /// <summary>Configuración actual, o la última guardada, o valores por defecto.</summary>
        public static PracticeConfig GetConfigForEditing()
        {
            if (CurrentConfig != null)
            {
                return CurrentConfig.Clone();
            }

            string json = PlayerPrefs.GetString(LastConfigKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    PracticeConfig saved = JsonUtility.FromJson<PracticeConfig>(json);
                    if (saved != null)
                    {
                        saved.targetMinutes = PracticeOptions.TargetMinutes[PracticeOptions.IndexOfMinutes(saved.targetMinutes)];
                        return saved;
                    }
                }
                catch (System.ArgumentException)
                {
                    // Datos corruptos: se ignoran y se usan los valores por defecto.
                }
            }

            return new PracticeConfig();
        }
    }
}
