using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Prueba automatizada del flujo del MVP en modo Play, pulsando los botones reales:
    /// Menú → Configuración → Auditorio → Iniciar → Pausar → Continuar → Finalizar → Resultados → Menú.
    /// Verifica escenas, temporizador (incluida la pausa) y datos de resultados; guarda capturas y un
    /// informe en Temp/HearMe_flowtest.txt. Menú: HearMe > Probar flujo completo.
    /// </summary>
    [InitializeOnLoad]
    internal static class HearMeFlowTest
    {
        private const string RequestFile = "Temp/HearMeFlowTest.request";
        private const string ReportFile = "Temp/HearMe_flowtest.txt";
        private const string StepKey = "HearMe.FlowTest.Step";
        private const string NextKey = "HearMe.FlowTest.Next";
        private const string DataKey = "HearMe.FlowTest.Data";
        private const string TestTopic = "Prueba automática: energías renovables";
        private const string PrefsBackupKey = "HearMe.FlowTest.PrefsBackup";
        private const string LastConfigPref = "hearme.practice.lastConfig";

        static HearMeFlowTest()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("HearMe/Probar flujo completo", priority = 51)]
        private static void Request()
        {
            File.WriteAllText(RequestFile, "test");
        }

        private static void Tick()
        {
            if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup < SessionState.GetFloat(NextKey, 0f))
            {
                return;
            }

            int step = SessionState.GetInt(StepKey, 0);
            if (step >= 2 && !EditorApplication.isPlaying)
            {
                return; // Esperando a que termine de entrar en Play.
            }

            try
            {
                RunStep(step);
            }
            catch (System.Exception exception)
            {
                Fail($"Excepción en el paso {step}: {exception.Message}");
            }
        }

        private static void RunStep(int step)
        {
            switch (step)
            {
                case 0:
                    if (EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        EditorApplication.isPlaying = false;
                        return;
                    }

                    SessionState.SetString(DataKey, string.Empty);
                    SessionState.SetString(PrefsBackupKey, PlayerPrefs.GetString(LastConfigPref, string.Empty));
                    File.Delete(ReportFile);
                    Log("Inicio de la prueba del flujo completo.");
                    EditorSceneManager.OpenScene(HearMeEditorPaths.MainMenuScene, OpenSceneMode.Single);
                    Next(1, 1f);
                    break;
                case 1:
                    EditorApplication.isPlaying = true;
                    Next(2, 6f);
                    break;
                case 2:
                    Expect("MainMenu");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_1_menu.png");
                    Click("StartPracticeButton");
                    Next(3, 3f);
                    break;
                case 3:
                    Expect("PracticeSetup");
                    TMP_InputField input = Find<TMP_InputField>("TopicInput");
                    input.text = TestTopic;
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_2_setup.png");
                    Click("StartButton");
                    Next(4, 4f);
                    break;
                case 4:
                    Expect("Auditorium");
                    Check(Text("Timer") == "00:00", "Temporizador en 00:00 antes de iniciar");
                    Click("StartButton");
                    Next(5, 3.2f);
                    break;
                case 5:
                    Check(Text("State").Contains("CURSO"), "Estado 'Exposición en curso' tras iniciar");
                    Check(Text("Timer") != "00:00", $"El temporizador avanza ({Text("Timer")})");
                    Click("PauseButton");
                    Next(6, 0.5f);
                    break;
                case 6:
                    Check(Text("State").Contains("PAUSA"), "Estado 'En pausa' tras pausar");
                    Check(Text("Label", "PauseButton") == "Continuar", "El botón cambia a 'Continuar'");
                    SessionState.SetString(DataKey, Text("Timer"));
                    Next(7, 2.5f);
                    break;
                case 7:
                    Check(Text("Timer") == SessionState.GetString(DataKey, ""), $"El tiempo se detiene en pausa ({Text("Timer")})");
                    Click("PauseButton");
                    Next(8, 2.2f);
                    break;
                case 8:
                    Check(Text("State").Contains("CURSO"), "Estado 'Exposición en curso' tras continuar");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_3_auditorium.png");
                    Click("FinishButton");
                    Next(9, 4f);
                    break;
                case 9:
                    Expect("Results");
                    string duration = Text("Duration");
                    Check(duration == "00:05" || duration == "00:06", $"Duración registrada sin contar la pausa ({duration}, esperado ~00:05)");
                    Check(Text("Value", "TEMA") == TestTopic, $"Tema conservado ('{Text("Value", "TEMA")}')");
                    Check(Text("Pauses").StartsWith("1 pausa"), $"Pausas registradas ('{Text("Pauses")}')");
                    Log($"Resultados: duración {duration} · {Text("Target")} · {Text("Comparison")} · {Text("Value", "FECHA DE PRÁCTICA")}");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_4_results.png");
                    Click("MenuButton");
                    Next(10, 3f);
                    break;
                default:
                    Expect("MainMenu");
                    Finish(SessionState.GetString(DataKey + ".failed", "") == "" ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS");
                    break;
            }
        }

        // ---------- Utilidades ----------

        private static void Expect(string sceneName)
        {
            string active = SceneManager.GetActiveScene().name;
            if (active != sceneName)
            {
                throw new System.Exception($"se esperaba la escena {sceneName} y está {active}");
            }

            Log($"OK  Escena {sceneName}");
        }

        private static void Click(string buttonName)
        {
            Find<Button>(buttonName).onClick.Invoke();
            Log($"    Clic en {buttonName}");
        }

        private static T Find<T>(string name, string parentName = null) where T : Component
        {
            foreach (T component in Object.FindObjectsByType<T>(FindObjectsInactive.Exclude))
            {
                if (component.name == name && (parentName == null || HasAncestor(component.transform, parentName)))
                {
                    return component;
                }
            }

            throw new System.Exception($"no se encontró {typeof(T).Name} '{name}'");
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

        private static string Text(string name, string parentName = null)
        {
            return Find<TMP_Text>(name, parentName).text;
        }

        private static void Check(bool condition, string description)
        {
            Log($"{(condition ? "OK " : "ERROR")} {description}");
            if (!condition)
            {
                SessionState.SetString(DataKey + ".failed", "1");
            }
        }

        private static void Fail(string message)
        {
            SessionState.SetString(DataKey + ".failed", "1");
            Log($"ERROR {message}");
            Finish("PRUEBA CON FALLOS");
        }

        private static void Finish(string verdict)
        {
            Log(verdict);

            // Restaura la última configuración real del usuario (la prueba usa un tema de ejemplo).
            string backup = SessionState.GetString(PrefsBackupKey, string.Empty);
            if (string.IsNullOrEmpty(backup))
            {
                PlayerPrefs.DeleteKey(LastConfigPref);
            }
            else
            {
                PlayerPrefs.SetString(LastConfigPref, backup);
            }

            PlayerPrefs.Save();
            EditorApplication.isPlaying = false;
            File.Delete(RequestFile);
            SessionState.EraseInt(StepKey);
            SessionState.EraseFloat(NextKey);
            SessionState.EraseString(DataKey + ".failed");
        }

        private static void Log(string line)
        {
            Debug.Log($"[HearMe][Prueba] {line}");
            File.AppendAllText(ReportFile, line + "\n");
        }

        private static void Next(int step, float delaySeconds)
        {
            SessionState.SetInt(StepKey, step);
            SessionState.SetFloat(NextKey, (float)EditorApplication.timeSinceStartup + delaySeconds);
        }
    }
}
