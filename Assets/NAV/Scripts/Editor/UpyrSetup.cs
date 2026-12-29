using System.Collections.Generic;
using System.IO;
using System.Linq;
using NAV.Gameplay.AI;
using NAV.Gameplay.Demo;
using NAV.Gameplay.Items;
using NAV.Presentation.Animation;
using NAV.Presentation.Audio;
using NAV.Presentation.Combat;
using NAV.World.Biomes;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Editor
{
    /// <summary>
    /// The upyr on a stand-in body (CREATURES_LORE_PLAN step L5, 2026-12-29) - NAV > Creatures > Set Up Upyr:
    /// UpyrCreature.asset (numbers), Upyr.controller (the Leshy's Mixamo mutant clips), Upyr.prefab (the
    /// villager Carpenter's body, dead grey, glowing eyes, ragdoll), the night entries of four biomes, and the
    /// demo's list of locked creatures. Its own model and clips come with L6: change Body and the clips here.
    /// Re-running keeps the definition as edited in the Inspector (numbers are written only when it is new) and
    /// the biome entries that are there already.
    /// </summary>
    internal static class UpyrSetup
    {
        private const string Body = "Assets/NAV/Art/Models/Npc/CarpenterM/Npc_CarpenterM.fbx";
        private const string BodyTexture = "Assets/NAV/Art/Models/Npc/CarpenterM/Npc_CarpenterM_BaseMap.png";
        private const string Clips = "Assets/NAV/Art/Models/Characters/Leshy/Animations/Mutant/Mutant_";
        private const string DefinitionPath = "Assets/NAV/ScriptableObjects/Creatures/UpyrCreature.asset";
        private const string PrefabPath = "Assets/NAV/Prefabs/Creatures/Upyr.prefab";
        private const string ControllerPath = "Assets/NAV/Animations/Creatures/Upyr.controller";
        private const string MaterialFolder = "Assets/NAV/Materials/Creatures";
        private const string Biomes = "Assets/NAV/ScriptableObjects/Biomes/";
        private const float Mass = 65f;

        // When the blow lands in each clip (s), seen in the clips.
        private const float SwipeHit = 1.42f;
        private const float PunchHit = 0.7f;

        [MenuItem("NAV/Creatures/Set Up Upyr")]
        internal static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("UpyrSetup: exit Play Mode first.");
                return;
            }

            CreatureDefinition definition = Definition();
            AnimatorController controller = Controller();
            GameObject prefab = Prefab(definition, controller);
            if (prefab == null)
            {
                return;
            }

            // Night count, nearest and farthest (m) it comes out of the ground.
            Spawn("PlainsBiome", prefab, 1);
            Spawn("BirchGroveBiome", prefab, 1);
            Spawn("ForestBiome", prefab, 2);
            Spawn("DenseForestBiome", prefab, 3);
            LockInDemo(definition);
            AddToConsole(prefab);
            AssetDatabase.SaveAssets();
            // Without this the prefab kept an import from before its animator controller existed (a T-pose in the game).
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("UpyrSetup: done.", prefab);
        }

        private static CreatureDefinition Definition()
        {
            var definition = AssetDatabase.LoadAssetAtPath<CreatureDefinition>(DefinitionPath);
            if (definition != null && new SerializedObject(definition).FindProperty("_nightOnly").boolValue)
            {
                return definition; // filled in already
            }

            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<CreatureDefinition>();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }

            var s = new SerializedObject(definition);
            s.FindProperty("_displayName").stringValue = "Upyr";
            s.FindProperty("_isHostile").boolValue = true;
            s.FindProperty("_isUnclean").boolValue = true;
            s.FindProperty("_surface").intValue = (int)NAV.Gameplay.Combat.HitSurface.Flesh;
            s.FindProperty("_maxHealth").floatValue = 45f;
            // A shuffle; hunting it hurries, but anyone who runs gets away.
            s.FindProperty("_moveSpeed").floatValue = 0.9f;
            s.FindProperty("_chaseSpeedMultiplier").floatValue = 2.3f;
            s.FindProperty("_turnSpeed").floatValue = 200f;
            s.FindProperty("_detectionRadius").floatValue = 11f;
            s.FindProperty("_viewAngle").floatValue = 160f;
            s.FindProperty("_alwaysNoticeDistance").floatValue = 3f;
            s.FindProperty("_eyeHeight").floatValue = 1.6f;
            s.FindProperty("_packAlertRadius").floatValue = 12f;
            s.FindProperty("_hearing").floatValue = 1.5f;
            s.FindProperty("_fireDistance").floatValue = 0f;
            s.FindProperty("_faction").intValue = (int)CreatureFaction.Unclean;
            s.FindProperty("_hunts").intValue = (int)CreatureFaction.None;
            s.FindProperty("_buildingDamage").floatValue = 0.6f;
            s.FindProperty("_nightOnly").boolValue = true;
            s.FindProperty("_riseSeconds").floatValue = 2.4f;
            s.FindProperty("_forgetSeconds").floatValue = 18f;
            // The plain attack: a slow swing of the arm, easy to parry.
            s.FindProperty("_attackDamage").floatValue = 10f;
            s.FindProperty("_attackDamageType").intValue = (int)NAV.Gameplay.Stats.DamageType.Blunt;
            s.FindProperty("_attackRange").floatValue = 1.8f;
            s.FindProperty("_attackCooldown").floatValue = 2.2f;
            s.FindProperty("_attackWindupSeconds").floatValue = 0.95f;
            s.FindProperty("_attackExtraReach").floatValue = 0.25f;
            s.FindProperty("_attackArc").floatValue = 80f;
            s.FindProperty("_attackRecoverySeconds").floatValue = 0.7f;
            s.FindProperty("_attackPauseSeconds").floatValue = 0.4f;
            SerializedProperty more = s.FindProperty("_moreAttacks");
            more.arraySize = 1;
            SerializedProperty bite = more.GetArrayElementAtIndex(0);
            Set(bite, "_name", "Blood Bite");
            Set(bite, "_minDistance", 0f);
            Set(bite, "_maxDistance", 1.8f);
            Set(bite, "_cooldown", 9f);
            Set(bite, "_weight", 0.5f);
            Set(bite, "_windupSeconds", 0.8f);
            Set(bite, "_trackingShare", 0.6f);
            Set(bite, "_recoverySeconds", 0.8f);
            Set(bite, "_damage", 14f);
            bite.FindPropertyRelative("_damageType").intValue = (int)NAV.Gameplay.Stats.DamageType.Pierce;
            bite.FindPropertyRelative("_healthShare").vector2Value = new Vector2(0f, 1f);
            Set(bite, "_reach", 1.95f);
            Set(bite, "_arc", 60f);
            Set(bite, "_poisonDamage", 0f);
            Set(bite, "_healShare", 1f);
            Set(bite, "_windupDepth", 1f);
            Set(bite, "_leapSeconds", 0f);
            // Dead flesh: arrows and spears go through it, axes and hammers don't.
            s.FindProperty("_slashTaken").floatValue = 1.1f;
            s.FindProperty("_pierceTaken").floatValue = 0.7f;
            s.FindProperty("_bluntTaken").floatValue = 1.25f;
            s.FindProperty("_patrolRadius").floatValue = 10f;
            s.FindProperty("_patrolWaitSeconds").floatValue = 5f;
            s.FindProperty("_searchWaitSeconds").floatValue = 6f;
            SerializedProperty loot = s.FindProperty("_lootDrops");
            loot.arraySize = 1;
            SerializedProperty bone = loot.GetArrayElementAtIndex(0);
            bone.FindPropertyRelative("_item").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/NAV/ScriptableObjects/Items/Bone.asset");
            bone.FindPropertyRelative("_amount").intValue = 1;
            bone.FindPropertyRelative("_chance").floatValue = 1f;
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static void Set(SerializedProperty owner, string name, float value) => owner.FindPropertyRelative(name).floatValue = value;

        private static void Set(SerializedProperty owner, string name, string value) => owner.FindPropertyRelative(name).stringValue = value;

        private static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath(Clips + name + ".fbx")
            .OfType<AnimationClip>().First(clip => !clip.name.StartsWith("__preview"));

        private static AnimatorController Controller()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller != null)
            {
                return controller;
            }

            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Vert", AnimatorControllerParameterType.Float);
            controller.AddParameter("State", AnimatorControllerParameterType.Float);
            AnimatorState walk = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree);
            tree.blendParameter = "Vert";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walking"), 1f);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.defaultState = walk;
            AddAttack(machine, walk, "Swipe", Clip("Swiping"));
            AddAttack(machine, walk, "Bite", Clip("Punch"));
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddAttack(AnimatorStateMachine machine, AnimatorState back, string name, AnimationClip clip)
        {
            AnimatorState state = machine.AddState(name);
            state.motion = clip;
            AnimatorStateTransition transition = state.AddTransition(back);
            transition.hasExitTime = true;
            transition.exitTime = 0.75f;
            transition.duration = 0.25f;
        }

        private static Material Material(string name, System.Action<Material> fill)
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            fill(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject Prefab(CreatureDefinition definition, AnimatorController controller)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Body);
            Material skin = Material("Upyr_Body", m =>
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BodyTexture));
                m.SetColor("_BaseColor", new Color(0.4f, 0.5f, 0.45f));
                m.SetFloat("_Smoothness", 0.1f);
                m.SetFloat("_Metallic", 0f);
            });
            Material eyes = Material("Upyr_Eyes", m =>
            {
                m.SetColor("_BaseColor", new Color(0.5f, 0.05f, 0.02f));
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // None would switch the emission off when the project is saved
                m.SetColor("_EmissionColor", new Color(1f, 0.07f, 0.015f) * 14f);
            });

            var root = new GameObject("Upyr");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = Enumerable.Repeat(skin, renderer.sharedMaterials.Length).ToArray();
                }

                Animator animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                AddEyes(animator, eyes);

                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = 0.4f;
                agent.height = 1.8f;
                agent.acceleration = 8f;
                agent.angularSpeed = 200f;
                agent.stoppingDistance = 1.4f;

                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.9f, 0f);
                capsule.height = 1.8f;
                capsule.radius = 0.32f;

                var creature = root.GetComponent<Creature>();
                if (creature == null)
                {
                    creature = root.AddComponent<Creature>();
                }

                var s = new SerializedObject(creature);
                s.FindProperty("_definition").objectReferenceValue = definition;
                s.FindProperty("_despawnDelaySeconds").floatValue = 20f;
                s.ApplyModifiedPropertiesWithoutUndo();

                var ragdoll = model.AddComponent<Ragdoll>();
                List<RagdollPart> parts = RagdollSetup.FitHumanoid(asset, model.transform, Mass, "upyr");
                if (parts == null)
                {
                    return null;
                }

                ragdoll.EditorConfigure(animator, parts, new Behaviour[0], new Collider[] { capsule }, RagdollSetup.SharedFleshMaterial());

                float walkSpeed = StrideSpeed(asset, Clip("Walking"));
                Debug.Log($"UpyrSetup: the walk clip goes {walkSpeed:0.00} m/s on this body.");
                var looks = root.AddComponent<CreatureAnimator>();
                s = new SerializedObject(looks);
                s.FindProperty("_creature").objectReferenceValue = creature;
                s.FindProperty("_animator").objectReferenceValue = animator;
                s.FindProperty("_model").objectReferenceValue = model.transform;
                s.FindProperty("_ragdoll").objectReferenceValue = ragdoll;
                s.FindProperty("_walkClipSpeed").floatValue = Mathf.Max(0.3f, walkSpeed);
                s.FindProperty("_runClipSpeed").floatValue = Mathf.Max(0.3f, walkSpeed);
                s.FindProperty("_playbackSpeedRange").vector2Value = new Vector2(0.5f, 2.2f);
                // It stands upright on a slope.
                s.FindProperty("_maxTilt").floatValue = 0f;
                SerializedProperty clips = s.FindProperty("_attackClips");
                clips.arraySize = 2;
                AttackClip(clips.GetArrayElementAtIndex(0), "Bite", "Swipe", SwipeHit);
                AttackClip(clips.GetArrayElementAtIndex(1), "Blood Bite", "Bite", PunchHit);
                s.ApplyModifiedPropertiesWithoutUndo();

                var voice = root.AddComponent<CreatureAudio>();
                s = new SerializedObject(voice);
                // A stand-in until L6: the bog lurker's recordings, deeper.
                s.FindProperty("_voice").stringValue = "bog_lurker";
                s.FindProperty("_pitch").floatValue = 0.72f;
                s.FindProperty("_mouth").vector2Value = new Vector2(1.6f, 0.2f);
                s.ApplyModifiedPropertiesWithoutUndo();
                root.AddComponent<UndeadEffects>();
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The clips walk on the spot: the ground speed they show is how far a foot travels back in half a cycle.</summary>
        private static float StrideSpeed(GameObject asset, AnimationClip clip)
        {
            GameObject body = Object.Instantiate(asset);
            body.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var animator = body.GetComponent<Animator>();
                Transform foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                Vector3 least = Vector3.one * float.MaxValue, most = -least;
                for (float t = 0f; t < clip.length; t += 0.02f)
                {
                    clip.SampleAnimation(body, t);
                    least = Vector3.Min(least, foot.position - hips.position);
                    most = Vector3.Max(most, foot.position - hips.position);
                }

                return (most.z - least.z) / (clip.length * 0.5f);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        private static void AttackClip(SerializedProperty entry, string attack, string state, float hit)
        {
            entry.FindPropertyRelative("Attack").stringValue = attack;
            entry.FindPropertyRelative("State").stringValue = state;
            entry.FindPropertyRelative("HitTime").floatValue = hit;
        }

        /// <summary>Two small lights in the face - what is seen of it first in the dark.</summary>
        private static void AddEyes(Animator animator, Material material)
        {
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = side < 0f ? "Eye_L" : "Eye_R";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.GetComponent<Renderer>().sharedMaterial = material;
                eye.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                eye.transform.position = head.position + EyeOffset(side);
                eye.transform.localScale = Vector3.one * 0.024f;
                eye.transform.SetParent(head, true);
            }
        }

        private static Vector3 EyeOffset(float side) => new(side * 0.033f, 0.085f, 0.092f);

        private static void Spawn(string biomeName, GameObject prefab, int nightCount)
        {
            var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(Biomes + biomeName + ".asset");
            var s = new SerializedObject(biome);
            SerializedProperty list = s.FindProperty("_creatureSpawns");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("_prefab").objectReferenceValue == prefab)
                {
                    return;
                }
            }

            list.arraySize++;
            SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("_count").intValue = 0;
            entry.FindPropertyRelative("_nightCount").intValue = nightCount;
            entry.FindPropertyRelative("_groupSize").vector2IntValue = new Vector2Int(1, 2);
            entry.FindPropertyRelative("_respawnSeconds").floatValue = 150f;
            entry.FindPropertyRelative("_spawnDistance").vector2Value = new Vector2(18f, 45f);
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(biome);
        }

        /// <summary>The developer console's "spawn upyr" (the open world scene; save it afterwards).</summary>
        private static void AddToConsole(GameObject prefab)
        {
            var console = Object.FindAnyObjectByType<NAV.UI.DevConsoleUI>(FindObjectsInactive.Include);
            if (console != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(console), "_creatures", prefab);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(console.gameObject.scene);
            }
        }

        private static void LockInDemo(CreatureDefinition definition)
        {
            var config = AssetDatabase.LoadAssetAtPath<DemoConfig>("Assets/NAV/Resources/DemoConfig.asset");
            if (config != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(config), "_lockedCreatures", definition);
            }
        }
    }
}
