using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The developer's own wolf and deer (2026-12-05, Tripo meshes without a rig): in Blender each mesh was fitted
    /// to an ithappy pack animal (the dog for the wolf, the deer for the deer), took that animal's skin weights
    /// (Data Transfer, nearest surface, rest pose) and was exported with the pack's skeleton under its own name
    /// (Dog_001_rig / Deer_001_rig) - so the pack's controllers and clips, the quadruped ragdoll and
    /// CreatureAnimator work unchanged. "Build Animal Models (Tripo)": importer settings, URP materials and the
    /// model prefabs Wolf_NAV.prefab / Deer_NAV.prefab (Animator with the pack controller), then Apply Animal
    /// Models (CreatureModelSetup now points at them) and Build Ragdolls.
    /// </summary>
    internal static class AnimalTripoSetup
    {
        internal const string WolfPrefab = "Assets/NAV/Art/Models/Creatures/Wolf/Wolf_NAV.prefab";
        internal const string DeerPrefab = "Assets/NAV/Art/Models/Creatures/Deer/Deer_NAV.prefab";
        private const string Controllers = "Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/";

        [MenuItem("NAV/Creatures/Build Animal Models (Tripo)")]
        private static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Animals (Tripo): stop Play Mode first.");
                return;
            }

            BuildModel("Assets/NAV/Art/Models/Creatures/Wolf/", "Wolf_NAV", "Wolf_Albedo.png", "Dog.controller", WolfPrefab);
            BuildModel("Assets/NAV/Art/Models/Creatures/Deer/", "Deer_NAV", "Deer_Albedo.png", "Deer.controller", DeerPrefab);
            BuildModel("Assets/NAV/Art/Models/Creatures/Boar/", "Boar_NAV", "Boar_Albedo.png", "Dog.controller", BoarPrefab);
            EnsureBoarCreature();
            AssetDatabase.SaveAssets();
            EditorApplication.ExecuteMenuItem("NAV/Creatures/Apply Animal Models");
            EditorApplication.ExecuteMenuItem("NAV/Animation/Build Ragdolls");
            Debug.Log("Animals (Tripo): wolf, deer and boar models built and applied.");
        }

        internal const string BoarPrefab = "Assets/NAV/Art/Models/Creatures/Boar/Boar_NAV.prefab";
        private const string BoarCreaturePrefab = "Assets/NAV/Prefabs/Creatures/WildBoar.prefab";
        private const string BoarDefinition = "Assets/NAV/ScriptableObjects/Creatures/WildBoarCreature.asset";
        private static readonly string[] BoarBiomes = { "ForestBiome", "DenseForestBiome", "BirchGroveBiome" };

        // The wild boar (2026-12-06, developer: "добавить кабана"): a Tripo model on the pack dog's skeleton
        // (ProjectTitle/BlenderScripts/boar_prepare.py + fit_animal.py). Its creature is made once from the wolf's
        // prefab and definition: hostile but peaceful until hit (it charges whoever strikes it), tougher than a
        // wolf, meat x2, hide, a tusk (Fang) at times; it lives in the forests and the birch groves in ones to threes.
        private static void EnsureBoarCreature()
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(BoarDefinition) == null)
            {
                AssetDatabase.CopyAsset("Assets/NAV/ScriptableObjects/Creatures/ForestWolfCreature.asset", BoarDefinition);
            }

            var definition = AssetDatabase.LoadAssetAtPath<NAV.Gameplay.AI.CreatureDefinition>(BoarDefinition);
            var so = new SerializedObject(definition);
            so.FindProperty("_displayName").stringValue = "Wild Boar";
            so.FindProperty("_isHostile").boolValue = true;
            so.FindProperty("_peacefulUntilProvoked").boolValue = true;
            so.FindProperty("_maxHealth").floatValue = 60f;
            so.FindProperty("_attackDamage").floatValue = 16f;
            so.FindProperty("_attackCooldown").floatValue = 1.6f;
            so.FindProperty("_detectionRadius").floatValue = 8f;
            so.FindProperty("_packAlertRadius").floatValue = 10f;
            so.FindProperty("_knockbackDistance").floatValue = 1.2f;
            so.FindProperty("_patrolRadius").floatValue = 12f;
            so.FindProperty("_patrolWaitSeconds").floatValue = 5f;
            SerializedProperty loot = so.FindProperty("_lootDrops");
            loot.ClearArray();
            AddLoot(loot, "Assets/NAV/ScriptableObjects/Items/RawBoarMeat.asset", 2, 1f);
            AddLoot(loot, "Assets/NAV/ScriptableObjects/Items/Hide.asset", 1, 1f);
            AddLoot(loot, "Assets/NAV/ScriptableObjects/Items/Fang.asset", 1, 0.5f);
            AddLoot(loot, "Assets/NAV/ScriptableObjects/Items/Bone.asset", 2, 0.5f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(BoarCreaturePrefab) == null)
            {
                AssetDatabase.CopyAsset("Assets/NAV/Prefabs/Creatures/ForestWolf.prefab", BoarCreaturePrefab);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(BoarCreaturePrefab);
            try
            {
                root.name = "WildBoar";
                var creature = root.GetComponent<NAV.Gameplay.AI.Creature>();
                var cso = new SerializedObject(creature);
                cso.FindProperty("_definition").objectReferenceValue = definition;
                cso.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, BoarCreaturePrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoarCreaturePrefab);
            foreach (string biomeName in BoarBiomes)
            {
                string[] guids = AssetDatabase.FindAssets(biomeName + " t:BiomeDefinition");
                if (guids.Length == 0)
                {
                    continue;
                }

                var biome = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guids[0]));
                var bso = new SerializedObject(biome);
                SerializedProperty spawns = bso.FindProperty("_creatureSpawns");
                bool present = false;
                for (int i = 0; i < spawns.arraySize; i++)
                {
                    present |= spawns.GetArrayElementAtIndex(i).FindPropertyRelative("_prefab").objectReferenceValue == prefab;
                }

                if (!present)
                {
                    spawns.InsertArrayElementAtIndex(spawns.arraySize);
                    SerializedProperty entry = spawns.GetArrayElementAtIndex(spawns.arraySize - 1);
                    entry.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
                    entry.FindPropertyRelative("_count").intValue = 2;
                    entry.FindPropertyRelative("_nightCount").intValue = 2;
                    entry.FindPropertyRelative("_groupSize").vector2IntValue = new Vector2Int(1, 3);
                    entry.FindPropertyRelative("_respawnSeconds").floatValue = 180f;
                    bso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(biome);
                }
            }
        }

        private static void AddLoot(SerializedProperty loot, string itemPath, int amount, float chance)
        {
            loot.InsertArrayElementAtIndex(loot.arraySize);
            SerializedProperty drop = loot.GetArrayElementAtIndex(loot.arraySize - 1);
            drop.FindPropertyRelative("_item").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(itemPath);
            drop.FindPropertyRelative("_amount").intValue = amount;
            drop.FindPropertyRelative("_chance").floatValue = chance;
        }

        // 2026-12-06 (developer: "у оленя и волка поломана анимация"): the pack clips key every bone's position,
        // forcing the pack animal's proportions onto our meshes (whose joints now sit in their own legs -
        // ProjectTitle/BlenderScripts/fit_animal.py). Our copies keep the rotations, the scales and only the rig
        // and Root positions; the pack controller runs them through an override.
        private static AnimatorOverrideController OwnController(string folder, string name, string packControllerPath)
        {
            var pack = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(packControllerPath);
            string clipFolder = folder + "Clips";
            if (!AssetDatabase.IsValidFolder(clipFolder))
            {
                AssetDatabase.CreateFolder(folder.TrimEnd('/'), "Clips");
            }

            string path = folder + name + ".overrideController";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (controller == null)
            {
                controller = new AnimatorOverrideController(pack);
                AssetDatabase.CreateAsset(controller, path);
            }

            controller.runtimeAnimatorController = pack;
            var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            controller.GetOverrides(overrides);
            for (int i = 0; i < overrides.Count; i++)
            {
                overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, RotationsOnly(overrides[i].Key, clipFolder));
            }

            controller.ApplyOverrides(overrides);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip RotationsOnly(AnimationClip source, string clipFolder)
        {
            string path = $"{clipFolder}/{source.name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            clip.frameRate = source.frameRate;
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                string bone = binding.path.Substring(binding.path.LastIndexOf('/') + 1);
                bool keepPosition = bone == "Root" || !binding.path.Contains("/");
                if (binding.propertyName.StartsWith("m_LocalPosition") && !keepPosition)
                {
                    continue;
                }

                AnimationUtility.SetEditorCurve(clip, binding, AnimationUtility.GetEditorCurve(source, binding));
            }

            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(source));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void BuildModel(string folder, string name, string albedo, string controller, string prefabPath)
        {
            string fbx = folder + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            string materialPath = folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + albedo));
            material.SetFloat("_Smoothness", 0.15f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            try
            {
                foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    renderer.sharedMaterial = material;
                }

                var animator = instance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = instance.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = OwnController(folder, name, Controllers + controller);
                animator.applyRootMotion = false;
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = name;
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
