using System;

namespace HearMe.Practice
{
    /// <summary>
    /// Datos reales registrados al terminar una sesión. Solo contiene medidas del cronómetro:
    /// no incluye análisis de voz ni de IA (fases posteriores del proyecto).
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

        public DateTime StartedAt => new DateTime(startedAtTicks, DateTimeKind.Local);
        public DateTime FinishedAt => new DateTime(finishedAtTicks, DateTimeKind.Local);
        public double TargetSeconds => targetMinutes * 60.0;

        /// <summary>Diferencia en segundos con el objetivo (positivo = se pasó del tiempo).</summary>
        public double DifferenceSeconds => durationSeconds - TargetSeconds;

        /// <summary>Margen para considerar que se cumplió el objetivo: 10 % del objetivo, mínimo 10 s (práctica de 1 min).</summary>
        public double ToleranceSeconds => Math.Max(10.0, TargetSeconds * 0.1);
    }
}
