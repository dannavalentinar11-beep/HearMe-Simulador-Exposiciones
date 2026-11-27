using HearMe.Audio;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Pantallas superpuestas del auditorio: preparación antes de comenzar (visible al entrar)
    /// y aviso de tiempo objetivo alcanzado (seguir exponiendo o finalizar).
    /// </summary>
    internal static class AuditoriumOverlayBuilder
    {
        public static void Build(Transform canvasRoot, AuditoriumHUDController hud, SessionControlsView sessionControls)
        {
            var serializedView = new SerializedObject(sessionControls);
            var session = (PracticeSessionController)serializedView.FindProperty("session").objectReferenceValue;

            TargetReachedPrompt prompt = BuildTargetPrompt(canvasRoot, session);
            PreparationPanel preparation = BuildPreparation(canvasRoot, hud);

            HearMeSceneUtility.Wire(sessionControls, "preparation", preparation);
            HearMeSceneUtility.Wire(sessionControls, "targetPrompt", prompt);
        }

        // ---------- Preparación ----------

        private static PreparationPanel BuildPreparation(Transform canvasRoot, AuditoriumHUDController hud)
        {
            UIPanel panel = HearMeUIFactory.CreateModal("PreparationPanel", canvasRoot, "Antes de comenzar", new Vector2(1400f, 960f), out RectTransform body);
            // Velo más ligero que un modal normal: el auditorio y el público se ven detrás.
            panel.GetComponent<Image>().color = HearMePalette.WithAlpha(HearMePalette.NightDeep, 0.55f);
            HearMeSceneUtility.Wire(panel, "startVisible", true);
            HearMeSceneUtility.Wire(panel, "playIntroOnStart", true);

            Transform card = body.parent;
            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", card, "PREPARACIÓN", 18f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;
            // Entre la barra de acento y el título (después de las capas de fondo de la tarjeta).
            eyebrow.transform.SetSiblingIndex(card.Find("Accent").GetSiblingIndex() + 1);

            // Dos columnas: resumen de la configuración y pautas.
            RectTransform columns = HearMeUIFactory.CreateRect("Columns", body);
            HorizontalLayoutGroup columnsLayout = HearMeUIFactory.AddHorizontalLayout(columns.gameObject, 56f, TextAnchor.UpperLeft);
            columnsLayout.childForceExpandHeight = false;
            HearMeUIFactory.SetLayoutSize(columns.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;

            RectTransform summary = HearMeUIFactory.CreateRect("Summary", columns);
            HearMeUIFactory.AddVerticalLayout(summary.gameObject, 16f);
            HearMeUIFactory.SetLayoutSize(summary.gameObject, preferredWidth: 420f, flexibleWidth: 0f);
            TextMeshProUGUI topic = SummaryRow(summary, "Topic", "TEMA", 2);
            TextMeshProUGUI modality = SummaryRow(summary, "Modality", "MODALIDAD", 1);
            TextMeshProUGUI difficulty = SummaryRow(summary, "Difficulty", "DIFICULTAD DEL PÚBLICO", 1);
            TextMeshProUGUI duration = SummaryRow(summary, "Duration", "DURACIÓN OBJETIVO", 1);

            RectTransform tips = HearMeUIFactory.CreateRect("Tips", columns);
            HearMeUIFactory.AddVerticalLayout(tips.gameObject, 18f);
            HearMeUIFactory.SetLayoutSize(tips.gameObject, flexibleWidth: 1f);
            TextMeshProUGUI tipsCaption = HearMeUIFactory.CreateText("Caption", tips, "PAUTAS PARA ESTA PRÁCTICA", 18f, HearMePalette.TextMuted, FontStyles.Bold);
            tipsCaption.characterSpacing = 8f;
            TextMeshProUGUI structureTip = TipRow(tips, "StructureTip", "Estructura");
            TextMeshProUGUI durationTip = TipRow(tips, "DurationTip", "Tiempo");
            TextMeshProUGUI audienceTip = TipRow(tips, "AudienceTip", "Público");

            MicrophoneSetupView microphone = BuildMicrophoneSection(body);

            // Pie: cambiar configuración / estoy listo.
            RectTransform footer = HearMeUIFactory.CreateRect("Footer", body);
            HorizontalLayoutGroup footerLayout = HearMeUIFactory.AddHorizontalLayout(footer.gameObject, 16f, TextAnchor.MiddleRight);
            footerLayout.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(footer.gameObject, preferredHeight: 76f, flexibleWidth: 1f);
            Button change = HearMeUIFactory.CreateButton("ChangeButton", footer, HearMeIcons.Label(HearMeIcons.Settings, "Cambiar configuración"), HearMeButtonStyle.Ghost, 76f);
            HearMeUIFactory.SetLayoutSize(change.gameObject, preferredWidth: 330f, preferredHeight: 76f, flexibleWidth: 0f);
            Button ready = HearMeUIFactory.CreateButton("ReadyButton", footer, HearMeIcons.Label(HearMeIcons.Check, "Estoy listo"), HearMeButtonStyle.Primary, 76f);
            HearMeUIFactory.SetLayoutSize(ready.gameObject, preferredWidth: 300f, preferredHeight: 76f, flexibleWidth: 0f);

            var controller = canvasRoot.gameObject.AddComponent<PreparationPanel>();
            HearMeSceneUtility.Wire(controller, "panel", panel);
            HearMeSceneUtility.Wire(controller, "hud", hud);
            HearMeSceneUtility.Wire(controller, "topicLabel", topic);
            HearMeSceneUtility.Wire(controller, "modalityLabel", modality);
            HearMeSceneUtility.Wire(controller, "difficultyLabel", difficulty);
            HearMeSceneUtility.Wire(controller, "durationLabel", duration);
            HearMeSceneUtility.Wire(controller, "structureTip", structureTip);
            HearMeSceneUtility.Wire(controller, "durationTip", durationTip);
            HearMeSceneUtility.Wire(controller, "audienceTip", audienceTip);
            HearMeSceneUtility.Wire(controller, "readyButton", ready);
            HearMeSceneUtility.Wire(controller, "changeButton", change);
            HearMeSceneUtility.Wire(controller, "microphoneSetup", microphone);
            return controller;
        }

        /// <summary>Consentimiento, explicación del uso del audio, elección de micrófono y prueba de nivel.</summary>
        private static MicrophoneSetupView BuildMicrophoneSection(Transform body)
        {
            Image section = HearMeUIFactory.CreateImage("MicrophoneSection", body, HearMeSpriteGenerator.Rounded,
                HearMePalette.WithAlpha(HearMePalette.NightDeep, 0.7f), sliced: true);
            section.pixelsPerUnitMultiplier = 0.8f;
            HearMeUIFactory.AddVerticalLayout(section.gameObject, 10f, new RectOffset(28, 28, 20, 20));
            HearMeUIFactory.SetLayoutSize(section.gameObject, flexibleWidth: 1f);

            RectTransform toggles = HearMeUIFactory.CreateRect("Toggles", section.transform);
            HorizontalLayoutGroup togglesLayout = HearMeUIFactory.AddHorizontalLayout(toggles.gameObject, 40f);
            togglesLayout.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(toggles.gameObject, preferredHeight: 52f, flexibleWidth: 1f);
            Toggle consent = HearMeUIFactory.CreateToggle("ConsentToggle", toggles, "Grabar mi voz durante esta práctica");
            consent.isOn = false;
            consent.targetGraphic.color = HearMePalette.VioletMuted; // Contraste sobre el fondo de la sección.
            HearMeUIFactory.SetLayoutSize(consent.gameObject, preferredWidth: 520f, preferredHeight: 52f, flexibleWidth: 0f);
            Toggle saveAudio = HearMeUIFactory.CreateToggle("SaveAudioToggle", toggles, "Guardar el audio en mi historial (solo en este equipo)");
            saveAudio.targetGraphic.color = HearMePalette.VioletMuted;
            saveAudio.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22f;
            HearMeUIFactory.SetLayoutSize(saveAudio.gameObject, preferredWidth: 640f, preferredHeight: 52f, flexibleWidth: 0f);
            TextMeshProUGUI explanation = HearMeUIFactory.CreateText("Explanation", section.transform, "—", 19f, HearMePalette.TextMuted);

            RectTransform deviceRow = HearMeUIFactory.CreateRect("DeviceRow", section.transform);
            HorizontalLayoutGroup deviceLayout = HearMeUIFactory.AddHorizontalLayout(deviceRow.gameObject, 18f);
            deviceLayout.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(deviceRow.gameObject, preferredHeight: 52f, flexibleWidth: 1f);
            TextMeshProUGUI caption = HearMeUIFactory.CreateText("Caption", deviceRow, "Micrófono", 20f, HearMePalette.TextPrimary, FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            HearMeUIFactory.SetLayoutSize(caption.gameObject, preferredWidth: 130f, flexibleWidth: 0f);
            Button device = HearMeUIFactory.CreateButton("DeviceButton", deviceRow, "—", HearMeButtonStyle.Secondary, 52f);
            HearMeUIFactory.SetLayoutSize(device.gameObject, preferredWidth: 560f, preferredHeight: 52f, flexibleWidth: 0f).minWidth = 560f;
            TextMeshProUGUI deviceLabel = device.GetComponentInChildren<TextMeshProUGUI>();
            deviceLabel.fontSize = 20f;
            deviceLabel.overflowMode = TextOverflowModes.Ellipsis;

            Image track = HearMeUIFactory.CreateImage("LevelTrack", deviceRow, HearMeSpriteGenerator.Rounded, HearMePalette.NightSurface, sliced: true);
            track.pixelsPerUnitMultiplier = 3f;
            HearMeUIFactory.SetLayoutSize(track.gameObject, preferredHeight: 12f, flexibleWidth: 1f);
            Image fill = HearMeUIFactory.CreateImage("Fill", track.transform, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            fill.pixelsPerUnitMultiplier = 3f;
            HearMeUIFactory.Stretch(fill.rectTransform);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);

            TextMeshProUGUI status = HearMeUIFactory.CreateText("Status", section.transform, "—", 20f, HearMePalette.TextMuted);

            var view = section.gameObject.AddComponent<MicrophoneSetupView>();
            HearMeSceneUtility.Wire(view, "recorder", Object.FindAnyObjectByType<MicrophoneRecorder>());
            HearMeSceneUtility.Wire(view, "bridge", Object.FindAnyObjectByType<SessionRecordingBridge>());
            HearMeSceneUtility.Wire(view, "consentToggle", consent);
            HearMeSceneUtility.Wire(view, "explanationLabel", explanation);
            HearMeSceneUtility.Wire(view, "deviceButton", device);
            HearMeSceneUtility.Wire(view, "deviceLabel", deviceLabel);
            HearMeSceneUtility.Wire(view, "levelFill", fill.rectTransform);
            HearMeSceneUtility.Wire(view, "statusLabel", status);
            HearMeSceneUtility.Wire(view, "saveAudioToggle", saveAudio);
            return view;
        }

        private static TextMeshProUGUI SummaryRow(Transform parent, string name, string caption, int maxLines)
        {
            RectTransform row = HearMeUIFactory.CreateRect(name + "Row", parent);
            HearMeUIFactory.AddVerticalLayout(row.gameObject, 2f);
            TextMeshProUGUI label = HearMeUIFactory.CreateText("Caption", row, caption, 17f, HearMePalette.TextMuted, FontStyles.Bold);
            label.characterSpacing = 8f;
            TextMeshProUGUI value = HearMeUIFactory.CreateText("Value", row, "—", 28f, HearMePalette.TextPrimary);
            value.overflowMode = TextOverflowModes.Ellipsis;
            value.maxVisibleLines = maxLines;
            // Altura mínima explícita: con Ellipsis, el layout podía dejar la fila en 0 y ocultar el valor.
            HearMeUIFactory.SetLayoutSize(value.gameObject, flexibleWidth: 1f).minHeight = 36f * maxLines;
            return value;
        }

        private static TextMeshProUGUI TipRow(Transform parent, string name, string title)
        {
            RectTransform row = HearMeUIFactory.CreateRect(name, parent);
            HorizontalLayoutGroup layout = HearMeUIFactory.AddHorizontalLayout(row.gameObject, 18f, TextAnchor.UpperLeft);
            layout.childForceExpandWidth = false;

            Image dot = HearMeUIFactory.CreateImage("Dot", row, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            dot.pixelsPerUnitMultiplier = 6f;
            LayoutElement dotLayout = HearMeUIFactory.SetLayoutSize(dot.gameObject, preferredWidth: 10f, preferredHeight: 10f, flexibleWidth: 0f);
            dotLayout.minWidth = 10f;

            RectTransform texts = HearMeUIFactory.CreateRect("Texts", row);
            HearMeUIFactory.AddVerticalLayout(texts.gameObject, 2f);
            HearMeUIFactory.SetLayoutSize(texts.gameObject, flexibleWidth: 1f);
            HearMeUIFactory.CreateText("Title", texts, title, 22f, HearMePalette.Turquoise, FontStyles.Bold);
            return HearMeUIFactory.CreateText("Text", texts, "—", 24f, HearMePalette.TextSoft);
        }

        // ---------- Tiempo objetivo alcanzado ----------

        private static TargetReachedPrompt BuildTargetPrompt(Transform canvasRoot, PracticeSessionController session)
        {
            Image card = HearMeUIFactory.CreateImage("TargetReachedPrompt", canvasRoot, HearMeSpriteGenerator.Rounded,
                new Color(1f, 1f, 1f, 0f), sliced: true, raycastTarget: true);
            HearMeUIFactory.AddSurface(card.rectTransform, HearMePalette.WithAlpha(HearMePalette.NightSurface, 0.97f), shadow: true, border: true,
                sheen: true, pixelsPerUnit: 0.6f);
            HearMeUIFactory.Place(card.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 206f), new Vector2(1180f, 150f));
            card.gameObject.AddComponent<CanvasGroup>();
            var panel = card.gameObject.AddComponent<UIPanel>();
            HearMeSceneUtility.Wire(panel, "startVisible", false);
            HearMeSceneUtility.Wire(panel, "animatedContent", card.rectTransform);
            HearMeSceneUtility.Wire(panel, "slideOffset", new Vector2(0f, -16f));

            HorizontalLayoutGroup row = HearMeUIFactory.AddHorizontalLayout(card.gameObject, 20f);
            row.padding = new RectOffset(40, 28, 20, 20);

            Image accent = HearMeUIFactory.CreateImage("Accent", card.transform, HearMeSpriteGenerator.Rounded, HearMePalette.Violet, sliced: true);
            accent.pixelsPerUnitMultiplier = 4f;
            HearMeUIFactory.SetLayoutSize(accent.gameObject, preferredWidth: 8f, preferredHeight: 80f, flexibleWidth: 0f);

            RectTransform texts = HearMeUIFactory.CreateRect("Texts", card.transform);
            HearMeUIFactory.AddVerticalLayout(texts.gameObject, 4f);
            // Ancho preferido mínimo: el texto se ajusta al espacio que dejan los botones (no los aprieta).
            HearMeUIFactory.SetLayoutSize(texts.gameObject, preferredWidth: 10f, flexibleWidth: 1f);
            HearMeUIFactory.CreateText("Title", texts, "Tiempo objetivo alcanzado", 28f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI message = HearMeUIFactory.CreateText("Message", texts, "—", 21f, HearMePalette.TextSoft);

            Button keepGoing = HearMeUIFactory.CreateButton("ContinueButton", card.transform, HearMeIcons.Label(HearMeIcons.Speaker, "Seguir exponiendo"), HearMeButtonStyle.Secondary, 68f);
            HearMeUIFactory.SetLayoutSize(keepGoing.gameObject, preferredWidth: 290f, preferredHeight: 68f, flexibleWidth: 0f).minWidth = 290f;
            Button finish = HearMeUIFactory.CreateButton("PromptFinishButton", card.transform, HearMeIcons.Label(HearMeIcons.Flag, "Finalizar"), HearMeButtonStyle.Primary, 68f);
            HearMeUIFactory.SetLayoutSize(finish.gameObject, preferredWidth: 210f, preferredHeight: 68f, flexibleWidth: 0f).minWidth = 210f;

            var prompt = canvasRoot.gameObject.AddComponent<TargetReachedPrompt>();
            HearMeSceneUtility.Wire(prompt, "panel", panel);
            HearMeSceneUtility.Wire(prompt, "session", session);
            HearMeSceneUtility.Wire(prompt, "messageLabel", message);
            HearMeSceneUtility.Wire(prompt, "continueButton", keepGoing);
            HearMeSceneUtility.Wire(prompt, "finishButton", finish);
            return prompt;
        }
    }
}
