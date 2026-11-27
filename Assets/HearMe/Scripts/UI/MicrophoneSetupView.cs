using HearMe.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Sección «Micrófono» de la pantalla de preparación: consentimiento para grabar, explicación del uso
    /// del audio, elección del micrófono y prueba de nivel en vivo (la prueba no guarda audio).
    /// </summary>
    public class MicrophoneSetupView : MonoBehaviour
    {
        [SerializeField] private MicrophoneRecorder recorder;
        [SerializeField] private SessionRecordingBridge bridge;
        [SerializeField] private Toggle consentToggle;
        [SerializeField] private TMP_Text explanationLabel;
        [SerializeField] private Button deviceButton;
        [SerializeField] private TMP_Text deviceLabel;
        [SerializeField] private RectTransform levelFill;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Toggle saveAudioToggle;

        private bool active;
        private string lastMessage;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            consentToggle.onValueChanged.AddListener(OnConsentChanged);
            deviceButton.onClick.AddListener(OnNextDevice);
            recorder.ErrorRaised += OnRecorderMessage;
            recorder.WarningRaised += OnRecorderMessage;
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            consentToggle.onValueChanged.RemoveListener(OnConsentChanged);
            deviceButton.onClick.RemoveListener(OnNextDevice);
            recorder.ErrorRaised -= OnRecorderMessage;
            recorder.WarningRaised -= OnRecorderMessage;
        }

        private void Start()
        {
            explanationLabel.text = VoiceConsent.Explanation;
            active = true;
            if (saveAudioToggle != null)
            {
                saveAudioToggle.SetIsOnWithoutNotify(VoiceConsent.SaveAudio);
                saveAudioToggle.onValueChanged.AddListener(isOn => VoiceConsent.SaveAudio = isOn);
            }

            if (!MicrophoneRecorder.IsSupported)
            {
                consentToggle.SetIsOnWithoutNotify(false);
                consentToggle.interactable = false;
                deviceButton.interactable = false;
                deviceLabel.text = "No disponible";
                SetStatus("Este navegador no permite grabar el micrófono (usa Chrome, Edge o Firefox actualizados). Puedes practicar sin grabar.", HearMePalette.TextMuted);
                bridge.SetRecordingRequested(false);
                return;
            }

            consentToggle.SetIsOnWithoutNotify(VoiceConsent.RecordVoice);
            RefreshDevice();
            ApplyConsent(consentToggle.isOn);
        }

        /// <summary>Se llama al cerrar la preparación: apaga la prueba y fija la elección para la exposición.</summary>
        public void Close()
        {
            active = false;
            recorder.StopTest();
            bool record = MicrophoneRecorder.IsSupported && consentToggle.isOn && MicrophoneRecorder.SelectedDevice != null;
            bridge.SetRecordingRequested(record);
        }

        private void Update()
        {
            float level = recorder.CurrentMode == MicrophoneRecorder.Mode.Testing ? recorder.Level : 0f;
            levelFill.anchorMax = new Vector2(Mathf.Lerp(levelFill.anchorMax.x, level, 0.35f), 1f);

            if (recorder.CurrentMode == MicrophoneRecorder.Mode.Testing && lastMessage == null)
            {
                SetStatus(recorder.IsSpeaking ? "Te escuchamos bien." : "Habla para probar: la barra debe moverse con tu voz.",
                    recorder.IsSpeaking ? HearMePalette.Turquoise : HearMePalette.TextMuted, keepMessage: false);
            }
        }

        private void OnConsentChanged(bool isOn)
        {
            VoiceConsent.RecordVoice = isOn;
            ApplyConsent(isOn);
        }

        private void ApplyConsent(bool isOn)
        {
            lastMessage = null;
            bridge.SetRecordingRequested(false);
            if (!isOn)
            {
                recorder.StopTest();
                deviceButton.interactable = MicrophoneRecorder.Devices.Length > 1;
                SetStatus("Practicarás sin grabar tu voz. El temporizador y el público funcionan igual.", HearMePalette.TextMuted, keepMessage: false);
                return;
            }

            if (MicrophoneRecorder.SelectedDevice == null)
            {
                SetStatus("No se encontró ningún micrófono. Conecta uno o practica sin grabar.", HearMePalette.Error);
                return;
            }

            MicrophoneRecorder.RequestPermission(granted =>
            {
                if (!active)
                {
                    return;
                }

                if (!granted)
                {
                    consentToggle.SetIsOnWithoutNotify(false);
                    SetStatus("Sin permiso para usar el micrófono. Puedes concederlo en los ajustes del sistema o practicar sin grabar.", HearMePalette.Error);
                    return;
                }

                if (recorder.StartTest())
                {
                    bridge.SetRecordingRequested(true);
                }
            });
        }

        private void OnNextDevice()
        {
            string[] devices = MicrophoneRecorder.Devices;
            if (devices.Length < 2)
            {
                return;
            }

            int index = System.Array.IndexOf(devices, MicrophoneRecorder.SelectedDevice);
            MicrophoneRecorder.SelectedDevice = devices[(index + 1) % devices.Length];
            RefreshDevice();

            if (consentToggle.isOn)
            {
                recorder.StopTest();
                ApplyConsent(true);
            }
        }

        private void RefreshDevice()
        {
            string[] devices = MicrophoneRecorder.Devices;
            string device = MicrophoneRecorder.SelectedDevice;
            deviceLabel.text = device ?? "Ningún micrófono detectado";
            deviceButton.interactable = devices.Length > 1;
        }

        private void OnRecorderMessage(string message)
        {
            if (active)
            {
                SetStatus(message, HearMePalette.Error);
            }
        }

        private void SetStatus(string message, Color color, bool keepMessage = true)
        {
            statusLabel.text = message;
            statusLabel.color = color;
            lastMessage = keepMessage ? message : null;
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = recorder != null && bridge != null && consentToggle != null && explanationLabel != null
                      && deviceButton != null && deviceLabel != null && levelFill != null && statusLabel != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] MicrophoneSetupView tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
