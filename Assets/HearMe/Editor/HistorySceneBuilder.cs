using System;
using HearMe.History;
using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera la escena «Historial de prácticas» (Assets/HearMe/Scenes/History.unity).
    /// Menú: HearMe > Construir escena > 6. Historial.
    /// </summary>
    internal static class HistorySceneBuilder
    {
        private const int BuildIndex = 5;

        [MenuItem("HearMe/Construir escena/6. Historial", priority = 6)]
        private static void BuildFromMenu()
        {
            if (HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.HistoryScene))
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
            Debug.Log("[HearMe] Generando escena History...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HearMeUIFactory.CreateUICamera();
            HearMeUIFactory.CreateEventSystem();
            Canvas canvas = HearMeUIFactory.CreateCanvas("HistoryCanvas");
            Transform root = canvas.transform;
            HearMeUIFactory.CreateBackdrop(root);

            var controller = new GameObject("HistoryController").AddComponent<HistoryController>();
            AudioSource audio = controller.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;

            // Encabezado.
            RectTransform header = HearMeUIFactory.CreateRect("Header", root);
            HearMeUIFactory.Place(header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -56f), new Vector2(1300f, 0f));
            HearMeUIFactory.AddVerticalLayout(header.gameObject, 6f);
            HearMeUIFactory.FitVertically(header.gameObject);
            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", header, "TU PROGRESO", 20f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;
            HearMeUIFactory.CreateText("Title", header, "Historial de prácticas", 48f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI evolution = HearMeUIFactory.CreateText("Evolution", header, "—", 22f, HearMePalette.TextSoft);

            Button back = HearMeUIFactory.CreateButton("BackButton", root, HearMeIcons.Label(HearMeIcons.Back, "Volver al menú"), HearMeButtonStyle.Secondary, 72f);
            HearMeUIFactory.Place((RectTransform)back.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -70f), new Vector2(300f, 72f));

            // Lista (izquierda).
            Image listCard = HearMeUIFactory.CreateCard("ListCard", root, new RectOffset(24, 24, 24, 24), 12f);
            listCard.rectTransform.anchorMin = new Vector2(0f, 0f);
            listCard.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            listCard.rectTransform.offsetMin = new Vector2(120f, 48f);
            listCard.rectTransform.offsetMax = new Vector2(-12f, -250f);
            TextMeshProUGUI empty = HearMeUIFactory.CreateText("Empty", listCard.transform,
                "Todavía no hay prácticas. Termina una práctica y aparecerá aquí con sus resultados.", 22f, HearMePalette.TextMuted);
            RectTransform listContent = ScrollList(listCard.transform, "List", out _);

            Button rowTemplate = HearMeUIFactory.CreateButton("RowTemplate", listContent, "Práctica", HearMeButtonStyle.Secondary, 96f);
            TextMeshProUGUI rowLabel = rowTemplate.GetComponentInChildren<TextMeshProUGUI>();
            rowLabel.fontSize = 22f;
            rowLabel.alignment = TextAlignmentOptions.MidlineLeft;
            rowLabel.textWrappingMode = TextWrappingModes.Normal;
            rowLabel.overflowMode = TextOverflowModes.Ellipsis;
            rowLabel.rectTransform.offsetMin = new Vector2(24f, 8f);
            rowLabel.rectTransform.offsetMax = new Vector2(-16f, -8f);
            HearMeUIFactory.SetLayoutSize(rowTemplate.gameObject, preferredHeight: 96f, flexibleWidth: 1f);

            // Detalle (derecha).
            Image detailCard = HearMeUIFactory.CreateCard("DetailCard", root, new RectOffset(40, 40, 32, 32), 16f);
            detailCard.rectTransform.anchorMin = new Vector2(0.36f, 0f);
            detailCard.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailCard.rectTransform.offsetMin = new Vector2(12f, 48f);
            detailCard.rectTransform.offsetMax = new Vector2(-120f, -250f);
            TextMeshProUGUI detailTitle = HearMeUIFactory.CreateText("DetailTitle", detailCard.transform, "—", 32f, HearMePalette.TextPrimary, FontStyles.Bold);
            detailTitle.textWrappingMode = TextWrappingModes.NoWrap;
            detailTitle.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform actions = HearMeUIFactory.CreateRect("DetailActions", detailCard.transform);
            HorizontalLayoutGroup actionsRow = HearMeUIFactory.AddHorizontalLayout(actions.gameObject, 14f);
            actionsRow.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(actions.gameObject, preferredHeight: 60f, flexibleWidth: 1f);
            Button play = HearMeUIFactory.CreateButton("PlayButton", actions, HearMeIcons.Label(HearMeIcons.Headphones, "Escuchar mi audio"), HearMeButtonStyle.Primary, 60f);
            play.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.SetLayoutSize(play.gameObject, preferredWidth: 280f, preferredHeight: 60f, flexibleWidth: 0f);
            Button script = HearMeUIFactory.CreateButton("ScriptButton", actions, HearMeIcons.Label(HearMeIcons.Document, "Abrir guion (Word)"), HearMeButtonStyle.Secondary, 60f);
            script.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.SetLayoutSize(script.gameObject, preferredWidth: 220f, preferredHeight: 60f, flexibleWidth: 0f);
            Button delete = HearMeUIFactory.CreateButton("DeleteButton", actions, HearMeIcons.Label(HearMeIcons.Delete, "Borrar práctica"), HearMeButtonStyle.Ghost, 60f);
            delete.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.SetLayoutSize(delete.gameObject, preferredWidth: 240f, preferredHeight: 60f, flexibleWidth: 0f);

            TextMeshProUGUI detailBody = HearMeUIFactory.CreateScrollText("DetailScroll", detailCard.transform, 22f, out ScrollRect detailScroll);
            detailBody.lineSpacing = 4f;
            HearMeUIFactory.SetLayoutSize(detailScroll.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;

            // Confirmación de borrado.
            UIPanel confirm = HearMeUIFactory.CreateModal("DeleteConfirmModal", root, "¿Borrar esta práctica?", new Vector2(980f, 480f), out RectTransform confirmBody);
            TextMeshProUGUI confirmText = HearMeUIFactory.CreateText("Text", confirmBody, "—", 24f, HearMePalette.TextSoft);
            HearMeUIFactory.SetLayoutSize(confirmText.gameObject, flexibleWidth: 1f);
            RectTransform confirmButtons = HearMeUIFactory.CreateRect("Buttons", confirmBody);
            HorizontalLayoutGroup confirmRow = HearMeUIFactory.AddHorizontalLayout(confirmButtons.gameObject, 16f, TextAnchor.MiddleRight);
            confirmRow.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(confirmButtons.gameObject, preferredHeight: 72f, flexibleWidth: 1f);
            Button no = HearMeUIFactory.CreateButton("ConfirmNoButton", confirmButtons, "Cancelar", HearMeButtonStyle.Ghost, 72f);
            HearMeUIFactory.SetLayoutSize(no.gameObject, preferredWidth: 220f, preferredHeight: 72f, flexibleWidth: 0f);
            Button yes = HearMeUIFactory.CreateButton("ConfirmYesButton", confirmButtons, "Sí, borrar", HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.SetLayoutSize(yes.gameObject, preferredWidth: 240f, preferredHeight: 72f, flexibleWidth: 0f);

            HearMeSceneUtility.Wire(controller, "listContent", listContent);
            HearMeSceneUtility.Wire(controller, "rowTemplate", rowTemplate);
            HearMeSceneUtility.Wire(controller, "emptyLabel", empty);
            HearMeSceneUtility.Wire(controller, "evolutionLabel", evolution);
            HearMeSceneUtility.Wire(controller, "detailRoot", detailCard.gameObject);
            HearMeSceneUtility.Wire(controller, "detailTitle", detailTitle);
            HearMeSceneUtility.Wire(controller, "detailBody", detailBody);
            HearMeSceneUtility.Wire(controller, "detailScroll", detailScroll);
            HearMeSceneUtility.Wire(controller, "playButton", play);
            HearMeSceneUtility.Wire(controller, "playButtonLabel", play.GetComponentInChildren<TextMeshProUGUI>());
            HearMeSceneUtility.Wire(controller, "scriptButton", script);
            HearMeSceneUtility.Wire(controller, "deleteButton", delete);
            HearMeSceneUtility.Wire(controller, "audioSource", audio);
            HearMeSceneUtility.Wire(controller, "confirmPanel", confirm);
            HearMeSceneUtility.Wire(controller, "confirmText", confirmText);
            HearMeSceneUtility.Wire(controller, "confirmYesButton", yes);
            HearMeSceneUtility.Wire(controller, "confirmNoButton", no);
            HearMeSceneUtility.Wire(controller, "backButton", back);
            HearMeUIFactory.SelectFirst(back.gameObject);

            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.HistoryScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.HistoryScene, BuildIndex);
            Debug.Log($"[HearMe] Escena History generada y agregada al build (posición {BuildIndex}).");
        }

        private static RectTransform ScrollList(Transform parent, string name, out ScrollRect scroll)
        {
            RectTransform area = HearMeUIFactory.CreateRect(name, parent);
            HearMeUIFactory.SetLayoutSize(area.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;
            area.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            RectTransform viewport = HearMeUIFactory.CreateRect("Viewport", area);
            HearMeUIFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = HearMeUIFactory.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            HearMeUIFactory.AddVerticalLayout(content.gameObject, 12f);
            HearMeUIFactory.FitVertically(content.gameObject);
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }
    }
}
