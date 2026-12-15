using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using NAV.Core.Save;
using NAV.Gameplay.Npc;
using NAV.Presentation.Animation;
using NAV.Presentation.Npc;

namespace NAV.Editor
{
    /// <summary>
    /// Builds the village resident base (VILLAGE_PLAN V4) - NAV > Npc > Build Npc Base:
    ///  - Animations/Npc/NpcAnimatorController: a Speed blend (idle - walk - run, Kevin Iglesias
    ///    Humanoid clips), Working (the two-handed swing looping - a placeholder until the jobs'
    ///    clips) and Talking (Talk01 looping);
    ///  - Prefabs/Npc/NpcBase: the root (NavMeshAgent, capsule, kinematic rigidbody, NpcActor,
    ///    NpcLocomotion, NpcBrain, NpcInteractable, NpcAnimator, NpcSpeechBubble) and a "Model" child -
    ///    the red Human Character Dummy (the player's old body; a placeholder, the developer swaps
    ///    the models later) with its Ragdoll (RagdollSetup.FitHumanoid);
    ///  - ScriptableObjects/Npc/Villager (a test resident "Житель");
    ///  - in the open scene a "Residents" object (NpcManager) wired to the SaveManager.
    /// Re-run to rebuild in place. Save the scene afterwards.
    /// </summary>
    internal static class NpcSetup
    {
        private const string ModelPrefabPath = "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Red.prefab";
        private const string ControllerFolder = "Assets/NAV/Animations/Npc";
        private const string ControllerPath = ControllerFolder + "/NpcAnimatorController.controller";
        private const string PrefabFolder = "Assets/NAV/Prefabs/Npc";
        private const string PrefabPath = PrefabFolder + "/NpcBase.prefab";
        private const string DefinitionFolder = "Assets/NAV/ScriptableObjects/Npc";
        private const string VillagerPath = DefinitionFolder + "/Villager.asset";
        private const string GravestonePath = "Assets/NAV/Prefabs/Player/Gravestone.prefab";
        private const float BodyMass = 70f;

        [MenuItem("NAV/Npc/Build Npc Base")]
        private static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("NpcSetup: exit Play Mode first.");
                return;
            }

            EnsureFolder(ControllerFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(DefinitionFolder);

            AnimatorController controller = BuildController();
            if (controller == null)
            {
                return;
            }

            GameObject prefab = BuildPrefab(controller);
            if (prefab == null)
            {
                return;
            }

            var villager = AssetDatabase.LoadAssetAtPath<NpcDefinition>(VillagerPath);
            if (villager == null)
            {
                villager = ScriptableObject.CreateInstance<NpcDefinition>();
                AssetDatabase.CreateAsset(villager, VillagerPath);
            }

            var serialized = new SerializedObject(villager);
            serialized.FindProperty("_id").stringValue = "Villager";
            serialized.FindProperty("_displayName").stringValue = "Villager";
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(villager);

            string sceneNote = SetUpScene(villager);
            AssetDatabase.SaveAssets();
            Debug.Log($"NpcSetup: {ControllerPath}, {PrefabPath}, {VillagerPath}; {sceneNote}. Save the scene.");
        }

        // ---- Animator ----

