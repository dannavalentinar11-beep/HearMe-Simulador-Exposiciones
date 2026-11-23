using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HearMe.Core
{
    /// <summary>
    /// Capa de fundido persistente entre escenas. Se crea sola la primera vez que se usa,
    /// por lo que no requiere configuración en el Inspector.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        private const float DefaultFadeDuration = 0.35f;
        private static readonly Color FadeColor = new Color32(0x07, 0x0B, 0x1E, 0xFF);

        private static ScreenFader instance;

        private CanvasGroup canvasGroup;
        private float fadeDuration = DefaultFadeDuration;

        public static ScreenFader Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Create();
                }

                return instance;
            }
        }

        private static ScreenFader Create()
        {
            var root = new GameObject("HearMe_ScreenFader");
            DontDestroyOnLoad(root);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            root.AddComponent<GraphicRaycaster>();

            var fader = root.AddComponent<ScreenFader>();
            fader.canvasGroup = root.AddComponent<CanvasGroup>();
            fader.canvasGroup.alpha = 0f;
            fader.canvasGroup.blocksRaycasts = false;
            fader.canvasGroup.interactable = false;

            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            var rect = (RectTransform)overlay.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = FadeColor;

            return fader;
        }

        public void FadeAndLoad(string sceneName)
        {
            StopAllCoroutines();
            StartCoroutine(FadeAndLoadRoutine(sceneName));
        }

        private IEnumerator FadeAndLoadRoutine(string sceneName)
        {
            SceneLoader.IsLoading = true;
            canvasGroup.blocksRaycasts = true;

            yield return FadeTo(1f);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            while (operation != null && !operation.isDone)
            {
                yield return null;
            }

            yield return FadeTo(0f);

            canvasGroup.blocksRaycasts = false;
            SceneLoader.IsLoading = false;
        }

        private IEnumerator FadeTo(float target)
        {
            float start = canvasGroup.alpha;
            float elapsed = 0f;

            // Tiempo no escalado: la transición funciona aunque la sesión haya pausado Time.timeScale.
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, elapsed / fadeDuration));
                yield return null;
            }

            canvasGroup.alpha = target;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                SceneLoader.IsLoading = false;
            }
        }
    }
}
