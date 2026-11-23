using System;

namespace HearMe.Practice
{
    /// <summary>
    /// Datos reales registrados al terminar una sesión: cronómetro y, si el estudiante aceptó grabar,
    /// la actividad de voz medida localmente con el micrófono. No incluye análisis de IA.
    /// </summary>
    [Serializable]
    public class PracticeResult
    {
        public string topic;
        public PracticeModality modality;
        public PracticeDifficulty difficulty;
        public int targetMinutes;
        public double durationSeconds;
        public double pausedSeconds;
        public int pauseCount;
        public long startedAtTicks;
        public long finishedAtTicks;

        // Voz (micrófono): medidas locales y aproximadas a partir del nivel de la señal.
        public VoiceCaptureStatus voiceStatus = VoiceCaptureStatus.NotRequested;
        public double recordedSeconds;
        public double speakingSeconds;
        public int longSilenceCount;
        public double longestSilenceSeconds;
        public bool voiceSignalDetected;

        public DateTime StartedAt => new DateTime(startedAtTicks, DateTimeKind.Local);
        public DateTime FinishedAt => new DateTime(finishedAtTicks, DateTimeKind.Local);
        public double TargetSeconds => targetMinutes * 60.0;

        /// <summary>Diferencia en segundos con el objetivo (positivo = se pasó del tiempo).</summary>
        public double DifferenceSeconds => durationSeconds - TargetSeconds;

        /// <summary>Margen para considerar que se cumplió el objetivo: 10 % del objetivo, mínimo 10 s (práctica de 1 min).</summary>
        public double ToleranceSeconds => Math.Max(10.0, TargetSeconds * 0.1);
    }
}
