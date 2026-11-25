using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Fuentes de HearMe como recursos de TextMeshPro (dinámicos: los caracteres se generan al usarse).
    /// - Sora Bold / SemiBold: títulos y botones principales.
    /// - Inter Regular / Medium / SemiBold: textos; «negrita» usa Inter SemiBold real (no negrita simulada).
    /// - Material Icons Round: respaldo de Inter, para escribir íconos dentro de cualquier texto.
    /// Licencias en Assets/HearMe/Art/Fonts (OFL y Apache 2.0).
    /// </summary>
    internal static class HearMeFonts
    {
        private const string Folder = "Assets/HearMe/Art/Fonts";

        public static TMP_FontAsset Heading => Get("Sora-Bold");
        public static TMP_FontAsset HeadingSemi => Get("Sora-SemiBold");
        public static TMP_FontAsset Body => GetBody();
        public static TMP_FontAsset BodyMedium => Get("Inter-Medium");
        public static TMP_FontAsset BodySemi => Get("Inter-SemiBold");
        // En Resources con nombre fijo: el texto lo pide con <font="HearMeIcons"> (Inter usa algunos de los mismos códigos privados).
        public static TMP_FontAsset Icons => Get("MaterialIconsRound-Regular", ".otf", "Assets/HearMe/Art/Fonts/Resources/Fonts & Materials/HearMeIcons.asset");

        private static TMP_FontAsset GetBody()
        {
            TMP_FontAsset body = Get("Inter-Regular");
            TMP_FontAsset semi = BodySemi;
            TMP_FontAsset icons = Icons;
            bool dirty = false;

            // <b> en textos con formato → Inter SemiBold real.
            if (body.fontWeightTable != null && body.fontWeightTable.Length > 7 && body.fontWeightTable[7].regularTypeface != semi)
            {
                body.fontWeightTable[7].regularTypeface = semi;
                dirty = true;
            }

            foreach (TMP_FontAsset asset in new[] { body, semi, BodyMedium, Heading, HeadingSemi })
            {
                if (asset.fallbackFontAssetTable == null)
                {
                    asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                }

                if (!asset.fallbackFontAssetTable.Contains(icons))
                {
                    asset.fallbackFontAssetTable.Add(icons);
                    EditorUtility.SetDirty(asset);
                }

                // Respaldo final para símbolos poco comunes.
                if (TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultFontAsset != asset
                    && !asset.fallbackFontAssetTable.Contains(TMP_Settings.defaultFontAsset))
                {
                    asset.fallbackFontAssetTable.Add(TMP_Settings.defaultFontAsset);
                    EditorUtility.SetDirty(asset);
                }
            }

            if (dirty)
            {
                EditorUtility.SetDirty(body);
            }

            return body;
        }

        private static TMP_FontAsset Get(string name, string extension = ".ttf", string customPath = null)
        {
            // v2: atlas único de 2048 (el nombre cambia para que se regenere).
            string assetPath = customPath ?? $"{Folder}/{name} SDF v2.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Folder}/{name}{extension}");
            if (font == null)
            {
                Debug.LogError($"[HearMe] Falta la fuente {Folder}/{name}{extension}. Se usa la fuente por defecto.");
                return TMP_Settings.defaultFontAsset;
            }

            // Un solo atlas grande (2048, ~500 caracteres): las texturas extra de un atlas múltiple no se guardan
            // dentro del recurso y los caracteres añadidos después se veían dañados (íconos de pausa/bandera).
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            asset.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(assetPath));
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = $"{name} SDF Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    asset.atlasTextures[i].name = $"{name} SDF Atlas {i}";
                    AssetDatabase.AddObjectToAsset(asset.atlasTextures[i], asset);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[HearMe] Fuente creada: {assetPath}");
            return asset;
        }
    }
}
