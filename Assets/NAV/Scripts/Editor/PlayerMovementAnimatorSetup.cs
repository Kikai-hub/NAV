using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// Crouch, swim and block animations for the player (2026-11-14, menu NAV > Animation > Setup
    /// Crouch, Swim and Block - re-runnable):
    ///  - Crouch: the humanoid crouch clips that came with Photon's demo assets (idle, walk, walk
    ///    left/right; backwards = walk played in reverse), copied to Animations/Player/Movement,
    ///    as a "Crouch" 2D blend tree on the Base Layer (bool Crouching).
    ///  - Swim: no humanoid swim clip in the project (SUIMONO's are legacy), so two are authored
    ///    here from muscle curves on the player's rig: "SwimTread" (upright, sculling arms,
    ///    cycling legs) and "SwimStroke" (body tilted forward, breaststroke arms, frog kick),
    ///    blended by MoveY in a "Swim" state entered from Any State (bool Swimming).
    ///  - Block: unarmed only for now (Brawler's Guard Idle, fists before the face) - the
    ///    developer adds the weapon blocks later. Added to the Upper Body layer by
    ///    PlayerCombatAnimatorSetup (AddBlockStates), entered while Blocking with HoldStyle 0.
    /// All clips are muscle clips on the humanoid avatar, so they fit the hero.
    /// </summary>
    internal static class PlayerMovementAnimatorSetup
    {
        private const string ControllerPath = "Assets/NAV/Animations/Player/PlayerAnimatorController.controller";
        private const string ClipFolder = "Assets/NAV/Animations/Player/Movement";
        private const string CrouchSource = "Assets/Photon/PhotonUnityNetworking/Demos/Shared Assets/Animations/HumanoidCrouch.fbx";
        private const string GuardSource = "Assets/Brawler Animations Sample/Animations/Guard_Idle.fbx";

        internal const string BlockingParameter = "Blocking";
        private const string CrouchingParameter = "Crouching";
        private const string SwimmingParameter = "Swimming";
        private const string HoldStyleParameter = "HoldStyle";
        private const float SampleRate = 30f;
        private static readonly string[] CrouchClipNames = { "HumanoidCrouchIdle", "HumanoidCrouchWalk", "HumanoidCrouchWalkLeft", "HumanoidCrouchWalkRight" };

        [MenuItem("NAV/Animation/Setup Crouch, Swim and Block")]
        private static void Setup()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"{nameof(PlayerMovementAnimatorSetup)}: no controller at {ControllerPath}.");
                return;
            }

            EnsureFolder();
            Dictionary<string, AnimationClip> crouch = CopyCrouchClips();
            float rootHeight = StandingRootHeight();
            AnimationClip tread = Save(BuildSwim(rootHeight, forward: false), "SwimTread");
            AnimationClip stroke = Save(BuildSwim(rootHeight, forward: true), "SwimStroke");
            BuildUnarmedBlock();

            AddParameter(controller, CrouchingParameter, AnimatorControllerParameterType.Bool);
            AddParameter(controller, SwimmingParameter, AnimatorControllerParameterType.Bool);
            AddParameter(controller, BlockingParameter, AnimatorControllerParameterType.Bool);

            AnimatorStateMachine baseMachine = controller.layers[0].stateMachine;
            RemoveState(baseMachine, "Crouch");
            RemoveState(baseMachine, "Swim");
            AnimatorState locomotion = FindState(baseMachine, "Locomotion");
            if (locomotion == null)
            {
                Debug.LogError($"{nameof(PlayerMovementAnimatorSetup)}: no 'Locomotion' state on the Base Layer.");
                return;
            }

            // --- Crouch: 2D blend by the move direction in the body's space ---
            var crouchTree = new BlendTree
            {
                name = "Crouch",
                blendType = BlendTreeType.FreeformDirectional2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY",
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(crouchTree, controller);
            crouchTree.AddChild(crouch["HumanoidCrouchIdle"], Vector2.zero);
            crouchTree.AddChild(crouch["HumanoidCrouchWalk"], new Vector2(0f, 1f));
            crouchTree.AddChild(crouch["HumanoidCrouchWalkLeft"], new Vector2(-1f, 0f));
            crouchTree.AddChild(crouch["HumanoidCrouchWalkRight"], new Vector2(1f, 0f));
            crouchTree.AddChild(crouch["HumanoidCrouchWalk"], new Vector2(0f, -1f));
            ChildMotion[] crouchChildren = crouchTree.children;
            crouchChildren[4].timeScale = -1f;
            crouchTree.children = crouchChildren;
            AnimatorState crouchState = baseMachine.AddState("Crouch", new Vector3(250f, 120f, 0f));
            crouchState.motion = crouchTree;
            Transition(locomotion, crouchState, 0.2f, (AnimatorConditionMode.If, CrouchingParameter));
            Transition(crouchState, locomotion, 0.2f, (AnimatorConditionMode.IfNot, CrouchingParameter));

            // --- Swim: tread water when still, stroke when moving ---
            var swimTree = new BlendTree
            {
                name = "Swim",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveY",
                hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(swimTree, controller);
            swimTree.useAutomaticThresholds = false;
            swimTree.AddChild(stroke, -1f);
            swimTree.AddChild(tread, 0f);
            swimTree.AddChild(stroke, 1f);
            AnimatorState swimState = baseMachine.AddState("Swim", new Vector3(250f, 240f, 0f));
            swimState.motion = swimTree;
            AnimatorStateTransition enter = baseMachine.AddAnyStateTransition(swimState);
            enter.hasExitTime = false;
            enter.duration = 0.35f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, SwimmingParameter);
            Transition(swimState, locomotion, 0.35f, (AnimatorConditionMode.IfNot, SwimmingParameter));

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"{nameof(PlayerMovementAnimatorSetup)}: crouch and swim states on the Base Layer, block clips in {ClipFolder}. Re-run NAV > Animation > Setup Player Combat Layers to (re)wire the block states.");
        }

        // ---- Block states (called by PlayerCombatAnimatorSetup while it rebuilds the Upper Body layer) ----

        /// <summary>Adds a held block pose per hold style to the Upper Body layer: entered from
        /// Any State while Blocking, left for Empty (which picks the right rest pose) when not.</summary>
        internal static void AddBlockStates(AnimatorController controller, AnimatorStateMachine upper, AnimatorState empty)
        {
            AddParameter(controller, BlockingParameter, AnimatorControllerParameterType.Bool);
            // Only unarmed for now (HoldStyle 0); the weapon blocks come later from the developer.
            (string Clip, int Style)[] blocks =
            {
                ("BlockUnarmed", 0),
            };
            for (int i = 0; i < blocks.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{blocks[i].Clip}.anim");
                if (clip == null)
                {
                    Debug.LogWarning($"{nameof(PlayerMovementAnimatorSetup)}: {blocks[i].Clip} not built yet - run NAV > Animation > Setup Crouch, Swim and Block first.");
                    continue;
                }

                AnimatorState state = upper.AddState("Block " + blocks[i].Clip.Substring(5), new Vector3(1000f, -300f + i * 60f, 0f));
                state.motion = clip;
                AnimatorStateTransition enter = upper.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, BlockingParameter);
                enter.AddCondition(AnimatorConditionMode.Equals, blocks[i].Style, HoldStyleParameter);

                AnimatorStateTransition leave = state.AddTransition(empty);
                leave.hasExitTime = false;
                leave.duration = 0.15f;
                leave.AddCondition(AnimatorConditionMode.IfNot, 0f, BlockingParameter);
                // Changing weapon while blocking: drop the pose, Any State picks the new one.
                AnimatorStateTransition changed = state.AddTransition(empty);
                changed.hasExitTime = false;
                changed.duration = 0.1f;
                changed.AddCondition(AnimatorConditionMode.NotEqual, blocks[i].Style, HoldStyleParameter);
            }
        }

        // ---- Clips ----

        private static Dictionary<string, AnimationClip> CopyCrouchClips()
        {
            var result = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(CrouchSource))
            {
                if (asset is AnimationClip source && !source.name.StartsWith("__preview") && System.Array.IndexOf(CrouchClipNames, source.name) >= 0)
                {
                    var copy = Object.Instantiate(source);
                    copy.name = source.name;
                    AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
                    settings.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(copy, settings);
                    result[source.name] = Save(copy, source.name);
                }
            }

            // Photon (with its demo assets) was removed on 2026-12-04: the copies made earlier in
            // ClipFolder are the source now.
            foreach (string clipName in CrouchClipNames)
            {
                if (!result.ContainsKey(clipName))
                {
                    var copied = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{clipName}.anim");
                    if (copied != null)
                    {
                        result[clipName] = copied;
                    }
                }
            }

            return result;
        }

        private static AnimationClip BuildSwim(float rootHeight, bool forward)
        {
            float period = forward ? 1.4f : 1.8f;
            int frames = Mathf.RoundToInt(period * SampleRate);
            var clip = new AnimationClip { name = forward ? "SwimStroke" : "SwimTread", frameRate = SampleRate };
            var curves = new Dictionary<string, AnimationCurve>();
            for (int f = 0; f <= frames; f++)
            {
                float t = f / SampleRate;
                float phase = (float)f / frames * Mathf.PI * 2f;
                Dictionary<string, float> m = forward ? StrokeMuscles(phase) : TreadMuscles(phase);
                // Every body muscle gets a key (0 = its middle) so nothing of another pose lingers.
                foreach (string muscle in HumanTrait.MuscleName)
                {
                    if (IsFinger(muscle))
                    {
                        continue;
                    }

                    Key(curves, muscle, t, m.TryGetValue(muscle, out float value) ? value : 0f);
                }

                // Body: tilted forward while stroking, nearly upright treading; a gentle heave.
                float tilt = forward ? 38f + Mathf.Sin(phase) * 4f : 8f + Mathf.Sin(phase) * 2f;
                // Square to the front (the body faces where the swimmer goes), only tilted.
                Quaternion body = Quaternion.Euler(tilt, 0f, 0f);
                var position = new Vector3(0f, rootHeight + Mathf.Sin(phase * 2f) * 0.015f, 0f);
                Key(curves, "RootT.x", t, position.x);
                Key(curves, "RootT.y", t, position.y);
                Key(curves, "RootT.z", t, position.z);
                Key(curves, "RootQ.x", t, body.x);
                Key(curves, "RootQ.y", t, body.y);
                Key(curves, "RootQ.z", t, body.z);
                Key(curves, "RootQ.w", t, body.w);
            }

            foreach (KeyValuePair<string, AnimationCurve> pair in curves)
            {
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), pair.Key), pair.Value);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        // Breaststroke: glide with arms forward, sweep out and back, elbows in, shoot forward;
        // frog kick out of phase with the pull. Head up to keep the face out of the water.
        private static Dictionary<string, float> StrokeMuscles(float p)
        {
            float pull = Mathf.Clamp01(Mathf.Sin(p));          // 0..1 during the pull half
            float recover = Mathf.Clamp01(-Mathf.Sin(p));      // 0..1 during the recovery half
            float kick = Mathf.Clamp01(Mathf.Sin(p + 2.2f));
            var m = new Dictionary<string, float>
            {
                ["Spine Front-Back"] = -0.15f,
                ["Chest Front-Back"] = -0.2f,
                ["Neck Nod Down-Up"] = -0.45f,
                ["Head Nod Down-Up"] = -0.4f,
            };
            foreach (string side in new[] { "Left", "Right" })
            {
                m[side + " Shoulder Down-Up"] = 0.3f + pull * 0.2f;
                m[side + " Arm Down-Up"] = 0.55f - pull * 0.35f + recover * 0.1f;
                m[side + " Arm Front-Back"] = 0.9f - pull * 1.1f + recover * 0.2f;
                m[side + " Arm Twist In-Out"] = 0.1f;
                m[side + " Forearm Stretch"] = 0.9f - recover * 1.4f;
                m[side + " Hand Down-Up"] = -0.2f + pull * 0.4f;
                m[side + " Upper Leg Front-Back"] = 0.05f + (1f - kick) * 0.45f;
                m[side + " Upper Leg In-Out"] = 0.15f + (1f - kick) * 0.35f;
                m[side + " Lower Leg Stretch"] = 0.9f - (1f - kick) * 1.5f;
                m[side + " Foot Up-Down"] = -0.4f;
            }

            return m;
        }

        // Treading water: arms scull side to side under the surface, legs cycle in turn.
        private static Dictionary<string, float> TreadMuscles(float p)
        {
            var m = new Dictionary<string, float>
            {
                ["Spine Front-Back"] = 0.05f,
                ["Neck Nod Down-Up"] = -0.1f,
                ["Head Nod Down-Up"] = -0.05f,
            };
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "Left" : "Right";
                float legPhase = p + s * Mathf.PI;
                m[side + " Shoulder Down-Up"] = 0.1f;
                m[side + " Arm Down-Up"] = 0.25f + Mathf.Sin(p * 2f) * 0.06f;
                m[side + " Arm Front-Back"] = 0.35f + Mathf.Sin(p) * 0.35f;
                m[side + " Arm Twist In-Out"] = Mathf.Sin(p) * 0.3f;
                m[side + " Forearm Stretch"] = 0.35f + Mathf.Cos(p) * 0.15f;
                m[side + " Hand Down-Up"] = Mathf.Sin(p) * 0.3f;
                m[side + " Upper Leg Front-Back"] = 0.25f + Mathf.Sin(legPhase) * 0.3f;
                m[side + " Upper Leg In-Out"] = 0.1f;
                m[side + " Lower Leg Stretch"] = 0.1f - Mathf.Clamp01(Mathf.Sin(legPhase + 1.2f)) * 0.9f;
                m[side + " Foot Up-Down"] = -0.2f;
            }

            return m;
        }

        // Unarmed: Brawler's guard (fists up before the face), held still. The weapon blocks are
        // left to the developer (2026-11-14: "only unarmed for now, I'll add the rest").
        private static void BuildUnarmedBlock()
        {
            AnimationClip guard = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(GuardSource))
            {
                if (asset is AnimationClip c && !c.name.StartsWith("__preview"))
                {
                    guard = c;
                }
            }

            if (guard == null)
            {
                throw new System.InvalidOperationException($"{nameof(PlayerMovementAnimatorSetup)}: no Guard_Idle clip at {GuardSource}.");
            }

            var unarmed = Object.Instantiate(guard);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(unarmed);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(unarmed, settings);
            Zero(unarmed, "AttackTwist");
            Save(unarmed, "BlockUnarmed");
        }

        /// <summary>The body height (RootT.y) an ordinary clip stands the player at.</summary>
        private static float StandingRootHeight()
        {
            var reference = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/NAV/Animations/Player/Combat/Stance1H.anim");
            AnimationCurve curve = reference != null
                ? AnimationUtility.GetEditorCurve(reference, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), "RootT.y"))
                : null;
            return curve != null && curve.length > 0 ? curve.keys[0].value : 1f;
        }

        // ---- Helpers ----

        private static bool IsFinger(string muscle) =>
            muscle.Contains("Thumb") || muscle.Contains("Index") || muscle.Contains("Middle") || muscle.Contains("Ring") || muscle.Contains("Little");

        private static void Key(Dictionary<string, AnimationCurve> curves, string property, float time, float value)
        {
            if (!curves.TryGetValue(property, out AnimationCurve curve))
            {
                curve = new AnimationCurve();
                curves[property] = curve;
            }

            curve.AddKey(new Keyframe(time, value));
        }

        private static void SetConstant(AnimationClip clip, string property, float value)
        {
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), property), AnimationCurve.Constant(0f, 2f, value));
        }

        // The upper-body twist (PlayerAnimator turns the spine by AttackTwist) is 0 for poses
        // authored facing forward.
        private static void Zero(AnimationClip clip, string parameter)
        {
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), parameter), AnimationCurve.Constant(0f, Mathf.Max(clip.length, 0.1f), 0f));
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(ClipFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Animations/Player", "Movement");
            }
        }

        /// <summary>Writes the clip to ClipFolder/name.anim, in place if it exists (keeps its GUID).</summary>
        private static AnimationClip Save(AnimationClip clip, string name)
        {
            EnsureFolder();
            clip.name = name;
            string path = $"{ClipFolder}/{name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void AddParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                if (parameter.name == name)
                {
                    return;
                }
            }

            controller.AddParameter(name, type);
        }

        private static AnimatorState FindState(AnimatorStateMachine machine, string name)
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name == name)
                {
                    return child.state;
                }
            }

            return null;
        }

        private static void RemoveState(AnimatorStateMachine machine, string name)
        {
            AnimatorState state = FindState(machine, name);
            if (state != null)
            {
                machine.RemoveState(state);
            }
        }

        private static void Transition(AnimatorState from, AnimatorState to, float duration, params (AnimatorConditionMode Mode, string Parameter)[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = duration;
            foreach ((AnimatorConditionMode mode, string parameter) in conditions)
            {
                transition.AddCondition(mode, 0f, parameter);
            }
        }
    }
}
