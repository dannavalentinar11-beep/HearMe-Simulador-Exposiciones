using UnityEditor;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Crea o actualiza materiales URP/Lit en Assets/HearMe/Art/Materials.
    /// Reutiliza el asset si ya existe, para no duplicar materiales al regenerar escenas.
    /// </summary>
    internal static class HearMeMaterialLibrary
    {
        private const string LitShader = "Universal Render Pipeline/Lit";

        public static Material Get(string name, Color color, float smoothness = 0.2f, float metallic = 0f)
        {
            Material material = LoadOrCreate(name);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Material con textura (madera, alfombra, tela). <paramref name="tiling"/> repite la textura.</summary>
        public static Material GetTextured(string name, Texture2D texture, Color tint, Vector2 tiling, float smoothness = 0.2f, float metallic = 0f)
        {
            Material material = Get(name, tint, smoothness, metallic);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", tiling);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Material emisivo; <paramref name="intensity"/> multiplica el color (HDR) para el Bloom.</summary>
        public static Material GetEmissive(string name, Color baseColor, Color emission, float intensity)
        {
            Material material = LoadOrCreate(name);
            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Smoothness", 0.3f);
            material.SetFloat("_Metallic", 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreate(string name)
        {
            string path = $"{HearMeEditorPaths.Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            Shader shader = Shader.Find(LitShader);
            if (shader == null)
            {
                Debug.LogError($"[HearMe] No se encontró el shader '{LitShader}'. ¿Está activo URP?");
                shader = Shader.Find("Standard");
            }

            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
