using UnityEngine;

namespace HearMe.UI
{
    /// <summary>
    /// Paleta «Cinematic Academic Simulator»: Midnight Navy #101322, Deep Violet #24213F, Cinematic Purple #6553A6,
    /// Digital Teal #39C6C8, Warm Amber #E9A96B y Soft White #F0EDF7. Los tonos intermedios se derivan de ellos.
    /// Centraliza los colores para que todas las pantallas sean consistentes.
    /// </summary>
    public static class HearMePalette
    {
        // Fondos (azul noche → azul profundo)
        public static readonly Color NightDeep = new Color32(0x10, 0x13, 0x22, 0xFF);   // Midnight Navy
        public static readonly Color Night = new Color32(0x18, 0x19, 0x30, 0xFF);       // Tarjetas (entre navy y violeta)
        public static readonly Color NightSurface = new Color32(0x24, 0x21, 0x3F, 0xFF); // Deep Violet
        public static readonly Color NightOverlay = new Color32(0x0A, 0x0C, 0x17, 0xD9);

        // Violeta
        public static readonly Color Violet = new Color32(0x65, 0x53, 0xA6, 0xFF);        // Cinematic Purple
        public static readonly Color VioletDeep = new Color32(0x3A, 0x31, 0x66, 0xFF);
        public static readonly Color VioletMuted = new Color32(0x2B, 0x28, 0x48, 0xFF);

        // Turquesa (acento principal)
        public static readonly Color Turquoise = new Color32(0x39, 0xC6, 0xC8, 0xFF);     // Digital Teal
        public static readonly Color TurquoiseBright = new Color32(0x6F, 0xDA, 0xDB, 0xFF);
        public static readonly Color TurquoiseDark = new Color32(0x2A, 0x9C, 0x9E, 0xFF);

        // Texto
        public static readonly Color TextPrimary = new Color32(0xF0, 0xED, 0xF7, 0xFF);  // Soft White
        public static readonly Color TextSoft = new Color32(0xDA, 0xD6, 0xE6, 0xFF);
        public static readonly Color TextMuted = new Color32(0xA3, 0x9F, 0xB8, 0xFF);
        public static readonly Color TextOnAccent = new Color32(0x10, 0x13, 0x22, 0xFF);

        // Estados
        public static readonly Color Error = new Color32(0xFF, 0x7A, 0x93, 0xFF);
        public static readonly Color Warning = new Color32(0xE9, 0xA9, 0x6B, 0xFF);       // Warm Amber

        public const string TurquoiseHex = "#39C6C8";

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
