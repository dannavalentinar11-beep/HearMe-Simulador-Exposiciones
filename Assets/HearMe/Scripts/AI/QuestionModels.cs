using System;

namespace HearMe.AI
{
    [Serializable]
    public class QuestionsRequest
    {
        public string topic;
        public string difficulty;
        public string transcript;
    }

    [Serializable]
    public class AudienceQuestion
    {
        public string question;
        public string focus;
        public string level;
        public string basedOn;
    }

    [Serializable]
    public class QuestionsResponse
    {
        public string model;
        public AudienceQuestion[] questions;
    }

    [Serializable]
    public class AnswerRequest
    {
        public string topic;
        public string transcript;
        public string question;
        public string answer;
    }

    /// <summary>Evaluación de la respuesta a una pregunta (generada por Gemini sobre lo que el estudiante escribió).</summary>
    [Serializable]
    public class AnswerFeedback
    {
        public string model;
        public int relevance;
        public int clarity;
        public int coherence;
        public int argumentation;
        public string summary;
        public string[] correct;
        public string[] incomplete;
        public string[] conceptualErrors;
        public string[] recommendations;
        public string improvedAnswer;
    }

    /// <summary>Pregunta, respuesta del estudiante y su evaluación (se guarda en el historial).</summary>
    [Serializable]
    public class QuestionAnswer
    {
        public AudienceQuestion question;
        public string answer;
        public bool evaluated;
        public AnswerFeedback feedback;
    }
}
