using System;
using HearMe.Audio;
using HearMe.Practice;
using NUnit.Framework;

namespace HearMe.Tests
{
    /// <summary>
    /// Pruebas de la medición local de voz con señales sintéticas de duración conocida
    /// (voz simulada con una onda modulada y ruido de fondo bajo).
    /// </summary>
    public class VoiceActivityAnalyzerTests
    {
        private const int Rate = 16000;
        private readonly Random random = new Random(7);

        private float[] Silence(double seconds, float noise = 0.002f)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)(random.NextDouble() * 2 - 1) * noise;
            }

            return samples;
        }

        private float[] Speech(double seconds)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)Rate;
                double envelope = 0.6 + 0.4 * Math.Sin(2 * Math.PI * 4 * t); // sílabas ~4 Hz, nunca llega a cero
                samples[i] = (float)(0.2 * envelope * Math.Sin(2 * Math.PI * 220 * t));
            }

            return samples;
        }

        private static void Feed(VoiceActivityAnalyzer analyzer, params float[][] parts)
        {
            foreach (float[] part in parts)
            {
                // En trozos irregulares, como llegan del micrófono.
                int offset = 0;
                while (offset < part.Length)
                {
                    int count = Math.Min(733, part.Length - offset);
                    var chunk = new float[count];
                    Array.Copy(part, offset, chunk, 0, count);
                    analyzer.Feed(chunk, count);
                    offset += count;
                }
            }
        }

        [Test]
        public void MeasuresSpeakingTimeAndLongSilence()
        {
            var analyzer = new VoiceActivityAnalyzer(Rate);
            Feed(analyzer, Silence(1), Speech(2), Silence(4), Speech(1), Silence(0.5));
            VoiceActivitySummary summary = analyzer.Summary();

            Assert.That(summary.hasSignal, Is.True);
            Assert.That(summary.speakingSeconds, Is.InRange(2.9, 3.8), "voz ≈ 3 s (más la tolerancia entre sílabas)");
            Assert.That(summary.longSilenceCount, Is.EqualTo(1), "un silencio de 4 s entre frases");
            Assert.That(summary.longestSilenceSeconds, Is.InRange(3.5, 4.0));
            Assert.That(summary.analyzedSeconds, Is.EqualTo(8.5).Within(0.05));
        }

        [Test]
        public void ShortPausesAreNotLongSilences()
        {
            var analyzer = new VoiceActivityAnalyzer(Rate);
            Feed(analyzer, Speech(1), Silence(1.5), Speech(1), Silence(2.5), Speech(1));
            Assert.That(analyzer.LongSilenceCount, Is.EqualTo(0));
        }

        [Test]
        public void SilenceBeforeSpeakingIsNotCounted()
        {
            var analyzer = new VoiceActivityAnalyzer(Rate);
            Feed(analyzer, Silence(5), Speech(1));
            Assert.That(analyzer.LongSilenceCount, Is.EqualTo(0));
            Assert.That(analyzer.SpeakingSeconds, Is.InRange(0.9, 1.4));
        }

        [Test]
        public void AbsoluteSilenceMeansNoSignal()
        {
            var analyzer = new VoiceActivityAnalyzer(Rate);
            Feed(analyzer, new float[Rate * 4]);
            Assert.That(analyzer.HasSignal, Is.False, "un micrófono bloqueado entrega ceros");
            Assert.That(analyzer.SpeakingSeconds, Is.EqualTo(0));
        }

        [Test]
        public void BackgroundNoiseIsNotSpeech()
        {
            var analyzer = new VoiceActivityAnalyzer(Rate);
            Feed(analyzer, Silence(6, noise: 0.006f));
            Assert.That(analyzer.SpeakingSeconds, Is.LessThan(0.3));
        }

        [Test]
        public void PcmBufferGrowsAndClamps()
        {
            var buffer = new PcmBuffer(1024);
            var samples = new float[3000];
            samples[0] = 2f;
            samples[1] = -2f;
            samples[2] = 0.5f;
            buffer.Append(samples, samples.Length);
            buffer.Append(samples, 10);

            short[] data = buffer.ToArray();
            Assert.That(data.Length, Is.EqualTo(3010));
            Assert.That(data[0], Is.EqualTo(short.MaxValue));
            Assert.That(data[1], Is.EqualTo(-short.MaxValue));
            Assert.That(data[2], Is.EqualTo((short)(0.5f * short.MaxValue)));
        }

        [Test]
        public void ResamplerConverts48kTo16kInChunks()
        {
            var resampler = new LinearResampler(48000, 16000);
            int produced = 0;
            int crossings = 0;
            float last = 0f;
            for (int chunk = 0; chunk < 48; chunk++) // 1 s en trozos de 1000 muestras
            {
                var input = new float[1000];
                for (int i = 0; i < input.Length; i++)
                {
                    double t = (chunk * 1000 + i) / 48000.0;
                    input[i] = (float)Math.Sin(2 * Math.PI * 220 * t);
                }

                float[] output = resampler.Process(input, input.Length, out int count);
                for (int i = 0; i < count; i++)
                {
                    if ((last < 0f) != (output[i] < 0f))
                    {
                        crossings++;
                    }

                    last = output[i];
                }

                produced += count;
            }

            Assert.That(produced, Is.InRange(15998, 16001), "1 s a 16 kHz");
            Assert.That(crossings, Is.InRange(436, 444), "la frecuencia de 220 Hz se conserva (~440 cruces por cero)");
        }

        [Test]
        public void VoiceSummaryReportsWhenNoVoiceWasDetected()
        {
            var result = new PracticeResult
            {
                voiceStatus = VoiceCaptureStatus.Recorded,
                voiceSignalDetected = true,
                recordedSeconds = 26,
                speakingSeconds = 0.2,
            };
            StringAssert.StartsWith("No se detectó voz en los 00:26 grabados", PracticeFormat.VoiceSummary(result));
        }

        [Test]
        public void VoiceSummaryNeverInventsData()
        {
            var result = new PracticeResult { voiceStatus = VoiceCaptureStatus.NotRequested };
            StringAssert.StartsWith("No disponible", PracticeFormat.VoiceSummary(result));

            result.voiceStatus = VoiceCaptureStatus.Recorded;
            result.voiceSignalDetected = false;
            StringAssert.StartsWith("No disponible", PracticeFormat.VoiceSummary(result));

            result.voiceSignalDetected = true;
            result.speakingSeconds = 48;
            result.recordedSeconds = 62;
            result.longSilenceCount = 2;
            result.longestSilenceSeconds = 4.2;
            Assert.That(PracticeFormat.VoiceSummary(result),
                Is.EqualTo("Hablaste aprox. 00:48 de 01:02 grabados · 2 silencios de 3 s o más (el más largo: 00:04)."));
        }
    }
}
