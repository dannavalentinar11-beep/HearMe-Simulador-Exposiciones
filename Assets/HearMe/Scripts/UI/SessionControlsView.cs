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
    /// Solo muestra los botones que tienen sentido en cada estado. Muestra el tiempo restante, avisa
    /// 30 s antes del objetivo y, al alcanzarlo, ofrece seguir o finalizar (nunca termina sola).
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

        [Header("Pantallas superpuestas")]
        [SerializeField] private PreparationPanel preparation;
        [SerializeField] private TargetReachedPrompt targetPrompt;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            session.StateChanged += OnStateChanged;
            session.RemainingWarning += OnRemainingWarning;
            session.TargetReached += OnTargetReached;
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
            session.RemainingWarning -= OnRemainingWarning;
            session.TargetReached -= OnTargetReached;
            startButton.onClick.RemoveListener(OnStart);
            pauseButton.onClick.RemoveListener(session.TogglePause);
            finishButton.onClick.RemoveListener(session.Finish);
        }

        private void Start()
        {
            OnStateChanged(session.State);
        }

        private void Update()
        {
            double elapsed = session.ElapsedSeconds;
            timerLabel.text = PracticeFormat.Duration(elapsed);
            UpdateTargetLabel();

            float progress = session.TargetSeconds > 0 ? (float)(elapsed / session.TargetSeconds) : 0f;
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            progressFillImage.color = progress > 1f ? HearMePalette.Violet : HearMePalette.Turquoise;

            ReadShortcuts();
        }

        /// <summary>Antes de iniciar: objetivo. Durante: tiempo restante. Pasado el objetivo: tiempo extra.</summary>
        private void UpdateTargetLabel()
        {
            string target = PracticeFormat.Duration(session.TargetSeconds);
            if (session.State == PracticeSessionState.Ready)
            {
                targetLabel.text = $"Objetivo {target}";
                targetLabel.color = HearMePalette.TextMuted;
                return;
            }

            double remaining = session.RemainingSeconds;
            if (remaining >= 0)
            {
                // Redondeo hacia arriba: «Quedan 00:01» hasta el último instante.
                targetLabel.text = $"Quedan {PracticeFormat.Duration(System.Math.Ceiling(remaining))}  ·  Objetivo {target}";
                targetLabel.color = remaining <= PracticeSessionController.WarningBeforeTargetSeconds ? HearMePalette.Warning : HearMePalette.TextMuted;
            }
            else
            {
                targetLabel.text = $"+{PracticeFormat.Duration(-remaining)} sobre el objetivo de {target}";
                targetLabel.color = HearMePalette.Violet;
            }
        }

        private void OnRemainingWarning()
        {
            hud.ShowNotice("Quedan 30 segundos para tu tiempo objetivo. Ve cerrando con tu conclusión.");
        }

        private void OnTargetReached()
        {
            if (targetPrompt != null)
            {
                targetPrompt.Open();
            }
            else
            {
                hud.ShowNotice("Llegaste a tu tiempo objetivo. Puedes seguir o finalizar.");
            }
        }

        private void ReadShortcuts()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || (preparation != null && preparation.IsOpen))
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
            if (state == PracticeSessionState.Finished && targetPrompt != null && targetPrompt.IsOpen)
            {
                targetPrompt.Close();
            }

            startButton.gameObject.SetActive(state == PracticeSessionState.Ready);
            pauseButton.gameObject.SetActive(state == PracticeSessionState.Running || state == PracticeSessionState.Paused);
            finishButton.gameObject.SetActive(state == PracticeSessionState.Running || state == PracticeSessionState.Paused);
            pauseButtonLabel.text = state == PracticeSessionState.Paused
                ? HearMeIcons.Label(HearMeIcons.Play, "Continuar")
                : HearMeIcons.Label(HearMeIcons.Pause, "Pausar");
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
                    hud.ShowNotice("Exposición finalizada. El público aplaude (reacción simulada); abriendo tus resultados…");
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
