using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HearMe.UI
{
    /// <summary>
    /// Barra de control de la exposición: temporizador, estado, progreso hacia el objetivo y botones
    /// Iniciar / Pausar-Continuar / Finalizar. Atajos: Espacio (iniciar, pausar, continuar), Esc (pausar).
    /// Solo muestra los botones que tienen sentido en cada estado.
    /// </summary>
    public class SessionControlsView : MonoBehaviour
    {
        [SerializeField] private PracticeSessionController session;
        [SerializeField] private AuditoriumHUDController hud;

        [Header("Textos")]
        [SerializeField] private TMP_Text stateLabel;
        [SerializeField] private TMP_Text timerLabel;
        [SerializeField] private TMP_Text targetLabel;

        [Header("Progreso")]
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private Image progressFillImage;

        [Header("Botones")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private TMP_Text pauseButtonLabel;
        [SerializeField] private Button finishButton;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            session.StateChanged += OnStateChanged;
            startButton.onClick.AddListener(OnStart);
            pauseButton.onClick.AddListener(session.TogglePause);
            finishButton.onClick.AddListener(session.Finish);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            session.StateChanged -= OnStateChanged;
            startButton.onClick.RemoveListener(OnStart);
            pauseButton.onClick.RemoveListener(session.TogglePause);
            finishButton.onClick.RemoveListener(session.Finish);
        }

        private void Start()
        {
            targetLabel.text = $"Objetivo {PracticeFormat.Duration(session.TargetSeconds)}";
            OnStateChanged(session.State);
        }

        private void Update()
        {
            double elapsed = session.ElapsedSeconds;
            timerLabel.text = PracticeFormat.Duration(elapsed);

            float progress = session.TargetSeconds > 0 ? (float)(elapsed / session.TargetSeconds) : 0f;
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            progressFillImage.color = progress > 1f ? HearMePalette.Violet : HearMePalette.Turquoise;

            ReadShortcuts();
        }

        private void ReadShortcuts()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (session.State == PracticeSessionState.Ready)
                {
                    OnStart();
                }
                else
                {
                    session.TogglePause();
                }
            }
            else if (keyboard.escapeKey.wasPressedThisFrame && session.State == PracticeSessionState.Running)
            {
                session.Pause();
            }
#endif
        }

        private void OnStart()
        {
            hud.ShowSpeakerView();
            session.StartSession();
        }

        private void OnStateChanged(PracticeSessionState state)
        {
            startButton.gameObject.SetActive(state == PracticeSessionState.Ready);
            pauseButton.gameObject.SetActive(state == PracticeSessionState.Running || state == PracticeSessionState.Paused);
            finishButton.gameObject.SetActive(state == PracticeSessionState.Running || state == PracticeSessionState.Paused);
            pauseButtonLabel.text = state == PracticeSessionState.Paused ? "Continuar" : "Pausar";
            hud.SetExitAvailable(state == PracticeSessionState.Ready);

            switch (state)
            {
                case PracticeSessionState.Running:
                    stateLabel.text = "EXPOSICIÓN EN CURSO";
                    stateLabel.color = HearMePalette.Turquoise;
                    break;
                case PracticeSessionState.Paused:
                    stateLabel.text = "EN PAUSA";
                    stateLabel.color = HearMePalette.Violet;
                    break;
                case PracticeSessionState.Finished:
                    stateLabel.text = "SESIÓN FINALIZADA";
                    stateLabel.color = HearMePalette.TextMuted;
                    break;
                default:
                    stateLabel.text = "LISTO PARA INICIAR";
                    stateLabel.color = HearMePalette.TextMuted;
                    break;
            }
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = session != null && hud != null && stateLabel != null && timerLabel != null && targetLabel != null
                      && progressFill != null && progressFillImage != null && startButton != null
                      && pauseButton != null && pauseButtonLabel != null && finishButton != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] SessionControlsView tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