        private static AnimatorController BuildController()
        {
            AnimationClip idle = Clip("HumanM@Idle01");
            AnimationClip walk = Clip("HumanM@Walk01_Forward");
            AnimationClip run = Clip("HumanM@Run01_Forward");
            AnimationClip talk = Clip("HumanM@Talk01");
            AnimationClip work = Clip("HumanM@Attack2H01");
            if (idle == null || walk == null || run == null || talk == null || work == null)
            {
                Debug.LogError("NpcSetup: a Kevin Iglesias clip is missing - controller not built.");
                return null;
            }

            // Cleared in place, never deleted and recreated (prefabs would lose it - see the
            // project's editor-script notes).
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            while (controller.parameters.Length > 0)
            {
                controller.RemoveParameter(0);
            }

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Working", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Talking", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states)
            {
                machine.RemoveState(child.state);
            }

            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
            {
                if (sub is BlendTree)
                {
                    Object.DestroyImmediate(sub, true);
                }
            }

            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 0.38f);
            tree.AddChild(run, 1f);
            machine.defaultState = locomotion;

            AnimatorState working = machine.AddState("Working");
            working.motion = work;
            AnimatorState talking = machine.AddState("Talking");
            talking.motion = talk;

            Link(locomotion, working, "Working", true);
            Link(working, locomotion, "Working", false);
            Link(locomotion, talking, "Talking", true);
            Link(talking, locomotion, "Talking", false);

            // The pack's swing and talk clips don't loop - each plays again from its end.
            foreach (AnimatorState looped in new[] { working, talking })
            {
                AnimatorStateTransition again = looped.AddTransition(looped);
                again.hasExitTime = true;
                again.exitTime = 1f;
                again.duration = 0.15f;
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void Link(AnimatorState from, AnimatorState to, string parameter, bool value)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.2f;
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
        }

        private static AnimationClip Clip(string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Model"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != fileName)
                {
                    continue;
                }

                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview"))
                    {
                        return clip;
                    }
                }
            }

            return null;
        }

        // ---- Prefab ----

        private static GameObject BuildPrefab(AnimatorController controller)
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefabPath);
            if (modelAsset == null)
            {
                Debug.LogError($"NpcSetup: {ModelPrefabPath} not found.");
                return null;
            }

            var root = new GameObject("NpcBase");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                var animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = 0.35f;
                agent.height = 1.8f;
                agent.speed = 1.6f;
                agent.angularSpeed = 540f;
                agent.acceleration = 12f;
                agent.stoppingDistance = 0.4f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;

                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.9f, 0f);
                capsule.height = 1.8f;
                capsule.radius = 0.3f;

                // Kinematic, so creatures' detection triggers see the resident.
                var body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;

                root.AddComponent<NpcActor>();
                root.AddComponent<NpcLocomotion>();
                root.AddComponent<NpcBrain>();
                root.AddComponent<NpcInteractable>();

                var ragdoll = model.AddComponent<Ragdoll>();
                List<RagdollPart> parts = RagdollSetup.FitHumanoid(modelAsset, model.transform, BodyMass, "village resident");
                if (parts == null)
                {
                    Object.DestroyImmediate(ragdoll);
                    ragdoll = null;
                }
                else
                {
                    ragdoll.EditorConfigure(animator, parts, new Behaviour[0], new Collider[] { capsule }, RagdollSetup.SharedFleshMaterial());
                }

                var npcAnimator = root.AddComponent<NpcAnimator>();
                var animatorSerialized = new SerializedObject(npcAnimator);
                animatorSerialized.FindProperty("_animator").objectReferenceValue = animator;
                animatorSerialized.FindProperty("_ragdoll").objectReferenceValue = ragdoll;
                animatorSerialized.ApplyModifiedPropertiesWithoutUndo();

                var bubble = root.AddComponent<NpcSpeechBubble>();
                var bubbleSerialized = new SerializedObject(bubble);
                var gravestone = AssetDatabase.LoadAssetAtPath<GameObject>(GravestonePath);
                var label = gravestone != null ? gravestone.GetComponent<NAV.Presentation.Character.GravestoneNameLabel>() : null;
                if (label != null)
                {
                    var labelSerialized = new SerializedObject(label);
                    bubbleSerialized.FindProperty("_font").objectReferenceValue = labelSerialized.FindProperty("_font").objectReferenceValue;
                    bubbleSerialized.FindProperty("_textShader").objectReferenceValue = labelSerialized.FindProperty("_textShader").objectReferenceValue;
                }
                else
                {
                    Debug.LogWarning("NpcSetup: no GravestoneNameLabel to copy the font and text shader from - the speech bubble is off.");
                }

                bubbleSerialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---- Scene ----

        private static string SetUpScene(NpcDefinition villager)
        {
            SaveManager saveManager = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            if (saveManager == null)
            {
                return "no world (SaveManager) in the open scene - scene not set up";
            }

            NpcManager manager = Object.FindAnyObjectByType<NpcManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                var go = new GameObject("Residents");
                Undo.RegisterCreatedObjectUndo(go, "Residents");
                manager = go.AddComponent<NpcManager>();
            }

            var serialized = new SerializedObject(manager);
            SerializedProperty list = serialized.FindProperty("_definitions");
            bool has = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                has |= list.GetArrayElementAtIndex(i).objectReferenceValue == villager;
            }

            if (!has)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = villager;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            var saveSerialized = new SerializedObject(saveManager);
            saveSerialized.FindProperty("_npcs").objectReferenceValue = manager;
            saveSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            return $"'{manager.name}' (NpcManager) wired to the SaveManager";
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
