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

        /// <summary>
        /// Texto que explica el uso del audio en esta versión. Debe cambiar cuando se active el envío a la IA
        /// (Módulo 7): entonces se pedirá un consentimiento adicional antes de enviar el audio.
        /// </summary>
        public const string Explanation =
            "Tu voz se usa solo para analizar esta práctica. El audio se procesa en este equipo para medir cuánto hablas " +
            "y tus silencios largos, se guarda solo en memoria y se borra al practicar de nuevo o al cerrar HearMe. " +
            "No se envía a ningún servicio externo. Puedes practicar sin grabar.";
    }
}
