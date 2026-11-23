using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera la escena del menú principal (Assets/HearMe/Scenes/MainMenu.unity) con todos
    /// los objetos y referencias asignadas. Menú: HearMe > Construir escena > Menú principal.
    /// </summary>
    internal static class MainMenuSceneBuilder
    {
        [MenuItem("HearMe/Construir escena/1. Menú principal", priority = 1)]
        private static void BuildFromMenu()
        {
            Debug.Log("[HearMe] Menú: construir escena del menú principal.");
            if (!HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.MainMenuScene))
            {
                Debug.Log("[HearMe] Construcción del menú principal cancelada por el usuario.");
                return;
            }

            BuildWithoutPrompt();
        }

        /// <summary>Genera la escena sin diálogos (usado también por la configuración inicial).</summary>
        internal static void BuildWithoutPrompt(System.Action onDone = null)
        {
            HearMeProjectSetup.EnsureFolders();
            HearMeProjectSetup.ApplyPlayerSettings();
            HearMeProjectSetup.EnsureTmpThen(() =>
            {
                Build();
                onDone?.Invoke();
            });
        }

        private static void Build()
        {
            Debug.Log("[HearMe] Generando escena MainMenu...");
            HearMeMenuBackdrop.GetOrRender(); // Antes de crear la escena: puede abrir el auditorio para renderizarlo.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            HearMeUIFactory.CreateUICamera();
            HearMeUIFactory.CreateEventSystem();
            Canvas canvas = HearMeUIFactory.CreateCanvas("MainMenuCanvas");
            Transform root = canvas.transform;

            HearMeUIFactory.CreateHeroBackdrop(root);
            Button[] menuButtons = CreateMenuContent(root);
            NoticeToast toast = HearMeUIFactory.CreateToast(root);
            UIPanel howItWorks = CreateHowItWorksPanel(root, out Button howItWorksClose);
            SettingsPanelController settings = CreateSettingsPanel(root);

            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            HearMeSceneUtility.Wire(controller, "startPracticeButton", menuButtons[0]);
            HearMeSceneUtility.Wire(controller, "howItWorksButton", menuButtons[1]);
            HearMeSceneUtility.Wire(controller, "settingsButton", menuButtons[2]);
            HearMeSceneUtility.Wire(controller, "exitButton", menuButtons[3]);
            HearMeSceneUtility.Wire(controller, "historyButton", menuButtons[4]);
            HearMeSceneUtility.Wire(controller, "howItWorksPanel", howItWorks);
            HearMeSceneUtility.Wire(controller, "howItWorksCloseButton", howItWorksClose);
            HearMeSceneUtility.Wire(controller, "settingsPanel", settings);
            HearMeSceneUtility.Wire(controller, "notice", toast);

            HearMeUIFactory.SelectFirst(menuButtons[0].gameObject);

            // Los paneles modales se guardan ocultos para no tapar el menú al editar.
            howItWorks.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);

            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.MainMenuScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.MainMenuScene, 0);
            Debug.Log("[HearMe] Escena MainMenu generada y agregada como primera escena del build.");
        }

        /// <summary>Crea marca, botones y pie. Devuelve los botones en orden: comenzar, cómo funciona, configuración, salir.</summary>
        private static Button[] CreateMenuContent(Transform root)
        {
            RectTransform content = HearMeUIFactory.CreateRect("MenuContent", root);
            HearMeUIFactory.Stretch(content);
            content.gameObject.AddComponent<CanvasGroup>();
            var intro = content.gameObject.AddComponent<UIPanel>();
            HearMeSceneUtility.Wire(intro, "startVisible", true);
            HearMeSceneUtility.Wire(intro, "playIntroOnStart", true);
            HearMeSceneUtility.Wire(intro, "animatedContent", content);

            // Marca
            RectTransform brand = HearMeUIFactory.CreateRect("Brand", content);
            HearMeUIFactory.Place(brand, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(170f, 20f), new Vector2(780f, 0f));
            HearMeUIFactory.AddVerticalLayout(brand.gameObject, 14f);
            HearMeUIFactory.FitVertically(brand.gameObject);

            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", brand, "SIMULADOR DE EXPOSICIONES", 22f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;

            HearMeUIFactory.CreateText("Title", brand, $"Hear<color={HearMePalette.TurquoiseHex}>Me</color>", 140f, HearMePalette.TextPrimary, FontStyles.Bold)
                .textWrappingMode = TextWrappingModes.NoWrap;

            HearMeUIFactory.CreateText("Tagline", brand, "Practica. Expón. Mejora.", 46f, HearMePalette.TextPrimary);

            Image accent = HearMeUIFactory.CreateImage("Accent", brand, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            accent.pixelsPerUnitMultiplier = 4f;
            brand.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(accent.gameObject, preferredWidth: 96f, preferredHeight: 6f, flexibleWidth: 0f);

            TextMeshProUGUI description = HearMeUIFactory.CreateText("Description", brand,
                "Ensaya tus presentaciones frente a un público virtual en un auditorio 3D y controla el tiempo de cada práctica.",
                26f, HearMePalette.TextMuted);
            description.lineSpacing = 12f;

            foreach (Transform child in brand)
            {
                if (child != accent.transform)
                {
                    HearMeUIFactory.SetLayoutSize(child.gameObject, flexibleWidth: 1f);
                }
            }

            // Botones
            RectTransform column = HearMeUIFactory.CreateRect("Buttons", content);
            HearMeUIFactory.Place(column, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-200f, 0f), new Vector2(520f, 0f));
            HearMeUIFactory.AddVerticalLayout(column.gameObject, 18f);
            HearMeUIFactory.FitVertically(column.gameObject);

            var buttons = new[]
            {
                HearMeUIFactory.CreateButton("StartPracticeButton", column, HearMeIcons.Label(HearMeIcons.Rocket, "Comenzar práctica"), HearMeButtonStyle.Primary, 84f),
                HearMeUIFactory.CreateButton("HowItWorksButton", column, HearMeIcons.Label(HearMeIcons.Help, "Cómo funciona"), HearMeButtonStyle.Secondary),
                HearMeUIFactory.CreateButton("SettingsButton", column, HearMeIcons.Label(HearMeIcons.Settings, "Configuración"), HearMeButtonStyle.Secondary),
                HearMeUIFactory.CreateButton("ExitButton", column, HearMeIcons.Label(HearMeIcons.Logout, "Salir"), HearMeButtonStyle.Ghost, 64f),
                HearMeUIFactory.CreateButton("HistoryButton", column, HearMeIcons.Label(HearMeIcons.History, "Historial de prácticas"), HearMeButtonStyle.Secondary),
            };
            buttons[4].transform.SetSiblingIndex(1); // Justo debajo de «Comenzar práctica».

            // Pie
            TextMeshProUGUI footer = HearMeUIFactory.CreateText("Footer", content, "HearMe 2.0 · Simulador de exposiciones · Ingeniería Multimedia", 20f, HearMePalette.TextMuted);
            footer.textWrappingMode = TextWrappingModes.NoWrap;
            HearMeUIFactory.Place(footer.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(170f, 48f), new Vector2(900f, 32f));

            return buttons;
        }

        private static UIPanel CreateHowItWorksPanel(Transform root, out Button closeButton)
        {
            UIPanel panel = HearMeUIFactory.CreateModal("HowItWorksPanel", root, "Cómo funciona", new Vector2(1080f, 760f), out RectTransform body);

            AddStep(body, "1", "Configura tu práctica", "Escribe el tema y elige modalidad, dificultad y duración objetivo.");
            AddStep(body, "2", "Entra al auditorio", "Un público virtual te espera frente al escenario, el atril y la pantalla.");
            AddStep(body, "3", "Expón con control", "Inicia, pausa, continúa y finaliza; el temporizador registra tu tiempo real.");
            AddStep(body, "4", "Revisa tus resultados", "Consulta tema, duración, fecha y estado. Las métricas de voz e IA llegarán en fases posteriores.");

            closeButton = HearMeUIFactory.CreateButton("CloseButton", body.parent, "Entendido", HearMeButtonStyle.Primary);
            HearMeUIFactory.SetLayoutSize(closeButton.gameObject, preferredWidth: 280f, preferredHeight: 72f, flexibleWidth: 0f);
            return panel;
        }

        private static void AddStep(Transform parent, string number, string title, string description)
        {
            RectTransform row = HearMeUIFactory.CreateRect($"Step{number}", parent);
            HorizontalLayoutGroup layout = HearMeUIFactory.AddHorizontalLayout(row.gameObject, 24f, TextAnchor.UpperLeft);
            layout.childForceExpandWidth = false;

            Image badge = HearMeUIFactory.CreateImage("Badge", row, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            badge.pixelsPerUnitMultiplier = 0.8f;
            HearMeUIFactory.SetLayoutSize(badge.gameObject, preferredWidth: 56f, preferredHeight: 56f, flexibleWidth: 0f);
            TextMeshProUGUI badgeText = HearMeUIFactory.CreateText("Number", badge.transform, number, 28f, HearMePalette.TextOnAccent, FontStyles.Bold, TextAlignmentOptions.Center);
            HearMeUIFactory.Stretch(badgeText.rectTransform);

            RectTransform texts = HearMeUIFactory.CreateRect("Texts", row);
            HearMeUIFactory.AddVerticalLayout(texts.gameObject, 4f);
            HearMeUIFactory.SetLayoutSize(texts.gameObject, flexibleWidth: 1f);
            HearMeUIFactory.CreateText("Title", texts, title, 28f, HearMePalette.TextPrimary, FontStyles.Bold);
            HearMeUIFactory.CreateText("Description", texts, description, 22f, HearMePalette.TextMuted);
        }

        private static SettingsPanelController CreateSettingsPanel(Transform root)
        {
            UIPanel panel = HearMeUIFactory.CreateModal("SettingsPanel", root, "Configuración", new Vector2(900f, 640f), out RectTransform body);
            var controller = panel.gameObject.AddComponent<SettingsPanelController>();

            // Volumen
            RectTransform volumeHeader = HearMeUIFactory.CreateRect("VolumeHeader", body);
            HearMeUIFactory.AddHorizontalLayout(volumeHeader.gameObject, 12f);
            TextMeshProUGUI volumeLabel = HearMeUIFactory.CreateText("Label", volumeHeader, "Volumen general", 26f, HearMePalette.TextPrimary);
            HearMeUIFactory.SetLayoutSize(volumeLabel.gameObject, flexibleWidth: 1f);
            TextMeshProUGUI volumeValue = HearMeUIFactory.CreateText("Value", volumeHeader, "80 %", 26f, HearMePalette.Turquoise, FontStyles.Bold, TextAlignmentOptions.Right);
            HearMeUIFactory.SetLayoutSize(volumeValue.gameObject, preferredWidth: 120f, flexibleWidth: 0f);
            Slider volumeSlider = HearMeUIFactory.CreateSlider("VolumeSlider", body);

            // Pantalla completa
            Toggle fullscreen = HearMeUIFactory.CreateToggle("FullscreenToggle", body, "Pantalla completa");
            HearMeUIFactory.CreateText("FullscreenHint", body, "El modo de pantalla se aplica en la versión compilada, no en el Editor.", 20f, HearMePalette.TextMuted);

            // Acciones
            RectTransform actions = HearMeUIFactory.CreateRect("Actions", body.parent);
            HorizontalLayoutGroup actionsLayout = HearMeUIFactory.AddHorizontalLayout(actions.gameObject, 16f);
            actionsLayout.childForceExpandWidth = true;
            HearMeUIFactory.SetLayoutSize(actions.gameObject, flexibleWidth: 1f);
            Button reset = HearMeUIFactory.CreateButton("ResetButton", actions, "Restablecer", HearMeButtonStyle.Secondary, 72f);
            Button close = HearMeUIFactory.CreateButton("CloseButton", actions, "Cerrar", HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.SetLayoutSize(reset.gameObject, preferredHeight: 72f, flexibleWidth: 1f);
            HearMeUIFactory.SetLayoutSize(close.gameObject, preferredHeight: 72f, flexibleWidth: 1f);

            HearMeSceneUtility.Wire(controller, "panel", panel);
            HearMeSceneUtility.Wire(controller, "volumeSlider", volumeSlider);
            HearMeSceneUtility.Wire(controller, "volumeValueLabel", volumeValue);
            HearMeSceneUtility.Wire(controller, "fullscreenToggle", fullscreen);
            HearMeSceneUtility.Wire(controller, "resetButton", reset);
            HearMeSceneUtility.Wire(controller, "closeButton", close);
            return controller;
        }
    }
}
