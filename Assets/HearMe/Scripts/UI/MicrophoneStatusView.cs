using HearMe.Audio;
using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Indicador del micrófono en la barra de sesión: deja claro cuándo se está grabando
    /// («Grabando» con punto rojo que late y nivel de audio en vivo), cuándo está en pausa y cuándo no se graba.
    /// </summary>
    public class MicrophoneStatusView : MonoBehaviour
    {
        private static readonly Color RecordingRed = new Color32(0xFF, 0x5A, 0x6E, 0xFF);

        [SerializeField] private MicrophoneRecorder recorder;
        [SerializeField] private SessionRecordingBridge bridge;
        [SerializeField] private PracticeSessionController session;
        [SerializeField] private Image dot;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform levelFill;

        private void Update()
        {
            if (recorder == null || bridge == null || session == null || dot == null || label == null || levelFill == null)
            {
                return;
            }

            float level = 0f;
            switch (recorder.CurrentMode)
            {
                case MicrophoneRecorder.Mode.Recording:
                    label.text = "Grabando";
                    float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                    dot.color = HearMePalette.WithAlpha(RecordingRed, pulse);
                    level = recorder.Level;
                    break;
                case MicrophoneRecorder.Mode.Paused:
                    label.text = "Micrófono en pausa";
                    dot.color = HearMePalette.Violet;
                    break;
                default:
                    bool waiting = session.State == PracticeSessionState.Ready && bridge.RecordingRequested;
                    label.text = waiting ? "Se grabará al iniciar" : "Sin grabación de voz";
                    dot.color = waiting ? HearMePalette.Turquoise : HearMePalette.TextMuted;
                    break;
            }

            levelFill.anchorMax = new Vector2(Mathf.Lerp(levelFill.anchorMax.x, level, 0.35f), 1f);
        }
    }
}
