using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Mantiene al día las escenas generadas de HearMe:
    /// - Si falta una escena que nunca se generó en este equipo, la genera.
    /// - Si una escena existente se generó con una versión anterior del generador, pregunta
    ///   si se quiere regenerar (y, si Unity está en Play, ofrece salir de Play para hacerlo).
    /// Al terminar vuelve a abrir la escena que estaba abierta.
    /// </summary>
    [InitializeOnLoad]
    internal static class HearMeFirstRunSetup
    {
        private readonly struct SceneBuilder
        {
            public readonly string Path;
            public readonly int Version;
            public readonly string Changes;
            public readonly Action<Action> Build;

            public SceneBuilder(string path, int version, string changes, Action<Action> build)
            {
                Path = path;
                Version = version;
                Changes = changes;
                Build = build;
            }

            public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
        }

        // Sube la versión cuando cambie el generador de una escena.
        // El menú va al final: su fondo es un renderizado del auditorio ya regenerado.
        private static readonly SceneBuilder[] Builders =
        {
            new SceneBuilder(HearMeEditorPaths.PracticeSetupScene, 6, "Paleta cinematográfica.", PracticeSetupSceneBuilder.BuildWithoutPrompt),
            new SceneBuilder(HearMeEditorPaths.AuditoriumScene, 20, "Corrige el resumen de preparación (modalidad, dificultad y duración no se veían).", AuditoriumSceneBuilder.BuildWithoutPrompt),
            new SceneBuilder(HearMeEditorPaths.ResultsScene, 11,"Botón «Ver un ejemplo (demostración)» rotulado para recorrer análisis, preguntas e historial sin IA.", ResultsSceneBuilder.BuildWithoutPrompt),
            new SceneBuilder(HearMeEditorPaths.AnalysisScene, 6, "Acceso a las preguntas del público.", AnalysisSceneBuilder.BuildWithoutPrompt),
            new SceneBuilder(HearMeEditorPaths.HistoryScene, 5, "Preguntas y respuestas en el detalle.", HistorySceneBuilder.BuildWithoutPrompt),
            new SceneBuilder(HearMeEditorPaths.QuestionsScene, 1, "Preguntas del público con IA y evaluación de respuestas.", QuestionsSceneBuilder.BuildWithoutPrompt),
            new SceneBuilder(HearMeEditorPaths.MainMenuScene, 13, "Paleta cinematográfica; fondo con la nueva iluminación.", MainMenuSceneBuilder.BuildWithoutPrompt),
        };

        /// <summary>
        /// Regenera todas las escenas sin abrir la interfaz de Unity:
        /// Unity -batchmode -quit -projectPath ... -executeMethod HearMe.EditorTools.HearMeFirstRunSetup.RegenerateAllBatch
        /// </summary>
        public static void RegenerateAllBatch()
        {
            int done = 0;
            foreach (SceneBuilder builder in Builders)
            {
                bool finished = false;
                builder.Build(() => finished = true);
                if (!finished)
                {
                    Debug.LogError($"[HearMe] La escena {builder.Name} no terminó de generarse en modo batch.");
                    EditorApplication.Exit(1);
                    return;
                }

                done++;
            }

            Debug.Log($"[HearMe] Escenas regeneradas en modo batch: {done}.");
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Aplicar actualizaciones sin preguntar (autorizado por la autora del proyecto): sale de Play,
        /// guarda la escena abierta y regenera. Cambia a false para volver a los diálogos de confirmación.
        /// </summary>
        private static readonly bool AutoApply = true;

        private const string AskedInPlayKey = "HearMe.AskedToLeavePlay";
        private static readonly string Prefix = "HearMe." + Application.dataPath.GetHashCode() + ".";

        static HearMeFirstRunSetup()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += Run;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += Run;
            }
        }

        private static void Run()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Run;
                return;
            }

            List<SceneBuilder> pending = Builders.Where(IsPending).ToList();
            if (pending.Count == 0)
            {
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                AskToLeavePlay(pending);
                return;
            }

            SceneBuilder next = pending[0];
            bool exists = File.Exists(next.Path);
            if (AutoApply)
            {
                var active = EditorSceneManager.GetActiveScene();
                if (active.isDirty && !string.IsNullOrEmpty(active.path))
                {
                    EditorSceneManager.SaveScene(active);
                }
            }
            else if (exists && !EditorUtility.DisplayDialog("HearMe",
                    $"Hay una versión nueva de la escena {next.Name}.\n\nCambios: {next.Changes}\n\n¿Regenerarla ahora? Se perderán los cambios manuales hechos en esa escena.",
                    "Regenerar", "Ahora no"))
            {
                // No volver a preguntar por esta versión; se puede regenerar desde el menú HearMe.
                MarkGenerated(next);
                Debug.Log($"[HearMe] Regeneración de {next.Name} pospuesta. Usa HearMe > Construir escena cuando quieras.");
                EditorApplication.delayCall += Run;
                return;
            }

            if (!AutoApply && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning($"[HearMe] Regeneración de {next.Name} cancelada: la escena abierta tiene cambios sin guardar.");
                return;
            }

            string previousScene = EditorSceneManager.GetActiveScene().path;
            MarkGenerated(next);
            Debug.Log($"[HearMe] {(exists ? "Actualización" : "Generación")} automática: {next.Name} (versión {next.Version}).");
            next.Build(() =>
            {
                if (!string.IsNullOrEmpty(previousScene) && previousScene != next.Path && File.Exists(previousScene))
                {
                    EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
                }

                EditorApplication.delayCall += Run;
            });
        }

        private static void AskToLeavePlay(List<SceneBuilder> pending)
        {
            if (AutoApply)
            {
                Debug.Log($"[HearMe] Saliendo de Play para aplicar: {string.Join(", ", pending.Select(p => p.Name))}.");
                EditorApplication.isPlaying = false; // Al entrar en modo edición se llama a Run().
                return;
            }

            if (SessionState.GetBool(AskedInPlayKey, false))
            {
                return;
            }

            SessionState.SetBool(AskedInPlayKey, true);
            string names = string.Join(", ", pending.Select(p => p.Name));
            if (EditorUtility.DisplayDialog("HearMe",
                    $"Hay escenas nuevas o actualizadas para aplicar: {names}.\n\nUnity está en modo Play y no se pueden generar escenas mientras se juega.\n\n¿Salir de Play y aplicarlas ahora?",
                    "Salir de Play y aplicar", "Seguir en Play"))
            {
                SessionState.SetBool(AskedInPlayKey, false);
                EditorApplication.isPlaying = false; // Al entrar en modo edición se llama a Run().
            }
            else
            {
                Debug.Log("[HearMe] Hay escenas pendientes de actualizar; se aplicarán al salir de Play.");
            }
        }

        /// <summary>Registra que la escena se acaba de generar con la versión actual (también desde el menú).</summary>
        internal static void NotifySceneGenerated(string scenePath)
        {
            foreach (SceneBuilder builder in Builders)
            {
                if (builder.Path == scenePath)
                {
                    MarkGenerated(builder);
                }
            }
        }

        private static bool IsPending(SceneBuilder builder)
        {
            int stored = StoredVersion(builder);
            if (!File.Exists(builder.Path))
            {
                // Solo se genera automáticamente si nunca se generó en este equipo.
                return stored == 0;
            }

            if (stored == 0)
            {
                // Escena existente generada antes de que hubiera control de versiones.
                stored = 1;
                EditorPrefs.SetInt(VersionKey(builder), stored);
            }

            return stored < builder.Version;
        }

        private static int StoredVersion(SceneBuilder builder)
        {
            return EditorPrefs.GetInt(VersionKey(builder), 0);
        }

        private static void MarkGenerated(SceneBuilder builder)
        {
            EditorPrefs.SetInt(VersionKey(builder), builder.Version);
        }

        private static string VersionKey(SceneBuilder builder)
        {
            return Prefix + "SceneVersion." + builder.Name;
        }
    }
}
