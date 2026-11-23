using System.Collections;
using UnityEngine;

namespace HearMe.UI
{
    /// <summary>
    /// Muestra y oculta un bloque de interfaz con fundido y desplazamiento suave.
    /// Requiere un CanvasGroup en el mismo objeto.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanel : MonoBehaviour
    {
        [Tooltip("Visible al cargar la escena.")]
        [SerializeField] private bool startVisible;

        [Tooltip("Si empieza visible, reproduce la animación de entrada al iniciar.")]
        [SerializeField] private bool playIntroOnStart;

        [Tooltip("Objeto que se desplaza durante la animación (opcional).")]
        [SerializeField] private RectTransform animatedContent;

        [SerializeField, Min(0.01f)] private float duration = 0.28f;
        [SerializeField] private Vector2 slideOffset = new Vector2(0f, -24f);

        private CanvasGroup canvasGroup;
        private Vector2 contentRestPosition;
        private bool initialized;
        private Coroutine running;

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            Initialize();
        }

        private void Start()
        {
            if (startVisible && playIntroOnStart)
            {
                running = StartCoroutine(Animate(true));
            }
        }

        private void Initialize()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            canvasGroup = GetComponent<CanvasGroup>();
            if (animatedContent != null)
            {
                contentRestPosition = animatedContent.anchoredPosition;
            }

            IsVisible = startVisible;
            ApplyState(startVisible && !playIntroOnStart ? 1f : 0f, startVisible);

            if (!startVisible)
            {
                gameObject.SetActive(false);
            }
        }

        public void Show()
        {
            Initialize();
            if (IsVisible && gameObject.activeSelf)
            {
                return;
            }

            IsVisible = true;
            gameObject.SetActive(true);
            Restart(true);
        }

        public void Hide()
        {
            Initialize();
            if (!IsVisible)
            {
                return;
            }

            IsVisible = false;
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }

            Restart(false);
        }

        private void Restart(bool show)
        {
            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(Animate(show));
        }

        private IEnumerator Animate(bool show)
        {
            float from = canvasGroup.alpha;
            float to = show ? 1f : 0f;
            float elapsed = 0f;

            canvasGroup.interactable = show;
            canvasGroup.blocksRaycasts = show;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                float alpha = Mathf.Lerp(from, to, t);
                canvasGroup.alpha = alpha;
                SetContentOffset(1f - alpha);
                yield return null;
            }

            ApplyState(to, show);
            running = null;

            if (!show)
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyState(float alpha, bool interactive)
        {
            canvasGroup.alpha = alpha;
            canvasGroup.interactable = interactive;
            canvasGroup.blocksRaycasts = interactive;
            SetContentOffset(1f - alpha);
        }

        private void SetContentOffset(float amount)
        {
            if (animatedContent != null)
            {
                animatedContent.anchoredPosition = contentRestPosition + slideOffset * amount;
            }
        }
    }
}
