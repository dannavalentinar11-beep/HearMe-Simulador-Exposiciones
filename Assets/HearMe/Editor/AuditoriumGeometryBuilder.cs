using System.Collections.Generic;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Construye la arquitectura provisional del auditorio con primitivas:
    /// sala, escenario, pantalla, atril y graderío. Medidas en metros.
    /// El público mira hacia +Z (hacia el escenario).
    /// </summary>
    internal static class AuditoriumGeometryBuilder
    {
        public const float HallWidth = 20f;
        public const float HallHeight = 7.5f;
        public const float BackZ = -12f;
        public const float FrontZ = 11f;
        public const float StageHeight = 0.9f;
        public const float StageFrontZ = 5.5f;

        public static readonly Vector3 LecternPosition = new Vector3(-3f, StageHeight, 7f);

        private const int Rows = 8;
        private const float FirstRowZ = 3.4f;
        private const float RowSpacing = 1.15f;
        private const float RowRise = 0.38f;
        private const float SeatSpacing = 0.8f;
        private const float AisleHalfWidth = 1.2f;
        private const int SeatsPerBlock = 10;

        private static Material Mat(string name, Color32 color, float smoothness = 0.2f)
        {
            return HearMeMaterialLibrary.Get(name, color, smoothness);
        }

        public static void BuildHall(Transform root)
        {
            Transform hall = HearMePrimitives.Group("Hall", root);
            float depth = FrontZ - BackZ;
            float centerZ = (FrontZ + BackZ) / 2f;
            Material floor = Mat("M_Floor", new Color32(0x1B, 0x20, 0x45, 0xFF), 0.1f);
            Material wall = Mat("M_Wall", new Color32(0x23, 0x2A, 0x55, 0xFF), 0.15f);
            Material ceiling = Mat("M_Ceiling", new Color32(0x11, 0x14, 0x2B, 0xFF), 0.05f);
            Material panel = Mat("M_WallPanel", new Color32(0x3A, 0x2C, 0x7A, 0xFF), 0.35f);
            Material strip = HearMeMaterialLibrary.GetEmissive("M_LedTurquoise", HearMePalette.Turquoise, HearMePalette.Turquoise, 2.2f);
            Material ceilingLight = HearMeMaterialLibrary.GetEmissive("M_CeilingLight", Color.white, new Color(1f, 0.92f, 0.82f), 1.6f);

            HearMePrimitives.Create("Floor", PrimitiveType.Cube, hall, new Vector3(0f, -0.05f, centerZ), new Vector3(HallWidth, 0.1f, depth), floor);
            HearMePrimitives.Create("Ceiling", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight + 0.05f, centerZ), new Vector3(HallWidth, 0.1f, depth), ceiling);
            HearMePrimitives.Create("WallBack", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight / 2f, BackZ - 0.05f), new Vector3(HallWidth, HallHeight, 0.1f), wall);
            HearMePrimitives.Create("WallFront", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight / 2f, FrontZ + 0.05f), new Vector3(HallWidth, HallHeight, 0.1f), wall);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (HallWidth / 2f + 0.05f);
                string label = side < 0 ? "Left" : "Right";
                HearMePrimitives.Create($"Wall{label}", PrimitiveType.Cube, hall, new Vector3(x, HallHeight / 2f, centerZ), new Vector3(0.1f, HallHeight, depth), wall);
                HearMePrimitives.Create($"LedStrip{label}", PrimitiveType.Cube, hall, new Vector3(x - side * 0.06f, 1.0f, centerZ), new Vector3(0.03f, 0.05f, depth), strip);

                for (int i = 0; i < 5; i++)
                {
                    float z = -9f + i * 4f;
                    HearMePrimitives.Create($"Panel{label}{i}", PrimitiveType.Cube, hall, new Vector3(x - side * 0.05f, 3.6f, z), new Vector3(0.05f, 4.6f, 1.4f), panel);
                }
            }

            // Paneles de luz en el techo.
            for (int i = 0; i < 4; i++)
            {
                float z = -8f + i * 4.2f;
                HearMePrimitives.Create($"CeilingLight{i}", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight - 0.02f, z), new Vector3(6f, 0.04f, 0.5f), ceilingLight);
            }
        }

        public static void BuildStage(Transform root)
        {
            Transform stage = HearMePrimitives.Group("Stage", root);
            Material stageMat = Mat("M_Stage", new Color32(0x2B, 0x25, 0x47, 0xFF), 0.45f);
            Material strip = HearMeMaterialLibrary.GetEmissive("M_LedTurquoise", HearMePalette.Turquoise, HearMePalette.Turquoise, 2.2f);
            float depth = FrontZ - StageFrontZ;

            HearMePrimitives.Create("Platform", PrimitiveType.Cube, stage, new Vector3(0f, StageHeight / 2f, StageFrontZ + depth / 2f), new Vector3(16f, StageHeight, depth), stageMat);
            HearMePrimitives.Create("EdgeLed", PrimitiveType.Cube, stage, new Vector3(0f, StageHeight - 0.03f, StageFrontZ - 0.01f), new Vector3(16f, 0.04f, 0.03f), strip);
            HearMePrimitives.Create("Step1", PrimitiveType.Cube, stage, new Vector3(-6.8f, 0.15f, StageFrontZ - 0.5f), new Vector3(2f, 0.3f, 1f), stageMat);
            HearMePrimitives.Create("Step2", PrimitiveType.Cube, stage, new Vector3(-6.8f, 0.45f, StageFrontZ - 0.25f), new Vector3(2f, 0.3f, 0.5f), stageMat);
        }

        /// <summary>Pantalla de proyección en la pared frontal, con un lienzo en el mundo que muestra el tema.</summary>
        public static PresentationScreen BuildScreen(Transform root)
        {
            Transform group = HearMePrimitives.Group("PresentationScreen", root);
            Material frame = Mat("M_ScreenFrame", new Color32(0x0A, 0x0C, 0x18, 0xFF), 0.5f);
            Material surface = HearMeMaterialLibrary.GetEmissive("M_ScreenSurface", HearMePalette.Night, new Color32(0x1C, 0x2B, 0x66, 0xFF), 1.2f);
            Vector3 center = new Vector3(0f, 4.1f, FrontZ - 0.1f);

            HearMePrimitives.Create("Frame", PrimitiveType.Cube, group, center, new Vector3(6.8f, 4.0f, 0.1f), frame);
            HearMePrimitives.Create("Surface", PrimitiveType.Cube, group, center + new Vector3(0f, 0f, -0.06f), new Vector3(6.4f, 3.6f, 0.02f), surface);

            // Lienzo del mundo: 1280×720 px a 0.005 m/px = 6.4 × 3.6 m.
            var canvasGo = new GameObject("ScreenCanvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(group, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvasGo.transform;
            rect.sizeDelta = new Vector2(1280f, 720f);
            rect.localScale = Vector3.one * 0.005f;
            rect.localPosition = center + new Vector3(0f, 0f, -0.09f);

            RectTransform content = HearMeUIFactory.CreateRect("Content", canvasGo.transform);
            HearMeUIFactory.Stretch(content);
            HearMeUIFactory.AddVerticalLayout(content.gameObject, 18f, new RectOffset(90, 90, 80, 70), TextAnchor.MiddleLeft);

            TextMeshProUGUI brand = HearMeUIFactory.CreateText("Brand", content, $"Hear<color={HearMePalette.TurquoiseHex}>Me</color>", 40f, HearMePalette.TextPrimary, FontStyles.Bold);
            brand.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI title = HearMeUIFactory.CreateText("Title", content, "Tema de la exposición", 92f, HearMePalette.TextPrimary, FontStyles.Bold);
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.maxVisibleLines = 3;
            TextMeshProUGUI subtitle = HearMeUIFactory.CreateText("Subtitle", content, "Modalidad", 46f, HearMePalette.Turquoise);
            TextMeshProUGUI footer = HearMeUIFactory.CreateText("Footer", content, "Duración objetivo", 32f, HearMePalette.TextMuted);

            var screen = group.gameObject.AddComponent<PresentationScreen>();
            HearMeSceneUtility.Wire(screen, "titleLabel", title);
            HearMeSceneUtility.Wire(screen, "subtitleLabel", subtitle);
            HearMeSceneUtility.Wire(screen, "footerLabel", footer);
            return screen;
        }

        public static void BuildLectern(Transform root)
        {
            Transform lectern = HearMePrimitives.Group("Lectern", root, LecternPosition);
            Material body = Mat("M_Lectern", new Color32(0xC9, 0xCC, 0xE3, 0xFF), 0.55f);
            Material dark = Mat("M_LecternTop", new Color32(0x2A, 0x2E, 0x55, 0xFF), 0.4f);
            Material metal = HearMeMaterialLibrary.Get("M_Metal", new Color32(0x9A, 0x9E, 0xB8, 0xFF), 0.8f, 0.9f);
            Material strip = HearMeMaterialLibrary.GetEmissive("M_LedTurquoise", HearMePalette.Turquoise, HearMePalette.Turquoise, 2.2f);

            HearMePrimitives.Create("Body", PrimitiveType.Cube, lectern, new Vector3(0f, 0.525f, 0f), new Vector3(0.8f, 1.05f, 0.55f), body);
            // Tablero inclinado hacia el orador (el borde del lado del público queda más alto).
            HearMePrimitives.Create("Top", PrimitiveType.Cube, lectern, new Vector3(0f, 1.1f, 0.03f), new Vector3(0.9f, 0.06f, 0.65f), dark, new Vector3(15f, 0f, 0f));
            HearMePrimitives.Create("Logo", PrimitiveType.Cube, lectern, new Vector3(0f, 0.8f, -0.28f), new Vector3(0.5f, 0.04f, 0.01f), strip);
            // Micrófono en la esquina izquierda y bajo, para no tapar la vista del orador.
            HearMePrimitives.Create("MicStand", PrimitiveType.Cylinder, lectern, new Vector3(-0.36f, 1.2f, 0.02f), new Vector3(0.012f, 0.1f, 0.012f), metal, new Vector3(35f, 0f, 0f));
            HearMePrimitives.Create("Mic", PrimitiveType.Sphere, lectern, new Vector3(-0.36f, 1.28f, 0.08f), Vector3.one * 0.04f, metal);
        }

        /// <summary>Graderío con pasillo central. Devuelve la posición y altura del piso de cada asiento.</summary>
        public static List<Vector3> BuildSeating(Transform root)
        {
            Transform seating = HearMePrimitives.Group("Seating", root);
            Material riser = Mat("M_Floor", new Color32(0x1B, 0x20, 0x45, 0xFF), 0.1f);
            Material seatMat = Mat("M_Seat", new Color32(0x3B, 0x3F, 0x7A, 0xFF), 0.15f);
            Material backMat = Mat("M_SeatBack", new Color32(0x2C, 0x2F, 0x62, 0xFF), 0.15f);
            var seats = new List<Vector3>();

            for (int row = 0; row < Rows; row++)
            {
                float z = FirstRowZ - row * RowSpacing;
                float floorY = row * RowRise;
                Transform rowGroup = HearMePrimitives.Group($"Row{row + 1}", seating);

                if (row > 0)
                {
                    HearMePrimitives.Create("Riser", PrimitiveType.Cube, rowGroup, new Vector3(0f, floorY / 2f, z), new Vector3(HallWidth - 1f, floorY, RowSpacing), riser);
                }

                for (int block = -1; block <= 1; block += 2)
                {
                    for (int i = 0; i < SeatsPerBlock; i++)
                    {
                        float x = block * (AisleHalfWidth + i * SeatSpacing);
                        Transform chair = HearMePrimitives.Group($"Seat{(block < 0 ? "L" : "R")}{i + 1}", rowGroup, new Vector3(x, floorY, z));
                        HearMePrimitives.Create("Base", PrimitiveType.Cube, chair, new Vector3(0f, 0.225f, 0f), new Vector3(0.6f, 0.45f, 0.55f), seatMat);
                        HearMePrimitives.Create("Back", PrimitiveType.Cube, chair, new Vector3(0f, 0.7f, -0.3f), new Vector3(0.6f, 0.55f, 0.08f), backMat, new Vector3(-8f, 0f, 0f));
                        seats.Add(new Vector3(x, floorY, z));
                    }
                }
            }

            return seats;
        }
    }
}
