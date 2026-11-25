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
using UnityEngine.UI;

namespace HearMe.Tests
{
    /// <summary>
    /// Capturas de entrega de todas las pantallas y de las dos cámaras del auditorio, renderizadas con la cámara de
    /// Unity (no el escritorio) en Evidencias/Entrega. Análisis, preguntas e historial usan datos de EJEMPLO
    /// (los temas empiezan por «Ejemplo»). También comprueba que cada pantalla muestre lo esperado.
    /// </summary>
    [Explicit("Genera las capturas de entrega; se ejecuta bajo pedido.")]
    public class DeliveryScreenshots
    {
        private const string Folder = "Evidencias/Entrega";

        [UnityTest]
        public IEnumerator CaptureAllScreens()
        {
            bool consent = VoiceConsent.RecordVoice;
            yield return new EnterPlayMode();
            VoiceConsent.RecordVoice = false;
            string historyRoot = Path.Combine(Path.GetTempPath(), "HearMeEntrega_" + Guid.NewGuid().ToString("N"));
            PracticeHistory.Root = historyRoot;
            Directory.CreateDirectory(Folder);

            try
            {
                yield return Load("MainMenu");
                yield return Shot("01_menu_principal");

                yield return Load("PracticeSetup");
                Find<TMP_InputField>("TopicInput").text = "Ejemplo: Marketing digital y su impacto en las empresas";
                Find<Button>("Option0", "DurationSelector").onClick.Invoke();
                yield return Wait(0.6f);
                yield return Shot("02_configuracion");

                Find<Button>("StartButton").onClick.Invoke();
                yield return WaitScene("Auditorium");
                yield return Wait(1.2f);
                yield return Shot("03_preparacion");

                Find<Button>("ReadyButton").onClick.Invoke();
                yield return Wait(0.5f);
                Find<Button>("StartButton").onClick.Invoke();
                yield return Wait(3f);
                yield return Shot("04_auditorio_vista_orador");

                Find<Button>("ViewButton").onClick.Invoke();
                yield return Wait(2.5f);
                yield return Shot("05_auditorio_vista_general");

                Find<Button>("ViewButton").onClick.Invoke();
                yield return Wait(2.5f);
                Find<Button>("FinishButton").onClick.Invoke();
                yield return Wait(1.2f);
                yield return Shot("06_aplauso_al_finalizar");
                yield return WaitScene("Results");
                yield return Wait(1f);
                yield return Shot("07_resultados");

                SeedExample();
                yield return Load("Analysis");
                yield return Shot("08_analisis_ia_ejemplo");
                GameObject.Find("ScrollArea").GetComponent<ScrollRect>().verticalNormalizedPosition = 0f;
                yield return Wait(0.3f);
                yield return Shot("09_correcciones_y_guion_ejemplo");

                yield return Load("Questions");
                StringAssert.Contains("indicadores", Find<TMP_Text>("QuestionText").text);
                StringAssert.Contains("Relevancia", Find<TMP_Text>("Text", "FeedbackScroll").text);
                yield return Shot("10_preguntas_del_publico_ejemplo");

                yield return Load("History");
                StringAssert.Contains("Preguntas del público", Find<TMP_Text>("Text", "DetailScroll").text);
                yield return Shot("11_historial_ejemplo");
            }
            finally
            {
                VoiceConsent.RecordVoice = consent;
                if (Directory.Exists(historyRoot))
                {
                    Directory.Delete(historyRoot, true);
                }
            }

            yield return new ExitPlayMode();
        }

