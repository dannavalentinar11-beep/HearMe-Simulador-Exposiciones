using UnityEngine;

namespace HearMe.UI
{
    /// <summary>
    /// Paleta visual de HearMe 2.0: azul noche #10182B, azul profundo #192C4A, violeta #7765C5,
    /// turquesa #4DD6C8, blanco #FFFFFF y gris claro #E7EAF0. Los tonos intermedios se derivan de ellos.
    /// Centraliza los colores para que todas las pantallas sean consistentes.
    /// </summary>
    public static class HearMePalette
    {
        // Fondos (azul noche → azul profundo)
        public static readonly Color NightDeep = new Color32(0x10, 0x18, 0x2B, 0xFF);   // Azul noche
        public static readonly Color Night = new Color32(0x14, 0x21, 0x3A, 0xFF);       // Tarjetas
        public static readonly Color NightSurface = new Color32(0x19, 0x2C, 0x4A, 0xFF); // Azul profundo
        public static readonly Color NightOverlay = new Color32(0x0A, 0x10, 0x1E, 0xD9);

        // Violeta
        public static readonly Color Violet = new Color32(0x77, 0x65, 0xC5, 0xFF);
        public static readonly Color VioletDeep = new Color32(0x3A, 0x31, 0x70, 0xFF);
        public static readonly Color VioletMuted = new Color32(0x2A, 0x2E, 0x58, 0xFF);

        // Turquesa (acento principal)
        public static readonly Color Turquoise = new Color32(0x4D, 0xD6, 0xC8, 0xFF);
        public static readonly Color TurquoiseBright = new Color32(0x7F, 0xE5, 0xDA, 0xFF);
        public static readonly Color TurquoiseDark = new Color32(0x34, 0xAF, 0xA3, 0xFF);

        // Texto
        public static readonly Color TextPrimary = new Color32(0xFF, 0xFF, 0xFF, 0xFF);  // Blanco
        public static readonly Color TextSoft = new Color32(0xE7, 0xEA, 0xF0, 0xFF);     // Gris claro
        public static readonly Color TextMuted = new Color32(0xA9, 0xB3, 0xC8, 0xFF);
        public static readonly Color TextOnAccent = new Color32(0x10, 0x18, 0x2B, 0xFF);

        // Estados
        public static readonly Color Error = new Color32(0xFF, 0x7A, 0x93, 0xFF);
        public static readonly Color Warning = new Color32(0xF5, 0xC2, 0x6B, 0xFF);

        public const string TurquoiseHex = "#4DD6C8";

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
