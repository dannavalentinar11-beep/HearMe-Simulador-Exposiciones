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
            RenderSettings.ambientSkyColor = new Color32(0x6E, 0x72, 0xA8, 0xFF);
            RenderSettings.ambientEquatorColor = new Color32(0x4A, 0x4C, 0x78, 0xFF);
            RenderSettings.ambientGroundColor = new Color32(0x1E, 0x1F, 0x34, 0xFF);
            RenderSettings.fog = false;

            Vector3 lectern = AuditoriumGeometryBuilder.LecternPosition;
            CreateSpot("StageKeyLight", lights, new Vector3(-1f, 7f, 2.5f), lectern + new Vector3(0f, 1.2f, 0.3f),
                new Color32(0xFF, 0xE2, 0xC4, 0xFF), 12f, 16f, 50f, LightShadows.Soft);

            // Luz frontal sobre el público (desde el escenario): ilumina las caras vistas desde el atril.
            CreateSpot("AudienceFrontLight", lights, new Vector3(0f, 6.8f, 7.5f), new Vector3(0f, 0.8f, -1.5f),
                new Color32(0xFF, 0xF4, 0xE6, 0xFF), 24f, 22f, 100f, LightShadows.None);
            CreateSpot("StageFillLight", lights, new Vector3(6f, 6.5f, 2f), new Vector3(0f, 1f, 8f),
                new Color32(0xC9, 0xD4, 0xFF, 0xFF), 5f, 16f, 70f, LightShadows.None);
            CreateSpot("StageBackLight", lights, new Vector3(0f, 7f, 10.5f), new Vector3(-2f, 0.9f, 6f),
                new Color32(0x9B, 0x7B, 0xFF, 0xFF), 4f, 12f, 80f, LightShadows.None);

            for (int i = 0; i < 3; i++)
            {
                CreatePoint($"HouseLight{i}", lights, new Vector3(0f, 6.6f, 2f - i * 4f), new Color32(0xE6, 0xE2, 0xF5, 0xFF), 5f, 12f);
            }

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

            var go = new GameObject("GlobalVolume", typeof(Volume));
            go.transform.SetParent(root, false);
            var volume = go.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }
}