        private static IEnumerator Shot(string name)
        {
            yield return null;
            HearMeCaptureTool.Capture($"{Folder}/{name}.png");
            Assert.That(File.Exists($"{Folder}/{name}.png"), Is.True, name);
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        private static IEnumerator Load(string scene)
        {
            EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/HearMe/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitScene(scene);
            yield return Wait(1.2f);
        }

        private static IEnumerator WaitScene(string name)
        {
            for (int i = 0; i < 900 && SceneManager.GetActiveScene().name != name; i++)
            {
                yield return null;
            }

            yield return null;
        }

        private static void SeedExample()
        {
            PracticeResult result = PracticeSessionStore.LastResult;
            result.topic = "Ejemplo: Marketing digital y su impacto en las empresas";
            result.durationSeconds = 58;
            result.recordedSeconds = 58;
            result.speakingSeconds = 51;
            result.voiceSignalDetected = true;
            result.voiceStatus = VoiceCaptureStatus.Recorded;
            result.longSilenceCount = 1;
            result.longestSilenceSeconds = 3.4;

            PracticeSessionStore.SetTranscription(new TranscriptionResponse
            {
                model = "models/ejemplo",
                audioSeconds = 58,
                speechDetected = true,
                transcript = "Bueno, eh, buenas tardes a todos. Hoy les voy a hablar del marketing digital y su impacto en las empresas. " +
                             "Primero, el marketing digital permite llegar a muchos más clientes con un costo menor que la publicidad tradicional. " +
                             "Por ejemplo, una tienda pequeña puede vender por redes sociales a todo el país sin abrir nuevas sedes. " +
                             "Segundo, o sea, se pueden medir los resultados de cada campaña y saber qué anuncio funciona mejor. " +
                             "Tercero, las empresas pueden conversar directamente con sus clientes y recibir opiniones en tiempo real. " +
                             "En conclusión, las empresas que no se adaptan al mundo digital pierden oportunidades y clientes.",
            });
            PracticeSessionStore.SetAnalysis(new AnalysisResponse
            {
                model = "models/ejemplo",
                summary = "Ejemplo: exposición clara y ordenada; conviene profundizar los argumentos con datos.",
                clarity = new ScoredCriterion { score = 86, explanation = "El tema se entiende desde el inicio." },
                organization = new ScoredCriterion { score = 88, explanation = "Introducción, tres ideas numeradas y conclusión." },
                contentDevelopment = new ScoredCriterion { score = 72, explanation = "Argumentos correctos pero sin datos que los respalden." },
                structure = new StructureAnalysis
                {
                    introduction = new StructurePart { present = true, quote = "Hoy les voy a hablar del marketing digital", comment = "Presenta el tema." },
                    development = new StructurePart { present = true, quote = "una tienda pequeña puede vender por redes sociales", comment = "Usa un ejemplo concreto." },
                    conclusion = new StructurePart { present = true, quote = "En conclusión, las empresas que no se adaptan", comment = "Cierre claro." },
                    coherence = "Las ideas siguen un orden lógico con conectores de orden.",
                },
                strengths = new[] { new Strength { text = "Usa un ejemplo concreto y cercano.", quote = "una tienda pequeña puede vender por redes sociales" } },
                improvements = new[] { "Evitar muletillas al iniciar y entre argumentos.", "Respaldar la medición de resultados con un dato." },
                corrections = new[]
                {
                    new Correction { issue = "Muletilla en el segundo argumento", why = "Resta formalidad y seguridad.", how = "Usa un conector de orden.",
                        originalQuote = "Segundo, o sea, se pueden medir los resultados", improvedVersion = "En segundo lugar, es posible medir los resultados de cada campaña." },
                },
                nextPractice = new[] { "Graba tu introducción tres veces sin muletillas.", "Prepara un dato para cada argumento." },
            });
            PracticeSessionStore.LastQuestions = new[]
            {
                new QuestionAnswer
                {
                    question = new AudienceQuestion { question = "¿Qué indicadores usarías para saber qué anuncio funciona mejor?", focus = "evidencia", level = "intermedia", basedOn = "medir los resultados de cada campaña" },
                    answer = "Revisaría las ventas que genera cada anuncio y cuántas personas hacen clic.",
                    evaluated = true,
                    feedback = new AnswerFeedback
                    {
                        relevance = 88, clarity = 82, coherence = 80, argumentation = 64,
                        summary = "Ejemplo: responde la pregunta con dos indicadores, pero no explica cómo compararlos.",
                        correct = new[] { "Relaciona el anuncio con las ventas." }, incomplete = new[] { "No menciona el costo de cada venta." },
                        conceptualErrors = new string[0], recommendations = new[] { "Agrega el costo por adquisición como tercer indicador." },
                        improvedAnswer = "Compararía las ventas, la tasa de clics y el costo por cada venta de cada anuncio [agrega un dato de tu fuente].",
                    },
                },
                new QuestionAnswer { question = new AudienceQuestion { question = "¿Qué riesgos tiene depender solo de las redes sociales para vender?", focus = "vacío conceptual", level = "avanzada", basedOn = "vender por redes sociales" } },
                new QuestionAnswer { question = new AudienceQuestion { question = "¿Cómo ayuda la conversación directa a mejorar la confianza en la marca?", focus = "comprensión", level = "básica", basedOn = "conversar con sus clientes" } },
            };

            PracticeRecord record = PracticeHistory.Load(PracticeSessionStore.CurrentRecordId ?? string.Empty) ?? PracticeHistory.CreateFor(result);
            record.result = result;
            record.hasTranscription = true;
            record.transcription = PracticeSessionStore.LastTranscription;
            record.hasAnalysis = true;
            record.analysis = PracticeSessionStore.LastAnalysis;
            record.overallScore = 84;
            record.hasQuestions = true;
            record.questions = PracticeSessionStore.LastQuestions;
            PracticeHistory.Save(record);
            PracticeSessionStore.CurrentRecordId = record.id;

            int[] scores = { 61, 70, 77 };
            for (int i = 0; i < scores.Length; i++)
            {
                DateTime when = DateTime.Now.AddDays(-(scores.Length - i) * 2);
                PracticeRecord old = PracticeHistory.CreateFor(new PracticeResult
                {
                    topic = i % 2 == 0 ? "Ejemplo: Energías renovables" : "Ejemplo: Inteligencia artificial en la educación",
                    targetMinutes = 3, durationSeconds = 168 + i * 5, startedAtTicks = when.Ticks, finishedAtTicks = when.AddMinutes(3).Ticks,
                });
                old.id += i;
                old.hasAnalysis = true;
                old.overallScore = scores[i];
                old.analysis = new AnalysisResponse { summary = "Práctica de ejemplo.", clarity = new ScoredCriterion { score = scores[i], explanation = "Ejemplo." } };
                PracticeHistory.Save(old);
            }
        }

        private static T Find<T>(string name, string parent = null) where T : Component
        {
            foreach (T component in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude))
            {
                if (component.name == name && (parent == null || HasAncestor(component.transform, parent)))
                {
                    return component;
                }
            }

            throw new Exception($"No se encontró {typeof(T).Name} «{name}».");
        }

        private static bool HasAncestor(Transform t, string name)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
            {
                if (p.name == name)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
