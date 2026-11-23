using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Barra inferior de control de la exposición: estado, temporizador, objetivo, progreso
    /// y botones Iniciar / Pausar-Continuar / Finalizar.
    /// </summary>
    internal static class AuditoriumSessionBarBuilder
    {
        public static SessionControlsView Build(Transform canvasRoot, AuditoriumHUDController hud)
        {
            var session = new GameObject("PracticeSession").AddComponent<PracticeSessionController>();

            Image bar = HearMeUIFactory.CreateCard("SessionBar", canvasRoot, new RectOffset(36, 28, 22, 22), 0f);
            Object.DestroyImmediate(bar.GetComponent<VerticalLayoutGroup>());
            HearMeUIFactory.Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1180f, 150f));
            HorizontalLayoutGroup row = HearMeUIFactory.AddHorizontalLayout(bar.gameObject, 28f);
            row.padding = new RectOffset(36, 28, 22, 22);
            row.childAlignment = TextAnchor.MiddleLeft;

            // Información: estado, tiempo, objetivo y progreso.
            RectTransform info = HearMeUIFactory.CreateRect("Info", bar.transform);
            HearMeUIFactory.AddVerticalLayout(info.gameObject, 2f);
            HearMeUIFactory.SetLayoutSize(info.gameObject, flexibleWidth: 1f);

            TextMeshProUGUI state = HearMeUIFactory.CreateText("State", info, "LISTO PARA INICIAR", 18f, HearMePalette.TextMuted, FontStyles.Bold);
            state.characterSpacing = 8f;

            RectTransform timeRow = HearMeUIFactory.CreateRect("TimeRow", info);
            HorizontalLayoutGroup timeLayout = HearMeUIFactory.AddHorizontalLayout(timeRow.gameObject, 18f, TextAnchor.LowerLeft);
            timeLayout.childForceExpandWidth = false;
            TextMeshProUGUI timer = HearMeUIFactory.CreateText("Timer", timeRow, "00:00", 56f, HearMePalette.TextPrimary, FontStyles.Bold);
            timer.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI target = HearMeUIFactory.CreateText("Target", timeRow, "Objetivo 05:00", 22f, HearMePalette.TextMuted);
            target.textWrappingMode = TextWrappingModes.NoWrap;

            Image track = HearMeUIFactory.CreateImage("ProgressTrack", info, HearMeSpriteGenerator.Rounded, HearMePalette.NightDeep, sliced: true);
            track.pixelsPerUnitMultiplier = 4f;
            HearMeUIFactory.SetLayoutSize(track.gameObject, preferredHeight: 8f, flexibleWidth: 1f);
            Image fill = HearMeUIFactory.CreateImage("Fill", track.transform, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            fill.pixelsPerUnitMultiplier = 4f;
            HearMeUIFactory.Stretch(fill.rectTransform);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);

            // Botones.
            Button start = HearMeUIFactory.CreateButton("StartButton", bar.transform, "Iniciar exposición", HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.SetLayoutSize(start.gameObject, preferredWidth: 300f, preferredHeight: 72f, flexibleWidth: 0f);
            Button pause = HearMeUIFactory.CreateButton("PauseButton", bar.transform, "Pausar", HearMeButtonStyle.Secondary, 72f);
            HearMeUIFactory.SetLayoutSize(pause.gameObject, preferredWidth: 220f, preferredHeight: 72f, flexibleWidth: 0f);
            Button finish = HearMeUIFactory.CreateButton("FinishButton", bar.transform, "Finalizar", HearMeButtonStyle.Secondary, 72f);
            HearMeUIFactory.SetLayoutSize(finish.gameObject, preferredWidth: 220f, preferredHeight: 72f, flexibleWidth: 0f);

            var view = bar.gameObject.AddComponent<SessionControlsView>();
            HearMeSceneUtility.Wire(view, "session", session);
            HearMeSceneUtility.Wire(view, "hud", hud);
            HearMeSceneUtility.Wire(view, "stateLabel", state);
            HearMeSceneUtility.Wire(view, "timerLabel", timer);
            HearMeSceneUtility.Wire(view, "targetLabel", target);
            HearMeSceneUtility.Wire(view, "progressFill", fill.rectTransform);
            HearMeSceneUtility.Wire(view, "progressFillImage", fill);
            HearMeSceneUtility.Wire(view, "startButton", start);
            HearMeSceneUtility.Wire(view, "pauseButton", pause);
            HearMeSceneUtility.Wire(view, "pauseButtonLabel", pause.GetComponentInChildren<TextMeshProUGUI>());
            HearMeSceneUtility.Wire(view, "finishButton", finish);
            return view;
        }
    }
}
