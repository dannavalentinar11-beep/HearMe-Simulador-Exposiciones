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
            "Tu voz se usa solo para analizar esta práctica. Se procesa en este equipo para medir cuánto hablas y tus " +
            "silencios largos, y se guarda solo en memoria hasta practicar de nuevo o cerrar HearMe. No sale del equipo " +
            "sin tu permiso: si eliges el análisis con IA, te pediremos autorización antes de enviarlo. Puedes practicar sin grabar.";

        /// <summary>Consentimiento específico antes de enviar el audio a Gemini (se pide cada vez).</summary>
        public const string AiUploadExplanation =
            "Para transcribir tu exposición, HearMe enviará el audio de esta práctica a Gemini, un servicio de Google, " +
            "a través del servidor de HearMe instalado en este equipo. Google procesa el audio para devolver el texto. " +
            "En el plan gratuito de Gemini, Google puede usar el contenido enviado para mejorar sus productos.\n\n" +
            "HearMe no guarda el audio: lo borra de la memoria al terminar la transcripción y, si se subió como archivo, " +
            "lo elimina de Gemini. Las métricas (ritmo y muletillas) se calculan después en tu equipo.";
    }
}
