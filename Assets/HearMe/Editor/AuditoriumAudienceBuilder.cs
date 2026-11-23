using System.Collections.Generic;
using System.Linq;
using HearMe.Practice;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Crea el público del auditorio:
    /// - Si hay personajes en Audience/Characters: personas reales animadas (Mixamo, Humanoid).
    /// - Si no: público provisional con primitivas.
    /// </summary>
    internal static class AuditoriumAudienceBuilder
    {
        private const string CharactersFolder = "Assets/HearMe/Art/Models/Audience/Characters";
        private const int RandomSeed = 20261109;

        // Ocupación (0–1) de las filas delanteras y traseras.
        private const float AnimatedOccupancyFront = 0.45f;
        private const float AnimatedOccupancyBack = 0.15f;
        private const float PrimitiveOccupancyFront = 0.7f;
        private const float PrimitiveOccupancyBack = 0.3f;

        public static AudienceController Build(Transform root, List<Vector3> seats, Transform lookTarget)
        {
            Transform group = HearMePrimitives.Group("Audience", root);
            var random = new System.Random(RandomSeed);
            HeightScales.Clear();

            List<GameObject> characters = LoadCharacters().Where(HasPlausibleHeight).ToList();
            var states = new List<string>();
            AnimatorController controller = characters.Count > 0 ? HearMeAudienceAnimatorBuilder.Build(out states) : null;
            var members = new List<AudienceMember>();

            if (characters.Count > 0 && controller != null)
            {
                string[] idles = HearMeAudienceAnimatorBuilder.PreferredIdles.Where(states.Contains).ToArray();
                if (idles.Length == 0)
                {
                    idles = new[] { states[0] };
                }

                Material phoneMat = PhoneMaterial();
                foreach (Vector3 seat in SelectSeats(seats, random, AnimatedOccupancyFront, AnimatedOccupancyBack))
                {
                    GameObject model = characters[random.Next(characters.Count)];
                    members.Add(CreateAnimatedPerson($"Person{members.Count + 1:00}", group, seat, model, controller, idles, phoneMat, random));
                }

                Debug.Log($"[HearMe] Público con {characters.Count} personajes y {states.Count} animaciones.");
            }
            else
            {
                Debug.Log("[HearMe] No hay personajes en Audience/Characters; se usa el público provisional.");
                var palette = new PrimitivePalette();
                foreach (Vector3 seat in SelectSeats(seats, random, PrimitiveOccupancyFront, PrimitiveOccupancyBack))
                {
                    members.Add(CreatePrimitivePerson($"Person{members.Count + 1:00}", group, seat, palette, random));
                }
            }

            var audience = group.gameObject.AddComponent<AudienceController>();
            var serialized = new SerializedObject(audience);
            SerializedProperty array = serialized.FindProperty("members");
            array.arraySize = members.Count;
            for (int i = 0; i < members.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = members[i];
            }

            serialized.FindProperty("lookTarget").objectReferenceValue = lookTarget;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return audience;
        }

        private static List<GameObject> LoadCharacters()
        {
            string[] paths = AssetDatabase.FindAssets("t:Model", new[] { CharactersFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p)
                .ToArray();

            // Reimporta las texturas con las reglas actuales (mapas normales, 1024 px).
            if (AssetDatabase.IsValidFolder(HearMeCharacterSetup.TexturesFolder))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { HearMeCharacterSetup.TexturesFolder }))
                {
                    string texturePath = AssetDatabase.GUIDToAssetPath(guid);
                    var textureImporter = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                    if (textureImporter != null && textureImporter.maxTextureSize != 1024)
                    {
                        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
                    }
                }
            }

            foreach (string path in paths)
            {
                HearMeCharacterSetup.Prepare(path);
            }

            AssetDatabase.SaveAssets();

            return paths
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(go => go != null && go.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                .ToList();
        }

        /// <summary>Elige asientos ocupados: más ocupación cerca del escenario.</summary>
        private static IEnumerable<Vector3> SelectSeats(List<Vector3> seats, System.Random random, float front, float back)
        {
            float minZ = seats.Min(s => s.z);
            float maxZ = seats.Max(s => s.z);
            foreach (Vector3 seat in seats)
            {
                float t = Mathf.InverseLerp(maxZ, minZ, seat.z);
                if (random.NextDouble() <= Mathf.Lerp(front, back, t))
                {
                    yield return seat;
                }
            }
        }

        // ---------- Personas animadas ----------

        private static AudienceMember CreateAnimatedPerson(string name, Transform parent, Vector3 seat, GameObject model,
            AnimatorController controller, string[] idles, Material phoneMat, System.Random random)
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            person.name = $"{name}_{model.name.Replace("Char_", string.Empty)}";
            float yaw = (float)(random.NextDouble() * 10.0 - 5.0);
            person.transform.SetPositionAndRotation(seat + new Vector3(0f, 0f, 0.02f), Quaternion.Euler(0f, yaw, 0f));
            person.transform.localScale = Vector3.one * HeightScale(model);

            Animator animator = person.GetComponent<Animator>();
            if (animator == null)
            {
                animator = person.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            foreach (SkinnedMeshRenderer skinned in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skinned.shadowCastingMode = ShadowCastingMode.Off;
                skinned.updateWhenOffscreen = false;
            }

            GameObject phone = CreatePhone(person.transform, animator, phoneMat);

            var visual = person.AddComponent<AudienceAnimatedVisual>();
            var serialized = new SerializedObject(visual);
            serialized.FindProperty("animator").objectReferenceValue = animator;
            serialized.FindProperty("phone").objectReferenceValue = phone;
            SerializedProperty idleArray = serialized.FindProperty("idleStates");
            idleArray.arraySize = idles.Length;
            for (int i = 0; i < idles.Length; i++)
            {
                idleArray.GetArrayElementAtIndex(i).stringValue = idles[i];
            }

            serialized.FindProperty("lookAwayState").stringValue = HearMeAudienceAnimatorBuilder.LookAwayState;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return person.AddComponent<AudienceMember>();
        }

        private const float TargetHeight = 1.72f;
        private const float MinPlausibleHeight = 1.2f;
        private const float MaxPlausibleHeight = 2.3f;

        /// <summary>Descarta personajes cuya medida no es la de una persona (escala o geometría extra en el FBX).</summary>
        private static bool HasPlausibleHeight(GameObject model)
        {
            float scale = HeightScale(model);
            float height = TargetHeight / scale;
            bool ok = height >= MinPlausibleHeight && height <= MaxPlausibleHeight;
            if (!ok)
            {
                Debug.LogWarning($"[HearMe] {model.name} se omite del público: mide {height:0.00} m en el archivo.");
            }

            return ok;
        }
        private static readonly Dictionary<GameObject, float> HeightScales = new Dictionary<GameObject, float>();

        /// <summary>
        /// Escala para que el personaje mida ~1.72 m de pie (cada FBX de Mixamo puede venir con otra escala).
        /// </summary>
        private static float HeightScale(GameObject model)
        {
            if (HeightScales.TryGetValue(model, out float cached))
            {
                return cached;
            }

            var probe = (GameObject)PrefabUtility.InstantiatePrefab(model);
            probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            probe.transform.localScale = Vector3.one;
            Renderer[] renderers = probe.GetComponentsInChildren<Renderer>();
            float scale = 1f;
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }

                if (bounds.size.y > 0.01f)
                {
                    scale = Mathf.Clamp(TargetHeight / bounds.size.y, 0.3f, 3f);
                }

                Debug.Log($"[HearMe] Estatura de {model.name}: {bounds.size.y:0.00} m → escala {scale:0.00}.");
            }

            Object.DestroyImmediate(probe);
            HeightScales[model] = scale;
            return scale;
        }

        /// <summary>Celular encendido sujeto a la mano derecha (se activa solo en el estado Celular).</summary>
        private static GameObject CreatePhone(Transform person, Animator animator, Material material)
        {
            Transform hand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand == null)
            {
                hand = person.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "RightHand" || t.name.EndsWith(":RightHand"));
            }

            GameObject phone = HearMePrimitives.Create("Phone", PrimitiveType.Cube, person, Vector3.zero, Vector3.one, material, isStatic: false);
            Transform anchor = hand != null ? hand : person;
            phone.transform.position = anchor.position + person.forward * 0.04f;
            phone.transform.rotation = person.rotation * Quaternion.Euler(-60f, 0f, 0f);
            phone.transform.localScale = Vector3.one;
            phone.transform.SetParent(anchor, true);

            // Tamaño en el mundo de 7 × 13 × 1 cm, sin importar la escala de los huesos.
            Vector3 lossy = anchor.lossyScale;
            phone.transform.localScale = new Vector3(0.07f / lossy.x, 0.13f / lossy.y, 0.01f / lossy.z);
            phone.SetActive(false);
            return phone;
        }

        private static Material PhoneMaterial()
        {
            return HearMeMaterialLibrary.GetEmissive("M_PhoneScreen", Color.white, new Color(0.55f, 0.8f, 1f), 2.5f);
        }

        // ---------- Público provisional (primitivas) ----------

        private sealed class PrimitivePalette
        {
            public readonly Material[] Clothes =
            {
                HearMeMaterialLibrary.Get("M_Audience_Cloth1", new Color32(0x6C, 0x4B, 0xD8, 0xFF), 0.15f),
                HearMeMaterialLibrary.Get("M_Audience_Cloth2", new Color32(0x2E, 0x9C, 0xA8, 0xFF), 0.15f),
                HearMeMaterialLibrary.Get("M_Audience_Cloth3", new Color32(0xD9, 0xDB, 0xE8, 0xFF), 0.15f),
                HearMeMaterialLibrary.Get("M_Audience_Cloth4", new Color32(0x3B, 0x4A, 0x8C, 0xFF), 0.15f),
                HearMeMaterialLibrary.Get("M_Audience_Cloth5", new Color32(0xB8, 0x5C, 0x7A, 0xFF), 0.15f),
                HearMeMaterialLibrary.Get("M_Audience_Cloth6", new Color32(0x2A, 0x2D, 0x3E, 0xFF), 0.15f),
            };

            public readonly Material[] Skins =
            {
                HearMeMaterialLibrary.Get("M_Audience_Skin1", new Color32(0xF1, 0xC9, 0xA5, 0xFF), 0.3f),
                HearMeMaterialLibrary.Get("M_Audience_Skin2", new Color32(0xC6, 0x8E, 0x63, 0xFF), 0.3f),
                HearMeMaterialLibrary.Get("M_Audience_Skin3", new Color32(0x8D, 0x5A, 0x3B, 0xFF), 0.3f),
                HearMeMaterialLibrary.Get("M_Audience_Skin4", new Color32(0x6E, 0x47, 0x30, 0xFF), 0.3f),
            };

            public readonly Material Eyes = HearMeMaterialLibrary.Get("M_Audience_Eyes", new Color32(0x10, 0x12, 0x20, 0xFF), 0.6f);
            public readonly Material Phone = PhoneMaterial();
        }

        private static AudienceMember CreatePrimitivePerson(string name, Transform parent, Vector3 seat, PrimitivePalette palette, System.Random random)
        {
            Material cloth = palette.Clothes[random.Next(palette.Clothes.Length)];
            Material skin = palette.Skins[random.Next(palette.Skins.Length)];
            Transform person = HearMePrimitives.Group(name, parent, seat + new Vector3(0f, 0.45f, 0.02f));

            GameObject body = HearMePrimitives.Create("Body", PrimitiveType.Capsule, person, new Vector3(0f, 0.36f, 0f), new Vector3(0.42f, 0.36f, 0.3f), cloth, isStatic: false);
            Transform head = HearMePrimitives.Group("Head", person, new Vector3(0f, 0.92f, 0.02f));
            HearMePrimitives.Create("Skull", PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * 0.24f, skin, isStatic: false);
            HearMePrimitives.Create("Eyes", PrimitiveType.Cube, head, new Vector3(0f, 0.02f, 0.108f), new Vector3(0.15f, 0.035f, 0.02f), palette.Eyes, isStatic: false);
            GameObject phone = HearMePrimitives.Create("Phone", PrimitiveType.Cube, person, new Vector3(0.02f, 0.5f, 0.24f), new Vector3(0.07f, 0.13f, 0.01f), palette.Phone, new Vector3(-50f, 0f, 0f), isStatic: false);
            phone.SetActive(false);

            var visual = person.gameObject.AddComponent<AudiencePrimitiveVisual>();
            HearMeSceneUtility.Wire(visual, "head", head);
            HearMeSceneUtility.Wire(visual, "body", body.transform);
            HearMeSceneUtility.Wire(visual, "phone", phone);
            return person.gameObject.AddComponent<AudienceMember>();
        }
    }
}
