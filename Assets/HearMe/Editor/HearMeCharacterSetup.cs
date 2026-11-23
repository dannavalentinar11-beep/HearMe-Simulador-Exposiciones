using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Preparación de los personajes de Mixamo:
    /// 1) Extrae las texturas incrustadas a Characters/Textures.
    /// 2) Extrae los materiales a Characters/Materials para poder ajustarlos.
    /// 3) Ajusta los materiales URP: sin aspecto metálico, brillo bajo y mapa normal correcto.
    /// </summary>
    internal static class HearMeCharacterSetup
    {
        public const string TexturesFolder = "Assets/HearMe/Art/Models/Audience/Characters/Textures";
        public const string MaterialsFolder = "Assets/HearMe/Art/Models/Audience/Characters/Materials";

        public static void Prepare(string modelPath)
        {
            EnsureTextures(modelPath);
            EnsureMaterials(modelPath);
            TuneMaterials(modelPath);
        }

        private static void EnsureTextures(string modelPath)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            string marker = $"{TexturesFolder}/.{Path.GetFileNameWithoutExtension(modelPath)}.extracted";
            if (importer == null || File.Exists(marker))
            {
                return;
            }

            Directory.CreateDirectory(TexturesFolder);
            bool extracted = importer.ExtractTextures(TexturesFolder);
            File.WriteAllText(marker, extracted ? "ok" : "none");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialSearch = ModelImporterMaterialSearch.RecursiveUp;
            importer.SaveAndReimport();
            Debug.Log($"[HearMe] Texturas de {Path.GetFileName(modelPath)}: {(extracted ? "extraídas" : "sin texturas incrustadas")}.");
        }

        /// <summary>Saca los materiales del FBX a archivos .mat editables (una sola vez).</summary>
        private static void EnsureMaterials(string modelPath)
        {
            string marker = $"{TexturesFolder}/.{Path.GetFileNameWithoutExtension(modelPath)}.materials";
            Material[] embedded = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>().ToArray();
            if (File.Exists(marker) || embedded.Length == 0)
            {
                return;
            }

            File.WriteAllText(marker, "ok");

            Directory.CreateDirectory(MaterialsFolder);
            string prefix = Path.GetFileNameWithoutExtension(modelPath);
            foreach (Material material in embedded)
            {
                string destination = AssetDatabase.GenerateUniqueAssetPath($"{MaterialsFolder}/{prefix}_{Sanitize(material.name)}.mat");
                string error = AssetDatabase.ExtractAsset(material, destination);
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogWarning($"[HearMe] No se pudo extraer el material {material.name}: {error}");
                }
            }

            AssetDatabase.WriteImportSettingsIfDirty(modelPath);
            AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>Ajusta todos los materiales que usa el modelo (ya externos).</summary>
        private static void TuneMaterials(string modelPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                return;
            }

            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || !AssetDatabase.GetAssetPath(material).StartsWith(MaterialsFolder))
                    {
                        continue;
                    }

                    if (material.HasProperty("_Metallic"))
                    {
                        material.SetFloat("_Metallic", 0f);
                    }

                    if (material.HasProperty("_Smoothness"))
                    {
                        material.SetFloat("_Smoothness", 0.22f);
                    }

                    if (material.HasProperty("_MetallicGlossMap"))
                    {
                        material.SetTexture("_MetallicGlossMap", null);
                        material.DisableKeyword("_METALLICSPECGLOSSMAP");
                    }

                    if (material.HasProperty("_SpecGlossMap"))
                    {
                        material.SetTexture("_SpecGlossMap", null);
                    }

                    if (material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") != null)
                    {
                        material.EnableKeyword("_NORMALMAP");
                        material.SetFloat("_BumpScale", 1f);
                    }

                    if (material.HasProperty("_EmissionColor"))
                    {
                        material.DisableKeyword("_EMISSION");
                        material.SetColor("_EmissionColor", Color.black);
                    }

                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }

            return name.Replace(':', '_');
        }
    }
}
