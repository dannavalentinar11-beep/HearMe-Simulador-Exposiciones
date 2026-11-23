using System;
using System.Collections;
using HearMe.AI;
using HearMe.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearMe.Tests
{
    /// <summary>
    /// Integración Unity → servidor de HearMe. Requiere el servidor en http://localhost:3000 iniciado con
    /// «node test/manual/run-with-stub.js» (Gemini SIMULADO, respuestas fijas). Si no está en marcha, se omite.
    /// </summary>
    public class ApiClientIntegrationTests
    {
        private static IEnumerator Wait<T>(Awaitable<T> operation, Action<T> onDone)
        {
            Awaitable<T>.Awaiter awaiter = operation.GetAwaiter();
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!awaiter.IsCompleted && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(awaiter.IsCompleted, Is.True, "el servidor respondió a tiempo");
            onDone(awaiter.GetResult());
        }

        [UnityTest]
        public IEnumerator TranscribesThroughServerAndMeasuresLocally()
        {
            ApiResult<HealthResponse> health = default;
            yield return Wait(HearMeApiClient.HealthAsync(), r => health = r);
            if (!health.Success)
            {
                Assert.Ignore("Servidor de HearMe no disponible: " + health.ErrorMessage);
            }

            Assert.That(health.Data.geminiConfigured, Is.True);
            if (health.Data.model != "gemini-simulado-pruebas")
            {
                Assert.Ignore("Esta prueba solo corre contra el servidor con Gemini simulado (no consume la cuota real).");
            }

            var samples = new short[16000 * 3];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = (short)(Math.Sin(2 * Math.PI * 220 * i / 16000.0) * 3000);
            }

            ApiResult<TranscriptionResponse> transcription = default;
            yield return Wait(HearMeApiClient.TranscribeAsync(WavEncoder.Encode(samples, 16000)), r => transcription = r);

            Assert.That(transcription.Success, Is.True, transcription.ErrorMessage);
            Assert.That(transcription.Data.speechDetected, Is.True);
            Assert.That(transcription.Data.audioSeconds, Is.EqualTo(3f).Within(0.01f));
            StringAssert.Contains("marketing digital", transcription.Data.transcript);

            SpeechMetricsResult metrics = SpeechMetrics.Compute(transcription.Data.transcript, transcription.Data.audioSeconds);
            Assert.That(metrics.FillerTotal, Is.EqualTo(5), SpeechMetrics.DescribeFillers(metrics));
        }

        [UnityTest]
        public IEnumerator ServerErrorsArriveAsReadableMessages()
        {
            ApiResult<HealthResponse> health = default;
            yield return Wait(HearMeApiClient.HealthAsync(), r => health = r);
            if (!health.Success)
            {
                Assert.Ignore("Servidor de HearMe no disponible.");
            }

            ApiResult<TranscriptionResponse> bad = default;
            yield return Wait(HearMeApiClient.TranscribeAsync(new byte[] { 1, 2, 3 }), r => bad = r);
            Assert.That(bad.Success, Is.False);
            Assert.That(bad.ErrorCode, Is.EqualTo("bad_audio"));
            Assert.That(bad.ErrorMessage, Is.Not.Empty);
        }
    }
}
