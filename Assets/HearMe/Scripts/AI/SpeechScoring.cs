using System;
using System.Collections.Generic;
using System.Linq;
using HearMe.Practice;

namespace HearMe.AI
{
    /// <summary>Un criterio de la evaluación: puntuación de 0 a 100 o «No disponible», con su explicación y su fuente.</summary>
    public class CriterionScore
    {
        public CriterionScore(string name, int? score, string explanation, string source)
        {
            Name = name;
            Score = score;
            Explanation = explanation;
            Source = source;
        }

        public string Name { get; }
        public int? Score { get; }
        public string Explanation { get; }

        /// <summary>«IA» (Gemini sobre la transcripción) o «Medido» (cálculo verificable en el equipo).</summary>
        public string Source { get; }
    }

    /// <summary>
    /// Evaluación final orientativa. Claridad, organización y desarrollo los puntúa la IA sobre la transcripción;
    /// ritmo, muletillas y tiempo se calculan aquí con fórmulas fijas y verificables. La puntuación general es el
    /// promedio de los criterios disponibles: si un criterio no se pudo medir no cuenta (ni suma ni resta).
    /// </summary>
    public static class SpeechScoring
    {
        public static List<CriterionScore> Criteria(AnalysisResponse analysis, SpeechMetricsResult metrics, PracticeResult result)
        {
            return new List<CriterionScore>
            {
                FromAi("Claridad", analysis?.clarity),
                FromAi("Organización", analysis?.organization),
                FromAi("Desarrollo del contenido", analysis?.contentDevelopment),
                Pace(metrics?.WordsPerMinute),
                Fillers(metrics?.FillersPerMinute, metrics?.FillerTotal ?? 0),
                Time(result),
            };
        }

        /// <summary>Promedio redondeado de los criterios disponibles; null si no hay ninguno.</summary>
        public static int? Overall(IEnumerable<CriterionScore> criteria)
        {
            List<int> available = criteria.Where(c => c.Score.HasValue).Select(c => c.Score.Value).ToList();
            return available.Count == 0 ? (int?)null : (int)Math.Round(available.Average(), MidpointRounding.AwayFromZero);
        }

        /// <summary>Ritmo: 100 dentro de 110–160 palabras por minuto; baja 2 puntos por cada palabra fuera del rango.</summary>
        public static CriterionScore Pace(double? wpm)
        {
            if (wpm == null)
            {
                return new CriterionScore("Ritmo de habla", null, "No disponible: la grabación es demasiado corta para medirlo.", "Medido");
            }

            int value = (int)Math.Round(wpm.Value);
            double distance = value < SpeechMetrics.RecommendedMinWpm ? SpeechMetrics.RecommendedMinWpm - value
                : value > SpeechMetrics.RecommendedMaxWpm ? value - SpeechMetrics.RecommendedMaxWpm : 0;
            int score = Clamp(100 - distance * 2);
            return new CriterionScore("Ritmo de habla", score, SpeechMetrics.DescribePace(wpm).Replace("Ritmo: ", string.Empty), "Medido");
        }

        /// <summary>Muletillas: 100 con hasta 1 por minuto; baja 12 puntos por cada muletilla adicional por minuto.</summary>
        public static CriterionScore Fillers(double? perMinute, int total)
        {
            if (perMinute == null)
            {
                return new CriterionScore("Uso de muletillas", null, "No disponible: la grabación es demasiado corta para medirlo.", "Medido");
            }

            int score = Clamp(100 - Math.Max(0, perMinute.Value - 1.0) * 12);
            string rate = perMinute.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            string explanation = total == 0
                ? "No se detectaron muletillas con las reglas de HearMe."
                : $"{total} muletilla(s), {rate} por minuto (lo recomendable es 1 o menos por minuto).";
            return new CriterionScore("Uso de muletillas", score, explanation, "Medido");
        }

        /// <summary>Tiempo: 100 dentro del margen; fuera de él baja según cuánto se aleja, en proporción al objetivo.</summary>
        public static CriterionScore Time(PracticeResult result)
        {
            if (result == null || result.TargetSeconds <= 0)
            {
                return new CriterionScore("Cumplimiento del tiempo", null, "No disponible.", "Medido");
            }

            double off = Math.Max(0, Math.Abs(result.DifferenceSeconds) - result.ToleranceSeconds);
            int score = Clamp(100 - off / result.TargetSeconds * 200);
            return new CriterionScore("Cumplimiento del tiempo", score, PracticeFormat.TargetComparison(result) + ".", "Medido");
        }

        private static CriterionScore FromAi(string name, ScoredCriterion criterion)
        {
            return criterion != null && criterion.IsAvailable
                ? new CriterionScore(name, Clamp(criterion.score), criterion.explanation, "IA")
                : new CriterionScore(name, null, "No disponible: la IA no pudo evaluarlo con esta transcripción.", "IA");
        }

        private static int Clamp(double value) => (int)Math.Round(Math.Max(0, Math.Min(100, value)));
    }
}
