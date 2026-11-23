using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace HearMe.AI
{
    /// <summary>
    /// Métricas verificables calculadas en el equipo a partir de la transcripción (no las estima la IA):
    /// palabras, palabras por minuto y muletillas detectadas con reglas explícitas.
    /// Reglas de muletillas (aproximadas, distinguen el uso como relleno del uso normal):
    /// - Vocalizaciones «eh», «ehh», «em», «mm», «ah»: siempre son relleno.
    /// - «o sea»: siempre se cuenta.
    /// - «este», «pues», «bueno», «digamos»: solo cuando van aislados entre pausas (comas, puntos, puntos
    ///   suspensivos), por ejemplo «…, este, …». «Este tema» o «pues lo hice» no se cuentan.
    /// - «entonces»: se informa solo si su uso es repetitivo (más de 3 veces y más de 2 por minuto).
    /// </summary>
    public static class SpeechMetrics
    {
        public const int RecommendedMinWpm = 110;
        public const int RecommendedMaxWpm = 160;

        private const string Pause = @"(?:^|[,;.:…!?¡¿—-])\s*";
        private const string PauseAfter = @"\s*(?=[,;.:…!?—-]|$)";

        private static readonly (string Label, Regex Pattern)[] FillerRules =
        {
            ("eh / em / mm", new Regex(@"(?<![\p{L}])(?:e+h+|e+m+|m{2,}|a+h+)(?![\p{L}])", RegexOptions.IgnoreCase)),
            ("o sea", new Regex(@"(?<![\p{L}])o\s+sea(?![\p{L}])", RegexOptions.IgnoreCase)),
            ("este", new Regex(Pause + @"este" + PauseAfter, RegexOptions.IgnoreCase)),
            ("pues", new Regex(Pause + @"pues" + PauseAfter, RegexOptions.IgnoreCase)),
            ("bueno", new Regex(Pause + @"bueno" + PauseAfter, RegexOptions.IgnoreCase)),
            ("digamos", new Regex(Pause + @"digamos" + PauseAfter, RegexOptions.IgnoreCase)),
        };

        private static readonly Regex Entonces = new Regex(@"(?<![\p{L}])entonces(?![\p{L}])", RegexOptions.IgnoreCase);
        private static readonly Regex Word = new Regex(@"[\p{L}\p{N}]+(?:['’-][\p{L}]+)*");
        private static readonly Regex Inaudible = new Regex(@"\[inaudible\]", RegexOptions.IgnoreCase);

        public static SpeechMetricsResult Compute(string transcript, double recordedSeconds)
        {
            string text = Inaudible.Replace(transcript ?? string.Empty, " ");
            int words = Word.Matches(text).Count;
            double minutes = recordedSeconds / 60.0;

            var fillers = new List<FillerCount>();
            foreach ((string label, Regex pattern) in FillerRules)
            {
                int count = pattern.Matches(text).Count;
                if (count > 0)
                {
                    fillers.Add(new FillerCount(label, count));
                }
            }

            int entonces = Entonces.Matches(text).Count;
            if (entonces > 3 && minutes > 0 && entonces / minutes > 2.0)
            {
                fillers.Add(new FillerCount("entonces (uso repetitivo)", entonces));
            }

            fillers.Sort((a, b) => b.Count.CompareTo(a.Count));
            int fillerTotal = fillers.Sum(f => f.Count);
            double? wpm = minutes >= 1.0 / 6.0 && words > 0 ? words / minutes : (double?)null; // Mínimo 10 s de audio.
            double? fillersPerMinute = minutes >= 1.0 / 6.0 ? fillerTotal / minutes : (double?)null;
            return new SpeechMetricsResult(words, wpm, fillers, fillerTotal, fillersPerMinute);
        }

        /// <summary>Texto para mostrar el ritmo con su referencia.</summary>
        public static string DescribePace(double? wpm)
        {
            if (wpm == null)
            {
                return "Ritmo: no disponible (grabación demasiado corta).";
            }

            int value = (int)Math.Round(wpm.Value);
            string verdict = value < RecommendedMinWpm ? "algo lento" : value > RecommendedMaxWpm ? "algo rápido" : "dentro del rango recomendado";
            return $"Ritmo: {value} palabras por minuto, {verdict} ({RecommendedMinWpm}–{RecommendedMaxWpm}).";
        }

        public static string DescribeFillers(SpeechMetricsResult metrics)
        {
            if (metrics.FillerTotal == 0)
            {
                return "Muletillas: no se detectaron con las reglas de HearMe.";
            }

            var builder = new StringBuilder($"Muletillas: {metrics.FillerTotal}");
            if (metrics.FillersPerMinute != null)
            {
                // Coma decimal sin depender de las culturas instaladas (WebGL/IL2CPP).
                string perMinute = metrics.FillersPerMinute.Value.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
                builder.Append($" ({perMinute} por minuto)");
            }

            builder.Append(" · ");
            builder.Append(string.Join(", ", metrics.Fillers.Select(f => $"«{f.Label}» ×{f.Count}")));
            builder.Append('.');
            return builder.ToString();
        }
    }

    public readonly struct FillerCount
    {
        public FillerCount(string label, int count)
        {
            Label = label;
            Count = count;
        }

        public string Label { get; }
        public int Count { get; }
    }

    public class SpeechMetricsResult
    {
        public SpeechMetricsResult(int words, double? wordsPerMinute, List<FillerCount> fillers, int fillerTotal, double? fillersPerMinute)
        {
            Words = words;
            WordsPerMinute = wordsPerMinute;
            Fillers = fillers;
            FillerTotal = fillerTotal;
            FillersPerMinute = fillersPerMinute;
        }

        public int Words { get; }
        public double? WordsPerMinute { get; }
        public IReadOnlyList<FillerCount> Fillers { get; }
        public int FillerTotal { get; }
        public double? FillersPerMinute { get; }
    }
}
