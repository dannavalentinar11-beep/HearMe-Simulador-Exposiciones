using HearMe.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HearMe.UI
{
    /// <summary>
    /// Controla la pantalla principal: navegación a la práctica, paneles de ayuda y
    /// configuración, y salida de la aplicación.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Botones principales")]
        [SerializeField] private Button startPracticeButton;
        [SerializeField] private Button howItWorksButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private Button historyButton;

        [Header("Paneles")]
        [SerializeField] private UIPanel howItWorksPanel;
        [SerializeField] private Button howItWorksCloseButton;
        [SerializeField] private SettingsPanelController settingsPanel;

        [Header("Mensajes")]
        [SerializeField] private NoticeToast notice;

        private Button lastOpener;

        private void Awake()
        {
            if (!ApplicationQuitter.IsSupported && exitButton != null)
            {
                exitButton.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            startPracticeButton.onClick.AddListener(OnStartPractice);
            howItWorksButton.onClick.AddListener(OnHowItWorks);
            settingsButton.onClick.AddListener(OnSettings);
            exitButton.onClick.AddListener(OnExit);
            howItWorksCloseButton.onClick.AddListener(CloseHowItWorks);
            if (historyButton != null)
            {
                historyButton.onClick.AddListener(OnHistory);
            }
        }

        private void OnHistory()
        {
            SceneLoader.Load(SceneNames.History);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            startPracticeButton.onClick.RemoveListener(OnStartPractice);
            howItWorksButton.onClick.RemoveListener(OnHowItWorks);
            settingsButton.onClick.RemoveListener(OnSettings);
            exitButton.onClick.RemoveListener(OnExit);
            howItWorksCloseButton.onClick.RemoveListener(CloseHowItWorks);
            if (historyButton != null)
            {
                historyButton.onClick.RemoveListener(OnHistory);
            }
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseOpenPanel();
            }
#endif
        }

        private void OnStartPractice()
        {
            if (SceneLoader.CanLoad(SceneNames.PracticeSetup))
            {
                SceneLoader.Load(SceneNames.PracticeSetup);
            }
            else
            {
                // La escena se construye en el módulo 2; mientras tanto se informa con claridad.
                notice.Show("La configuración de práctica se habilita en el siguiente módulo.");
            }
        }

        private void OnHowItWorks()
        {
            lastOpener = howItWorksButton;
            howItWorksPanel.Show();
            Select(howItWorksCloseButton);
        }

        private void OnSettings()
        {
            lastOpener = settingsButton;
            settingsPanel.Panel.Show();
            Select(settingsPanel.CloseButton);
        }

        private void OnExit()
        {
            ApplicationQuitter.Quit();
        }

        private void CloseHowItWorks()
        {
            howItWorksPanel.Hide();
            RestoreSelection();
        }

        private void CloseOpenPanel()
        {
            if (howItWorksPanel.IsVisible)
            {
                CloseHowItWorks();
            }
            else if (settingsPanel.Panel.IsVisible)
            {
                settingsPanel.Close();
                RestoreSelection();
            }
        }

        private void RestoreSelection()
        {
            if (lastOpener != null)
            {
                Select(lastOpener);
            }
        }

        private static void Select(Selectable target)
        {
            if (EventSystem.current != null && target != null)
            {
                EventSystem.current.SetSelectedGameObject(target.gameObject);
            }
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = startPracticeButton != null && howItWorksButton != null && settingsButton != null
                      && exitButton != null && howItWorksPanel != null && howItWorksCloseButton != null
                      && settingsPanel != null && notice != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] MainMenuController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
