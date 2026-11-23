using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>Utilidades compartidas por los generadores de escenas.</summary>
    internal static class HearMeSceneUtility
    {
        private const string LegacySampleScene = "Assets/Scenes/SampleScene.unity";

        /// <summary>
        /// Pide confirmación si la escena ya existe y guarda cambios pendientes de la escena abierta.
        /// Devuelve false si el usuario cancela.
        /// </summary>
        public static bool ConfirmOverwrite(string scenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            if (!File.Exists(scenePath))
            {
                return true;
            }

            return EditorUtility.DisplayDialog(
                "HearMe",
                $"La escena {Path.GetFileName(scenePath)} ya existe. ¿Quieres regenerarla?\nSe perderán los cambios manuales hechos en esa escena.",
                "Regenerar",
                "Cancelar");
        }

        /// <summary>Asigna un campo serializado (incluidos privados con [SerializeField]).</summary>
        public static void Wire(Object target, string fieldName, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindOrLog(serialized, target, fieldName);
            if (property == null)
            {
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Wire(Object target, string fieldName, bool value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindOrLog(serialized, target, fieldName);
            if (property == null)
            {
                return;
            }

            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Wire(Object target, string fieldName, Vector2 value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindOrLog(serialized, target, fieldName);
            if (property == null)
            {
                return;
            }

            property.vector2Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SaveScene(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                Debug.LogError($"[HearMe] No se pudo guardar la escena en {path}.");
                return;
            }

            HearMeFirstRunSetup.NotifySceneGenerated(path);
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// Agrega la escena a la lista del build en la posición indicada y retira la escena
        /// de ejemplo de la plantilla (el archivo no se elimina).
        /// </summary>
        public static void AddToBuild(string scenePath, int index)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath || s.path == LegacySampleScene);
            index = Mathf.Clamp(index, 0, scenes.Count);
            scenes.Insert(index, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets(); // Escribe ProjectSettings/EditorBuildSettings.asset en disco.
        }

        private static SerializedProperty FindOrLog(SerializedObject serialized, Object target, string fieldName)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[HearMe] No existe el campo '{fieldName}' en {target.GetType().Name}.");
            }

            return property;
        }
    }
}
