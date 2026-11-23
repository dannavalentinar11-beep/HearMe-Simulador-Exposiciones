using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Texturas procedurales del auditorio (madera, alfombra, tela) generadas una vez como PNG en
    /// Assets/HearMe/Art/Textures/Environment. Sin descargas: todo se calcula aquí con ruido y patrones.
    /// </summary>
    internal static class HearMeTextureLibrary
    {
        private const string Folder = HearMeEditorPaths.Textures + "/Environment";
        private const int Size = 512;

        public static Texture2D WoodPlanks => GetOrCreate("T_WoodPlanks", Planks);
        public static Texture2D WoodSlat => GetOrCreate("T_WoodSlat", Slat);
        public static Texture2D Carpet => GetOrCreate("T_Carpet", CarpetPixel);
        public static Texture2D Fabric => GetOrCreate("T_Fabric", FabricPixel);
        public static Texture2D AcousticFelt => GetOrCreate("T_Felt", FeltPixel);

        private static Texture2D GetOrCreate(string name, Func<float, float, Color> pixel)
        {
            string path = $"{Folder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(Folder);
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    texture.SetPixel(x, y, pixel(x / (float)Size, y / (float)Size));
                }
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Ruido periódico (se repite sin costuras en 0..1).
        private static float Noise(float u, float v, float frequency, int seed)
        {
            float f = frequency;
            float x = u * f;
            float y = v * f;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = x - x0;
            float ty = y - y0;
            int period = Mathf.RoundToInt(f);
            float a = Hash(x0 % period, y0 % period, seed);
            float b = Hash((x0 + 1) % period, y0 % period, seed);
            float c = Hash(x0 % period, (y0 + 1) % period, seed);
            float d = Hash((x0 + 1) % period, (y0 + 1) % period, seed);
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private static float Fbm(float u, float v, float baseFrequency, int seed)
        {
            return Noise(u, v, baseFrequency, seed) * 0.5f + Noise(u, v, baseFrequency * 2f, seed + 1) * 0.3f + Noise(u, v, baseFrequency * 4f, seed + 2) * 0.2f;
        }

        /// <summary>Tablones de roble tostado: 8 tablas, veta alargada y juntas oscuras.</summary>
        private static Color Planks(float u, float v)
        {
            const int boards = 8;
            int board = Mathf.FloorToInt(v * boards);
            float local = v * boards - board;
            float offset = Hash(board, 0, 7);
            float grain = Fbm((u + offset) % 1f, v, 4f, 3 + board) * 0.6f + Mathf.Sin((v * 90f + Fbm(u, v, 8f, 9) * 6f)) * 0.08f;
            Color light = new Color32(0x9C, 0x6B, 0x43, 0xFF);
            Color dark = new Color32(0x5E, 0x3B, 0x22, 0xFF);
            Color color = Color.Lerp(dark, light, Mathf.Clamp01(grain + 0.25f + offset * 0.2f));
            float joint = Mathf.Min(local, 1f - local) < 0.025f ? 0.55f : 1f;
            float end = Mathf.Abs(((u + offset * 0.5f) % 0.5f) - 0.25f) > 0.248f ? 0.6f : 1f;
            return color * joint * end;
        }

        /// <summary>Madera de listones (veta vertical fina, tono nogal).</summary>
        private static Color Slat(float u, float v)
        {
            float grain = Fbm(u * 0.25f, v, 6f, 21) * 0.7f + Mathf.Sin(u * 160f + Fbm(u, v, 3f, 22) * 8f) * 0.06f;
            return Color.Lerp(new Color32(0x4A, 0x2E, 0x1C, 0xFF), new Color32(0x8A, 0x5A, 0x36, 0xFF), Mathf.Clamp01(grain + 0.2f));
        }

        /// <summary>Alfombra azul grafito con fibra y un patrón discreto.</summary>
        private static Color CarpetPixel(float u, float v)
        {
            float fiber = Hash((int)(u * Size), (int)(v * Size), 31) * 0.25f + Fbm(u, v, 16f, 32) * 0.35f;
            float pattern = (Mathf.FloorToInt(u * 16f) + Mathf.FloorToInt(v * 16f)) % 2 == 0 ? 0.04f : 0f;
            Color baseColor = new Color32(0x1E, 0x24, 0x3A, 0xFF);
            return baseColor * (0.8f + fiber + pattern);
        }

        /// <summary>Tela de butaca (trama fina) en tono neutro: el color lo pone el material.</summary>
        private static Color FabricPixel(float u, float v)
        {
            int px = (int)(u * Size);
            int py = (int)(v * Size);
            float weave = ((px / 2 + py / 2) % 2 == 0) ? 0.06f : 0f;
            float fuzz = Hash(px, py, 41) * 0.12f + Fbm(u, v, 24f, 42) * 0.18f;
            float value = 0.72f + weave + fuzz;
            return new Color(value, value, value);
        }

        /// <summary>Fieltro acústico con fibra suave (neutro).</summary>
        private static Color FeltPixel(float u, float v)
        {
            float value = 0.7f + Fbm(u, v, 32f, 51) * 0.22f + Hash((int)(u * Size), (int)(v * Size), 52) * 0.08f;
            return new Color(value, value, value);
        }
    }
}
