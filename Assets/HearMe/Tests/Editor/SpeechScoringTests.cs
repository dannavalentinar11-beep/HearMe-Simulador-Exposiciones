using System.Collections.Generic;
using HearMe.AI;
using HearMe.Practice;
using NUnit.Framework;

namespace HearMe.Tests
{
    /// <summary>Fórmulas de la evaluación orientativa (criterios medidos en el equipo y promedio).</summary>
    public class SpeechScoringTests
    {
        [Test]
        public void PaceIsFullInsideRecommendedRange()
        {
            Assert.That(SpeechScoring.Pace(130).Score, Is.EqualTo(100));
            Assert.That(SpeechScoring.Pace(100).Score, Is.EqualTo(80), "10 palabras por debajo → −20");
            Assert.That(SpeechScoring.Pace(185).Score, Is.EqualTo(50), "25 por encima → −50");
            Assert.That(SpeechScoring.Pace(null).Score, Is.Null);
        }

        [Test]
        public void FillersLoseTwelvePointsPerExtraPerMinute()
        {
            Assert.That(SpeechScoring.Fillers(0.8, 1).Score, Is.EqualTo(100));
            Assert.That(SpeechScoring.Fillers(3.5, 7).Score, Is.EqualTo(70));
            Assert.That(SpeechScoring.Fillers(20, 40).Score, Is.EqualTo(0));
            Assert.That(SpeechScoring.Fillers(null, 0).Score, Is.Null);
        }

        [Test]
        public void TimeIsFullWithinTolerance()
        {
            var onTime = new PracticeResult { targetMinutes = 1, durationSeconds = 65 };
            Assert.That(SpeechScoring.Time(onTime).Score, Is.EqualTo(100));

            var short_ = new PracticeResult { targetMinutes = 5, durationSeconds = 150 }; // 150 s menos, margen 30 s
            Assert.That(SpeechScoring.Time(short_).Score, Is.EqualTo(20));
        }

        [Test]
        public void OverallIgnoresUnavailableCriteria()
        {
            var criteria = new List<CriterionScore>
            {
                new CriterionScore("A", 80, "", "IA"),
                new CriterionScore("B", null, "No disponible", "IA"),
                new CriterionScore("C", 61, "", "Medido"),
            };
            Assert.That(SpeechScoring.Overall(criteria), Is.EqualTo(71));
            Assert.That(SpeechScoring.Overall(new List<CriterionScore> { new CriterionScore("X", null, "", "IA") }), Is.Null);
        }

        [Test]
        public void MissingAiCriterionIsNotAvailableInsteadOfZero()
        {
            var analysis = new AnalysisResponse { clarity = new ScoredCriterion { score = 0, explanation = null } };
            List<CriterionScore> criteria = SpeechScoring.Criteria(analysis, null, null);
            Assert.That(criteria[0].Score, Is.Null, "sin explicación = no evaluado, no un 0");
            StringAssert.StartsWith("No disponible", criteria[0].Explanation);
        }
    }
}
