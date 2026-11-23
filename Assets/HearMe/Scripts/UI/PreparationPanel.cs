using HearMe.Core;
using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Pantalla de preparación al entrar al auditorio: resume la configuración y da pautas de estructura
    /// según la modalidad y la duración. La exposición solo puede iniciarse después de «Estoy listo».
    /// Las pautas son orientaciones fijas del simulador, no un análisis del estudiante.
    /// </summary>
    public class PreparationPanel : MonoBehaviour
    {
        [SerializeField] private UIPanel panel;
        [SerializeField] private AuditoriumHUDController hud;

        [Header("Resumen")]
        [SerializeField] private TMP_Text topicLabel;
        [SerializeField] private TMP_Text modalityLabel;
        [SerializeField] private TMP_Text difficultyLabel;
        [SerializeField] private TMP_Text durationLabel;

        [Header("Pautas")]
        [SerializeField] private TMP_Text structureTip;
        [SerializeField] private TMP_Text durationTip;
        [SerializeField] private TMP_Text audienceTip;

        [Header("Botones")]
        [SerializeField] private Button readyButton;
        [SerializeField] private Button changeButton;

        [Header("Micrófono (opcional)")]
        [SerializeField] private MicrophoneSetupView microphoneSetup;

        public bool IsOpen => panel != null && panel.IsVisible;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            readyButton.onClick.AddListener(OnReady);
            changeButton.onClick.AddListener(OnChange);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            readyButton.onClick.RemoveListener(OnReady);
            changeButton.onClick.RemoveListener(OnChange);
        }

        private void Start()
        {
            PracticeConfig config = PracticeSessionStore.ActiveConfig;
            string topic = config.topic?.Trim();
            topicLabel.text = string.IsNullOrEmpty(topic) ? "Tema sin definir" : topic;
            modalityLabel.text = PracticeOptions.GetLabel(config.modality);
            difficultyLabel.text = PracticeOptions.GetLabel(config.difficulty);
            durationLabel.text = PracticeOptions.FormatMinutes(config.targetMinutes);

            structureTip.text = StructureTip(config.modality);
            durationTip.text = DurationTip(config.targetMinutes);
            audienceTip.text = AudienceTip(config.difficulty);
        }

        private void OnReady()
        {
            if (microphoneSetup != null)
            {
                microphoneSetup.Close();
            }

            panel.Hide();
            hud.ShowReadyNotice();
        }

        private void OnChange()
        {
            SceneLoader.Load(SceneNames.PracticeSetup);
        }

        private static string StructureTip(PracticeModality modality)
        {
            switch (modality)
            {
                case PracticeModality.ProjectDefense:
                    return "Sigue el orden problema → objetivo → metodología → resultados → conclusión.";
                case PracticeModality.Pitch:
                    return "Plantea el problema, tu solución, su valor y cierra con una invitación concreta.";
                case PracticeModality.FreePresentation:
                    return "Define tu idea central y organízala en introducción, desarrollo y conclusión.";
                default:
                    return "Presenta el tema, desarrolla dos o tres ideas con ejemplos y cierra con una conclusión.";
            }
        }

        private static string DurationTip(int minutes)
        {
            if (minutes <= 1)
            {
                return "Práctica rápida: una idea principal, un ejemplo y una conclusión clara.";
            }

            if (minutes <= 5)
            {
                return $"En {minutes} minutos caben dos o tres ideas bien explicadas. Te avisaremos 30 s antes del final.";
            }

            return $"En {minutes} minutos marca bien las transiciones entre ideas. Te avisaremos 30 s antes del final.";
        }

        private static string AudienceTip(PracticeDifficulty difficulty)
        {
            switch (difficulty)
            {
                case PracticeDifficulty.Intermediate:
                    return "Algunas personas se distraerán. Sigue mirando a la sala y mantén tu ritmo.";
                case PracticeDifficulty.Advanced:
                    return "Público exigente: habrá más distracciones. Mantén la calma y vuelve a tu estructura.";
                default:
                    return "El público estará atento. Aprovecha para practicar el contacto visual.";
            }
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = panel != null && hud != null && topicLabel != null && modalityLabel != null && difficultyLabel != null
                      && durationLabel != null && structureTip != null && durationTip != null && audienceTip != null
                      && readyButton != null && changeButton != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] PreparationPanel tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
