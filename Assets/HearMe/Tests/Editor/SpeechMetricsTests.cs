using System.Linq;
using HearMe.AI;
using HearMe.Audio;
using NUnit.Framework;

namespace HearMe.Tests
{
    /// <summary>Reglas de muletillas y ritmo sobre transcripciones de ejemplo.</summary>
    public class SpeechMetricsTests
    {
        private static int Count(SpeechMetricsResult metrics, string label) =>
            metrics.Fillers.Where(f => f.Label == label).Select(f => f.Count).DefaultIfEmpty(0).Sum();

        [Test]
        public void CountsFillersButNotNormalUses()
        {
            const string text = "Bueno, eh, hoy les voy a hablar de este tema. O sea, es importante, este, porque pues lo usamos " +
                                "todos los días. Ehh... la energía solar es limpia.";
            SpeechMetricsResult metrics = SpeechMetrics.Compute(text, 60);

            Assert.That(Count(metrics, "eh / em / mm"), Is.EqualTo(2), "«eh» y «Ehh»");
            Assert.That(Count(metrics, "o sea"), Is.EqualTo(1));
            Assert.That(Count(metrics, "este"), Is.EqualTo(1), "solo «, este,»; «este tema» es un demostrativo");
            Assert.That(Count(metrics, "bueno"), Is.EqualTo(1), "«Bueno,» al inicio");
            Assert.That(Count(metrics, "pues"), Is.EqualTo(0), "«porque pues lo usamos» no está aislado entre pausas");
            Assert.That(metrics.FillerTotal, Is.EqualTo(5));
        }

        [Test]
        public void EntoncesOnlyWhenRepetitive()
        {
            const string few = "Entonces empezamos. Luego vemos el resultado y entonces concluimos.";
            Assert.That(Count(SpeechMetrics.Compute(few, 60), "entonces (uso repetitivo)"), Is.EqualTo(0));

            const string many = "Entonces empezamos. Entonces vemos. Entonces seguimos. Entonces medimos. Entonces concluimos.";
            Assert.That(Count(SpeechMetrics.Compute(many, 60), "entonces (uso repetitivo)"), Is.EqualTo(5));
        }

        [Test]
        public void WordsPerMinuteUsesRecordedTime()
        {
            string text = string.Join(" ", Enumerable.Repeat("palabra", 120));
            SpeechMetricsResult metrics = SpeechMetrics.Compute(text, 60);
            Assert.That(metrics.Words, Is.EqualTo(120));
            Assert.That(metrics.WordsPerMinute, Is.EqualTo(120).Within(0.001));
            StringAssert.Contains("dentro del rango recomendado", SpeechMetrics.DescribePace(metrics.WordsPerMinute));
        }

        [Test]
        public void InaudibleIsNotAWord()
        {
            SpeechMetricsResult metrics = SpeechMetrics.Compute("Hola [inaudible] a todos", 30);
            Assert.That(metrics.Words, Is.EqualTo(3));
        }

        [Test]
        public void TooShortHasNoPace()
        {
            SpeechMetricsResult metrics = SpeechMetrics.Compute("Hola a todos", 5);
            Assert.That(metrics.WordsPerMinute, Is.Null);
            StringAssert.Contains("no disponible", SpeechMetrics.DescribePace(metrics.WordsPerMinute));
        }

        [Test]
        public void WavEncoderWritesPcmHeader()
        {
            byte[] wav = WavEncoder.Encode(new short[16000], 16000);
            Assert.That(wav.Length, Is.EqualTo(44 + 32000));
            Assert.That(System.Text.Encoding.ASCII.GetString(wav, 0, 4), Is.EqualTo("RIFF"));
            Assert.That(System.Text.Encoding.ASCII.GetString(wav, 8, 4), Is.EqualTo("WAVE"));
            Assert.That(System.BitConverter.ToInt32(wav, 24), Is.EqualTo(16000), "frecuencia");
            Assert.That(System.BitConverter.ToInt16(wav, 22), Is.EqualTo(1), "mono");
            Assert.That(System.BitConverter.ToInt16(wav, 34), Is.EqualTo(16), "16 bits");
        }
    }
}
