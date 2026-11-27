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
            CreateAnalysisCard(right, root);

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
            HearMeUIFactory.Place(actions, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -90f), new Vector2(1000f, 76f));
            HorizontalLayoutGroup layout = HearMeUIFactory.AddHorizontalLayout(actions.gameObject, 16f, TextAnchor.MiddleRight);
            layout.childForceExpandWidth = false;
            Button history = HearMeUIFactory.CreateButton("HistoryButton", actions, HearMeIcons.Label(HearMeIcons.History, "Historial"), HearMeButtonStyle.Ghost, 76f);
            HearMeUIFactory.SetLayoutSize(history.gameObject, preferredWidth: 240f, preferredHeight: 76f, flexibleWidth: 0f);
            Button again = HearMeUIFactory.CreateButton("AgainButton", actions, HearMeIcons.Label(HearMeIcons.Refresh, "Practicar de nuevo"), HearMeButtonStyle.Secondary, 76f);
            HearMeUIFactory.SetLayoutSize(again.gameObject, preferredWidth: 340f, preferredHeight: 76f, flexibleWidth: 0f);
            Button menu = HearMeUIFactory.CreateButton("MenuButton", actions, HearMeIcons.Label(HearMeIcons.Back, "Volver al menú"), HearMeButtonStyle.Primary, 76f);
            HearMeUIFactory.SetLayoutSize(menu.gameObject, preferredWidth: 320f, preferredHeight: 76f, flexibleWidth: 0f);

            HearMeSceneUtility.Wire(controller, "againButton", again);
            HearMeSceneUtility.Wire(controller, "menuButton", menu);
            HearMeSceneUtility.Wire(controller, "historyButton", history);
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

        /// <summary>
        /// Tarjeta «Tu voz con IA»: estado del servidor, botón de transcripción (con consentimiento previo),
        /// métricas calculadas en el equipo y acceso a la transcripción.
        /// </summary>
        private static void CreateAnalysisCard(Transform parent, Transform canvasRoot)
        {
            Image card = HearMeUIFactory.CreateCard("VoiceAnalysisCard", parent, new RectOffset(40, 40, 30, 30), 14f);
            HearMeUIFactory.SetLayoutSize(card.gameObject).flexibleHeight = 1f;
            HearMeUIFactory.CreateText("Title", card.transform, "Tu voz con IA", 28f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI status = HearMeUIFactory.CreateText("AiStatus", card.transform, "—", 20f, HearMePalette.TextMuted);
            TextMeshProUGUI metrics = HearMeUIFactory.CreateText("AiMetrics", card.transform, string.Empty, 22f, HearMePalette.TextPrimary);
            metrics.lineSpacing = 8f;

            RectTransform spacer = HearMeUIFactory.CreateRect("Spacer", card.transform);
            HearMeUIFactory.SetLayoutSize(spacer.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;

            RectTransform buttons = HearMeUIFactory.CreateRect("AiButtons", card.transform);
            HorizontalLayoutGroup row = HearMeUIFactory.AddHorizontalLayout(buttons.gameObject, 14f);
            row.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(buttons.gameObject, preferredHeight: 64f, flexibleWidth: 1f);
            Button transcribe = HearMeUIFactory.CreateButton("TranscribeButton", buttons, HearMeIcons.Label(HearMeIcons.Waveform, "Transcribir y medir mi discurso"), HearMeButtonStyle.Primary, 64f);
            transcribe.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.SetLayoutSize(transcribe.gameObject, preferredWidth: 470f, preferredHeight: 64f, flexibleWidth: 0f);
            Button viewTranscript = HearMeUIFactory.CreateButton("TranscriptButton", buttons, HearMeIcons.Label(HearMeIcons.Document, "Ver transcripción"), HearMeButtonStyle.Secondary, 64f);
            viewTranscript.GetComponentInChildren<TextMeshProUGUI>().fontSize = 24f;
            HearMeUIFactory.SetLayoutSize(viewTranscript.gameObject, preferredWidth: 280f, preferredHeight: 64f, flexibleWidth: 0f);
            Button analysis = HearMeUIFactory.CreateButton("AnalysisButton", buttons, HearMeIcons.Label(HearMeIcons.Insights, "Ver análisis con IA"), HearMeButtonStyle.Primary, 64f);
            analysis.GetComponentInChildren<TextMeshProUGUI>().fontSize = 24f;
            HearMeUIFactory.SetLayoutSize(analysis.gameObject, preferredWidth: 300f, preferredHeight: 64f, flexibleWidth: 0f);
            analysis.transform.SetSiblingIndex(1); // Después de «Transcribir», antes de «Ver transcripción».
            // Fila propia debajo de los botones de IA: en pantallas angostas no cabe junto a «Transcribir».
            Button demo = HearMeUIFactory.CreateButton("DemoButton", card.transform, HearMeIcons.Label(HearMeIcons.Insights, "Ver un ejemplo (demostración, sin IA)"), HearMeButtonStyle.Secondary, 56f);
            demo.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.SetLayoutSize(demo.gameObject, preferredHeight: 56f, flexibleWidth: 1f);

            // Consentimiento antes de enviar el audio.
            UIPanel consent = HearMeUIFactory.CreateModal("AiConsentModal", canvasRoot, "Enviar tu audio a Gemini", new Vector2(1100f, 640f), out RectTransform consentBody);
            TextMeshProUGUI consentText = HearMeUIFactory.CreateText("Text", consentBody, "—", 23f, HearMePalette.TextSoft);
            HearMeUIFactory.SetLayoutSize(consentText.gameObject, flexibleWidth: 1f);
            RectTransform consentSpacer = HearMeUIFactory.CreateRect("Spacer", consentBody);
            HearMeUIFactory.SetLayoutSize(consentSpacer.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;
            RectTransform consentButtons = HearMeUIFactory.CreateRect("Buttons", consentBody);
            HorizontalLayoutGroup consentRow = HearMeUIFactory.AddHorizontalLayout(consentButtons.gameObject, 16f, TextAnchor.MiddleRight);
            consentRow.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(consentButtons.gameObject, preferredHeight: 72f, flexibleWidth: 1f);
            Button cancel = HearMeUIFactory.CreateButton("ConsentCancelButton", consentButtons, "No enviar", HearMeButtonStyle.Ghost, 72f);
            HearMeUIFactory.SetLayoutSize(cancel.gameObject, preferredWidth: 220f, preferredHeight: 72f, flexibleWidth: 0f);
            Button accept = HearMeUIFactory.CreateButton("ConsentAcceptButton", consentButtons, HearMeIcons.Label(HearMeIcons.Check, "Enviar y transcribir"), HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.SetLayoutSize(accept.gameObject, preferredWidth: 320f, preferredHeight: 72f, flexibleWidth: 0f);

            // Transcripción completa con desplazamiento.
            UIPanel transcriptPanel = HearMeUIFactory.CreateModal("TranscriptModal", canvasRoot, "Transcripción de tu exposición", new Vector2(1300f, 820f), out RectTransform transcriptBody);
            HearMeUIFactory.CreateText("Note", transcriptBody, "Texto devuelto por Gemini, tal como lo transcribió (incluye las muletillas).", 20f, HearMePalette.TextMuted);
            TextMeshProUGUI transcriptText = HearMeUIFactory.CreateScrollText("TranscriptScroll", transcriptBody, 24f, out ScrollRect transcriptScroll);
            HearMeUIFactory.SetLayoutSize(transcriptScroll.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;
            Button close = HearMeUIFactory.CreateButton("TranscriptCloseButton", transcriptBody, "Cerrar", HearMeButtonStyle.Secondary, 64f);
            HearMeUIFactory.SetLayoutSize(close.gameObject, preferredWidth: 220f, preferredHeight: 64f, flexibleWidth: 0f);

            var controller = card.gameObject.AddComponent<AiTranscriptionController>();
            HearMeSceneUtility.Wire(controller, "statusLabel", status);
            HearMeSceneUtility.Wire(controller, "metricsLabel", metrics);
            HearMeSceneUtility.Wire(controller, "transcribeButton", transcribe);
            HearMeSceneUtility.Wire(controller, "transcribeButtonLabel", transcribe.GetComponentInChildren<TextMeshProUGUI>());
            HearMeSceneUtility.Wire(controller, "transcriptButton", viewTranscript);
            HearMeSceneUtility.Wire(controller, "analysisButton", analysis);
            HearMeSceneUtility.Wire(controller, "demoButton", demo);
            HearMeSceneUtility.Wire(controller, "consentPanel", consent);
            HearMeSceneUtility.Wire(controller, "consentText", consentText);
            HearMeSceneUtility.Wire(controller, "consentAcceptButton", accept);
            HearMeSceneUtility.Wire(controller, "consentCancelButton", cancel);
            HearMeSceneUtility.Wire(controller, "transcriptPanel", transcriptPanel);
            HearMeSceneUtility.Wire(controller, "transcriptText", transcriptText);
            HearMeSceneUtility.Wire(controller, "transcriptCloseButton", close);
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
