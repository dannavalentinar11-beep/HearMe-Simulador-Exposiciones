using System;

namespace HearMe.Audio
{
    /// <summary>
    /// Mide de forma local y verificable cuánto habla el estudiante y cuántos silencios largos hace,
    /// a partir del nivel de la señal del micrófono (no reconoce palabras ni emociones).
    /// Divide el audio en tramos de 30 ms, estima el ruido de fondo y marca como «voz» los tramos
    /// claramente por encima de él. Los valores son aproximados y así se presentan.
    /// </summary>
    public class VoiceActivityAnalyzer
    {
        /// <summary>Un silencio entre frases a partir de esta duración se cuenta como silencio largo.</summary>
        public const double LongSilenceSeconds = 3.0;

        private const double FrameSeconds = 0.03;
        // Por debajo nunca se considera voz. Bajo (≈ -46 dB) para micrófonos de portátil con poco volumen;
        // el ruido de fondo se filtra con NoiseMultiplier.
        private const float MinSpeechRms = 0.005f;
        private const float NoiseMultiplier = 3.5f;  // La voz debe superar el ruido de fondo en este factor.
        private const double HangoverSeconds = 0.25; // Tolerancia para no cortar la voz entre sílabas.
        private const float SignalEpsilon = 1e-5f;

        private readonly int frameLength;
        private readonly double frameSeconds;
        private double frameSumSquares;
        private int frameFill;
        private float noiseFloor = 0.004f;
        private double hangover;
        private double currentSilence;
        private bool speechStarted;
        private bool currentSilenceCounted;

        public VoiceActivityAnalyzer(int sampleRate)
        {
            if (sampleRate <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRate));
            }

            frameLength = Math.Max(1, (int)Math.Round(sampleRate * FrameSeconds));
            frameSeconds = frameLength / (double)sampleRate;
        }

        public double AnalyzedSeconds { get; private set; }
        public double SpeakingSeconds { get; private set; }
        public int LongSilenceCount { get; private set; }
        public double LongestSilenceSeconds { get; private set; }

        /// <summary>Verdadero si llegó alguna señal distinta de cero (detecta micrófonos bloqueados que entregan silencio absoluto).</summary>
        public bool HasSignal { get; private set; }

        /// <summary>Verdadero si el último tramo analizado se consideró voz.</summary>
        public bool IsSpeaking { get; private set; }

        public void Feed(float[] samples, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float s = samples[i];
                frameSumSquares += s * s;
                frameFill++;
                if (frameFill == frameLength)
                {
                    ProcessFrame((float)Math.Sqrt(frameSumSquares / frameLength));
                    frameSumSquares = 0;
                    frameFill = 0;
                }
            }
        }

        public VoiceActivitySummary Summary()
        {
            return new VoiceActivitySummary(AnalyzedSeconds, SpeakingSeconds, LongSilenceCount, LongestSilenceSeconds, HasSignal);
        }

        private void ProcessFrame(float rms)
        {
            if (float.IsNaN(rms) || float.IsInfinity(rms))
            {
                rms = 0f; // Un valor inválido no debe contaminar el ruido de fondo de toda la sesión.
            }

            AnalyzedSeconds += frameSeconds;
            if (rms > SignalEpsilon)
            {
                HasSignal = true;
            }

            float threshold = Math.Max(MinSpeechRms, noiseFloor * NoiseMultiplier);
            bool loud = rms > threshold;
            if (loud)
            {
                hangover = HangoverSeconds;
            }
            else
            {
                hangover -= frameSeconds;
                // El ruido de fondo se aprende solo en los tramos sin voz: baja rápido y sube despacio.
                noiseFloor = rms < noiseFloor ? noiseFloor * 0.9f + rms * 0.1f : noiseFloor * 0.995f + rms * 0.005f;
            }

            IsSpeaking = loud || hangover > 0;
            if (IsSpeaking)
            {
                SpeakingSeconds += frameSeconds;
                speechStarted = true;
                currentSilence = 0;
                currentSilenceCounted = false;
                return;
            }

            if (!speechStarted)
            {
                return; // El silencio antes de empezar a hablar no es una pausa del discurso.
            }

            currentSilence += frameSeconds;
            if (currentSilence > LongestSilenceSeconds)
            {
                LongestSilenceSeconds = currentSilence;
            }

            if (!currentSilenceCounted && currentSilence >= LongSilenceSeconds)
            {
                currentSilenceCounted = true;
                LongSilenceCount++;
            }
        }
    }

    /// <summary>Resumen de actividad de voz de una sesión.</summary>
    [Serializable]
    public struct VoiceActivitySummary
    {
        public double analyzedSeconds;
        public double speakingSeconds;
        public int longSilenceCount;
        public double longestSilenceSeconds;
        public bool hasSignal;

        public VoiceActivitySummary(double analyzed, double speaking, int longSilences, double longestSilence, bool signal)
        {
            analyzedSeconds = analyzed;
            speakingSeconds = speaking;
            longSilenceCount = longSilences;
            longestSilenceSeconds = longestSilence;
            hasSignal = signal;
        }
    }
}
