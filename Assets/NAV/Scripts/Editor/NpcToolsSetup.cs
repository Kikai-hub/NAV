using System.Collections.Generic;
using NAV.Gameplay.Npc;
using NAV.Presentation.Animation;
using NAV.Presentation.Equipment;
using NAV.Presentation.Npc;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Npc > Set Up Work Tools (developer 2026-12-19: each trade its own tool and work clip):
    /// <list type="number">
    /// <item>the residents' controller gets a work state per style (WorkStyle int): Working = hammering the ground
    /// (builder), Work_Chop = the one-handed side swing at an upright trunk (MiningOneHand Wall - the woodcutter's
    /// axe), Work_Gather = picking with the hands (herbalist), Bow_Load / Bow_Hold / Bow_Release (hunter; Shoot plays
    /// the release, then he draws again) - Kevin Iglesias' Crafting and Archer packs; plus HoldingItem /
    /// HoldingLeftItem / HoldStyle for HandGrip;</item>
    /// <item>every resident body (the NPC definitions' bodies and NpcBase) gets hand sockets B-handProp.R/.L in its fist
    /// and a HandGrip fitted from its model (HandGripSetup.FitGrip - as the hero's), and NpcToolView on its root.</item>
    /// </list>
    /// The tools themselves are the trades' data (TradesSetup). Safe to run again.
    /// </summary>
    internal static class NpcToolsSetup
    {
        private const string NpcFolder = "Assets/NAV/ScriptableObjects/Npc";
        private const string NpcBasePath = "Assets/NAV/Prefabs/Npc/NpcBase.prefab";

        [MenuItem("NAV/Npc/Set Up Work Tools")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("NpcToolsSetup: exit Play Mode first.");
                return;
            }

            AnimatorController controller = NpcSetup.LoadController();
            if (controller == null || !AddWorkStates(controller))
            {
                Debug.LogError("NpcToolsSetup: the residents' controller is missing or a clip wasn't found - nothing changed.");
                return;
            }

            // The hero's sockets give the starting turn round the grip axis (the developer's bodies share the Tripo rig).
            HeldItemView hero = Object.FindAnyObjectByType<HeldItemView>(FindObjectsInactive.Include);
            Animator heroAnimator = hero != null ? hero.GetComponent<Animator>() : null;
            Quaternion rightTurn = SocketTurn(heroAnimator, true);
            Quaternion leftTurn = SocketTurn(heroAnimator, false);

            int done = 0;
            foreach (string path in BodyPrefabPaths())
            {
                if (FitBody(path, rightTurn, leftTurn, heroAnimator))
                {
                    done++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"NpcToolsSetup: work states in {controller.name}; hand sockets, grip and tool view on {done} resident bodies.");
        }

        // ---- the controller ----

        private static readonly string[] OwnStates = { "Work_Chop", "Work_Gather", "Bow_Load", "Bow_Hold", "Bow_Release" };

        /// <summary>The work states per style (also called by NpcSetup when it rebuilds the controller).</summary>
        internal static bool AddWorkStates(AnimatorController controller)
        {
            AnimationClip chop = Clip("HumanM@MiningOneHand01_R - Wall");
            AnimationClip gather = Clip("HumanM@Gathering01");
            AnimationClip load = Clip("HumanM@BowShot01 - Load");
            AnimationClip hold = Clip("HumanM@BowShot01 - Hold");
            AnimationClip release = Clip("HumanM@BowShot01 - Release");
            if (chop == null || gather == null || load == null || hold == null || release == null)
            {
                return false;
            }

            Parameter(controller, "WorkStyle", AnimatorControllerParameterType.Int);
            Parameter(controller, "Shoot", AnimatorControllerParameterType.Trigger);
            Parameter(controller, "HoldingItem", AnimatorControllerParameterType.Bool);
            Parameter(controller, "HoldingLeftItem", AnimatorControllerParameterType.Bool);
            Parameter(controller, "HoldStyle", AnimatorControllerParameterType.Int);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState locomotion = null, working = null;
            foreach (ChildAnimatorState child in machine.states)
            {
                if (System.Array.IndexOf(OwnStates, child.state.name) >= 0)
                {
                    machine.RemoveState(child.state);
                }
                else if (child.state.name == "Locomotion")
                {
                    locomotion = child.state;
                }
                else if (child.state.name == "Working")
                {
                    working = child.state;
                }
            }

            if (locomotion == null || working == null)
            {
                return false;
            }

            // Hammering = WorkStyle 0 (the builder, and anyone without a trade).
            foreach (AnimatorStateTransition transition in locomotion.transitions)
            {
                if (transition.destinationState == working)
                {
                    locomotion.RemoveTransition(transition);
                }
            }

            Enter(locomotion, working, 0);

            AnimatorState chopState = Looped(machine, "Work_Chop", chop);
            Enter(locomotion, chopState, 1);
            Leave(chopState, locomotion);

            AnimatorState gatherState = Looped(machine, "Work_Gather", gather);
            Enter(locomotion, gatherState, 2);
            Leave(gatherState, locomotion);

            // The bow: draw, hold drawn; Shoot - release, then draw again.
            AnimatorState loadState = machine.AddState("Bow_Load");
            loadState.motion = load;
            AnimatorState holdState = Looped(machine, "Bow_Hold", hold);
            AnimatorState releaseState = machine.AddState("Bow_Release");
            releaseState.motion = release;
            Enter(locomotion, loadState, 3);
            AnimatorStateTransition drawn = loadState.AddTransition(holdState);
            drawn.hasExitTime = true;
            drawn.exitTime = 0.95f;
            drawn.duration = 0.1f;
            AnimatorStateTransition loose = holdState.AddTransition(releaseState);
            loose.hasExitTime = false;
            loose.duration = 0.05f;
            loose.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");
            AnimatorStateTransition again = releaseState.AddTransition(loadState);
            again.hasExitTime = true;
            again.exitTime = 0.95f;
            again.duration = 0.1f;
            foreach (AnimatorState bow in new[] { loadState, holdState, releaseState })
            {
                Leave(bow, locomotion);
            }

            EditorUtility.SetDirty(controller);
            return true;
        }

        private static void Parameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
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

        private static AnimatorState Looped(AnimatorStateMachine machine, string name, AnimationClip clip)
        {
            AnimatorState state = machine.AddState(name);
            state.motion = clip;
            AnimatorStateTransition again = state.AddTransition(state);
            again.hasExitTime = true;
            again.exitTime = 1f;
            again.duration = 0.15f;
            return state;
        }

        private static void Enter(AnimatorState locomotion, AnimatorState state, int style)
        {
            AnimatorStateTransition enter = locomotion.AddTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.2f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Working");
            enter.AddCondition(AnimatorConditionMode.Equals, style, "WorkStyle");
        }

        private static void Leave(AnimatorState state, AnimatorState locomotion)
        {
            AnimatorStateTransition leave = state.AddTransition(locomotion);
            leave.hasExitTime = false;
            leave.duration = 0.2f;
            leave.AddCondition(AnimatorConditionMode.IfNot, 0f, "Working");
        }

        private static AnimationClip Clip(string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Model"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) != fileName)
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

            Debug.LogError($"NpcToolsSetup: clip '{fileName}' not found.");
            return null;
        }

        // ---- the bodies ----

        private static IEnumerable<string> BodyPrefabPaths()
        {
            var paths = new HashSet<string>();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(NpcBasePath) != null)
            {
                paths.Add(NpcBasePath);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:NpcDefinition", new[] { NpcFolder }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<NpcDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                for (int i = 0; definition != null && i < Mathf.Max(1, definition.BodyCount); i++)
                {
                    GameObject prefab = definition.PrefabFor(i);
                    if (prefab != null)
                    {
                        paths.Add(AssetDatabase.GetAssetPath(prefab));
                    }
                }
            }

            return paths;
        }

        private static bool FitBody(string path, Quaternion rightTurn, Quaternion leftTurn, Animator hero)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Animator animator = root.GetComponentInChildren<Animator>();
                GameObject source = animator != null ? PrefabUtility.GetCorrespondingObjectFromOriginalSource(animator.gameObject) : null;
                if (animator == null || !animator.isHuman || source == null || source.GetComponent<Animator>() == null)
                {
                    Debug.LogWarning($"NpcToolsSetup: {path} has no humanoid model instance - skipped.");
                    return false;
                }

                EnsureSocket(animator, true, rightTurn);
                EnsureSocket(animator, false, leftTurn);
                HandGrip grip = animator.GetComponent<HandGrip>();
                if (grip == null)
                {
                    grip = animator.gameObject.AddComponent<HandGrip>();
                }

                if (!HandGripSetup.FitGrip(grip, animator, source))
                {
                    // A body without finger chains in its avatar (WoodcutterF): no wrapping fingers - the socket goes
                    // where the other bodies' fists have it (in the palm, a little below the knuckles).
                    Object.DestroyImmediate(grip);
                    foreach (bool right in new[] { true, false })
                    {
                        Transform hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                        hand.Find(right ? "B-handProp.R" : "B-handProp.L").localPosition = FallbackSocket;
                    }

                    Debug.LogWarning($"NpcToolsSetup: {path} - no finger chains, the tool sits in the palm without a grip.");
                }

                // The tool's turn in the fist as the hero holds it, carried over by the hand's own shape (fingers' way,
                // knuckles' line) - the bones' axes differ between the bodies (2026-12-19: "лук очень криво стоит").
                foreach (bool right in new[] { true, false })
                {
                    MatchHeroTurn(animator, hero, right);
                }

                if (root.GetComponent<NpcToolView>() == null && root.GetComponent<NpcActor>() != null)
                {
                    root.AddComponent<NpcToolView>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static readonly Vector3 FallbackSocket = new(0f, 0.11f, -0.018f);

        private static void EnsureSocket(Animator animator, bool right, Quaternion turn)
        {
            Transform hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            string name = right ? "B-handProp.R" : "B-handProp.L";
            Transform socket = hand.Find(name);
            if (socket == null)
            {
                socket = new GameObject(name).transform;
                socket.SetParent(hand, false);
            }

            socket.localPosition = Vector3.zero;
            socket.localRotation = turn; // FitGrip then moves it into the fist and lines its up with the grip axis
            socket.localScale = Vector3.one;
        }

        /// <summary>The socket's turn so that, in the trade clip's key pose (right hand: the axe swing; left hand: the
        /// bow held drawn), the tool stands to the body exactly as the hero's does in the same pose - both bodies sampled
        /// in that pose, the hero's socket carried over relative to the body's root. Hands differ too much between the
        /// bodies for an anatomical match (the bow was ~35 deg off).</summary>
        private static void MatchHeroTurn(Animator body, Animator hero, bool right)
        {
            if (hero == null || !hero.isHuman)
            {
                return;
            }

            string name = right ? "B-handProp.R" : "B-handProp.L";
            HumanBodyBones handBone = right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
            Transform heroSocket = hero.GetBoneTransform(handBone).Find(name);
            Transform bodyHand = body.GetBoneTransform(handBone);
            Transform socket = bodyHand != null ? bodyHand.Find(name) : null;
            AnimationClip pose = Clip(right ? "HumanM@MiningOneHand01_R - Wall" : "HumanM@BowShot01 - Hold");
            if (heroSocket == null || socket == null || pose == null)
            {
                return;
            }

            float time = right ? pose.length * 0.25f : pose.length * 0.5f;
            Quaternion local;
            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(hero.gameObject, pose, time);
                AnimationMode.SampleAnimationClip(body.gameObject, pose, time);
                AnimationMode.EndSampling();
                Quaternion relative = Quaternion.Inverse(hero.transform.rotation) * heroSocket.rotation;
                Quaternion wanted = body.transform.rotation * relative;
                local = Quaternion.Inverse(bodyHand.rotation) * wanted;
            }
            finally
            {
                AnimationMode.StopAnimationMode();
            }

            socket.localRotation = local;
        }

        private static Quaternion SocketTurn(Animator hero, bool right)
        {
            if (hero == null || !hero.isHuman)
            {
                return Quaternion.identity;
            }

            Transform hand = hero.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform socket = hand != null ? hand.Find(right ? "B-handProp.R" : "B-handProp.L") : null;
            return socket != null ? socket.localRotation : Quaternion.identity;
        }
    }
}
