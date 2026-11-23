using UnityEngine;

namespace HearMe.Audio
{
    /// <summary>
    /// Elección del estudiante sobre grabar su voz. Se pregunta en la pantalla de preparación de cada
    /// práctica; se recuerda la última elección solo como valor inicial del interruptor.
    /// </summary>
    public static class VoiceConsent
    {
        private const string Key = "hearme.mic.consent";
        private const string SaveKey = "hearme.mic.saveAudio";

        /// <summary>Guardar una copia del audio en el historial (solo en este equipo). Activado por defecto, se puede desactivar.</summary>
        public static bool SaveAudio
        {
            get => PlayerPrefs.GetInt(SaveKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(SaveKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool RecordVoice
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Uso del audio al grabar (se muestra en la preparación).</summary>
        public const string Explanation =
            "Tu voz se usa solo para analizar tus prácticas. Se procesa en este equipo para medir cuánto hablas y tus " +
            "silencios largos. Si activas «Guardar en mi historial», el audio se guarda solo en este equipo y puedes borrarlo " +
            "desde Historial. No sale del equipo sin tu permiso: antes de enviarlo a la IA te pediremos autorización.";

        /// <summary>Consentimiento específico antes de enviar el audio a Gemini (se pide cada vez).</summary>
        public const string AiUploadExplanation =
            "Para transcribir tu exposición, HearMe enviará el audio de esta práctica a Gemini, un servicio de Google, " +
            "a través del servidor de HearMe instalado en este equipo. Google procesa el audio para devolver el texto. " +
            "En el plan gratuito de Gemini, Google puede usar el contenido enviado para mejorar sus productos.\n\n" +
            "Si se subió como archivo, HearMe lo elimina de Gemini al terminar. La única copia que queda es la de tu " +
            "historial en este equipo (si elegiste guardarla), que puedes borrar cuando quieras. Las métricas (ritmo y " +
            "muletillas) se calculan después en tu equipo.";
    }
}
