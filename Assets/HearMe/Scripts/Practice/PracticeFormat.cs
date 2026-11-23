using System;

namespace HearMe.Practice
{
    /// <summary>Formatos de tiempo y fecha en español, sin depender de la cultura del sistema.</summary>
    public static class PracticeFormat
    {
        private static readonly string[] Days = { "domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado" };
        private static readonly string[] Months =
        {
            "enero", "febrero", "marzo", "abril", "mayo", "junio",
            "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre",
        };

        /// <summary>mm:ss, o h:mm:ss si pasa de una hora.</summary>
        public static string Duration(double seconds)
        {
            int total = Math.Max(0, (int)Math.Floor(seconds));
            int hours = total / 3600;
            int minutes = total % 3600 / 60;
            int secs = total % 60;
            return hours > 0 ? $"{hours}:{minutes:00}:{secs:00}" : $"{minutes:00}:{secs:00}";
        }

        /// <summary>Ej.: "lunes, 9 de noviembre de 2026 · 13:45".</summary>
        public static string Date(DateTime date)
        {
            return $"{Days[(int)date.DayOfWeek]}, {date.Day} de {Months[date.Month - 1]} de {date.Year} · {date:HH:mm}";
        }

        /// <summary>Comparación honesta entre la duración real y la objetivo.</summary>
        public static string TargetComparison(PracticeResult result)
        {
            double difference = result.DifferenceSeconds;
            if (Math.Abs(difference) <= result.ToleranceSeconds)
            {
                return "Dentro del tiempo objetivo";
            }

            return difference < 0
                ? $"Por debajo del objetivo (faltaron {Duration(-difference)})"
                : $"Por encima del objetivo (sobraron {Duration(difference)})";
        }
    }
}
