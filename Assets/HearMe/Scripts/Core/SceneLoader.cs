using UnityEngine;

namespace HearMe.Core
{
    /// <summary>
    /// Punto único para cambiar de escena. Verifica que la escena exista en el build
    /// y delega la transición visual en <see cref="ScreenFader"/>.
    /// </summary>
    public static class SceneLoader
    {
        public static bool IsLoading { get; internal set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsLoading = false;
        }

        /// <summary>True si la escena está agregada y habilitada en la lista de escenas del build.</summary>
        public static bool CanLoad(string sceneName)
        {
            return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        /// <summary>
        /// Inicia la carga con transición. Devuelve false si ya hay una carga en curso
        /// o si la escena no está en el build.
        /// </summary>
        public static bool Load(string sceneName)
        {
            if (IsLoading)
            {
                return false;
            }

            if (!CanLoad(sceneName))
            {
                Debug.LogWarning($"[HearMe] La escena '{sceneName}' no está en la lista de escenas del build.");
                return false;
            }

            ScreenFader.Instance.FadeAndLoad(sceneName);
            return true;
        }
    }
}
