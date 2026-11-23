using System;
using HearMe.Results;
using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera la escena de resultados (Assets/HearMe/Scenes/Results.unity).
    /// Menú: HearMe > Construir escena > 4. Resultados.
    /// </summary>
    internal static class ResultsSceneBuilder
    {
        private const int BuildIndex = 3;

        private static readonly string[] FutureIndicators =
        {
            "Transcripción del discurso",
            "Ritmo de habla (palabras por minuto)",
            "Palabras de relleno (muletillas)",
            "Análisis, correcciones y preguntas con IA",
        };

        [MenuItem("HearMe/Construir escena/4. Resultados", priority = 4)]
        private static void BuildFromMenu()
        {
            if (!HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.ResultsScene))
            {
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
            Debug.Log("[HearMe] Generando escena Results...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HearMeUIFactory.CreateUICamera();
            HearMeUIFactory.CreateEventSystem();
            Canvas canvas = HearMeUIFactory.CreateCanvas("ResultsCanvas");
            Transform root = canvas.transform;
            HearMeUIFactory.CreateBackdrop(root);

            RectTransform content = HearMeUIFactory.CreateRect("Content", root);
            HearMeUIFactory.Stretch(content);
            content.gameObject.AddComponent<CanvasGroup>();
            var intro = content.gameObject.AddComponent<UIPanel>();
            HearMeSceneUtility.Wire(intro, "startVisible", true);
            HearMeSceneUtility.Wire(intro, "playIntroOnStart", true);
            HearMeSceneUtility.Wire(intro, "animatedContent", content);

            var controller = new GameObject("PracticeResultsController").AddComponent<PracticeResultsController>();
            CreateHeader(content, controller);
            CreateSummary(content, controller);
            RectTransform right = HearMeUIFactory.CreateRect("RightColumn", content);
            right.anchorMin = new Vector2(0.56f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(16f, 60f);
            right.offsetMax = new Vector2(-120f, -250f);
            HearMeUIFactory.AddVerticalLayout(right.gameObject, 24f);
            CreateDurationCard(right, controller);
            CreateFutureCard(right);

            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.ResultsScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.ResultsScene, BuildIndex);
            Debug.Log($"[HearMe] Escena Results generada y agregada al build (posición {BuildIndex}).");
        }

        private static void CreateHeader(Transform content, PracticeResultsController controller)
        {
            RectTransform header = HearMeUIFactory.CreateRect("Header", content);
            HearMeUIFactory.Place(header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -70f), new Vector2(1000f, 0f));
            HearMeUIFactory.AddVerticalLayout(header.gameObject, 6f);
            HearMeUIFactory.FitVertically(header.gameObject);
            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", header, "RESULTADOS DE LA PRÁCTICA", 20f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;
            HearMeUIFactory.CreateText("Title", header, "Tu exposición ha terminado", 52f, HearMePalette.TextPrimary, FontStyles.Bold);
            HearMeUIFactory.CreateText("Subtitle", header, "Analicemos cómo lo hiciste.", 24f, HearMePalette.TextMuted);

            RectTransform actions = HearMeUIFactory.CreateRect("Actions", content);
            HearMeUIFactory.Place(actions, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -90f), new Vector2(600f, 76f));
            HorizontalLayoutGroup layout = HearMeUIFactory.AddHorizontalLayout(actions.gameObject, 16f, TextAnchor.MiddleRight);
            layout.childForceExpandWidth = false;
            Button again = HearMeUIFactory.CreateButton("AgainButton", actions, "Practicar de nuevo", HearMeButtonStyle.Secondary, 76f);
            HearMeUIFactory.SetLayoutSize(again.gameObject, preferredWidth: 290f, preferredHeight: 76f, flexibleWidth: 0f);
            Button menu = HearMeUIFactory.CreateButton("MenuButton", actions, "Volver al menú", HearMeButtonStyle.Primary, 76f);
            HearMeUIFactory.SetLayoutSize(menu.gameObject, preferredWidth: 290f, preferredHeight: 76f, flexibleWidth: 0f);

            HearMeSceneUtility.Wire(controller, "againButton", again);
            HearMeSceneUtility.Wire(controller, "menuButton", menu);
            HearMeUIFactory.SelectFirst(menu.gameObject);
        }

        private static void CreateSummary(Transform content, PracticeResultsController controller)
        {
            Image card = HearMeUIFactory.CreateCard("SummaryCard", content, new RectOffset(48, 48, 40, 40), 20f);
            card.rectTransform.anchorMin = new Vector2(0f, 0f);
            card.rectTransform.anchorMax = new Vector2(0.56f, 1f);
            card.rectTransform.offsetMin = new Vector2(120f, 60f);
            card.rectTransform.offsetMax = new Vector2(-16f, -250f);

            HearMeUIFactory.CreateText("Title", card.transform, "Resumen de la sesión", 34f, HearMePalette.TextPrimary, FontStyles.Bold);
            HearMeSceneUtility.Wire(controller, "topicLabel", Row(card.transform, "TEMA", 2));
            HearMeSceneUtility.Wire(controller, "modalityLabel", Row(card.transform, "MODALIDAD", 1));
            HearMeSceneUtility.Wire(controller, "difficultyLabel", Row(card.transform, "DIFICULTAD DEL PÚBLICO", 1));
            HearMeSceneUtility.Wire(controller, "dateLabel", Row(card.transform, "FECHA DE PRÁCTICA", 1));
            HearMeSceneUtility.Wire(controller, "statusLabel", Row(card.transform, "ESTADO DE LA SESIÓN", 1));
            TextMeshProUGUI voice = Row(card.transform, "VOZ (MEDIDA CON EL MICRÓFONO)", 3);
            voice.fontSize = 24f;
            voice.overflowMode = TextOverflowModes.Overflow;
            HearMeSceneUtility.Wire(controller, "voiceLabel", voice);
        }

        private static void CreateDurationCard(Transform parent, PracticeResultsController controller)
        {
            Image card = HearMeUIFactory.CreateCard("DurationCard", parent, new RectOffset(40, 40, 32, 32), 6f);
            HearMeUIFactory.SetLayoutSize(card.gameObject, preferredHeight: 300f);

            TextMeshProUGUI caption = HearMeUIFactory.CreateText("Caption", card.transform, "DURACIÓN REAL REGISTRADA", 18f, HearMePalette.TextMuted, FontStyles.Bold);
            caption.characterSpacing = 8f;
            TextMeshProUGUI duration = HearMeUIFactory.CreateText("Duration", card.transform, "00:00", 96f, HearMePalette.Turquoise, FontStyles.Bold);
            duration.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI target = HearMeUIFactory.CreateText("Target", card.transform, "Objetivo", 24f, HearMePalette.TextMuted);
            TextMeshProUGUI comparison = HearMeUIFactory.CreateText("Comparison", card.transform, "Comparación", 26f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI pauses = HearMeUIFactory.CreateText("Pauses", card.transform, "Pausas", 22f, HearMePalette.TextMuted);

            HearMeSceneUtility.Wire(controller, "durationLabel", duration);
            HearMeSceneUtility.Wire(controller, "targetLabel", target);
            HearMeSceneUtility.Wire(controller, "comparisonLabel", comparison);
            HearMeSceneUtility.Wire(controller, "pausesLabel", pauses);
        }

        /// <summary>Indicadores previstos para fases posteriores, marcados claramente como no disponibles.</summary>
        private static void CreateFutureCard(Transform parent)
        {
            Image card = HearMeUIFactory.CreateCard("FutureIndicatorsCard", parent, new RectOffset(40, 40, 30, 30), 12f);
            HearMeUIFactory.SetLayoutSize(card.gameObject).flexibleHeight = 1f;
            HearMeUIFactory.CreateText("Title", card.transform, "Indicadores en desarrollo", 28f, HearMePalette.TextPrimary, FontStyles.Bold);
            HearMeUIFactory.CreateText("Note", card.transform, "Requieren análisis de voz e IA y se activarán en fases posteriores del proyecto.", 20f, HearMePalette.TextMuted);

            foreach (string indicator in FutureIndicators)
            {
                RectTransform row = HearMeUIFactory.CreateRect("Indicator", card.transform);
                HorizontalLayoutGroup layout = HearMeUIFactory.AddHorizontalLayout(row.gameObject, 12f);
                layout.childForceExpandWidth = false;
                HearMeUIFactory.SetLayoutSize(row.gameObject, preferredHeight: 40f);

                TextMeshProUGUI label = HearMeUIFactory.CreateText("Label", row, indicator, 22f, HearMePalette.TextPrimary, alignment: TextAlignmentOptions.MidlineLeft);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                HearMeUIFactory.SetLayoutSize(label.gameObject, flexibleWidth: 1f);

                Image chip = HearMeUIFactory.CreateImage("Chip", row, HearMeSpriteGenerator.Rounded, HearMePalette.VioletMuted, sliced: true);
                chip.pixelsPerUnitMultiplier = 1.5f;
                HearMeUIFactory.SetLayoutSize(chip.gameObject, preferredWidth: 170f, preferredHeight: 36f, flexibleWidth: 0f);
                TextMeshProUGUI chipText = HearMeUIFactory.CreateText("Text", chip.transform, "No disponible", 18f, HearMePalette.TextMuted, alignment: TextAlignmentOptions.Center);
                HearMeUIFactory.Stretch(chipText.rectTransform);
            }
        }

        private static TextMeshProUGUI Row(Transform parent, string caption, int lines)
        {
            RectTransform row = HearMeUIFactory.CreateRect(caption, parent);
            HearMeUIFactory.AddVerticalLayout(row.gameObject, 2f);
            TextMeshProUGUI label = HearMeUIFactory.CreateText("Caption", row, caption, 18f, HearMePalette.TextMuted, FontStyles.Bold);
            label.characterSpacing = 8f;
            TextMeshProUGUI value = HearMeUIFactory.CreateText("Value", row, "—", 30f, HearMePalette.TextPrimary, alignment: TextAlignmentOptions.TopLeft);
            value.overflowMode = TextOverflowModes.Ellipsis;
            HearMeUIFactory.SetLayoutSize(value.gameObject, preferredHeight: 40f * lines);
            return value;
        }
    }
}
