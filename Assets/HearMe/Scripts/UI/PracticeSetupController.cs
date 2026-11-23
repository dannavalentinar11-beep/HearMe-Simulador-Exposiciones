using HearMe.Core;
using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HearMe.UI
{
    /// <summary>
    /// Pantalla de configuración de práctica: tema, modalidad, dificultad y duración objetivo.
    /// Al comenzar, guarda la configuración en <see cref="PracticeSessionStore"/> y abre el auditorio.
    /// </summary>
    public class PracticeSetupController : MonoBehaviour
    {
        [Header("Formulario")]
        [SerializeField] private TMP_InputField topicInput;
        [SerializeField] private TMP_Text topicErrorLabel;
        [SerializeField] private OptionSelector modalitySelector;
        [SerializeField] private TMP_Text modalityDescription;
        [SerializeField] private OptionSelector difficultySelector;
        [SerializeField] private TMP_Text difficultyDescription;
        [SerializeField] private OptionSelector durationSelector;

        [Header("Resumen")]
        [SerializeField] private TMP_Text summaryTopic;
        [SerializeField] private TMP_Text summaryModality;
        [SerializeField] private TMP_Text summaryDifficulty;
        [SerializeField] private TMP_Text summaryDuration;

        [Header("Acciones")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button backButton;
        [SerializeField] private NoticeToast notice;

        private PracticeConfig config;

        private void Awake()
        {
            config = PracticeSessionStore.GetConfigForEditing();
        }

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            topicInput.characterLimit = PracticeConfig.MaxTopicLength;
            topicInput.onValueChanged.AddListener(OnTopicChanged);
            topicInput.onSubmit.AddListener(OnTopicSubmitted);
            modalitySelector.SelectionChanged += OnModalityChanged;
            difficultySelector.SelectionChanged += OnDifficultyChanged;
            durationSelector.SelectionChanged += OnDurationChanged;
            startButton.onClick.AddListener(OnStart);
            backButton.onClick.AddListener(OnBack);

            ApplyConfigToForm();
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            topicInput.onValueChanged.RemoveListener(OnTopicChanged);
            topicInput.onSubmit.RemoveListener(OnTopicSubmitted);
            modalitySelector.SelectionChanged -= OnModalityChanged;
            difficultySelector.SelectionChanged -= OnDifficultyChanged;
            durationSelector.SelectionChanged -= OnDurationChanged;
            startButton.onClick.RemoveListener(OnStart);
            backButton.onClick.RemoveListener(OnBack);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !topicInput.isFocused)
            {
                OnBack();
            }
#endif
        }

        private void ApplyConfigToForm()
        {
            topicInput.SetTextWithoutNotify(config.topic);
            modalitySelector.SetSelected(System.Array.IndexOf(PracticeOptions.Modalities, config.modality), notify: false);
            difficultySelector.SetSelected(System.Array.IndexOf(PracticeOptions.Difficulties, config.difficulty), notify: false);
            durationSelector.SetSelected(PracticeOptions.IndexOfMinutes(config.targetMinutes), notify: false);
            topicErrorLabel.text = string.Empty;
            RefreshTexts();
        }

        private void OnTopicChanged(string value)
        {
            config.topic = value;
            if (topicErrorLabel.text.Length > 0 && PracticeConfig.ValidateTopic(value, out _))
            {
                topicErrorLabel.text = string.Empty;
            }

            RefreshTexts();
        }

        private void OnTopicSubmitted(string value)
        {
            OnStart();
        }

        private void OnModalityChanged(int index)
        {
            config.modality = PracticeOptions.Modalities[index];
            RefreshTexts();
        }

        private void OnDifficultyChanged(int index)
        {
            config.difficulty = PracticeOptions.Difficulties[index];
            RefreshTexts();
        }

        private void OnDurationChanged(int index)
        {
            config.targetMinutes = PracticeOptions.TargetMinutes[index];
            RefreshTexts();
        }

        private void RefreshTexts()
        {
            modalityDescription.text = PracticeOptions.GetDescription(config.modality);
            difficultyDescription.text = PracticeOptions.GetDescription(config.difficulty);

            string topic = config.topic?.Trim();
            summaryTopic.text = string.IsNullOrEmpty(topic) ? "<i>Sin definir</i>" : topic;
            summaryModality.text = PracticeOptions.GetLabel(config.modality);
            summaryDifficulty.text = PracticeOptions.GetLabel(config.difficulty);
            summaryDuration.text = PracticeOptions.FormatMinutes(config.targetMinutes);
        }

        private void OnStart()
        {
            if (SceneLoader.IsLoading)
            {
                return;
            }

            if (!PracticeConfig.ValidateTopic(config.topic, out string error))
            {
                topicErrorLabel.text = error;
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(topicInput.gameObject);
                }

                topicInput.ActivateInputField();
                return;
            }

            PracticeSessionStore.SetConfig(config);

            if (SceneLoader.CanLoad(SceneNames.Auditorium))
            {
                SceneLoader.Load(SceneNames.Auditorium);
            }
            else
            {
                // El auditorio se construye en el módulo 3; la configuración ya quedó guardada.
                notice.Show("Configuración guardada. El auditorio 3D se habilita en el siguiente módulo.");
            }
        }

        private void OnBack()
        {
            SceneLoader.Load(SceneNames.MainMenu);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = topicInput != null && topicErrorLabel != null
                      && modalitySelector != null && modalityDescription != null
                      && difficultySelector != null && difficultyDescription != null
                      && durationSelector != null
                      && summaryTopic != null && summaryModality != null
                      && summaryDifficulty != null && summaryDuration != null
                      && startButton != null && backButton != null && notice != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] PracticeSetupController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
