using System.Collections;
using TMPro;
using UnityEngine;

namespace HearMe.UI
{
    /// <summary>Mensaje breve que aparece y desaparece solo.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class NoticeToast : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField, Min(0.5f)] private float visibleSeconds = 3f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.25f;

        private CanvasGroup canvasGroup;
        private Coroutine running;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        public void Show(string message)
        {
            if (messageLabel == null)
            {
                Debug.LogError("[HearMe] NoticeToast: falta asignar 'Message Label'.", this);
                return;
            }

            messageLabel.text = message;
            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            yield return Fade(1f);
            yield return new WaitForSecondsRealtime(visibleSeconds);
            yield return Fade(0f);
            running = null;
        }

        private IEnumerator Fade(float target)
        {
            float start = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(start, target, elapsed / fadeSeconds);
                yield return null;
            }

            canvasGroup.alpha = target;
        }
    }
}
