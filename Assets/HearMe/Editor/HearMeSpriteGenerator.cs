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

        /// <summary>Borde fino de rectángulo redondeado (efecto cristal en tarjetas y botones).</summary>
        public static Sprite Outline => GetOrCreate(HearMeEditorPaths.OutlineSprite, CreateOutlineTexture, RoundedBorder);

        /// <summary>Sombra difusa para separar tarjetas del fondo.</summary>
        public static Sprite Shadow => GetOrCreate(HearMeEditorPaths.ShadowSprite, CreateShadowTexture, ShadowBorder);

        /// <summary>Anillo para indicadores circulares (relleno radial).</summary>
        public static Sprite Ring => GetOrCreate(HearMeEditorPaths.RingSprite, CreateRingTexture, 0);

        /// <summary>Velo horizontal: opaco a la izquierda y transparente a la derecha (texto legible sobre una imagen).</summary>
        public static Sprite Scrim => GetOrCreate(HearMeEditorPaths.Textures + "/HM_ScrimLeft.png", CreateScrimTexture, 0);

        private static Texture2D CreateScrimTexture()
        {
            const int width = 256;
            var texture = new Texture2D(width, 4, TextureFormat.RGBA32, false);
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                float alpha = Mathf.Lerp(0.96f, 0.35f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.75f)));
                for (int y = 0; y < 4; y++)
                {
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        public const int ShadowPadding = 30;
        private const int ShadowSize = 160;
        private const int ShadowBorder = 64;

        private static float RoundedDistance(float x, float y, int size, float radius)
        {
            float half = size / 2f;
            float inner = half - radius;
            float px = Mathf.Abs(x + 0.5f - half) - inner;
            float py = Mathf.Abs(y + 0.5f - half) - inner;
            float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
        }

        private static Texture2D CreateOutlineTexture()
        {
            var texture = new Texture2D(RoundedSize, RoundedSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < RoundedSize; y++)
            {
                for (int x = 0; x < RoundedSize; x++)
                {
                    float d = RoundedDistance(x, y, RoundedSize, RoundedRadius);
                    float alpha = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + 2.2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        private static Texture2D CreateShadowTexture()
        {
            var texture = new Texture2D(ShadowSize, ShadowSize, TextureFormat.RGBA32, false);
            float radius = RoundedRadius + ShadowPadding;
            for (int y = 0; y < ShadowSize; y++)
            {
                for (int x = 0; x < ShadowSize; x++)
                {
                    float d = RoundedDistance(x, y, ShadowSize, radius) + ShadowPadding;
                    float alpha = d <= 0f ? 1f : Mathf.Exp(-(d * d) / (2f * 12f * 12f));
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
            }

            texture.Apply();
            return texture;
        }

        private static Texture2D CreateRingTexture()
        {
            const int size = 256;
            const float thickness = 18f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float outer = Mathf.Clamp01(half - 1f - r + 0.5f);
                    float inner = Mathf.Clamp01(r - (half - 1f - thickness) + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, outer * inner));
                }
            }

            texture.Apply();
            return texture;
        }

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

        /// <summary>Fondo: degradado diagonal azul noche → azul profundo, luz violeta arriba, viñeta y grano sutil.</summary>
        private static Texture2D CreateBackgroundTexture()
        {
            const int width = 960;
            const int height = 540;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color deep = new Color32(0x0D, 0x14, 0x26, 0xFF);
            Color mid = new Color32(0x15, 0x22, 0x40, 0xFF);
            Color high = new Color32(0x24, 0x2A, 0x5C, 0xFF);
            var random = new System.Random(11);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (width - 1f);
                    float v = y / (height - 1f);
                    float diagonal = Mathf.Clamp01((u * 0.55f + v * 0.85f) / 1.4f);
                    Color color = diagonal < 0.5f ? Color.Lerp(deep, mid, diagonal * 2f) : Color.Lerp(mid, high, (diagonal - 0.5f) * 2f);

                    // Viñeta suave hacia los bordes.
                    float dx = (u - 0.5f) * 1.6f;
                    float dy = (v - 0.55f) * 1.9f;
                    float vignette = Mathf.Clamp01(1f - (dx * dx + dy * dy) * 0.35f);
                    color *= Mathf.Lerp(0.72f, 1f, vignette);

                    // Grano muy sutil para evitar bandas en el degradado.
                    float grain = ((float)random.NextDouble() - 0.5f) * 0.018f;
                    texture.SetPixel(x, y, new Color(color.r + grain, color.g + grain, color.b + grain, 1f));
                }
            }

            texture.Apply();
            return texture;
        }
    }
}
