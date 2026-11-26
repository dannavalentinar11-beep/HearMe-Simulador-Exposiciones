using System;
using System.Collections;
using System.IO;
using System.Reflection;
using HearMe.AI;
using HearMe.Audio;
using HearMe.EditorTools;
using HearMe.History;
using HearMe.Practice;
using HearMe.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HearMe.Tests
{
    /// <summary>
    /// Graba un video MP4 de 30 s recorriendo el simulador (menú, configuración, preparación, exposición,
    /// vista de la sala, resultados, análisis e historial). Renderiza la propia cámara de Unity: no captura
    /// el escritorio. El análisis y el historial usan datos de EJEMPLO, rotulados así en el video.
    /// Solo se ejecuta pidiéndolo por nombre (Explicit):
    /// Unity -batchmode -runTests -testPlatform EditMode -testFilter HearMe.Tests.TourVideoRecorder
    /// </summary>
    [Explicit("Graba el video del recorrido; se ejecuta solo bajo pedido.")]
    public class TourVideoRecorder
    {
        private const int Fps = 30;
        private const int Width = 1280;
        private const int Height = 720;
        private const string Output = "Evidencias/HearMe_recorrido_30s.mp4";

        private MediaEncoder encoder;
        private Texture2D frame;
        private TextMeshProUGUI caption;
        private GameObject captionRoot;
        private int frames;

        [UnityTest]
        public IEnumerator RecordTour()
        {
            bool consent = VoiceConsent.RecordVoice;
            yield return new EnterPlayMode();
            VoiceConsent.RecordVoice = false; // Sin micrófono durante la grabación.
            string historyRoot = Path.Combine(Path.GetTempPath(), "HearMeTour_" + Guid.NewGuid().ToString("N"));
            PracticeHistory.Root = historyRoot;
            SeedHistory();

            Directory.CreateDirectory("Evidencias");
            frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var attributes = new VideoTrackAttributes
            {
                frameRate = new MediaRational(Fps),
                width = Width,
                height = Height,
                includeAlpha = false,
                bitRateMode = UnityEditor.VideoBitrateMode.High,
            };
            Time.captureFramerate = Fps; // El tiempo del juego avanza 1/30 s por cuadro, aunque grabar sea más lento.

            try
            {
                encoder = new MediaEncoder(Path.GetFullPath(Output), attributes);

                // 1. Menú principal.
                yield return Load(SceneNames("MainMenu"));
                CreateCaption();
                SetCaption("HearMe · Simulador de exposiciones universitarias");
                for (int i = 0; i < 20; i++)
                {
                    yield return null; // Primera escena: espera a que su cámara y su interfaz estén listas.
                }
                yield return Record(3.5f);

                // 2. Configuración: tema escrito en vivo y 1 minuto.
                yield return Load(SceneNames("PracticeSetup"));
                SetCaption("1 · Configura tu exposición: tema, modalidad, dificultad y duración");
                TMP_InputField topic = Find<TMP_InputField>("TopicInput");
                topic.text = string.Empty;
                const string text = "Marketing digital y su impacto en las empresas";
                for (int i = 0; i <= text.Length; i++)
                {
                    topic.text = text.Substring(0, i);
                    yield return Record(1f / 20f * 1.5f, 1);
                }

                Find<Button>("Option0", "DurationSelector").onClick.Invoke();
                yield return Record(1.6f);

                // 3. Preparación en el auditorio.
                Find<Button>("StartButton").onClick.Invoke();
                yield return WaitScene("Auditorium");
                SetCaption("2 · Prepárate: pautas personalizadas y prueba de micrófono");
                yield return Record(3.5f);

                // 4. Exposición: el público reacciona y la cámara recorre la sala.
                Find<Button>("ReadyButton").onClick.Invoke();
                yield return Record(0.6f);
                Find<Button>("StartButton").onClick.Invoke();
                SetCaption("3 · Expón frente a un público 3D con temporizador en vivo");
                AuditoriumCameraRig rig = UnityEngine.Object.FindAnyObjectByType<AuditoriumCameraRig>();
                FieldInfo yaw = typeof(AuditoriumCameraRig).GetField("yaw", BindingFlags.NonPublic | BindingFlags.Instance);
                for (int i = 0; i < Fps * 6; i++)
                {
                    float t = i / (float)(Fps * 6);
                    yaw.SetValue(rig, Mathf.Sin(t * Mathf.PI * 2f) * 35f);
                    yield return Record(1f / Fps, 1);
                }

                Find<Button>("ViewButton").onClick.Invoke();
                SetCaption("Cámara 2 · Vista general: escenario, atril y público");
                yield return Record(3.5f);

                Find<Button>("ViewButton").onClick.Invoke();
                SetCaption("Cámara 1 · Vista del orador (el temporizador no se reinicia)");
                yield return Record(2.5f);

                Find<Button>("PauseButton").onClick.Invoke();
                SetCaption("Pausar: el temporizador y el micrófono se detienen");
                yield return Record(2.5f);
                Find<Button>("PauseButton").onClick.Invoke();
                SetCaption("Continuar: la exposición sigue donde quedó");
                yield return Record(2f);

                // 5. Finalizar: aplauso (reacción programada) y resultados.
                Find<Button>("FinishButton").onClick.Invoke();
                SetCaption("Finalizar: el público aplaude (reacción simulada, no evalúa)");
                for (int i = 0; i < Fps * 6 && SceneManager.GetActiveScene().name != "Results"; i++)
                {
                    yield return Record(1f / Fps, 1);
                }

                yield return WaitScene("Results");
                SetCaption("4 · Resultados: tiempo real, pausas y voz medida");
                yield return Record(2.5f);

                // 6. Análisis con IA (ejemplo).
                SeedAnalysis();
                yield return Load(SceneNames("Analysis"));
                SetCaption("5 · Análisis con IA: puntuación y correcciones (datos de ejemplo)");
                ScrollRect scroll = GameObject.Find("ScrollArea").GetComponent<ScrollRect>();
                for (int i = 0; i < Fps * 4; i++)
                {
                    scroll.verticalNormalizedPosition = Mathf.Lerp(1f, 0.45f, Mathf.SmoothStep(0f, 1f, i / (float)(Fps * 4)));
                    yield return Record(1f / Fps, 1);
                }

                // 7. Preguntas del público (ejemplo).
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
                            summary = "Ejemplo: responde con dos indicadores, pero no explica cómo compararlos.",
                            correct = new[] { "Relaciona el anuncio con las ventas." }, incomplete = new[] { "No menciona el costo de cada venta." },
                            conceptualErrors = new string[0], recommendations = new[] { "Agrega el costo por adquisición." },
                            improvedAnswer = "Compararía las ventas, la tasa de clics y el costo por venta de cada anuncio [agrega un dato].",
                        },
                    },
                    new QuestionAnswer { question = new AudienceQuestion { question = "¿Qué riesgos tiene depender solo de las redes sociales?", focus = "vacío conceptual", level = "avanzada", basedOn = "vender por redes sociales" } },
                    new QuestionAnswer { question = new AudienceQuestion { question = "¿Cómo mejora la confianza conversar con los clientes?", focus = "comprensión", level = "básica", basedOn = "conversar con sus clientes" } },
                };
                yield return Load(SceneNames("Questions"));
                SetCaption("6 · Preguntas del público con IA y evaluación de respuestas (ejemplo)");
                yield return Record(4f);

                // 8. Historial.
                yield return Load(SceneNames("History"));
                SetCaption("7 · Historial: tus prácticas, tu audio y tu evolución (ejemplo)");
                yield return Record(2.6f);

                Debug.Log($"[HearMe] Video del recorrido: {frames} cuadros ({frames / (float)Fps:0.0} s) → {Path.GetFullPath(Output)}");
            }
            finally
            {
                encoder?.Dispose();
                Time.captureFramerate = 0;
                UnityEngine.Object.DestroyImmediate(frame);
                VoiceConsent.RecordVoice = consent;
                if (Directory.Exists(historyRoot))
                {
                    Directory.Delete(historyRoot, true);
                }
            }

            Assert.That(File.Exists(Output), Is.True);
            yield return new ExitPlayMode();
        }

        // ---------- Grabación ----------

        private IEnumerator Record(float seconds, int minFrames = 0)
        {
            int count = Mathf.Max(minFrames, Mathf.RoundToInt(seconds * Fps));
            for (int i = 0; i < count; i++)
            {
                yield return null;
                if (HearMeCaptureTool.RenderFrame(frame))
                {
                    encoder.AddFrame(frame);
                    if (frames % 75 == 0)
                    {
                        // Cuadros de control para revisar el video sin reproducirlo.
                        Directory.CreateDirectory("Evidencias/Pruebas/recorrido");
                        File.WriteAllBytes($"Evidencias/Pruebas/recorrido/cuadro_{frames / Fps:00}s.png", frame.EncodeToPNG());
                    }

                    frames++;
                }
            }
        }

        private static string SceneNames(string name) => $"Assets/HearMe/Scenes/{name}.unity";

        private IEnumerator Load(string path)
        {
            EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitScene(Path.GetFileNameWithoutExtension(path));
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitScene(string name)
        {
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != name; i++)
            {
                yield return null;
            }

            yield return null;
            yield return null;
        }

        // ---------- Rótulos ----------

        private void CreateCaption()
        {
            captionRoot = new GameObject("TourCaption", typeof(Canvas), typeof(CanvasScaler));
            UnityEngine.Object.DontDestroyOnLoad(captionRoot);
            var canvas = captionRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = captionRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var pill = new GameObject("Pill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(captionRoot.transform, false);
            var rect = (RectTransform)pill.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -20f);
            rect.sizeDelta = new Vector2(1500f, 74f);
            pill.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.17f, 0.88f);

            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(pill.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(24f, 0f);
            labelRect.offsetMax = new Vector2(-24f, 0f);
            caption = label.GetComponent<TextMeshProUGUI>();
            caption.font = HearMeFonts.HeadingSemi;
            caption.fontSize = 32f;
            caption.alignment = TextAlignmentOptions.Center;
            caption.color = HearMePalette.TextPrimary;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void SetCaption(string text)
        {
            caption.text = $"<color={HearMePalette.TurquoiseHex}>●</color>  {text}";
        }

        // ---------- Datos de ejemplo ----------

        private static void SeedAnalysis()
        {
            // Práctica de ejemplo de 1 minuto (coherente con la duración que se muestra).
            PracticeResult result = PracticeSessionStore.LastResult;
            if (result != null)
            {
                result.durationSeconds = 58;
                result.recordedSeconds = 58;
                result.speakingSeconds = 51;
                result.voiceSignalDetected = true;
                result.voiceStatus = VoiceCaptureStatus.Recorded;
                result.longSilenceCount = 1;
                result.longestSilenceSeconds = 3.4;
            }

            PracticeSessionStore.SetTranscription(new TranscriptionResponse
            {
                model = "models/ejemplo",
                audioSeconds = 58,
                speechDetected = true,
                transcript = "Bueno, eh, buenas tardes a todos. Hoy les voy a hablar del marketing digital y su impacto en las empresas. " +
                             "Primero, el marketing digital permite llegar a muchos más clientes con un costo menor que la publicidad tradicional. " +
                             "Por ejemplo, una tienda pequeña puede vender por redes sociales a todo el país sin abrir nuevas sedes. " +
                             "Segundo, o sea, se pueden medir los resultados de cada campaña y saber qué anuncio funciona mejor, cuántas personas lo vieron " +
                             "y cuántas compraron. Tercero, las empresas pueden conversar directamente con sus clientes, responder preguntas y recibir opiniones " +
                             "en tiempo real, lo que mejora la confianza en la marca. En conclusión, las empresas que no se adaptan al mundo digital " +
                             "pierden oportunidades y clientes, mientras que las que lo aprovechan crecen con menos inversión.",
            });
            PracticeSessionStore.SetAnalysis(new AnalysisResponse
            {
                model = "models/ejemplo",
                summary = "Ejemplo: exposición clara y ordenada; conviene profundizar los argumentos.",
                clarity = new ScoredCriterion { score = 86, explanation = "El tema se entiende desde el inicio." },
                organization = new ScoredCriterion { score = 88, explanation = "Introducción, dos ideas y conclusión." },
                contentDevelopment = new ScoredCriterion { score = 72, explanation = "Argumentos correctos pero poco profundos." },
                structure = new StructureAnalysis
                {
                    introduction = new StructurePart { present = true, quote = "Hoy les voy a hablar del marketing digital", comment = "Presenta el tema." },
                    development = new StructurePart { present = true, quote = "una tienda pequeña puede vender por redes sociales", comment = "Usa un ejemplo concreto." },
                    conclusion = new StructurePart { present = true, quote = "En conclusión, las empresas deben adaptarse", comment = "Cierre claro." },
                    coherence = "Las ideas siguen un orden lógico.",
                },
                strengths = new[] { new Strength { text = "Usa un ejemplo concreto.", quote = "una tienda pequeña puede vender por redes sociales" } },
                improvements = new[] { "Evitar muletillas al iniciar y entre argumentos." },
                corrections = new[]
                {
                    new Correction { issue = "Muletilla en el segundo argumento", why = "Resta formalidad.", how = "Usa un conector de orden.",
                        originalQuote = "Segundo, o sea, se pueden medir los resultados", improvedVersion = "En segundo lugar, es posible medir los resultados de cada campaña." },
                },
                nextPractice = new[] { "Graba tu introducción tres veces sin muletillas." },
            });
        }

        private static void SeedHistory()
        {
            int[] scores = { 61, 68, 74, 81 };
            for (int i = 0; i < scores.Length; i++)
            {
                DateTime when = DateTime.Now.AddDays(-(scores.Length - i) * 2);
                PracticeRecord record = PracticeHistory.CreateFor(new PracticeResult
                {
                    topic = i % 2 == 0 ? "Ejemplo: Marketing digital" : "Ejemplo: Energías renovables",
                    targetMinutes = 3,
                    durationSeconds = 170 + i * 6,
                    startedAtTicks = when.Ticks,
                    finishedAtTicks = when.AddMinutes(3).Ticks,
                });
                record.id += i;
                record.hasAnalysis = true;
                record.overallScore = scores[i];
                record.analysis = new AnalysisResponse
                {
                    summary = "Práctica de ejemplo.",
                    clarity = new ScoredCriterion { score = scores[i], explanation = "Ejemplo." },
                };
                PracticeHistory.Save(record);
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
