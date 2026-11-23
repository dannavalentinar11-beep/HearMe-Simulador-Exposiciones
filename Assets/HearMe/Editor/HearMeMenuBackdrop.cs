using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Fondo del menú principal: un renderizado real del auditorio 3D de HearMe (vista de la sala, con el público
    /// en su pose sentada), guardado como imagen. Se genera una vez; bórralo para volver a generarlo.
    /// </summary>
    internal static class HearMeMenuBackdrop
    {
        public static Sprite GetOrRender()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(HearMeEditorPaths.MenuBackdropSprite);
            if (existing != null || !File.Exists(HearMeEditorPaths.AuditoriumScene))
            {
                return existing;
            }

            string previous = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(HearMeEditorPaths.AuditoriumScene, OpenSceneMode.Single);
            try
            {
                foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                {
                    canvas.gameObject.SetActive(false); // Solo la sala, sin interfaz.
                }

                Camera camera = Camera.main;
                // Vista del orador: de frente al público, con los rostros visibles.
                GameObject hall = GameObject.Find("SpeakerViewAnchor");
                if (camera == null || hall == null)
                {
                    Debug.LogWarning("[HearMe] No se pudo renderizar el fondo del menú: falta la cámara o la vista de la sala.");
                    return null;
                }

                camera.transform.SetPositionAndRotation(hall.transform.position, hall.transform.rotation);
                SampleSeatedPoses();
                HearMeCaptureTool.Capture(HearMeEditorPaths.MenuBackdropSprite);
            }
            finally
            {
                if (AnimationMode.InAnimationMode())
                {
                    AnimationMode.StopAnimationMode();
                }

                if (!string.IsNullOrEmpty(previous) && File.Exists(previous))
                {
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                }
            }

            AssetDatabase.ImportAsset(HearMeEditorPaths.MenuBackdropSprite, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(HearMeEditorPaths.MenuBackdropSprite);
            if (importer == null)
            {
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            Debug.Log("[HearMe] Fondo del menú renderizado desde el auditorio.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(HearMeEditorPaths.MenuBackdropSprite);
        }

        /// <summary>En el Editor los personajes no se animan: se coloca a cada uno en un momento de su animación sentada.</summary>
        private static void SampleSeatedPoses()
        {
            var random = new System.Random(5);
            AnimationMode.StartAnimationMode();
            AnimationMode.BeginSampling();
            foreach (Animator animator in Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude))
            {
                if (animator.runtimeAnimatorController is AnimatorController controller
                    && controller.layers.Length > 0
                    && controller.layers[0].stateMachine.defaultState?.motion is AnimationClip clip)
                {
                    AnimationMode.SampleAnimationClip(animator.gameObject, clip, (float)(random.NextDouble() * clip.length));
                }
            }

            AnimationMode.EndSampling();
        }
    }
}
