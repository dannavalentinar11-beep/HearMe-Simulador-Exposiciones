namespace HearMe.Practice
{
    /// <summary>
    /// Parámetros del comportamiento básico del público según la dificultad.
    /// Es un comportamiento simulado: no reacciona todavía a la voz del orador.
    /// </summary>
    public readonly struct AudienceProfile
    {
        /// <summary>Probabilidad (0–1) de que una persona se distraiga en cada cambio de estado.</summary>
        public readonly float DistractionChance;

        /// <summary>Segundos mínimos y máximos entre cambios de estado.</summary>
        public readonly float MinInterval;
        public readonly float MaxInterval;

        public AudienceProfile(float distractionChance, float minInterval, float maxInterval)
        {
            DistractionChance = distractionChance;
            MinInterval = minInterval;
            MaxInterval = maxInterval;
        }

        public static AudienceProfile For(PracticeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case PracticeDifficulty.Intermediate: return new AudienceProfile(0.25f, 4f, 9f);
                case PracticeDifficulty.Advanced: return new AudienceProfile(0.45f, 3f, 7f);
                default: return new AudienceProfile(0.08f, 6f, 12f);
            }
        }
    }
}
