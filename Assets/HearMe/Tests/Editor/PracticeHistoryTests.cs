using System;
using System.Collections;
using System.IO;
using HearMe.AI;
using HearMe.Audio;
using HearMe.EditorTools;
using HearMe.History;
using HearMe.Practice;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HearMe.Tests
{
    /// <summary>Historial en una carpeta temporal (no toca el historial real del estudiante).</summary>
    public class PracticeHistoryTests
    {
        private string previousRoot;
        private string tempRoot;

        [SetUp]
        public void SetUp()
        {
            previousRoot = PracticeHistory.Root;
            tempRoot = Path.Combine(Path.GetTempPath(), "HearMeHistoryTests_" + Guid.NewGuid().ToString("N"));
            PracticeHistory.Root = tempRoot;
        }

        [TearDown]
        public void TearDown()
        {
            PracticeHistory.Root = previousRoot;
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, true);
            }
        }

        private static PracticeResult Result(string topic, DateTime when, double seconds = 62) => new PracticeResult
        {
            topic = topic,
            targetMinutes = 1,
            durationSeconds = seconds,
            startedAtTicks = when.Ticks,
            finishedAtTicks = when.AddSeconds(seconds).Ticks,
        };

        [Test]
        public void SavesLoadsUpdatesAndDeletes()
        {
            PracticeRecord record = PracticeHistory.CreateFor(Result("Energía solar", DateTime.Now));
            PracticeHistory.Save(record);

            PracticeRecord loaded = PracticeHistory.Load(record.id);
            Assert.That(loaded.result.topic, Is.EqualTo("Energía solar"));
            Assert.That(loaded.hasAnalysis, Is.False);

            PracticeHistory.Update(record.id, r =>
            {
                r.hasAnalysis = true;
                r.analysis = new AnalysisResponse { summary = "Bien ordenada." };
                r.overallScore = 81;
            });
            loaded = PracticeHistory.Load(record.id);
            Assert.That(loaded.HasScore, Is.True);
            Assert.That(loaded.analysis.summary, Is.EqualTo("Bien ordenada."));

            PracticeHistory.Delete(record.id);
            Assert.That(PracticeHistory.Load(record.id), Is.Null);
            Assert.That(PracticeHistory.LoadAll(), Is.Empty);
        }

        [Test]
        public void ListsNewestFirstAndSkipsCorruptRecords()
        {
            PracticeHistory.Save(PracticeHistory.CreateFor(Result("Antigua", DateTime.Now.AddDays(-2))));
            PracticeHistory.Save(PracticeHistory.CreateFor(Result("Reciente", DateTime.Now)));
            string broken = Path.Combine(tempRoot, "dañada");
            Directory.CreateDirectory(broken);
            File.WriteAllText(Path.Combine(broken, "practica.json"), "{ esto no es json");

            var all = PracticeHistory.LoadAll();
            Assert.That(all.Count, Is.EqualTo(2));
            Assert.That(all[0].result.topic, Is.EqualTo("Reciente"));
        }

        [Test]
        public void AudioIsSavedAndCanBePlayedBack()
        {
            PracticeRecord record = PracticeHistory.CreateFor(Result("Con audio", DateTime.Now));
            var samples = new short[16000];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = (short)(Math.Sin(2 * Math.PI * 220 * i / 16000.0) * 8000);
            }

            PracticeHistory.SaveAudio(record.id, new VoiceRecording(samples, 16000, default, false));
            record.hasAudio = true;
            PracticeHistory.Save(record);

            Assert.That(PracticeHistory.Load(record.id).hasAudio, Is.True);
            AudioClip clip = WavDecoder.ToClip(File.ReadAllBytes(PracticeHistory.AudioPathOf(record.id)), "prueba");
            Assert.That(clip.frequency, Is.EqualTo(16000));
            Assert.That(clip.length, Is.EqualTo(1f).Within(0.01f));
            UnityEngine.Object.DestroyImmediate(clip);
        }

        [Test]
        public void ScriptPlainTextHasAllParts()
        {
            var script = new ScriptResponse
            {
                title = "Marketing digital",
                introduction = "Buenas tardes.",
                sections = new[] { new ScriptSection { heading = "Alcance", text = "Llega a más clientes [agrega un dato]." } },
                conclusion = "En conclusión, adaptarse es clave.",
                deliveryTips = new[] { "Haz una pausa antes de concluir." },
            };
            string text = script.ToPlainText("Marketing digital", "hoy");
            StringAssert.Contains("INTRODUCCIÓN", text);
            StringAssert.Contains("1. ALCANCE", text);
            StringAssert.Contains("CONCLUSIÓN", text);
            StringAssert.Contains("• Haz una pausa", text);
            StringAssert.Contains("[entre corchetes]", text);
        }

        [UnityTest]
        public IEnumerator HistoryScreenShowsRecordsAndEvolution()
        {
            yield return new EnterPlayMode();
            // Al entrar en Play se recargan los estáticos: se fija la carpeta temporal y se crean los datos aquí.
            PracticeHistory.Root = tempRoot;
            PracticeHistory.Save(Scored("Ejemplo de prueba: primera práctica", DateTime.Now.AddDays(-3), 62));
            PracticeHistory.Save(Scored("Ejemplo de prueba: segunda práctica", DateTime.Now.AddDays(-1), 74));
            PracticeHistory.Save(PracticeHistory.CreateFor(Result("Ejemplo de prueba: sin análisis", DateTime.Now)));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HearMeEditorPaths.HistoryScene, new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            TMP_Text evolution = GameObject.Find("Evolution").GetComponent<TMP_Text>();
            StringAssert.Contains("62  →  74", evolution.text);
            StringAssert.Contains("+12", evolution.text);
            Assert.That(GameObject.Find("HistoryCanvas/ListCard/List/Viewport/Content").transform.childCount, Is.EqualTo(4), "plantilla oculta + 3 prácticas");
            StringAssert.Contains("no tiene análisis con IA", GameObject.Find("DetailScroll").GetComponentInChildren<TMP_Text>().text);

            Directory.CreateDirectory("Evidencias/Pruebas");
            HearMeCaptureTool.Capture("Evidencias/Pruebas/historial_ejemplo.png");
            yield return null;
            yield return new ExitPlayMode();
        }

        private static PracticeRecord Scored(string topic, DateTime when, int score)
        {
            PracticeRecord record = PracticeHistory.CreateFor(Result(topic, when));
            record.id += score;
            record.hasAnalysis = true;
            record.overallScore = score;
            record.analysis = new AnalysisResponse
            {
                summary = "Ejemplo de prueba.",
                clarity = new ScoredCriterion { score = score, explanation = "Ejemplo." },
                strengths = new[] { new Strength { text = "Presenta el tema al inicio.", quote = "" } },
            };
            return record;
        }
    }
}
