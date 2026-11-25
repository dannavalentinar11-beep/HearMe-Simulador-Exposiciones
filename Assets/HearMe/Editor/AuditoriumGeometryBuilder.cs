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

        // ---------- Materiales del auditorio (texturas procedurales) ----------

        private static Material Carpet => HearMeMaterialLibrary.GetTextured("M_Carpet", HearMeTextureLibrary.Carpet, Color.white, new Vector2(10f, 10f), 0.05f);
        private static Material StageWood => HearMeMaterialLibrary.GetTextured("M_StageWood", HearMeTextureLibrary.WoodPlanks, Color.white, new Vector2(4f, 3f), 0.55f);
        private static Material SlatWood => HearMeMaterialLibrary.GetTextured("M_SlatWood", HearMeTextureLibrary.WoodSlat, Color.white, new Vector2(1f, 3f), 0.35f);
        private static Material DarkWood => HearMeMaterialLibrary.GetTextured("M_DarkWood", HearMeTextureLibrary.WoodSlat, new Color(0.55f, 0.5f, 0.5f), new Vector2(1f, 1f), 0.4f);
        private static Material Felt => HearMeMaterialLibrary.GetTextured("M_FeltWall", HearMeTextureLibrary.AcousticFelt, new Color32(0x4A, 0x50, 0x6C, 0xFF), new Vector2(6f, 3f), 0.05f);
        private static Material SeatFabric => HearMeMaterialLibrary.GetTextured("M_SeatFabric", HearMeTextureLibrary.Fabric, new Color32(0x2B, 0x5E, 0x6E, 0xFF), new Vector2(2f, 2f), 0.12f);
        private static Material Curtain => HearMeMaterialLibrary.GetTextured("M_Curtain", HearMeTextureLibrary.Fabric, new Color32(0x4A, 0x1C, 0x2E, 0xFF), new Vector2(1f, 6f), 0.25f);
        private static Material BlackMetal => HearMeMaterialLibrary.Get("M_BlackMetal", new Color32(0x1A, 0x1C, 0x22, 0xFF), 0.6f, 0.8f);
        private static Material Plaster => HearMeMaterialLibrary.Get("M_Plaster", new Color32(0x2E, 0x33, 0x48, 0xFF), 0.1f);
        private static Material CeilingDark => HearMeMaterialLibrary.Get("M_CeilingDark", new Color32(0x14, 0x16, 0x20, 0xFF), 0.05f);
        private static Material CloudPanel => HearMeMaterialLibrary.Get("M_CloudPanel", new Color32(0xD8, 0xD8, 0xDE, 0xFF), 0.1f);
        private static Material WarmLight => HearMeMaterialLibrary.GetEmissive("M_WarmLight", Color.white, new Color(1f, 0.85f, 0.65f), 3.5f);
        private static Material AisleLight => HearMeMaterialLibrary.GetEmissive("M_AisleLight", new Color(1f, 0.8f, 0.55f), new Color(1f, 0.75f, 0.45f), 2.5f);
        // Luz fría (azul-violeta) para paredes y techo; la cálida (ámbar) queda para el escenario.
        private static Material CoolLight => HearMeMaterialLibrary.GetEmissive("M_CoolLight", Color.white, new Color(0.55f, 0.5f, 1f), 3f);
        private static Material CeilingCool => HearMeMaterialLibrary.GetEmissive("M_CeilingCool", Color.white, new Color(0.75f, 0.8f, 1f), 2.6f);
        private static Material TurquoiseLed => HearMeMaterialLibrary.GetEmissive("M_LedTurquoise", HearMePalette.Turquoise, HearMePalette.Turquoise, 2.2f);
        private static Material ExitSign => HearMeMaterialLibrary.GetEmissive("M_ExitSign", new Color(0.1f, 0.6f, 0.3f), new Color(0.15f, 0.95f, 0.45f), 2.5f);

        public static void BuildHall(Transform root)
        {
            Transform hall = HearMePrimitives.Group("Hall", root);
            float depth = FrontZ - BackZ;
            float centerZ = (FrontZ + BackZ) / 2f;

            HearMePrimitives.Create("Floor", PrimitiveType.Cube, hall, new Vector3(0f, -0.05f, centerZ), new Vector3(HallWidth, 0.1f, depth), Carpet);
            HearMePrimitives.Create("Ceiling", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight + 0.05f, centerZ), new Vector3(HallWidth, 0.1f, depth), CeilingDark);
            HearMePrimitives.Create("WallBack", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight / 2f, BackZ - 0.05f), new Vector3(HallWidth, HallHeight, 0.1f), Felt);
            HearMePrimitives.Create("WallFront", PrimitiveType.Cube, hall, new Vector3(0f, HallHeight / 2f, FrontZ + 0.05f), new Vector3(HallWidth, HallHeight, 0.1f), Plaster);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (HallWidth / 2f + 0.05f);
                string label = side < 0 ? "Left" : "Right";
                HearMePrimitives.Create($"Wall{label}", PrimitiveType.Cube, hall, new Vector3(x, HallHeight / 2f, centerZ), new Vector3(0.1f, HallHeight, depth), Felt);

                // Zócalo de madera oscura y paneles acústicos de listones verticales.
                HearMePrimitives.Create($"Wainscot{label}", PrimitiveType.Cube, hall, new Vector3(x - side * 0.06f, 0.6f, centerZ), new Vector3(0.04f, 1.2f, depth), DarkWood);
                Transform slats = HearMePrimitives.Group($"Slats{label}", hall);
                for (float z = BackZ + 0.6f; z < FrontZ - 0.6f; z += 0.22f)
                {
                    HearMePrimitives.Create("Slat", PrimitiveType.Cube, slats, new Vector3(x - side * 0.1f, 3.6f, z), new Vector3(0.06f, 4.6f, 0.09f), SlatWood);
                }

                // Apliques de luz cálida entre los listones.
                for (int i = 0; i < 5; i++)
                {
                    float z = -9.5f + i * 4.4f;
                    HearMePrimitives.Create($"Sconce{label}{i}", PrimitiveType.Cube, hall, new Vector3(x - side * 0.16f, 2.4f, z), new Vector3(0.05f, 0.9f, 0.12f), CoolLight);
                }

                HearMePrimitives.Create($"ExitSign{label}", PrimitiveType.Cube, hall, new Vector3(x - side * 0.4f, 2.6f, BackZ + 0.08f), new Vector3(0.6f, 0.22f, 0.04f), ExitSign);
            }

            // Pared trasera: listones también, con una franja turquesa de la marca.
            Transform backSlats = HearMePrimitives.Group("SlatsBack", hall);
            for (float x = -HallWidth / 2f + 0.5f; x < HallWidth / 2f - 0.4f; x += 0.22f)
            {
                HearMePrimitives.Create("Slat", PrimitiveType.Cube, backSlats, new Vector3(x, 4.4f, BackZ + 0.06f), new Vector3(0.09f, 3.6f, 0.06f), SlatWood);
            }

            HearMePrimitives.Create("BackBrandLine", PrimitiveType.Cube, hall, new Vector3(0f, 2.45f, BackZ + 0.05f), new Vector3(HallWidth - 1f, 0.04f, 0.03f), TurquoiseLed);

            // Techo: nubes acústicas suspendidas con luces empotradas cálidas.
            for (int i = 0; i < 5; i++)
            {
                float z = -9.5f + i * 3.8f;
                Transform cloud = HearMePrimitives.Group($"CeilingCloud{i}", hall, new Vector3(0f, HallHeight - 0.6f, z));
                HearMePrimitives.Create("Panel", PrimitiveType.Cube, cloud, Vector3.zero, new Vector3(13f, 0.08f, 2.6f), CloudPanel);
                for (int j = -2; j <= 2; j++)
                {
                    HearMePrimitives.Create($"Downlight{j}", PrimitiveType.Cylinder, cloud, new Vector3(j * 2.6f, -0.045f, 0f), new Vector3(0.22f, 0.01f, 0.22f), CeilingCool);
                }
            }
        }

        public static void BuildStage(Transform root)
        {
            Transform stage = HearMePrimitives.Group("Stage", root);
            float depth = FrontZ - StageFrontZ;

            HearMePrimitives.Create("Platform", PrimitiveType.Cube, stage, new Vector3(0f, StageHeight / 2f, StageFrontZ + depth / 2f), new Vector3(16f, StageHeight, depth), StageWood);
            HearMePrimitives.Create("Fascia", PrimitiveType.Cube, stage, new Vector3(0f, StageHeight / 2f, StageFrontZ - 0.02f), new Vector3(16f, StageHeight, 0.04f), DarkWood);
            HearMePrimitives.Create("EdgeLed", PrimitiveType.Cube, stage, new Vector3(0f, StageHeight - 0.03f, StageFrontZ - 0.05f), new Vector3(16f, 0.03f, 0.02f), AisleLight);
            HearMePrimitives.Create("Step1", PrimitiveType.Cube, stage, new Vector3(-6.8f, 0.15f, StageFrontZ - 0.5f), new Vector3(2f, 0.3f, 1f), StageWood);
            HearMePrimitives.Create("Step2", PrimitiveType.Cube, stage, new Vector3(-6.8f, 0.45f, StageFrontZ - 0.25f), new Vector3(2f, 0.3f, 0.5f), StageWood);

            // Telones laterales de terciopelo: pliegues con cilindros alternados.
            for (int side = -1; side <= 1; side += 2)
            {
                Transform curtain = HearMePrimitives.Group(side < 0 ? "CurtainLeft" : "CurtainRight", stage);
                for (int i = 0; i < 9; i++)
                {
                    float x = side * (6.2f + i * 0.28f);
                    float z = FrontZ - 0.6f + ((i % 2 == 0) ? 0f : 0.12f);
                    HearMePrimitives.Create("Fold", PrimitiveType.Cylinder, curtain, new Vector3(x, StageHeight + (HallHeight - StageHeight) / 2f, z),
                        new Vector3(0.32f, (HallHeight - StageHeight) / 2f, 0.18f), Curtain);
                }
            }

            // Valance superior y barra de focos.
            HearMePrimitives.Create("Valance", PrimitiveType.Cube, stage, new Vector3(0f, HallHeight - 0.45f, FrontZ - 0.5f), new Vector3(HallWidth, 0.9f, 0.2f), Curtain);
            HearMePrimitives.Create("LightTruss", PrimitiveType.Cube, stage, new Vector3(0f, HallHeight - 1.3f, StageFrontZ + 0.8f), new Vector3(14f, 0.12f, 0.12f), BlackMetal);
            for (int i = -3; i <= 3; i++)
            {
                HearMePrimitives.Create($"Spot{i}", PrimitiveType.Cylinder, stage, new Vector3(i * 2f, HallHeight - 1.5f, StageFrontZ + 0.8f),
                    new Vector3(0.18f, 0.16f, 0.18f), BlackMetal, new Vector3(35f, 0f, 0f));
            }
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
            Material body = SlatWood;
            Material dark = Mat("M_LecternTop", new Color32(0x1C, 0x1E, 0x26, 0xFF), 0.55f);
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
            Material riser = Carpet;
            Material fabric = SeatFabric;
            Material shell = DarkWood;
            Material metal = BlackMetal;
            Material aisle = AisleLight;
            var seats = new List<Vector3>();

            for (int row = 0; row < Rows; row++)
            {
                float z = FirstRowZ - row * RowSpacing;
                float floorY = row * RowRise;
                Transform rowGroup = HearMePrimitives.Group($"Row{row + 1}", seating);

                if (row > 0)
                {
                    HearMePrimitives.Create("Riser", PrimitiveType.Cube, rowGroup, new Vector3(0f, floorY / 2f, z), new Vector3(HallWidth - 1f, floorY, RowSpacing), riser);
                    // Luz de pasillo en cada escalón (guía cálida a ambos lados del pasillo central).
                    HearMePrimitives.Create("AisleLightL", PrimitiveType.Cube, rowGroup, new Vector3(-AisleHalfWidth + 0.45f, floorY - 0.06f, z + RowSpacing / 2f + 0.005f), new Vector3(0.18f, 0.03f, 0.01f), aisle);
                    HearMePrimitives.Create("AisleLightR", PrimitiveType.Cube, rowGroup, new Vector3(AisleHalfWidth - 0.45f, floorY - 0.06f, z + RowSpacing / 2f + 0.005f), new Vector3(0.18f, 0.03f, 0.01f), aisle);
                }

                for (int block = -1; block <= 1; block += 2)
                {
                    for (int i = 0; i < SeatsPerBlock; i++)
                    {
                        float x = block * (AisleHalfWidth + i * SeatSpacing);
                        Transform chair = HearMePrimitives.Group($"Seat{(block < 0 ? "L" : "R")}{i + 1}", rowGroup, new Vector3(x, floorY, z));
                        BuildChair(chair, fabric, shell, metal);
                        seats.Add(new Vector3(x, floorY, z));
                    }

                    // Apoyabrazos al final de cada bloque.
                    float endX = block * (AisleHalfWidth + (SeatsPerBlock - 0.5f) * SeatSpacing);
                    HearMePrimitives.Create("ArmEnd", PrimitiveType.Cube, rowGroup, new Vector3(endX, floorY + 0.62f, z - 0.02f), new Vector3(0.06f, 0.05f, 0.5f), shell);
                }
            }

            return seats;
        }

        /// <summary>
        /// Butaca tapizada: cojín y respaldo acolchados, carcasa de madera, apoyabrazos y pie metálico.
        /// El respaldo es más bajo (llega a 0,95 m) para que los rostros de la fila siguiente se vean.
        /// La altura del asiento (0,45 m) coincide con la pose sentada de los personajes.
        /// </summary>
        private static void BuildChair(Transform chair, Material fabric, Material shell, Material metal)
        {
            HearMePrimitives.Create("Pedestal", PrimitiveType.Cube, chair, new Vector3(0f, 0.17f, -0.05f), new Vector3(0.08f, 0.34f, 0.3f), metal);
            HearMePrimitives.Create("SeatShell", PrimitiveType.Cube, chair, new Vector3(0f, 0.36f, 0f), new Vector3(0.56f, 0.06f, 0.5f), shell);
            HearMePrimitives.Create("Cushion", PrimitiveType.Cube, chair, new Vector3(0f, 0.415f, 0.01f), new Vector3(0.52f, 0.07f, 0.47f), fabric);
            HearMePrimitives.Create("CushionFront", PrimitiveType.Cylinder, chair, new Vector3(0f, 0.415f, 0.245f), new Vector3(0.07f, 0.26f, 0.07f), fabric, new Vector3(0f, 0f, 90f));
            HearMePrimitives.Create("BackShell", PrimitiveType.Cube, chair, new Vector3(0f, 0.69f, -0.29f), new Vector3(0.56f, 0.52f, 0.05f), shell, new Vector3(-10f, 0f, 0f));
            HearMePrimitives.Create("BackPad", PrimitiveType.Cube, chair, new Vector3(0f, 0.7f, -0.255f), new Vector3(0.5f, 0.44f, 0.05f), fabric, new Vector3(-10f, 0f, 0f));
            HearMePrimitives.Create("BackTop", PrimitiveType.Cylinder, chair, new Vector3(0f, 0.945f, -0.335f), new Vector3(0.06f, 0.28f, 0.06f), shell, new Vector3(0f, 0f, 90f));
            HearMePrimitives.Create("Arm", PrimitiveType.Cube, chair, new Vector3(-0.31f, 0.62f, -0.02f), new Vector3(0.06f, 0.05f, 0.5f), shell);
            HearMePrimitives.Create("ArmPost", PrimitiveType.Cube, chair, new Vector3(-0.31f, 0.47f, -0.12f), new Vector3(0.04f, 0.26f, 0.04f), metal);
        }
    }
}
