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
                    if (!SceneReady("MainMenu", step)) break;
                    Expect("MainMenu");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_1_menu.png");
                    Click("StartPracticeButton");
                    Next(3, 3f);
                    break;
                case 3:
                    if (!SceneReady("PracticeSetup", step)) break;
                    Expect("PracticeSetup");
                    TMP_InputField input = Find<TMP_InputField>("TopicInput");
                    input.text = TestTopic;
                    Find<Button>("Option0", "DurationSelector").onClick.Invoke(); // 1 minuto
                    Check(Text("Value", "DurationRow") == "1 min", $"Duración de 1 minuto seleccionada ('{Text("Value", "DurationRow")}')");
                    Find<Button>("Option3", "ModalitySelector").onClick.Invoke();
                    Check(Text("Value", "ModalityRow") == "Presentación libre", $"Modalidad «Presentación libre» ('{Text("Value", "ModalityRow")}')");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_2_setup.png");
                    Click("StartButton");
                    Next(4, 4f);
                    break;
                case 4:
                    if (!SceneReady("Auditorium", step)) break;
                    Expect("Auditorium");
                    Check(Object.FindAnyObjectByType<HearMe.UI.PreparationPanel>().IsOpen, "La pantalla de preparación aparece al entrar");
                    Check(Text("Value", "TopicRow") == TestTopic, "La preparación resume el tema");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_3a_preparation.png");
                    Click("ReadyButton");
                    Next(41, 1f);
                    break;
                case 41:
                    Check(!Object.FindAnyObjectByType<HearMe.UI.PreparationPanel>().IsOpen, "«Estoy listo» cierra la preparación");
                    Check(Text("Timer") == "00:00", "Temporizador en 00:00 antes de iniciar");
                    Check(Text("Target") == "Objetivo 01:00", $"Objetivo visible ('{Text("Target")}')");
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
                    Check(Text("Label", "PauseButton").EndsWith("Continuar"), "El botón cambia a 'Continuar'");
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
                    Check(Text("Target").StartsWith("Quedan"), $"Muestra el tiempo restante ('{Text("Target")}')");
                    Next(81, 26.5f); // Hasta ~31 s de exposición.
                    break;
                case 81:
                    Check(Text("Message", "NoticeToast").Contains("30 segundos"), $"Aviso de 30 s ('{Text("Message", "NoticeToast")}', a los {Text("Timer")})");
                    Next(82, 30.5f); // Hasta pasar 1:00.
                    break;
                case 82:
                    Check(Object.FindAnyObjectByType<HearMe.UI.TargetReachedPrompt>().IsOpen, $"Aviso de objetivo alcanzado (a los {Text("Timer")})");
                    Check(Text("State").Contains("CURSO"), "La exposición NO se finaliza sola al llegar al objetivo");
                    Check(Text("Target").StartsWith("+"), $"Muestra el tiempo extra ('{Text("Target")}')");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_3b_target.png");
                    Click("ContinueButton");
                    Next(83, 1.5f);
                    break;
                case 83:
                    Check(!Object.FindAnyObjectByType<HearMe.UI.TargetReachedPrompt>().IsOpen, "«Seguir exponiendo» cierra el aviso y la sesión sigue");
                    Check(Text("State").Contains("CURSO"), "Sigue en curso tras «Seguir exponiendo»");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_3_auditorium.png");
                    Click("FinishButton");
                    Next(9, 4f);
                    break;
                case 9:
                    if (!SceneReady("Results", step)) break;
                    Expect("Results");
                    string duration = Text("Duration");
                    Check(duration.StartsWith("01:0"), $"Duración registrada sin contar la pausa ({duration}, esperado ~01:03)");
                    Check(Text("Value", "TEMA") == TestTopic, $"Tema conservado ('{Text("Value", "TEMA")}')");
                    Check(Text("Pauses").StartsWith("1 pausa"), $"Pausas registradas ('{Text("Pauses")}')");
                    Log($"Resultados: duración {duration} · {Text("Target")} · {Text("Comparison")} · {Text("Value", "FECHA DE PRÁCTICA")}");
                    HearMeCaptureTool.Capture("Temp/HearMe_flow_4_results.png");
                    Click("MenuButton");
                    Next(10, 3f);
                    break;
                default:
                    if (!SceneReady("MainMenu", step)) break;
                    Expect("MainMenu");
                    Finish(SessionState.GetString(DataKey + ".failed", "") == "" ? "PRUEBA SUPERADA" : "PRUEBA CON FALLOS");
                    break;
            }
        }

        // ---------- Utilidades ----------

        /// <summary>
        /// Espera (hasta 15 s, reintentando cada segundo) a que cargue la escena: si Unity va lento,
        /// por ejemplo sin foco, el cambio de escena con fundido tarda más.
        /// </summary>
        private static bool SceneReady(string sceneName, int step)
        {
            const string retryKey = "HearMe.FlowTest.Retry";
            if (SceneManager.GetActiveScene().name == sceneName)
            {
                SessionState.EraseInt(retryKey);
                return true;
            }

            int tries = SessionState.GetInt(retryKey, 0);
            if (tries >= 15)
            {
                SessionState.EraseInt(retryKey);
                return true; // Expect() informará el error.
            }

            SessionState.SetInt(retryKey, tries + 1);
            Next(step, 1f);
            return false;
        }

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
