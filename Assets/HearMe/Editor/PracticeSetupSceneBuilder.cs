using System;
using System.Linq;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera la escena de configuración de práctica (Assets/HearMe/Scenes/PracticeSetup.unity).
    /// Menú: HearMe > Construir escena > 2. Configuración de práctica.
    /// </summary>
    internal static class PracticeSetupSceneBuilder
    {
        private const int BuildIndex = 1;

        [MenuItem("HearMe/Construir escena/2. Configuración de práctica", priority = 2)]
        private static void BuildFromMenu()
        {
            Debug.Log("[HearMe] Menú: construir escena de configuración de práctica.");
            if (!HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.PracticeSetupScene))
            {
                Debug.Log("[HearMe] Construcción de la configuración de práctica cancelada por el usuario.");
                return;
            }

            BuildWithoutPrompt();
        }

        internal static void BuildWithoutPrompt(Action onDone = null)
        {
            HearMeProjectSetup.EnsureFolders();
            HearMeProjectSetup.EnsureTmpThen(() =>
            {
                Build();
                onDone?.Invoke();
            });
        }

        private static void Build()
        {
            Debug.Log("[HearMe] Generando escena PracticeSetup...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            HearMeUIFactory.CreateUICamera();
            HearMeUIFactory.CreateEventSystem();
            Canvas canvas = HearMeUIFactory.CreateCanvas("PracticeSetupCanvas");
            Transform root = canvas.transform;
            HearMeUIFactory.CreateBackdrop(root);

            RectTransform content = HearMeUIFactory.CreateRect("Content", root);
            HearMeUIFactory.Stretch(content);
            content.gameObject.AddComponent<CanvasGroup>();
            var intro = content.gameObject.AddComponent<UIPanel>();
            HearMeSceneUtility.Wire(intro, "startVisible", true);
            HearMeSceneUtility.Wire(intro, "playIntroOnStart", true);
            HearMeSceneUtility.Wire(intro, "animatedContent", content);

            Button back = CreateHeader(content);
            var controller = new GameObject("PracticeSetupController").AddComponent<PracticeSetupController>();
            CreateForm(content, controller, out TMP_InputField topicInput);
            Button start = CreateSummary(content, controller);
            NoticeToast toast = HearMeUIFactory.CreateToast(root);

            HearMeSceneUtility.Wire(controller, "startButton", start);
            HearMeSceneUtility.Wire(controller, "backButton", back);
            HearMeSceneUtility.Wire(controller, "notice", toast);

            HearMeUIFactory.SelectFirst(topicInput.gameObject);

            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.PracticeSetupScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.PracticeSetupScene, BuildIndex);
            Debug.Log("[HearMe] Escena PracticeSetup generada y agregada al build (posición 1).");
        }

        private static Button CreateHeader(Transform content)
        {
            Button back = HearMeUIFactory.CreateButton("BackButton", content, HearMeIcons.Label(HearMeIcons.Back, "Volver al menú"), HearMeButtonStyle.Ghost, 52f);
            back.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -36f), new Vector2(260f, 52f));

            RectTransform header = HearMeUIFactory.CreateRect("Header", content);
            HearMeUIFactory.Place(header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -104f), new Vector2(1400f, 0f));
            HearMeUIFactory.AddVerticalLayout(header.gameObject, 6f);
            HearMeUIFactory.FitVertically(header.gameObject);

            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", header, "CONFIGURACIÓN DE PRÁCTICA", 20f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;
            HearMeUIFactory.CreateText("Title", header, "Prepara tu exposición", 52f, HearMePalette.TextPrimary, FontStyles.Bold);
            HearMeUIFactory.CreateText("Subtitle", header, "Define el tema y las condiciones de la práctica. Podrás cambiarlas cada vez que practiques.", 24f, HearMePalette.TextMuted);
            return back;
        }

        private static void CreateForm(Transform content, PracticeSetupController controller, out TMP_InputField topicInput)
        {
            Image card = HearMeUIFactory.CreateCard("FormCard", content, new RectOffset(48, 48, 32, 32), 18f);
            RectTransform rect = card.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0.6f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(120f, 60f);
            rect.offsetMax = new Vector2(-16f, -270f);

            // Tema
            RectTransform topicSection = CreateSection(card.transform, "TopicSection", "Tema de la exposición");
            topicInput = HearMeUIFactory.CreateInputField("TopicInput", topicSection, "Ej.: Energías renovables en Colombia");
            TextMeshProUGUI topicError = CreateHint(topicSection, "TopicError", string.Empty, HearMePalette.Error);

            // Modalidad
            RectTransform modalitySection = CreateSection(card.transform, "ModalitySection", "Modalidad");
            OptionSelector modality = HearMeUIFactory.CreateOptionSelector("ModalitySelector", modalitySection,
                PracticeOptions.Modalities.Select(PracticeOptions.GetLabel).ToArray(), 52f, perRow: 2, fontSize: 22f);
            TextMeshProUGUI modalityDescription = CreateHint(modalitySection, "ModalityDescription",
                PracticeOptions.GetDescription(PracticeModality.ClassPresentation), HearMePalette.TextMuted);

            // Dificultad
            RectTransform difficultySection = CreateSection(card.transform, "DifficultySection", "Dificultad del público");
            OptionSelector difficulty = HearMeUIFactory.CreateOptionSelector("DifficultySelector", difficultySection,
                PracticeOptions.Difficulties.Select(PracticeOptions.GetLabel).ToArray(), 56f);
            TextMeshProUGUI difficultyDescription = CreateHint(difficultySection, "DifficultyDescription",
                PracticeOptions.GetDescription(PracticeDifficulty.Basic), HearMePalette.TextMuted);

            // Duración
            RectTransform durationSection = CreateSection(card.transform, "DurationSection", "Duración objetivo");
            OptionSelector duration = HearMeUIFactory.CreateOptionSelector("DurationSelector", durationSection,
                PracticeOptions.TargetMinutes.Select(PracticeOptions.FormatMinutes).ToArray(), 56f);

            HearMeSceneUtility.Wire(controller, "topicInput", topicInput);
            HearMeSceneUtility.Wire(controller, "topicErrorLabel", topicError);
            HearMeSceneUtility.Wire(controller, "modalitySelector", modality);
            HearMeSceneUtility.Wire(controller, "modalityDescription", modalityDescription);
            HearMeSceneUtility.Wire(controller, "difficultySelector", difficulty);
            HearMeSceneUtility.Wire(controller, "difficultyDescription", difficultyDescription);
            HearMeSceneUtility.Wire(controller, "durationSelector", duration);
        }

        private static Button CreateSummary(Transform content, PracticeSetupController controller)
        {
            Image card = HearMeUIFactory.CreateCard("SummaryCard", content, new RectOffset(48, 48, 40, 40), 18f);
            RectTransform rect = card.rectTransform;
            rect.anchorMin = new Vector2(0.6f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(16f, 60f);
            rect.offsetMax = new Vector2(-120f, -270f);

            Image accent = HearMeUIFactory.CreateImage("Accent", card.transform, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            accent.pixelsPerUnitMultiplier = 4f;
            card.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(accent.gameObject, preferredWidth: 72f, preferredHeight: 6f, flexibleWidth: 0f);

            Stretchy(HearMeUIFactory.CreateText("Title", card.transform, "Resumen", 36f, HearMePalette.TextPrimary, FontStyles.Bold));

            TextMeshProUGUI topic = CreateSummaryRow(card.transform, "Topic", "TEMA", 2);
            TextMeshProUGUI modality = CreateSummaryRow(card.transform, "Modality", "MODALIDAD", 1);
            TextMeshProUGUI difficulty = CreateSummaryRow(card.transform, "Difficulty", "DIFICULTAD", 1);
            TextMeshProUGUI duration = CreateSummaryRow(card.transform, "Duration", "DURACIÓN OBJETIVO", 1);

            RectTransform spacer = HearMeUIFactory.CreateRect("Spacer", card.transform);
            HearMeUIFactory.SetLayoutSize(spacer.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;

            Stretchy(HearMeUIFactory.CreateText("Note", card.transform,
                "La duración objetivo es una referencia: el temporizador registrará tu tiempo real.", 20f, HearMePalette.TextMuted));

            Button start = HearMeUIFactory.CreateButton("StartButton", card.transform, HearMeIcons.Label(HearMeIcons.Forward, "Comenzar práctica"), HearMeButtonStyle.Primary, 80f);
            HearMeUIFactory.SetLayoutSize(start.gameObject, preferredHeight: 80f, flexibleWidth: 1f);

            HearMeSceneUtility.Wire(controller, "summaryTopic", topic);
            HearMeSceneUtility.Wire(controller, "summaryModality", modality);
            HearMeSceneUtility.Wire(controller, "summaryDifficulty", difficulty);
            HearMeSceneUtility.Wire(controller, "summaryDuration", duration);
            return start;
        }

        private static RectTransform CreateSection(Transform parent, string name, string label)
        {
            RectTransform section = HearMeUIFactory.CreateRect(name, parent);
            HearMeUIFactory.AddVerticalLayout(section.gameObject, 10f);
            HearMeUIFactory.CreateText("Label", section, label, 26f, HearMePalette.TextPrimary, FontStyles.Bold);
            return section;
        }

        private static TextMeshProUGUI CreateHint(Transform parent, string name, string text, Color color)
        {
            TextMeshProUGUI hint = HearMeUIFactory.CreateText(name, parent, text, 21f, color);
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            hint.overflowMode = TextOverflowModes.Ellipsis;
            HearMeUIFactory.SetLayoutSize(hint.gameObject, preferredHeight: 28f);
            return hint;
        }

        private static TextMeshProUGUI CreateSummaryRow(Transform parent, string name, string label, int maxLines)
        {
            RectTransform row = HearMeUIFactory.CreateRect(name + "Row", parent);
            HearMeUIFactory.AddVerticalLayout(row.gameObject, 2f);
            HearMeUIFactory.SetLayoutSize(row.gameObject, flexibleWidth: 1f);

            TextMeshProUGUI caption = HearMeUIFactory.CreateText("Caption", row, label, 18f, HearMePalette.TextMuted, FontStyles.Bold);
            caption.characterSpacing = 8f;

            TextMeshProUGUI value = HearMeUIFactory.CreateText("Value", row, "—", 28f, HearMePalette.TextPrimary,
                alignment: TextAlignmentOptions.TopLeft);
            value.overflowMode = TextOverflowModes.Ellipsis;
            value.maxVisibleLines = maxLines;
            HearMeUIFactory.SetLayoutSize(value.gameObject, preferredHeight: 36f * maxLines);
            return value;
        }

        private static void Stretchy(TextMeshProUGUI text)
        {
            HearMeUIFactory.SetLayoutSize(text.gameObject, flexibleWidth: 1f);
        }
    }
}
