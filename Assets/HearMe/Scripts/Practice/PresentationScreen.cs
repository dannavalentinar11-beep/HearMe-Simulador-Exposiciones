using TMPro;
using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>Muestra en la pantalla del auditorio el tema y la modalidad de la práctica.</summary>
    public class PresentationScreen : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private TMP_Text footerLabel;

        private void Start()
        {
            if (titleLabel == null || subtitleLabel == null || footerLabel == null)
            {
                Debug.LogError("[HearMe] PresentationScreen tiene referencias sin asignar.", this);
                return;
            }

            PracticeConfig config = PracticeSessionStore.ActiveConfig;
            string topic = config.topic?.Trim();
            titleLabel.text = string.IsNullOrEmpty(topic) ? "Tema sin definir" : topic;
            subtitleLabel.text = PracticeOptions.GetLabel(config.modality);
            footerLabel.text = $"Duración objetivo: {PracticeOptions.FormatMinutes(config.targetMinutes)}";
        }
    }
}
