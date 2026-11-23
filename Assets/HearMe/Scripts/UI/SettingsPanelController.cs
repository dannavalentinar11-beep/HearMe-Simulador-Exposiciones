using HearMe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Panel de configuración general: volumen y pantalla completa.
    /// Lee y escribe en <see cref="AppSettings"/>.
    /// </summary>
    public class SettingsPanelController : MonoBehaviour
    {
        [SerializeField] private UIPanel panel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueLabel;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;

        public UIPanel Panel => panel;
        public Button CloseButton => closeButton;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                return;
            }

            // En celulares la app siempre ocupa toda la pantalla: la opción no aplica.
            fullscreenToggle.gameObject.SetActive(!Application.isMobilePlatform);
            RefreshFromSettings();
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            resetButton.onClick.AddListener(OnReset);
            closeButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (!HasReferences())
            {
                return;
            }

            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenChanged);
            resetButton.onClick.RemoveListener(OnReset);
            closeButton.onClick.RemoveListener(Close);
        }

        public void Close()
        {
            panel.Hide();
        }

        private void RefreshFromSettings()
        {
            volumeSlider.SetValueWithoutNotify(AppSettings.MasterVolume);
            fullscreenToggle.SetIsOnWithoutNotify(AppSettings.Fullscreen);
            UpdateVolumeLabel(AppSettings.MasterVolume);
        }

        private void OnVolumeChanged(float value)
        {
            AppSettings.SetMasterVolume(value);
            UpdateVolumeLabel(value);
        }

        private void OnFullscreenChanged(bool isOn)
        {
            AppSettings.SetFullscreen(isOn);
        }

        private void OnReset()
        {
            AppSettings.ResetToDefaults();
            RefreshFromSettings();
        }

        private void UpdateVolumeLabel(float value)
        {
            volumeValueLabel.text = $"{Mathf.RoundToInt(value * 100f)} %";
        }

        private bool HasReferences()
        {
            bool ok = panel != null && volumeSlider != null && volumeValueLabel != null
                      && fullscreenToggle != null && resetButton != null && closeButton != null;
            if (!ok)
            {
                Debug.LogError("[HearMe] SettingsPanelController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
