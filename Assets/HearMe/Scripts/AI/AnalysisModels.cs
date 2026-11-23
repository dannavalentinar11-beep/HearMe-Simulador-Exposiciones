using System;

namespace HearMe.AI
{
    /// <summary>Datos que se envían al servidor para analizar la exposición (solo texto, no audio).</summary>
    [Serializable]
    public class AnalysisRequest
    {
        public string topic;
        public string modality;
        public string difficulty;
        public float targetSeconds;
        public float durationSeconds;
        public string transcript;
    }

    [Serializable]
    public class ScoredCriterion
    {
        public int score;
        public string explanation;

        /// <summary>El servidor envía null si el modelo no pudo puntuar; JsonUtility lo deja sin explicación.</summary>
        public bool IsAvailable => !string.IsNullOrWhiteSpace(explanation);
    }

    [Serializable]
    public class StructurePart
    {
        public bool present;
        public string quote;
        public string comment;
    }

    [Serializable]
    public class StructureAnalysis
    {
        public StructurePart introduction;
        public StructurePart development;
        public StructurePart conclusion;
        public string coherence;
    }

    [Serializable]
    public class Strength
    {
        public string text;
        public string quote;
    }

    [Serializable]
    public class Correction
    {
        public string issue;
        public string why;
        public string how;
        public string originalQuote;
        public string improvedVersion;
    }

    /// <summary>Análisis devuelto por el servidor. Las citas ya vienen comprobadas contra la transcripción.</summary>
    [Serializable]
    public class AnalysisResponse
    {
        public string model;
        public string summary;
        public ScoredCriterion clarity;
        public ScoredCriterion organization;
        public ScoredCriterion contentDevelopment;
        public StructureAnalysis structure;
        public Strength[] strengths;
        public string[] improvements;
        public Correction[] corrections;
        public string[] nextPractice;
    }
}
