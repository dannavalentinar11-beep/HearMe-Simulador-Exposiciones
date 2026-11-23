using UnityEngine;

namespace HearMe.Core
{
    /// <summary>Cierra la aplicación. En el Editor detiene el modo Play.</summary>
    public static class ApplicationQuitter
    {
        /// <summary>False en plataformas donde Application.Quit no hace nada (WebGL).</summary>
        public static bool IsSupported
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;
#else
                return true;
#endif
            }
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
