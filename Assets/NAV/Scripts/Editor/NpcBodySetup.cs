using System.Collections.Generic;
using NAV.Gameplay.Npc;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The developer's resident bodies (2026-12-18, Tripo models with a Mixamo skeleton, 1 m tall,
    /// T-pose) - NAV > Npc > Build Npc Bodies:
    /// <list type="bullet">
    /// <item>Art/Models/Npc/&lt;Body&gt;/Npc_&lt;Body&gt;.fbx: Humanoid from this model, scaled to Height (men 1.78 m,
    /// women 1.68 m - measured from the feet to HeadTop_End after a first import), no imported
    /// materials; the 4K base map read at 2048;</item>
    /// <item>Npc_&lt;Body&gt;_Body.mat (URP Lit, the base map, matte);</item>
    /// <item>Prefabs/Npc/Npc_&lt;Body&gt;.prefab - built like NpcBase (NpcSetup.BuildPrefab: the residents'
    /// animator controller with the Kevin Iglesias clips, ragdoll, speech line, quest mark);</item>
    /// <item>the definitions' Bodies: Herbalist (woman), Woodcutter (man, woman), Hunter (man, woman),
    /// Carpenter (man), Villager (all six) - new definitions copy the Villager; all listed in the open
    /// scene's NpcManager.</item>
    /// </list>
    /// Run NAV > Npc > Build Npc Base first (the controller). Re-run to rebuild in place; save the scene.
    /// </summary>
    internal static class NpcBodySetup
    {
        private const string ModelFolder = "Assets/NAV/Art/Models/Npc";
        private const string PrefabFolder = "Assets/NAV/Prefabs/Npc";
        private const string DefinitionFolder = "Assets/NAV/ScriptableObjects/Npc";
        private const float ManHeight = 1.78f;
        private const float WomanHeight = 1.68f;

        private sealed class BodySpec
        {
            public string Name;
            public bool Female;
            public string DisplayName;
            public string Trade;
        }

        private static readonly BodySpec[] Bodies =
        {
            new() { Name = "HerbalistF", Female = true, DisplayName = "Herbalist", Trade = "Herbalist" },
            new() { Name = "WoodcutterM", Female = false, DisplayName = "Woodcutter", Trade = "Woodcutter" },
            new() { Name = "WoodcutterF", Female = true, DisplayName = "Woodcutter (woman)", Trade = "Woodcutter" },
            new() { Name = "HunterM", Female = false, DisplayName = "Hunter", Trade = "Hunter" },
            new() { Name = "HunterF", Female = true, DisplayName = "Huntress", Trade = "Hunter" },
            new() { Name = "CarpenterM", Female = false, DisplayName = "Carpenter", Trade = "Carpenter" },
        };

        [MenuItem("NAV/Npc/Build Npc Bodies")]
        private static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("NpcBodySetup: exit Play Mode first.");
                return;
            }

            AnimatorController controller = NpcSetup.LoadController();
            if (controller == null)
            {
                Debug.LogError("NpcBodySetup: no residents' animator controller - run NAV > Npc > Build Npc Base first.");
                return;
            }

            NpcSetup.EnableIkPass(controller);
            var built = new Dictionary<string, GameObject>();
            foreach (BodySpec spec in Bodies)
            {
                GameObject prefab = BuildBody(spec, controller);
                if (prefab != null)
                {
                    built[spec.Name] = prefab;
                }
            }

            var definitions = new List<NpcDefinition>();
            foreach (string trade in new[] { "Herbalist", "Woodcutter", "Hunter", "Carpenter" })
            {
                NpcDefinition definition = GetOrCreateDefinition(trade);
                SetBodies(definition, built, spec => spec.Trade == trade);
                definitions.Add(definition);
            }

            NpcDefinition villager = AssetDatabase.LoadAssetAtPath<NpcDefinition>(DefinitionFolder + "/Villager.asset");
            if (villager != null)
            {
                // The test resident: any of the six, always called "Villager".
                SetBodies(villager, built, _ => true, keepNames: false);
                definitions.Add(villager);
            }

            AssetDatabase.SaveAssets();
            string scene = AddToScene(definitions);
            Debug.Log($"NpcBodySetup: {built.Count}/{Bodies.Length} bodies built; definitions Herbalist, Woodcutter, Hunter, Carpenter, Villager updated; {scene}. Save the scene.");
        }

        private static GameObject BuildBody(BodySpec spec, AnimatorController controller)
        {
            string folder = $"{ModelFolder}/{spec.Name}";
            string fbxPath = $"{folder}/Npc_{spec.Name}.fbx";
            string texturePath = $"{folder}/Npc_{spec.Name}_BaseMap.png";
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter importer)
            {
                Debug.LogError($"NpcBodySetup: {fbxPath} not found.");
                return null;
            }

            if (AssetImporter.GetAtPath(texturePath) is TextureImporter textureImporter && textureImporter.maxTextureSize != 2048)
            {
                textureImporter.maxTextureSize = 2048;
                textureImporter.sRGBTexture = true;
                textureImporter.SaveAndReimport();
            }

            // A fresh Humanoid mapping every run: the bone map kept in the meta from an earlier file
            // (another hierarchy - the first Tripo export) makes the avatar invalid. Generic first clears it.
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.humanDescription = new HumanDescription
            {
                // Unity's own defaults for a new avatar (a bare struct would be all zeros).
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false,
            };
            importer.SaveAndReimport();

            // First at scale 1 to measure, then to the wanted height.
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.useFileScale = true;
            importer.globalScale = 1f;
            importer.SaveAndReimport();

            float height = MeasureHeight(fbxPath);
            if (height <= 0.01f)
            {
                Debug.LogError($"NpcBodySetup: {fbxPath} - can't measure the body (no HeadTop_End bone?).");
                return null;
            }

            float wanted = spec.Female ? WomanHeight : ManHeight;
            importer.globalScale = wanted / height;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Animator animator = model.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogError($"NpcBodySetup: {fbxPath} did not become a Humanoid (check the Rig tab's mapping).");
                return null;
            }

            Material material = GetOrCreateMaterial($"{folder}/Npc_{spec.Name}_Body.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            GameObject prefab = NpcSetup.BuildPrefab(controller, model, $"{PrefabFolder}/Npc_{spec.Name}.prefab", material);
            Debug.Log($"NpcBodySetup: {spec.Name} - {height:0.00} m in the file, scale {importer.globalScale:0.###} -> {wanted} m.", prefab);
            return prefab;
        }

        private static float MeasureHeight(string fbxPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject instance = Object.Instantiate(model);
            try
            {
                float top = float.MinValue;
                float bottom = float.MaxValue;
                foreach (Transform bone in instance.GetComponentsInChildren<Transform>())
                {
                    if (bone.name.EndsWith("HeadTop_End"))
                    {
                        top = bone.position.y;
                    }

                    if (bone.name.EndsWith("Toe_End") || bone.name.EndsWith("Foot"))
                    {
                        bottom = Mathf.Min(bottom, bone.position.y);
                    }
                }

                // The soles are a little under the foot/toe joints - and the root sits on the floor.
                bottom = Mathf.Min(bottom, instance.transform.position.y);
                return top > float.MinValue ? top - bottom : 0f;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static Material GetOrCreateMaterial(string path, Texture2D baseMap)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.15f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static NpcDefinition GetOrCreateDefinition(string trade)
        {
            string path = $"{DefinitionFolder}/{trade}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (definition == null)
            {
                var villager = AssetDatabase.LoadAssetAtPath<NpcDefinition>(DefinitionFolder + "/Villager.asset");
                definition = villager != null ? Object.Instantiate(villager) : ScriptableObject.CreateInstance<NpcDefinition>();
                AssetDatabase.CreateAsset(definition, path);
                var serialized = new SerializedObject(definition);
                serialized.FindProperty("_id").stringValue = trade;
                serialized.FindProperty("_displayName").stringValue = trade;
                serialized.FindProperty("_dialogue").objectReferenceValue = null; // their own dialogue comes with their meeting
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return definition;
        }

        private static void SetBodies(NpcDefinition definition, Dictionary<string, GameObject> built, System.Func<BodySpec, bool> include, bool keepNames = true)
        {
            var serialized = new SerializedObject(definition);
            SerializedProperty list = serialized.FindProperty("_bodies");
            list.ClearArray();
            foreach (BodySpec spec in Bodies)
            {
                if (!include(spec) || !built.TryGetValue(spec.Name, out GameObject prefab))
                {
                    continue;
                }

                list.arraySize++;
                SerializedProperty body = list.GetArrayElementAtIndex(list.arraySize - 1);
                body.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
                body.FindPropertyRelative("Female").boolValue = spec.Female;
                body.FindPropertyRelative("DisplayName").stringValue = keepNames ? spec.DisplayName : string.Empty;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static string AddToScene(List<NpcDefinition> definitions)
        {
            NpcManager manager = Object.FindAnyObjectByType<NpcManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                return "no NpcManager in the open scene - definitions not listed there";
            }

            var serialized = new SerializedObject(manager);
            SerializedProperty list = serialized.FindProperty("_definitions");
            foreach (NpcDefinition definition in definitions)
            {
                bool has = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    has |= list.GetArrayElementAtIndex(i).objectReferenceValue == definition;
                }

                if (!has)
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = definition;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            return $"listed in '{manager.name}' (NpcManager)";
        }
    }
}
