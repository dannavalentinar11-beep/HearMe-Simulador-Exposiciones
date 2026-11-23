using UnityEngine;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Ajusta el CanvasScaler a la proporción de la pantalla para que la interfaz (diseñada a 1920x1080)
    /// quepa siempre completa: en pantallas más anchas que 16:9 (celulares en horizontal, 19.5:9, 20:9)
    /// se ajusta a la altura; en las más estrechas (tabletas 4:3, 16:10) se ajusta al ancho.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    [DisallowMultipleComponent]
    public class AdaptiveCanvasScaler : MonoBehaviour
    {
        /// <summary>
        /// Lo añade a todo canvas escalado de cada escena que se cargue, también en las escenas
        /// generadas antes de que existiera este componente.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            AttachToAll();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, _) => AttachToAll();
        }

        private static void AttachToAll()
        {
            foreach (CanvasScaler canvasScaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include))
            {
                if (canvasScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                    && canvasScaler.GetComponent<AdaptiveCanvasScaler>() == null)
                {
                    canvasScaler.gameObject.AddComponent<AdaptiveCanvasScaler>();
                }
            }
        }

        private CanvasScaler scaler;
        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            Apply();
        }

        private void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight)
            {
                Apply();
            }
        }

        private void Apply()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            if (scaler == null || lastWidth <= 0 || lastHeight <= 0)
            {
                return;
            }

            Vector2 reference = scaler.referenceResolution;
            float screenAspect = (float)lastWidth / lastHeight;
            float referenceAspect = reference.x / reference.y;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = screenAspect >= referenceAspect ? 1f : 0f;
        }
    }
}
