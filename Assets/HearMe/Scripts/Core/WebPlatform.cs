using System.Runtime.InteropServices;

namespace HearMe.Core
{
    /// <summary>
    /// Puente con el navegador para la versión web (Plugins/WebGL/HearMeWeb.jslib).
    /// En Windows, Android y el editor no hace nada: allí se usan las API nativas de Unity.
    /// </summary>
    public static class WebPlatform
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool IsWeb = true;

        [DllImport("__Internal")] private static extern int HearMeMic_IsSupported();
        [DllImport("__Internal")] private static extern void HearMeMic_Start();
        [DllImport("__Internal")] private static extern void HearMeMic_Stop();
        [DllImport("__Internal")] private static extern int HearMeMic_State();
        [DllImport("__Internal")] private static extern int HearMeMic_Available();
        [DllImport("__Internal")] private static extern int HearMeMic_Read(float[] buffer, int maxCount);
        [DllImport("__Internal")] private static extern string HearMeWeb_ApiUrl();
        [DllImport("__Internal")] private static extern void HearMeWeb_Download(string name, byte[] bytes, int length, string mime);
        [DllImport("__Internal")] private static extern void HearMeWeb_SyncFiles();

        /// <summary>Guarda en el navegador los archivos escritos (historial); sin esto se pierden al recargar.</summary>
        public static void SyncFiles() => HearMeWeb_SyncFiles();

        public static bool MicSupported => HearMeMic_IsSupported() == 1;
        public static void MicStart() => HearMeMic_Start();
        public static void MicStop() => HearMeMic_Stop();
        public static MicState MicCurrentState => (MicState)HearMeMic_State();
        public static int MicAvailable => HearMeMic_Available();
        public static int MicRead(float[] buffer) => HearMeMic_Read(buffer, buffer.Length);

        /// <summary>Dirección del servidor de IA en internet (definida en index.html); vacía si no hay.</summary>
        public static string ApiUrl => HearMeWeb_ApiUrl() ?? string.Empty;

        public static void Download(string fileName, byte[] bytes, string mime) => HearMeWeb_Download(fileName, bytes, bytes.Length, mime);
#else
        public const bool IsWeb = false;
        public static bool MicSupported => false;
        public static void MicStart() { }
        public static void MicStop() { }
        public static MicState MicCurrentState => MicState.Off;
        public static int MicAvailable => 0;
        public static int MicRead(float[] buffer) => 0;
        public static string ApiUrl => string.Empty;
        public static void Download(string fileName, byte[] bytes, string mime) { }
        public static void SyncFiles() { }
#endif

        public enum MicState
        {
            Off = 0,
            Requesting = 1,
            Recording = 2,
            Denied = 3,
            NoDevice = 4,
            Failed = 5,
        }
    }
}
