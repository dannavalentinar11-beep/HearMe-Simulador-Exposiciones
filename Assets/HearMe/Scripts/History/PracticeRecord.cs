using System;
using HearMe.AI;
using HearMe.Practice;

namespace HearMe.History
{
    /// <summary>
    /// Una práctica guardada en el historial: resultado del temporizador y de la voz, y, si se pidieron,
    /// la transcripción, el análisis con IA y el guion. El audio va aparte (audio.wav en la misma carpeta).
    /// </summary>
    [Serializable]
    public class PracticeRecord
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string id;
        public long savedAtTicks;
        public PracticeResult result;
        public bool hasAudio;

        public bool hasTranscription;
        public TranscriptionResponse transcription;

        public bool hasAnalysis;
        public AnalysisResponse analysis;
        public int overallScore = -1; // -1: sin puntuación

        public bool hasScript;
        public ScriptResponse script;
        public string scriptFile;

        public bool hasQuestions;
        public QuestionAnswer[] questions;

        public DateTime Date => result != null && result.startedAtTicks > 0 ? result.StartedAt : new DateTime(savedAtTicks, DateTimeKind.Local);
        public bool HasScore => hasAnalysis && overallScore >= 0;
    }
}
