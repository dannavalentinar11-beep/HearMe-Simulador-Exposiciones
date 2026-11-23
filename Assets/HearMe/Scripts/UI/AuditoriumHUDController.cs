using HearMe.Core;
using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Interfaz superpuesta del auditorio: datos de la práctica, cambio de vista y salida.
    /// </summary>
    public class AuditoriumHUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text topicLabel;
        [SerializeField] private TMP_Text detailsLabel;
        [SerializeField] private Button viewButton;
        [SerializeField] private TMP_Text viewButtonLabel;
        [SerializeField] private Button exitButton;
        [SerializeField] private GameObject lookHint;
        [SerializeField] private AuditoriumCameraRig cameraRig;
        [SerializeField] private NoticeToast notice;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            viewButton.onClick.AddListener(OnToggleView);
            exitButton.onClick.AddListener(OnExit);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            viewButton.onClick.RemoveListener(OnToggleView);
            exitButton.onClick.RemoveListener(OnExit);
        }

        private void Start()
        {
            PracticeConfig config = PracticeSessionStore.ActiveConfig;
            string topic = config.topic?.Trim();
            topicLabel.text = string.IsNullOrEmpty(topic) ? "Tema sin definir" : topic;
            detailsLabel.text = $"{PracticeOptions.GetLabel(config.modality)}  ·  Dificultad {PracticeOptions.GetLabel(config.difficulty).ToLowerInvariant()}  ·  Objetivo {PracticeOptions.FormatMinutes(config.targetMinutes)}";
            RefreshView();

            if (InputHints.IsTouchDevice)
            {
                TMP_Text hintText = lookHint.GetComponentInChildren<TMP_Text>(true);
                if (hintText != null)
                {
                    hintText.text = "Desliza el dedo sobre la sala para mirar al público.";
                }
            }
        }

        /// <summary>Se llama al cerrar la pantalla de preparación.</summary>
        public void ShowReadyNotice()
        {
            ShowNotice(InputHints.IsTouchDevice
                ? "Auditorio listo. Toca «Iniciar exposición» cuando estés preparado."
                : "Auditorio listo. Pulsa «Iniciar exposición» (o Espacio) cuando estés preparado.");
        }

        public void ShowNotice(string message)
        {
            notice.Show(message);
        }

        /// <summary>Lleva la cámara a la vista del orador (al iniciar la exposición).</summary>
        public void ShowSpeakerView()
        {
            cameraRig.SetView(AuditoriumCameraRig.View.Speaker);
            RefreshView();
        }

        /// <summary>Durante la exposición se oculta "Salir": para terminar se usa "Finalizar".</summary>
        public void SetExitAvailable(bool available)
        {
            exitButton.gameObject.SetActive(available);
        }

        private void OnToggleView()
        {
            cameraRig.ToggleView();
            RefreshView();
        }

        private void RefreshView()
        {
            bool speaker = cameraRig.CurrentView == AuditoriumCameraRig.View.Speaker;
            viewButtonLabel.text = speaker ? "Ver la sala" : "Vista del orador";
            lookHint.SetActive(speaker);
        }

        private void OnExit()
        {
            SceneLoader.Load(SceneNames.PracticeSetup);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = topicLabel != null && detailsLabel != null && viewButton != null && viewButtonLabel != null
                      && exitButton != null && lookHint != null && cameraRig != null && notice != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] AuditoriumHUDController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
