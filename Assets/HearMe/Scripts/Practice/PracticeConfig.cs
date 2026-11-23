using System;

namespace HearMe.Practice
{
    /// <summary>
    /// Configuración elegida por el estudiante antes de entrar al auditorio.
    /// Campos públicos para poder serializarla con JsonUtility.
    /// </summary>
    [Serializable]
    public class PracticeConfig
    {
        public const int MinTopicLength = 3;
        public const int MaxTopicLength = 120;

        public string topic = string.Empty;
        public PracticeModality modality = PracticeModality.ClassPresentation;
        public PracticeDifficulty difficulty = PracticeDifficulty.Basic;
        public int targetMinutes = PracticeOptions.DefaultTargetMinutes;

        public PracticeConfig Clone()
        {
            return (PracticeConfig)MemberwiseClone();
        }

        /// <summary>Valida el tema. Devuelve false y un mensaje si no es válido.</summary>
        public static bool ValidateTopic(string value, out string error)
        {
            string trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length == 0)
            {
                error = "Escribe el tema de tu exposición.";
                return false;
            }

            if (trimmed.Length < MinTopicLength)
            {
                error = $"El tema debe tener al menos {MinTopicLength} caracteres.";
                return false;
            }

            if (trimmed.Length > MaxTopicLength)
            {
                error = $"El tema no puede superar {MaxTopicLength} caracteres.";
                return false;
            }

            error = string.Empty;
            return true;
        }
    }
}
