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
    /// Genera la escena «Preguntas del público» (Assets/HearMe/Scenes/Questions.unity).
    /// Menú: HearMe > Construir escena > 7. Preguntas del público.
    /// </summary>
    internal static class QuestionsSceneBuilder
    {
        private const int BuildIndex = 6;

        [MenuItem("HearMe/Construir escena/7. Preguntas del público", priority = 7)]
        private static void BuildFromMenu()
        {
            if (HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.QuestionsScene))
            {
                BuildWithoutPrompt();
            }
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
            Debug.Log("[HearMe] Generando escena Questions...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HearMeUIFactory.CreateUICamera();
            HearMeUIFactory.CreateEventSystem();
            Canvas canvas = HearMeUIFactory.CreateCanvas("QuestionsCanvas");
            Transform root = canvas.transform;
            HearMeUIFactory.CreateBackdrop(root);
            var controller = new GameObject("QuestionsController").AddComponent<QuestionsController>();

            // Encabezado.
            RectTransform header = HearMeUIFactory.CreateRect("Header", root);
            HearMeUIFactory.Place(header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -56f), new Vector2(1250f, 0f));
            HearMeUIFactory.AddVerticalLayout(header.gameObject, 6f);
            HearMeUIFactory.FitVertically(header.gameObject);
            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", header, "PREGUNTAS DEL PÚBLICO", 20f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;
            HearMeUIFactory.CreateText("Title", header, "Responde como en una sustentación", 46f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI topic = HearMeUIFactory.CreateText("Topic", header, "—", 24f, HearMePalette.TextMuted);
            topic.textWrappingMode = TextWrappingModes.NoWrap;
            topic.overflowMode = TextOverflowModes.Ellipsis;

            Button back = HearMeUIFactory.CreateButton("BackButton", root, HearMeIcons.Label(HearMeIcons.Back, "Volver al análisis"), HearMeButtonStyle.Secondary, 72f);
            HearMeUIFactory.Place((RectTransform)back.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -70f), new Vector2(340f, 72f));

            // Estado (cargando / error).
            RectTransform statusBox = HearMeUIFactory.CreateRect("StatusBox", root);
            HearMeUIFactory.Place(statusBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1200f, 0f));
            HearMeUIFactory.AddVerticalLayout(statusBox.gameObject, 28f, alignment: TextAnchor.UpperCenter, expandWidth: false);
            HearMeUIFactory.FitVertically(statusBox.gameObject);
            TextMeshProUGUI status = HearMeUIFactory.CreateText("Status", statusBox, "—", 30f, HearMePalette.TextSoft, alignment: TextAlignmentOptions.Center);
            HearMeUIFactory.SetLayoutSize(status.gameObject, preferredWidth: 1200f);
            Button retry = HearMeUIFactory.CreateButton("RetryButton", statusBox, HearMeIcons.Label(HearMeIcons.Refresh, "Reintentar"), HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.SetLayoutSize(retry.gameObject, preferredWidth: 300f, preferredHeight: 72f, flexibleWidth: 0f);

            // Área de trabajo: lista de preguntas + pregunta seleccionada.
            RectTransform work = HearMeUIFactory.CreateRect("WorkArea", root);
            HearMeUIFactory.Stretch(work);
            work.offsetMin = new Vector2(120f, 48f);
            work.offsetMax = new Vector2(-120f, -240f);

            Image listCard = HearMeUIFactory.CreateCard("ListCard", work, new RectOffset(20, 20, 20, 20), 12f);
            listCard.rectTransform.anchorMin = new Vector2(0f, 0f);
            listCard.rectTransform.anchorMax = new Vector2(0.27f, 1f);
            listCard.rectTransform.offsetMin = Vector2.zero;
            listCard.rectTransform.offsetMax = new Vector2(-12f, 0f);
            RectTransform list = HearMeUIFactory.CreateRect("List", listCard.transform);
            HearMeUIFactory.AddVerticalLayout(list.gameObject, 12f);
            HearMeUIFactory.SetLayoutSize(list.gameObject, flexibleWidth: 1f);
            Button template = HearMeUIFactory.CreateButton("QuestionTemplate", list, "Pregunta", HearMeButtonStyle.Secondary, 92f);
            TextMeshProUGUI templateLabel = template.GetComponentInChildren<TextMeshProUGUI>();
            templateLabel.fontSize = 22f;
            templateLabel.alignment = TextAlignmentOptions.MidlineLeft;
            templateLabel.textWrappingMode = TextWrappingModes.Normal;
            templateLabel.rectTransform.offsetMin = new Vector2(22f, 6f);
            HearMeUIFactory.SetLayoutSize(template.gameObject, preferredHeight: 92f, flexibleWidth: 1f);

            Image detail = HearMeUIFactory.CreateCard("DetailCard", work, new RectOffset(40, 40, 32, 32), 14f);
            detail.rectTransform.anchorMin = new Vector2(0.27f, 0f);
            detail.rectTransform.anchorMax = new Vector2(1f, 1f);
            detail.rectTransform.offsetMin = new Vector2(12f, 0f);
            detail.rectTransform.offsetMax = Vector2.zero;
            TextMeshProUGUI question = HearMeUIFactory.CreateText("QuestionText", detail.transform, "—", 30f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI meta = HearMeUIFactory.CreateText("Meta", detail.transform, "—", 20f, HearMePalette.TextMuted);
            HearMeUIFactory.CreateText("AnswerLabel", detail.transform, "Tu respuesta", 22f, HearMePalette.TextSoft, FontStyles.Bold);
            TMP_InputField answer = HearMeUIFactory.CreateInputField("AnswerInput", detail.transform, "Escribe aquí lo que responderías al público…", 170f);
            answer.lineType = TMP_InputField.LineType.MultiLineNewline;
            answer.characterLimit = 3000;
            answer.textComponent.textWrappingMode = TextWrappingModes.Normal;
            answer.textComponent.alignment = TextAlignmentOptions.TopLeft;
            answer.textComponent.fontSize = 23f;
            ((TextMeshProUGUI)answer.placeholder).alignment = TextAlignmentOptions.TopLeft;
            answer.textViewport.offsetMin = new Vector2(22f, 14f);
            answer.textViewport.offsetMax = new Vector2(-22f, -14f);

            RectTransform actions = HearMeUIFactory.CreateRect("Actions", detail.transform);
            HorizontalLayoutGroup actionsRow = HearMeUIFactory.AddHorizontalLayout(actions.gameObject, 14f);
            actionsRow.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(actions.gameObject, preferredHeight: 64f, flexibleWidth: 1f);
            Button evaluate = HearMeUIFactory.CreateButton("EvaluateButton", actions, HearMeIcons.Label(HearMeIcons.Sparkle, "Evaluar mi respuesta"), HearMeButtonStyle.Primary, 64f);
            HearMeUIFactory.SetLayoutSize(evaluate.gameObject, preferredWidth: 380f, preferredHeight: 64f, flexibleWidth: 0f);

            TextMeshProUGUI feedback = HearMeUIFactory.CreateScrollText("FeedbackScroll", detail.transform, 22f, out ScrollRect feedbackScroll);
            feedback.lineSpacing = 4f;
            HearMeUIFactory.SetLayoutSize(feedbackScroll.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;

            HearMeSceneUtility.Wire(controller, "topicLabel", topic);
            HearMeSceneUtility.Wire(controller, "statusLabel", status);
            HearMeSceneUtility.Wire(controller, "retryButton", retry);
            HearMeSceneUtility.Wire(controller, "backButton", back);
            HearMeSceneUtility.Wire(controller, "workArea", work.gameObject);
            HearMeSceneUtility.Wire(controller, "listContent", list);
            HearMeSceneUtility.Wire(controller, "questionTemplate", template);
            HearMeSceneUtility.Wire(controller, "questionLabel", question);
            HearMeSceneUtility.Wire(controller, "metaLabel", meta);
            HearMeSceneUtility.Wire(controller, "answerInput", answer);
            HearMeSceneUtility.Wire(controller, "evaluateButton", evaluate);
            HearMeSceneUtility.Wire(controller, "evaluateButtonLabel", evaluate.GetComponentInChildren<TextMeshProUGUI>());
            HearMeSceneUtility.Wire(controller, "feedbackBody", feedback);
            HearMeSceneUtility.Wire(controller, "feedbackScroll", feedbackScroll);
            HearMeUIFactory.SelectFirst(back.gameObject);

            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.QuestionsScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.QuestionsScene, BuildIndex);
            Debug.Log($"[HearMe] Escena Questions generada y agregada al build (posición {BuildIndex}).");
        }
    }
}
