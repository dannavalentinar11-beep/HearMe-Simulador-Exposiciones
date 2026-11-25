using System.IO;
using HearMe.Practice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Captura de verificación: abre el auditorio, entra en Play, guarda una imagen de la vista del
    /// orador y otra de la sala en Temp/, y sale de Play. Se activa con el menú
    /// HearMe > Capturar auditorio, o creando el archivo Temp/HearMeCapture.request.
    /// </summary>
    [InitializeOnLoad]
    internal static class HearMeCaptureTool
    {
        private const string RequestFile = "Temp/HearMeCapture.request";
        private const string SpeakerShot = "Temp/HearMe_capture_speaker.png";
        private const string HallShot = "Temp/HearMe_capture_hall.png";
        private const string StepKey = "HearMe.Capture.Step";
        private const string NextKey = "HearMe.Capture.Next";

        static HearMeCaptureTool()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("HearMe/Capturar auditorio", priority = 50)]
        private static void Request()
        {
            File.WriteAllText(RequestFile, "capture");
        }

        private const string RefreshRequestFile = "Temp/HearMeRefresh.request";

        private static void Tick()
        {
            // Permite pedir una actualización de assets sin que Unity tenga el foco.
            if (File.Exists(RefreshRequestFile) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete(RefreshRequestFile);
                AssetDatabase.Refresh();
                return;
            }

            if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup < SessionState.GetFloat(NextKey, 0f))
            {
                return;
            }

            switch (SessionState.GetInt(StepKey, 0))
            {
                case 0:
                    if (EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        EditorApplication.isPlaying = false;
                        return;
                    }

                    EditorSceneManager.OpenScene(HearMeEditorPaths.AuditoriumScene, OpenSceneMode.Single);
                    Next(1, 1f);
                    break;
                case 1:
                    EditorApplication.isPlaying = true;
                    Next(2, 9f);
                    break;
                case 2:
                    if (!EditorApplication.isPlaying)
                    {
                        return;
                    }

                    Capture(SpeakerShot);
                    Next(3, 2f);
                    break;
                case 3:
                    Object.FindAnyObjectByType<AuditoriumCameraRig>()?.SetView(AuditoriumCameraRig.View.Hall);
                    Next(4, 5f);
                    break;
                case 4:
                    Capture(HallShot);
                    Next(5, 2f);
                    break;
                default:
                    EditorApplication.isPlaying = false;
                    File.Delete(RequestFile);
                    SessionState.EraseInt(StepKey);
                    SessionState.EraseFloat(NextKey);
                    Debug.Log($"[HearMe] Capturas guardadas: {SpeakerShot} y {HallShot}.");
                    break;
            }
        }

        /// <summary>
        /// Renderiza la cámara principal (URP, con post-procesado) a un PNG de 1600×900. Los lienzos
        /// "Screen Space - Overlay" se pasan temporalmente a "Screen Space - Camera" para incluir la interfaz.
        /// </summary>
        internal static void Capture(string relativePath)
        {
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            if (RenderFrame(texture))
            {
                string fullPath = Path.GetFullPath(relativePath);
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
                Debug.Log($"[HearMe] Captura guardada: {fullPath}");
            }

            Object.DestroyImmediate(texture);
        }

        /// <summary>
        /// Renderiza la cámara principal con toda la interfaz dentro de <paramref name="target"/> (mismo tamaño).
        /// Lo usan las capturas y el grabador de video del recorrido.
        /// </summary>
        internal static bool RenderFrame(Texture2D target)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogWarning("[HearMe] Captura: no hay cámara principal.");
                return false;
            }

            var overlays = new System.Collections.Generic.List<Canvas>();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.gameObject.scene.IsValid())
                {
                    overlays.Add(canvas);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = camera.nearClipPlane + 0.5f;
                }
            }

            Canvas.ForceUpdateCanvases();
            int previousMask = camera.cullingMask;
            camera.cullingMask = ~0; // Incluye los lienzos (la cámara de las pantallas 2D no dibuja ninguna capa).
            try
            {
                RenderInto(camera, target);
                return true;
            }
            finally
            {
                camera.cullingMask = previousMask;
                foreach (Canvas canvas in overlays)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
            }
        }

        private static void RenderInto(Camera camera, Texture2D texture)
        {
            var rt = RenderTexture.GetTemporary(texture.width, texture.height, 24, RenderTextureFormat.ARGB32);
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request))
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
            }
            else
            {
                RenderTexture previous = camera.targetTexture;
                camera.targetTexture = rt;
                camera.Render();
                camera.targetTexture = previous;
            }

            RenderTexture active = RenderTexture.active;
            RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
        }

        private static void Next(int step, float delaySeconds)
        {
            SessionState.SetInt(StepKey, step);
            SessionState.SetFloat(NextKey, (float)EditorApplication.timeSinceStartup + delaySeconds);
        }
    }
}
