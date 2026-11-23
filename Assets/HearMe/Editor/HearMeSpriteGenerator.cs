using System.IO;
using UnityEditor;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera los sprites base de la interfaz (rectángulo redondeado, brillo radial y degradado de fondo)
    /// como PNG dentro de Assets/HearMe/Art/Textures. Si ya existen, se reutilizan.
    /// </summary>
    internal static class HearMeSpriteGenerator
    {
        private const int RoundedSize = 64;
        private const int RoundedRadius = 22;
        private const int RoundedBorder = 26;

        public static Sprite Rounded => GetOrCreate(HearMeEditorPaths.RoundedSprite, CreateRoundedTexture, RoundedBorder);
        public static Sprite Glow => GetOrCreate(HearMeEditorPaths.GlowSprite, CreateGlowTexture, 0);
        public static Sprite Background => GetOrCreate(HearMeEditorPaths.BackgroundSprite, CreateBackgroundTexture, 0);

        private static Sprite GetOrCreate(string path, System.Func<Texture2D> factory, int border)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            Texture2D texture = factory();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D CreateRoundedTexture()
        {
            var texture = new Texture2D(RoundedSize, RoundedSize, TextureFormat.RGBA32, false);
            float half = RoundedSize / 2f;
            float inner = half - RoundedRadius;

            for (int y = 0; y < RoundedSize; y++)
            {
                for (int x = 0; x < RoundedSize; x++)
                {
                    // Distancia con signo a un rectángulo redondeado (suavizado de 1 px).
                    float px = Mathf.Abs(x + 0.5f - half) - inner;
                    float py = Mathf.Abs(y + 0.5f - half) - inner;
                    float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                    float distance = outside + Mathf.Min(Mathf.Max(px, py), 0f) - RoundedRadius;
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        private static Texture2D CreateGlowTexture()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        private static Texture2D CreateBackgroundTexture()
        {
            const int width = 4;
            const int height = 512;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color top = new Color32(0x22, 0x26, 0x55, 0xFF);    // Azul profundo con un toque violeta
            Color middle = new Color32(0x16, 0x22, 0x3D, 0xFF);
            Color bottom = new Color32(0x10, 0x18, 0x2B, 0xFF); // Azul noche

            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                Color color = t > 0.5f
                    ? Color.Lerp(middle, top, (t - 0.5f) * 2f)
                    : Color.Lerp(bottom, middle, t * 2f);
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            return texture;
        }
    }
}
