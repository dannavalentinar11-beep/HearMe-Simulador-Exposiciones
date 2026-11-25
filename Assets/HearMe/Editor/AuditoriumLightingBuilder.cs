using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Iluminación en tiempo real del auditorio (URP Forward+): focos del escenario,
    /// luces de sala tenues, brillo de la pantalla, luz ambiental y post-procesado.
    /// </summary>
    internal static class AuditoriumLightingBuilder
    {
        public static void Build(Transform root)
        {
            Transform lights = HearMePrimitives.Group("Lighting", root);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Ambiente frío azul-violeta (profundidad); la luz cálida se reserva para el escenario.
            RenderSettings.ambientSkyColor = new Color32(0x6E, 0x6C, 0xA6, 0xFF);
            RenderSettings.ambientEquatorColor = new Color32(0x4C, 0x47, 0x72, 0xFF);
            RenderSettings.ambientGroundColor = new Color32(0x24, 0x20, 0x26, 0xFF);
            RenderSettings.ambientIntensity = 1.35f;
            RenderSettings.fog = false;

            Vector3 lectern = AuditoriumGeometryBuilder.LecternPosition;
            CreateSpot("StageKeyLight", lights, new Vector3(-1f, 7f, 2.5f), lectern + new Vector3(0f, 1.2f, 0.3f),
                new Color32(0xE9, 0xA9, 0x6B, 0xFF), 16f, 16f, 50f, LightShadows.Soft);

            // Luz frontal sobre el público (desde el escenario): ilumina las caras vistas desde el atril.
            CreateSpot("AudienceFrontLight", lights, new Vector3(0f, 6.8f, 7.5f), new Vector3(0f, 0.8f, -1.5f),
                new Color32(0xFF, 0xEC, 0xD8, 0xFF), 24f, 22f, 100f, LightShadows.None);
            CreateSpot("StageFillLight", lights, new Vector3(6f, 6.5f, 2f), new Vector3(0f, 1f, 8f),
                new Color32(0xC9, 0xD4, 0xFF, 0xFF), 5f, 16f, 70f, LightShadows.None);
            CreateSpot("StageBackLight", lights, new Vector3(0f, 7f, 10.5f), new Vector3(-2f, 0.9f, 6f),
                new Color32(0x9B, 0x7B, 0xFF, 0xFF), 4f, 12f, 80f, LightShadows.None);

            // Luces de sala neutras-frías bajo las nubes acústicas: rostros legibles sin quitar protagonismo al escenario.
            for (int i = 0; i < 4; i++)
            {
                float z = 3f - i * 4f;
                CreatePoint($"HouseLightL{i}", lights, new Vector3(-4.5f, 6.4f, z), new Color32(0xD4, 0xD6, 0xFF, 0xFF), 9f, 12f);
                CreatePoint($"HouseLightR{i}", lights, new Vector3(4.5f, 6.4f, z), new Color32(0xD4, 0xD6, 0xFF, 0xFF), 9f, 12f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                CreateSpot(side < 0 ? "WallWashLeft" : "WallWashRight", lights, new Vector3(side * 7.5f, 6.8f, -1f), new Vector3(side * 10f, 2.5f, -1f),
                    new Color32(0x7A, 0x6A, 0xFF, 0xFF), 14f, 14f, 120f, LightShadows.None);
            }

            // Baño ámbar del escenario (calidez y protagonismo del orador).
            CreateSpot("StageAmberWash", lights, new Vector3(0f, 6.6f, 4.5f), new Vector3(0f, 0.9f, 8.2f),
                new Color32(0xE9, 0xA9, 0x6B, 0xFF), 20f, 14f, 95f, LightShadows.None);

            CreatePoint("ScreenGlow", lights, new Vector3(0f, 4f, 9.6f), new Color32(0x4C, 0x7B, 0xFF, 0xFF), 1.5f, 7f);
            CreateVolume(root);
        }

        private static void CreateSpot(string name, Transform parent, Vector3 position, Vector3 target, Color color,
            float intensity, float range, float angle, LightShadows shadows)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(target - position);
            var light = go.GetComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.6f;
            light.shadows = shadows;
        }

        private static void CreatePoint(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void CreateVolume(Transform root)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(HearMeEditorPaths.VolumeProfile);
            if (profile == null)
            {
                Debug.LogWarning($"[HearMe] No se encontró {HearMeEditorPaths.VolumeProfile}; el auditorio no tendrá post-procesado.");
                return;
            }

            ConfigureProfile(profile);
            var go = new GameObject("GlobalVolume", typeof(Volume));
            go.transform.SetParent(root, false);
            var volume = go.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>Aspecto cinematográfico: tonemapping ACES, bloom suave en las luces, ligero contraste y viñeta.</summary>
        private static void ConfigureProfile(VolumeProfile profile)
        {
            T Ensure<T>() where T : VolumeComponent
            {
                if (!profile.TryGet(out T component))
                {
                    component = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(component, profile);
                }

                component.active = true;
                return component;
            }

            var tonemapping = Ensure<UnityEngine.Rendering.Universal.Tonemapping>();
            tonemapping.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);

            var bloom = Ensure<UnityEngine.Rendering.Universal.Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.6f);

            var color = Ensure<UnityEngine.Rendering.Universal.ColorAdjustments>();
            color.postExposure.Override(0.85f);
            color.contrast.Override(12f);
            color.saturation.Override(6f);

            var vignette = Ensure<UnityEngine.Rendering.Universal.Vignette>();
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }
    }
}
