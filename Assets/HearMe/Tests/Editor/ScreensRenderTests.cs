using System.Collections;
using System.IO;
using HearMe.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HearMe.Tests
{
    /// <summary>
    /// Abre cada pantalla en modo Play y guarda un renderizado de su propia cámara en Evidencias/Pruebas
    /// (revisión visual del diseño; no captura el escritorio). Falla si alguna escena registra errores.
    /// </summary>
    public class ScreensRenderTests
    {
        [UnityTest]
        public IEnumerator EveryScreenRendersWithoutErrors()
        {
            yield return new EnterPlayMode();
            Directory.CreateDirectory("Evidencias/Pruebas");
            string[] scenes =
            {
                HearMeEditorPaths.MainMenuScene,
                HearMeEditorPaths.PracticeSetupScene,
                HearMeEditorPaths.AuditoriumScene,
                HearMeEditorPaths.ResultsScene,
            };

            foreach (string scene in scenes)
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                yield return new WaitForSecondsRealtime(1.5f); // Animaciones de entrada y fundido.

                string name = Path.GetFileNameWithoutExtension(scene);
                HearMeCaptureTool.Capture($"Evidencias/Pruebas/pantalla_{name}.png");
                yield return null;
                Assert.That(File.Exists($"Evidencias/Pruebas/pantalla_{name}.png"), Is.True, name);
            }

            yield return new ExitPlayMode();
        }
    }
}
