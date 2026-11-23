using UnityEngine;

namespace HearMe.Core
{
    /// <summary>
    /// Preferencias generales de la aplicación (no de la práctica), guardadas en PlayerPrefs.
    /// Se cargan y aplican automáticamente al iniciar el juego.
    /// </summary>
    public static class AppSettings
    {
        public const float DefaultMasterVolume = 0.8f;
        public const bool DefaultFullscreen = true;

        private const string MasterVolumeKey = "hearme.settings.masterVolume";
        private const string FullscreenKey = "hearme.settings.fullscreen";

        public static float MasterVolume { get; private set; } = DefaultMasterVolume;
        public static bool Fullscreen { get; private set; } = DefaultFullscreen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            MasterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume);
            AudioListener.volume = MasterVolume;

            // Solo forzamos el modo de pantalla si el usuario ya lo eligió alguna vez.
            if (PlayerPrefs.HasKey(FullscreenKey))
            {
                Fullscreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
                ApplyFullscreen();
            }
            else
            {
                Fullscreen = Screen.fullScreen;
            }
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
            PlayerPrefs.Save();
        }

        public static void SetFullscreen(bool enabled)
        {
            Fullscreen = enabled;
            ApplyFullscreen();
            PlayerPrefs.SetInt(FullscreenKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            SetMasterVolume(DefaultMasterVolume);
            SetFullscreen(DefaultFullscreen);
        }

        private static void ApplyFullscreen()
        {
            // En el Editor no tiene efecto visible; se aplica en la versión compilada.
            Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
    }
}
