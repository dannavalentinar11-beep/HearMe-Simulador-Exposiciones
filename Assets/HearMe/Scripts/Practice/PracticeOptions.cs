namespace HearMe.Practice
{
    /// <summary>Textos y valores disponibles para configurar una práctica.</summary>
    public static class PracticeOptions
    {
        public static readonly PracticeModality[] Modalities =
        {
            PracticeModality.ClassPresentation,
            PracticeModality.ProjectDefense,
            PracticeModality.Pitch,
            PracticeModality.FreePresentation,
        };

        public static readonly PracticeDifficulty[] Difficulties =
        {
            PracticeDifficulty.Basic,
            PracticeDifficulty.Intermediate,
            PracticeDifficulty.Advanced,
        };

        /// <summary>1 minuto: práctica rápida.</summary>
        public static readonly int[] TargetMinutes = { 1, 3, 5, 10, 15, 20 };

        public const int DefaultTargetMinutes = 5;

        public static string GetLabel(PracticeModality modality)
        {
            switch (modality)
            {
                case PracticeModality.ProjectDefense: return "Sustentación de proyecto";
                case PracticeModality.Pitch: return "Pitch breve";
                case PracticeModality.FreePresentation: return "Presentación libre";
                default: return "Exposición en clase";
            }
        }

        public static string GetDescription(PracticeModality modality)
        {
            switch (modality)
            {
                case PracticeModality.ProjectDefense: return "Defiende tu proyecto ante un jurado evaluador.";
                case PracticeModality.Pitch: return "Comunica una idea de forma breve y persuasiva.";
                case PracticeModality.FreePresentation: return "Practica cualquier presentación académica sin un formato fijo.";
                default: return "Presenta un tema ante tus compañeros y el docente.";
            }
        }

        public static string GetLabel(PracticeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case PracticeDifficulty.Intermediate: return "Intermedia";
                case PracticeDifficulty.Advanced: return "Avanzada";
                default: return "Básica";
            }
        }

        public static string GetDescription(PracticeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case PracticeDifficulty.Intermediate: return "Algunos estudiantes se distraen, cambian de postura o pierden la atención.";
                case PracticeDifficulty.Advanced: return "Público exigente: más distracciones y preguntas más desafiantes.";
                default: return "Público generalmente atento y receptivo.";
            }
        }

        public static string FormatMinutes(int minutes)
        {
            return $"{minutes} min";
        }

        public static int IndexOfMinutes(int minutes)
        {
            for (int i = 0; i < TargetMinutes.Length; i++)
            {
                if (TargetMinutes[i] == minutes)
                {
                    return i;
                }
            }

            return System.Array.IndexOf(TargetMinutes, DefaultTargetMinutes);
        }
    }
}
