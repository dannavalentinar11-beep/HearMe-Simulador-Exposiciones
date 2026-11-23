using System;
using System.Collections;
using System.IO;
using HearMe.AI;
using HearMe.EditorTools;
using HearMe.Practice;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HearMe.Tests
{
    /// <summary>
    /// Abre la pantalla de análisis en modo Play con un análisis de EJEMPLO (no real) y comprueba lo que muestra:
    /// citas, «No disponible», puntuación orientativa y aviso. Guarda un renderizado de la propia cámara de Unity
    /// en Evidencias/Pruebas para revisar el diseño (no captura el escritorio).
    /// </summary>
    public class AnalysisSceneRenderTests
    {
        [UnityTest]
        public IEnumerator AnalysisScreenShowsSampleAnalysis()
        {
            yield return new EnterPlayMode();

            var result = new PracticeResult
            {
                topic = "Ejemplo de prueba: marketing digital",
                modality = PracticeModality.ClassPresentation,
                difficulty = PracticeDifficulty.Intermediate,
                targetMinutes = 1,
                durationSeconds = 62,
                startedAtTicks = DateTime.Now.Ticks,
                finishedAtTicks = DateTime.Now.Ticks,
                voiceStatus = VoiceCaptureStatus.Recorded,
                recordedSeconds = 62,
                speakingSeconds = 50,
                voiceSignalDetected = true,
                longSilenceCount = 1,
            };
            PracticeSessionStore.SetResult(result);
            PracticeSessionStore.SetTranscription(new TranscriptionResponse
            {
                model = "models/ejemplo",
                audioSeconds = 62,
                speechDetected = true,
                transcript = "Bueno, eh, buenas tardes. Hoy les voy a hablar del marketing digital. Primero, permite llegar a más clientes. " +
                             "O sea, cuesta menos. En conclusión, las empresas deben adaptarse.",
            });
            PracticeSessionStore.SetAnalysis(new AnalysisResponse
            {
                model = "models/ejemplo",
                summary = "Ejemplo de prueba: exposición breve y ordenada.",
                clarity = new ScoredCriterion { score = 82, explanation = "El tema se entiende desde el inicio." },
                organization = new ScoredCriterion { score = 75, explanation = "Tiene introducción y conclusión." },
                contentDevelopment = new ScoredCriterion { score = 0, explanation = null }, // No evaluado
                structure = new StructureAnalysis
                {
                    introduction = new StructurePart { present = true, quote = "Hoy les voy a hablar del marketing digital", comment = "Presenta el tema." },
                    development = new StructurePart { present = true, quote = "", comment = "Una idea con poco detalle." },
                    conclusion = new StructurePart { present = false, quote = "", comment = "" },
                    coherence = "Las ideas siguen un orden lógico.",
                },
                strengths = new[] { new Strength { text = "Presenta el tema al inicio.", quote = "Hoy les voy a hablar del marketing digital" } },
                improvements = new[] { "Desarrollar más los argumentos." },
                corrections = new[]
                {
                    new Correction { issue = "Muletilla al iniciar", why = "Resta seguridad.", how = "Empieza con una frase preparada.",
                        originalQuote = "Bueno, eh, buenas tardes", improvedVersion = "Buenas tardes a todos." },
                },
                nextPractice = new[] { "Graba tu introducción tres veces." },
            });

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HearMeEditorPaths.AnalysisScene, new LoadSceneParameters(LoadSceneMode.Single));
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            string criteria = Find("Criteria").text;
            StringAssert.Contains("Claridad", criteria);
            StringAssert.Contains("No disponible", criteria, "el criterio no evaluado no aparece como 0");
            StringAssert.Contains("Dijiste: «Bueno, eh, buenas tardes»", Find("Body", "CorrectionsCard").text);
            StringAssert.Contains("No se identificó", Find("Body", "StructureCard").text, "conclusión ausente");
            StringAssert.Contains("no es una evaluación académica oficial", Find("Footer").text);
            Assert.That(Find("OverallScore").text, Does.Match(@"^\d+"));

            Directory.CreateDirectory("Evidencias/Pruebas");
            HearMeCaptureTool.Capture("Evidencias/Pruebas/analisis_ejemplo.png");
            yield return null;

            PracticeSessionStore.SetResult(null);
            yield return new ExitPlayMode();
        }

        private static TMP_Text Find(string name, string parent = null)
        {
            foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
            {
                if (text.name == name && (parent == null || HasAncestor(text.transform, parent)))
                {
                    return text;
                }
            }

            Assert.Fail($"No se encontró el texto «{name}».");
            return null;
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
