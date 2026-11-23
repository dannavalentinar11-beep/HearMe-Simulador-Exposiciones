using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Crea (o actualiza) el Animator Controller del público con un estado por cada animación
    /// importada en Audience/Animations. Activa el IK Pass para la mirada y las manos.
    /// </summary>
    internal static class HearMeAudienceAnimatorBuilder
    {
        public const string AnimationsFolder = "Assets/HearMe/Art/Models/Audience/Animations";
        public const string ControllerPath = "Assets/HearMe/Art/Models/Audience/AC_Audience.controller";

        // Excluidas: "TypeToSit" es una transición y "Sitting" es sentarse en el suelo (no en silla).
        private static readonly HashSet<string> Excluded = new HashSet<string> { "TypeToSit", "Sitting" };

        public static readonly string[] PreferredIdles = { "SittingIdle" };
        public const string LookAwayState = "SittingTalking";

        public static AnimatorController Build(out List<string> stateNames)
        {
            stateNames = new List<string>();
            List<AnimationClip> clips = LoadClips();
            if (clips.Count == 0)
            {
                return null;
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states.ToArray())
            {
                machine.RemoveState(child.state);
            }

            AnimatorState defaultState = null;
            foreach (AnimationClip clip in clips)
            {
                AnimatorState state = machine.AddState(clip.name);
                state.motion = clip;
                stateNames.Add(clip.name);
                if (clip.name == PreferredIdles[0] || defaultState == null)
                {
                    defaultState = state;
                }
            }

            machine.defaultState = defaultState;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static List<AnimationClip> LoadClips()
        {
            var clips = new List<AnimationClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { AnimationsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                {
                    if (!clip.name.StartsWith("__preview__") && !Excluded.Contains(clip.name))
                    {
                        clips.Add(clip);
                    }
                }
            }

            return clips.OrderBy(c => c.name).ToList();
        }
    }
}
