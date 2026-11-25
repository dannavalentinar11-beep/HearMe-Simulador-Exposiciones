using System;
using System.Collections.Generic;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera la escena del auditorio 3D (Assets/HearMe/Scenes/Auditorium.unity):
    /// arquitectura, público, iluminación, cámara con dos vistas e interfaz superpuesta.
    /// Menú: HearMe > Construir escena > 3. Auditorio 3D.
    /// </summary>
    internal static class AuditoriumSceneBuilder
    {
        private const int BuildIndex = 2;

        private static readonly Vector3 SpeakerEye = AuditoriumGeometryBuilder.LecternPosition + new Vector3(0f, 1.62f, 0.75f);
        private static readonly Vector3 SpeakerLookAt = new Vector3(0f, 2.0f, -1.5f);
        private static readonly Vector3 HallEye = new Vector3(9f, 5.6f, -1.5f); // Costado alto: escenario, atril y rostros del público a la vez.
        private static readonly Vector3 HallLookAt = new Vector3(-2.5f, 1.4f, 5f);

        [MenuItem("HearMe/Construir escena/3. Auditorio 3D", priority = 3)]
        private static void BuildFromMenu()
        {
            Debug.Log("[HearMe] Menú: construir escena del auditorio.");
            if (!HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.AuditoriumScene))
            {
                Debug.Log("[HearMe] Construcción del auditorio cancelada por el usuario.");
                return;
            }

            BuildWithoutPrompt();
        }

        internal static void BuildWithoutPrompt(Action onDone = null)
        {
            HearMeProjectSetup.EnsureFolders();
            HearMeProjectSetup.EnsureTmpThen(() =>
            {
                Build();
                onDone?.Invoke();
            });
        }

        private static void Build()
        {
            Debug.Log("[HearMe] Generando escena Auditorium...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Transform environment = HearMePrimitives.Group("Environment", null);
            AuditoriumGeometryBuilder.BuildHall(environment);
            AuditoriumGeometryBuilder.BuildStage(environment);
            AuditoriumGeometryBuilder.BuildScreen(environment);
            AuditoriumGeometryBuilder.BuildLectern(environment);
            List<Vector3> seats = AuditoriumGeometryBuilder.BuildSeating(environment);
            AuditoriumLightingBuilder.Build(environment);

            AuditoriumCameraRig rig = CreateCameraRig(out Transform speakerAnchor);
            AudienceController audience = AuditoriumAudienceBuilder.Build(environment, seats, speakerAnchor);

            HearMeUIFactory.CreateEventSystem();
            CreateHud(rig);

            AssetDatabase.SaveAssets(); // Materiales creados o actualizados.
            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.AuditoriumScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.AuditoriumScene, BuildIndex);
            Debug.Log($"[HearMe] Escena Auditorium generada: {seats.Count} asientos, {audience.MemberCount} personas. Agregada al build (posición {BuildIndex}).");
        }

        private static AuditoriumCameraRig CreateCameraRig(out Transform speakerAnchor)
        {
            Transform rigRoot = HearMePrimitives.Group("CameraRig", null);

            speakerAnchor = HearMePrimitives.Group("SpeakerViewAnchor", rigRoot);
            speakerAnchor.SetPositionAndRotation(SpeakerEye, Quaternion.LookRotation(SpeakerLookAt - SpeakerEye));
            Transform hallAnchor = HearMePrimitives.Group("HallViewAnchor", rigRoot);
            hallAnchor.SetPositionAndRotation(HallEye, Quaternion.LookRotation(HallLookAt - HallEye));

            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(rigRoot, false);
            cameraGo.transform.SetPositionAndRotation(speakerAnchor.position, speakerAnchor.rotation);
            var camera = cameraGo.GetComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = HearMePalette.NightDeep;

            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var rig = rigRoot.gameObject.AddComponent<AuditoriumCameraRig>();
            HearMeSceneUtility.Wire(rig, "cameraTransform", cameraGo.transform);
            HearMeSceneUtility.Wire(rig, "speakerAnchor", speakerAnchor);
            HearMeSceneUtility.Wire(rig, "hallAnchor", hallAnchor);
            return rig;
        }

        private static void CreateHud(AuditoriumCameraRig rig)
        {
            Canvas canvas = HearMeUIFactory.CreateCanvas("AuditoriumHUD", 10);
            Transform root = canvas.transform;

            // Datos de la práctica (arriba a la izquierda).
            Image info = HearMeUIFactory.CreateCard("PracticeInfo", root, new RectOffset(32, 32, 24, 24), 6f);
            HearMeUIFactory.Place(info.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(860f, 0f));
            HearMeUIFactory.FitVertically(info.gameObject);
            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", info.transform, "AUDITORIO  ·  PRÁCTICA", 18f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 10f;
            TextMeshProUGUI topic = HearMeUIFactory.CreateText("Topic", info.transform, "Tema", 34f, HearMePalette.TextPrimary, FontStyles.Bold);
            topic.textWrappingMode = TextWrappingModes.NoWrap;
            topic.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI details = HearMeUIFactory.CreateText("Details", info.transform, "Detalles", 20f, HearMePalette.TextMuted);

            // Acciones (arriba a la derecha).
            RectTransform actions = HearMeUIFactory.CreateRect("Actions", root);
            HearMeUIFactory.Place(actions, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -40f), new Vector2(472f, 64f));
            HorizontalLayoutGroup layout = HearMeUIFactory.AddHorizontalLayout(actions.gameObject, 12f, TextAnchor.MiddleRight);
            layout.childForceExpandWidth = false;
            Button view = HearMeUIFactory.CreateButton("ViewButton", actions, HearMeIcons.Label(HearMeIcons.Eye, "Ver la sala"), HearMeButtonStyle.Secondary, 64f);
            HearMeUIFactory.SetLayoutSize(view.gameObject, preferredWidth: 280f, preferredHeight: 64f, flexibleWidth: 0f);
            Button exit = HearMeUIFactory.CreateButton("ExitButton", actions, HearMeIcons.Label(HearMeIcons.Logout, "Salir"), HearMeButtonStyle.Secondary, 64f);
            HearMeUIFactory.SetLayoutSize(exit.gameObject, preferredWidth: 180f, preferredHeight: 64f, flexibleWidth: 0f);

            // Indicación para mirar alrededor (debajo de los datos de la práctica).
            Image hint = HearMeUIFactory.CreateImage("LookHint", root, HearMeSpriteGenerator.Rounded,
                HearMePalette.WithAlpha(HearMePalette.Night, 0.85f), sliced: true);
            hint.pixelsPerUnitMultiplier = 0.8f;
            HearMeUIFactory.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -200f), new Vector2(700f, 56f));
            TextMeshProUGUI hintText = HearMeUIFactory.CreateText("Text", hint.transform, "Mantén el clic derecho y mueve el mouse para mirar al público.",
                20f, HearMePalette.TextPrimary, alignment: TextAlignmentOptions.MidlineLeft);
            HearMeUIFactory.Stretch(hintText.rectTransform);
            hintText.rectTransform.offsetMin = new Vector2(24f, 0f);
            hintText.rectTransform.offsetMax = new Vector2(-24f, 0f);

            NoticeToast toast = HearMeUIFactory.CreateToast(root);
            ((RectTransform)toast.transform).anchoredPosition = new Vector2(0f, 210f); // Encima de la barra de sesión.

            var hud = canvas.gameObject.AddComponent<AuditoriumHUDController>();
            HearMeSceneUtility.Wire(hud, "topicLabel", topic);
            HearMeSceneUtility.Wire(hud, "detailsLabel", details);
            HearMeSceneUtility.Wire(hud, "viewButton", view);
            HearMeSceneUtility.Wire(hud, "viewButtonLabel", view.GetComponentInChildren<TextMeshProUGUI>());
            HearMeSceneUtility.Wire(hud, "exitButton", exit);
            HearMeSceneUtility.Wire(hud, "lookHint", hint.gameObject);
            HearMeSceneUtility.Wire(hud, "cameraRig", rig);
            HearMeSceneUtility.Wire(hud, "notice", toast);

            SessionControlsView sessionControls = AuditoriumSessionBarBuilder.Build(root, hud);
            AuditoriumOverlayBuilder.Build(root, hud, sessionControls);
        }
    }
}
