using UnityEngine;

namespace HearMe.UI
{
    /// <summary>
    /// Paleta visual de HearMe: azul noche, violeta y turquesa.
    /// Centraliza los colores para que todas las pantallas sean consistentes.
    /// </summary>
    public static class HearMePalette
    {
        // Fondos (azul noche)
        public static readonly Color NightDeep = new Color32(0x07, 0x0B, 0x1E, 0xFF);
        public static readonly Color Night = new Color32(0x0E, 0x14, 0x33, 0xFF);
        public static readonly Color NightSurface = new Color32(0x17, 0x1E, 0x45, 0xFF);
        public static readonly Color NightOverlay = new Color32(0x05, 0x08, 0x18, 0xD9);

        // Violeta
        public static readonly Color Violet = new Color32(0x7B, 0x5C, 0xFF, 0xFF);
        public static readonly Color VioletDeep = new Color32(0x2B, 0x1F, 0x6B, 0xFF);
        public static readonly Color VioletMuted = new Color32(0x26, 0x24, 0x5E, 0xFF);

        // Turquesa (acento principal)
        public static readonly Color Turquoise = new Color32(0x2E, 0xE6, 0xD6, 0xFF);
        public static readonly Color TurquoiseBright = new Color32(0x6F, 0xF5, 0xE9, 0xFF);
        public static readonly Color TurquoiseDark = new Color32(0x1A, 0xB0, 0xA4, 0xFF);

        // Texto
        public static readonly Color TextPrimary = new Color32(0xF4, 0xF6, 0xFF, 0xFF);
        public static readonly Color TextMuted = new Color32(0xA9, 0xB0, 0xD6, 0xFF);
        public static readonly Color TextOnAccent = new Color32(0x07, 0x0B, 0x1E, 0xFF);

        // Estados
        public static readonly Color Error = new Color32(0xFF, 0x7A, 0x93, 0xFF);

        public const string TurquoiseHex = "#2EE6D6";

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
