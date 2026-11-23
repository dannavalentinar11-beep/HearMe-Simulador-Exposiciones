using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Aviso al alcanzar el tiempo objetivo. No finaliza la exposición: el estudiante elige
    /// seguir exponiendo (el temporizador sigue contando) o finalizar ahora.
    /// </summary>
    public class TargetReachedPrompt : MonoBehaviour
    {
        [SerializeField] private UIPanel panel;
        [SerializeField] private PracticeSessionController session;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button finishButton;

        public bool IsOpen => panel != null && panel.IsVisible;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            continueButton.onClick.AddListener(Close);
            finishButton.onClick.AddListener(OnFinish);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            continueButton.onClick.RemoveListener(Close);
            finishButton.onClick.RemoveListener(OnFinish);
        }

        public void Open()
        {
            messageLabel.text = $"Llegaste a tu tiempo objetivo de {PracticeFormat.Duration(session.TargetSeconds)}. " +
                                "Puedes terminar tu idea con calma: el temporizador sigue contando.";
            panel.Show();
        }

        public void Close()
        {
            panel.Hide();
        }

        private void OnFinish()
        {
            panel.Hide();
            session.Finish();
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = panel != null && session != null && messageLabel != null && continueButton != null && finishButton != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] TargetReachedPrompt tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
