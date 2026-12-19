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

            var dummy = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefabPath);
            if (dummy == null)
            {
                Debug.LogError($"NpcSetup: {ModelPrefabPath} not found.");
                return;
            }

            GameObject prefab = BuildPrefab(controller, dummy, PrefabPath, null);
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

        /// <summary>IK Pass on the base layer - FootGrounding puts the feet on the ground in OnAnimatorIK.</summary>
        internal static void EnableIkPass(AnimatorController controller)
        {
            AnimatorControllerLayer[] layers = controller.layers;
            if (!layers[0].iKPass)
            {
                layers[0].iKPass = true;
                controller.layers = layers;
                EditorUtility.SetDirty(controller);
            }
        }

        /// <summary>The residents' controller (built by Build Npc Base).</summary>
        internal static AnimatorController LoadController() => AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

        private static AnimatorController BuildController()
        {
            AnimationClip idle = Clip("HumanM@Idle01");
            AnimationClip walk = Clip("HumanM@Walk01_Forward");
            AnimationClip run = Clip("HumanM@Run01_Forward");
            AnimationClip talk = Clip("HumanM@Talk01");
            // Work: hammering from the developer's Human Crafting Animations FREE (2026-12-15); the 2H swing
            // stays as the fallback. Per-job clips (Gathering, Mining, Fishing, Farming) - VILLAGE_PLAN V6.
            AnimationClip work = Clip("HumanM@HammeringGround01_R - Loop") ?? Clip("HumanM@Attack2H01");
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

            EnsureLying(controller);
            NpcToolsSetup.AddWorkStates(controller); // the trades' own work clips (2026-12-19)
            EnableIkPass(controller);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---- Lying (2026-12-15, V4 check: the standing idle played on a body turned on its back -
        // knees bent up in the air) ----

        private const string LieClipPath = ControllerFolder + "/Npc_Lie.anim";

        [MenuItem("NAV/Npc/Add Lying Pose")]
        private static void AddLyingPose()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("NpcSetup: exit Play Mode first.");
                return;
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError("NpcSetup: no controller - run NAV > Npc > Build Npc Base.");
                return;
            }

            EnsureLying(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"NpcSetup: lying pose ({LieClipPath}) in {ControllerPath}.");
        }

        /// <summary>A "Lying" bool and state playing a still pose made of humanoid muscles: straight
        /// spine and legs, arms along the body, head level - NpcAnimator turns the body flat on its back.
        /// Added in place (parameter/state kept if already there).</summary>
        private static void EnsureLying(AnimatorController controller)
        {
            AnimationClip clip = LieClip();
            bool hasParameter = false;
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                hasParameter |= parameter.name == "Lying";
            }

            if (!hasParameter)
            {
                controller.AddParameter("Lying", AnimatorControllerParameterType.Bool);
            }

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState lying = null;
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name == "Lying")
                {
                    lying = child.state;
                }
            }

            if (lying == null)
            {
                lying = machine.AddState("Lying");
                AnimatorStateTransition enter = machine.AddAnyStateTransition(lying);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, "Lying");
                AnimatorStateTransition leave = lying.AddTransition(machine.defaultState);
                leave.hasExitTime = false;
                leave.duration = 0.2f;
                leave.AddCondition(AnimatorConditionMode.IfNot, 0f, "Lying");
            }

            lying.motion = clip;
        }

        private static AnimationClip LieClip()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(LieClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "Npc_Lie" };
                AssetDatabase.CreateAsset(clip, LieClipPath);
            }

            clip.ClearCurves();
            // Every muscle at its middle (straight), then the few that differ from a flat, relaxed body.
            var pose = new System.Collections.Generic.Dictionary<string, float>();
            foreach (string muscle in HumanTrait.MuscleName)
            {
                pose[muscle] = 0f;
            }

            foreach (string side in new[] { "Left", "Right" })
            {
                pose[side + " Arm Down-Up"] = -0.6f;          // arms along the body
                pose[side + " Arm Front-Back"] = 0.1f;
                pose[side + " Forearm Stretch"] = 0.9f;       // elbows almost straight
                pose[side + " Upper Leg Front-Back"] = 0.53f; // legs straight along the body (0 lifts them ~24 deg; + lowers)
                pose[side + " Upper Leg In-Out"] = -0.05f;
                pose[side + " Lower Leg Stretch"] = 1f;       // knees straight
                pose[side + " Foot Up-Down"] = 0.1f;
            }

            foreach (KeyValuePair<string, float> muscle in pose)
            {
                clip.SetCurve(string.Empty, typeof(Animator), muscle.Key, AnimationCurve.Constant(0f, 1f, muscle.Value));
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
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

        /// <summary>A resident prefab around a Humanoid body (the dummy, or one of the developer's
        /// bodies - NpcBodySetup): the components, the animator controller, the ragdoll, the speech
        /// line and the quest mark. Material (optional) replaces the body's materials.</summary>
        internal static GameObject BuildPrefab(AnimatorController controller, GameObject modelAsset, string prefabPath, Material material)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                var animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                if (material != null)
                {
                    foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        var materials = new Material[renderer.sharedMaterials.Length];
                        for (int i = 0; i < materials.Length; i++)
                        {
                            materials[i] = material;
                        }

                        renderer.sharedMaterials = materials;
                    }
                }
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

                // Feet on the slope (the player's foot IK; the controller's base layer has IK Pass on).
                if (animator.avatar != null && animator.avatar.isHuman)
                {
                    var feet = model.AddComponent<FootGrounding>();
                    var feetSerialized = new SerializedObject(feet);
                    feetSerialized.FindProperty("_owner").objectReferenceValue = root.transform;
                    feetSerialized.ApplyModifiedPropertiesWithoutUndo();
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

                // "!" / "?" over the head (V5) - same font and shader as the speech line.
                var marker = root.AddComponent<NpcQuestMarker>();
                var markerSerialized = new SerializedObject(marker);
                markerSerialized.FindProperty("_font").objectReferenceValue = bubbleSerialized.FindProperty("_font").objectReferenceValue;
                markerSerialized.FindProperty("_textShader").objectReferenceValue = bubbleSerialized.FindProperty("_textShader").objectReferenceValue;
                markerSerialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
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
