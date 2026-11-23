using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Preparación del proyecto: carpetas, ajustes de Player y recursos esenciales de TextMeshPro.
    /// </summary>
    internal static class HearMeProjectSetup
    {
        private const string TmpPackageName = "TMP Essential Resources";

        private static Action pendingAfterTmp;

        public static bool IsTmpReady => File.Exists(HearMeEditorPaths.TmpSettings);

        public static void EnsureFolders()
        {
            foreach (string folder in HearMeEditorPaths.Folders)
            {
                EnsureFolder(folder);
            }
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "HearMe";
            if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
            {
                PlayerSettings.companyName = "HearMe";
            }

            // La exposición (temporizador, micrófono) sigue aunque la ventana pierda el foco.
            PlayerSettings.runInBackground = true;
            // El servidor de HearMe corre en este equipo (http://localhost:3000); sin esto Unity bloquea HTTP.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
        }

        /// <summary>
        /// Ejecuta <paramref name="then"/> cuando los recursos de TMP estén disponibles,
        /// importándolos primero si hace falta.
        /// </summary>
        public static void EnsureTmpThen(Action then)
        {
            if (IsTmpReady)
            {
                then();
                return;
            }

            pendingAfterTmp = then;
            AssetDatabase.importPackageCompleted += OnPackageImported;
            AssetDatabase.importPackageFailed += OnPackageFailed;
            AssetDatabase.importPackageCancelled += OnPackageCancelled;

            Debug.Log("[HearMe] Importando TMP Essential Resources...");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        private static void OnPackageImported(string packageName)
        {
            if (!packageName.Contains(TmpPackageName))
            {
                return;
            }

            Unsubscribe();
            Action next = pendingAfterTmp;
            pendingAfterTmp = null;

            // Esperamos un ciclo del Editor para que TMP_Settings quede disponible.
            EditorApplication.delayCall += () =>
            {
                AssetDatabase.Refresh();
                if (IsTmpReady)
                {
                    next?.Invoke();
                }
                else
                {
                    Debug.LogError("[HearMe] No se encontró TMP Settings tras la importación. Usa Window > TextMeshPro > Import TMP Essential Resources y vuelve a ejecutar el menú HearMe.");
                }
            };
        }

        private static void OnPackageFailed(string packageName, string error)
        {
            if (!packageName.Contains(TmpPackageName))
            {
                return;
            }

            Unsubscribe();
            pendingAfterTmp = null;
            Debug.LogError($"[HearMe] Falló la importación de TMP Essential Resources: {error}");
        }

        private static void OnPackageCancelled(string packageName)
        {
            if (!packageName.Contains(TmpPackageName))
            {
                return;
            }

            Unsubscribe();
            pendingAfterTmp = null;
            Debug.LogWarning("[HearMe] Importación de TMP Essential Resources cancelada.");
        }

        private static void Unsubscribe()
        {
            AssetDatabase.importPackageCompleted -= OnPackageImported;
            AssetDatabase.importPackageFailed -= OnPackageFailed;
            AssetDatabase.importPackageCancelled -= OnPackageCancelled;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
