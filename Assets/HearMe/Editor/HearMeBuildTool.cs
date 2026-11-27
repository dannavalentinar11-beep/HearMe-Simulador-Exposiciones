using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Compila el simulador como ejecutable de Windows en Build/HearMe.exe.
    /// Menú: HearMe > Compilar ejecutable (Windows), o creando Temp/HearMeBuild.request.
    /// </summary>
    [InitializeOnLoad]
    public static class HearMeBuildTool
    {
        /// <summary>
        /// Para línea de comandos: Unity -batchmode -quit -projectPath ... -executeMethod HearMe.EditorTools.HearMeBuildTool.BuildBatch
        /// </summary>
        public static void BuildBatch()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// Para línea de comandos: ... -buildTarget Android -executeMethod HearMe.EditorTools.HearMeBuildTool.BuildAndroidBatch
        /// Requiere el módulo "Android Build Support" (con SDK, NDK y OpenJDK) instalado desde Unity Hub.
        /// </summary>
        public static void BuildAndroidBatch()
        {
            bool ok = BuildAndroid();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("HearMe/Compilar para celular (Android APK)", priority = 61)]
        private static void BuildAndroidFromMenu()
        {
            BuildAndroid();
        }

        /// <summary>
        /// Versión web (para iPhone/iPad en Safari, o cualquier navegador):
        /// ... -buildTarget WebGL -executeMethod HearMe.EditorTools.HearMeBuildTool.BuildWebBatch
        /// </summary>
        public static void BuildWebBatch()
        {
            bool ok = BuildWeb();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("HearMe/Compilar versión web (iPhone y navegador)", priority = 62)]
        private static void BuildWebFromMenu()
        {
            BuildWeb();
        }

        private const string WebOutputPath = "BuildWeb";

        private static bool BuildWeb()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[HearMe] Falta el módulo Web Build Support. Instálalo desde Unity Hub.");
                return false;
            }

            // Gzip con descompresión en el navegador: funciona en cualquier alojamiento estático (sin cabeceras especiales).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            // El auditorio (41 personas animadas) necesita más de 2 GB en algunos navegadores; 4 GB es el máximo de WebAssembly.
            PlayerSettings.WebGL.maximumMemorySize = 4096;

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Debug.Log($"[HearMe] Compilando versión web con {scenes.Length} escenas.");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WebOutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            });

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[HearMe] Versión web lista: {Path.GetFullPath(WebOutputPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s).");
                return true;
            }

            Debug.LogError($"[HearMe] La compilación web falló: {summary.result}, {summary.totalErrors} error(es).");
            return false;
        }

        private const string RequestFile = "Temp/HearMeBuild.request";
        private const string OutputPath = "Build/HearMe.exe";
        private const string AndroidOutputPath = "BuildAndroid/HearMe.apk";

        private static bool BuildAndroid()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[HearMe] Falta el módulo Android Build Support. Instálalo desde Unity Hub > Installs > 6000.4.1f1 > Add modules.");
                return false;
            }

            // Celular en horizontal (el auditorio y la interfaz están pensados en apaisado).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            // Respetar la cámara frontal / muesca: la interfaz no queda tapada.
            PlayerSettings.Android.renderOutsideSafeArea = false;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.hearme.simulador");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.buildAppBundle = false;

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Debug.Log($"[HearMe] Compilando APK con {scenes.Length} escenas.");
            Directory.CreateDirectory(Path.GetDirectoryName(AndroidOutputPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = AndroidOutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[HearMe] APK listo: {Path.GetFullPath(AndroidOutputPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s).");
                return true;
            }

            Debug.LogError($"[HearMe] La compilación del APK falló: {summary.result}, {summary.totalErrors} error(es).");
            return false;
        }

        static HearMeBuildTool()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("HearMe/Compilar ejecutable (Windows)", priority = 60)]
        private static void BuildFromMenu()
        {
            Build();
        }

        private static void Tick()
        {
            if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            File.Delete(RequestFile);
            Build();
        }

        private static bool Build()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Debug.Log($"[HearMe] Compilando ejecutable con {scenes.Length} escenas: {string.Join(", ", scenes)}");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[HearMe] Ejecutable listo: {Path.GetFullPath(OutputPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s).");
                return true;
            }

            Debug.LogError($"[HearMe] La compilación del ejecutable falló: {summary.result}, {summary.totalErrors} error(es).");
            return false;
        }
    }
}
