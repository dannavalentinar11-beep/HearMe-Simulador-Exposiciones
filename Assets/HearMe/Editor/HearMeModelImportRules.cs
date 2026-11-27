using System.IO;
using UnityEditor;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Reglas de importación para los modelos del público (Mixamo):
    /// - Audience/Characters: personajes Humanoid con materiales importados.
    /// - Audience/Animations: animaciones Humanoid en bucle, sin desplazamiento de la raíz
    ///   (la persona se queda en su silla) y sin materiales.
    /// </summary>
    internal class HearMeModelImportRules : AssetPostprocessor
    {
        private const string AudienceFolder = "Assets/HearMe/Art/Models/Audience/";
        private const string CharactersFolder = AudienceFolder + "Characters/";
        private const string AnimationsFolder = AudienceFolder + "Animations/";

        /// <summary>Subir este número vuelve a importar los modelos con las reglas actuales.</summary>
        public override uint GetVersion() => 2;

        private bool IsCharacter => assetPath.StartsWith(CharactersFolder);
        private bool IsAnimation => assetPath.StartsWith(AnimationsFolder);

        private void OnPreprocessModel()
        {
            if (!IsCharacter && !IsAnimation)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.globalScale = 1f;
            importer.useFileScale = true;

            if (IsAnimation)
            {
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importCameras = false;
                importer.importLights = false;
            }
            else
            {
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.isReadable = false;
                // Las expresiones faciales (blend shapes) no se usan; en WebGL cada una de las 41 personas
                // duplicaba esos datos en memoria y agotaba el límite del navegador.
                importer.importBlendShapes = false;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!IsAnimation)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            string clipName = Path.GetFileNameWithoutExtension(assetPath).Replace("Anim_", string.Empty);
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = clipName;
                clip.loopTime = true;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
        }

        /// <summary>Texturas de personajes: mapas normales marcados como tales y tamaño máximo 1024 px (rendimiento).</summary>
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(CharactersFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Compressed;

            if (name.EndsWith("_Normal"))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else if (name.EndsWith("_Gloss") || name.EndsWith("_Glossiness") || name.EndsWith("_Specular") || name.EndsWith("_Opacity"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!IsCharacter && !IsAnimation)
            {
                return;
            }

            Debug.Log($"[HearMe] Importado {Path.GetFileName(assetPath)} como Humanoid ({(IsCharacter ? "personaje" : "animación")}).");
        }
    }
}
