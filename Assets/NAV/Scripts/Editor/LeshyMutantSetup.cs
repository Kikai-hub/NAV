using System.Collections.Generic;
using System.IO;
using NAV.Gameplay.Bosses;
using NAV.Presentation.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The developer's Mixamo "Mutant" clips on the Leshy (2026-12-18, "Да, подключай") -
    /// NAV > Characters > Bake Leshy Mutant Animations:
    /// <list type="number">
    /// <item>Animations/Mutant/*.fbx are imported as Humanoid clips (Mixamo's skeleton maps itself), played in
    /// place (the root's motion is dropped - the NavMeshAgent moves him; walk / run / idle loop);</item>
    /// <item>the Leshy's skeleton is Tripo's with the bones renamed to mixamorig:* - their rest poses differ from
    /// Mixamo's, so the clips can't be used as they are. A Humanoid avatar is built from the Leshy model's T-pose
    /// (by the mixamorig names), each clip is played on it through Unity's humanoid retargeting and recorded,
    /// frame by frame at 30 fps, into a plain Transform clip of the Leshy's own Generic rig
    /// (Animations/Mutant/Leshy_M_*.anim). In the game nothing changes on the Leshy but his clips: still Generic,
    /// LegGrounding, the small form plays the same clips;</item>
    /// <item>while recording, the moments are measured: the blows' hits (the hand fastest - punch and swipe; the
    /// hands lowest - the jump attack), the walk's and the run's ground speed (how fast the planted foot slides
    /// back);</item>
    /// <item>Leshy.controller: Idle / Walk / Run blend on Speed; Slam = Jump Attack, Sweep = Swiping, Punch (new),
    /// Roar = Roaring; the flinch stays his own (Leshy_HitReact); stepping on the spot while turning (TurnLeft /
    /// TurnRight bools); Die (Dying - only the lead-in to the ragdoll, Death Rule);</item>
    /// <item>the boss prefab: each blow's hit delay and duration, the roar's length, the animator's walk / run speeds.</item>
    /// </list>
    /// LeshyAnimationSetup (NAV > Characters > Build Leshy Animations) re-applies this controller when the baked
    /// clips exist.
    /// </summary>
    internal static class LeshyMutantSetup
    {
        private const string Folder = LeshyModelSetup.Folder + "Animations/Mutant/";
        private const string ControllerPath = LeshyModelSetup.Folder + "Leshy.controller";
        private const string OwnHitReact = LeshyModelSetup.Folder + "Animations/Leshy_HitReact.anim";
        private const string BossPrefabPath = "Assets/NAV/Prefabs/Bosses/Leshy.prefab";
        private const float Fps = 30f;

        /// <summary>How much of the jump attack's leap is kept (Mixamo's ~2.5 m jump x his size was ~6 m).</summary>
        private const float JumpHeightScale = 0.3f;

        // The limb / spine segments whose rest directions are matched to the Mutant's (parent first).
        private static readonly (string From, string To)[] Segments =
        {
            ("Hips", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Spine2", "Neck"), ("Neck", "Head"), ("Head", "HeadTop_End"),
            ("LeftShoulder", "LeftArm"), ("LeftArm", "LeftForeArm"), ("LeftForeArm", "LeftHand"), ("LeftHand", "LeftHandMiddle1"),
            ("RightShoulder", "RightArm"), ("RightArm", "RightForeArm"), ("RightForeArm", "RightHand"), ("RightHand", "RightHandMiddle1"),
            ("LeftUpLeg", "LeftLeg"), ("LeftLeg", "LeftFoot"), ("LeftFoot", "LeftToeBase"),
            ("RightUpLeg", "RightLeg"), ("RightLeg", "RightFoot"), ("RightFoot", "RightToeBase"),
        };

        private static readonly (string File, string Clip, bool Loop)[] Sources =
        {
            ("Mutant_Idle", "Idle", true),
            ("Mutant_Walking", "Walk", true),
            ("Mutant_Run", "Run", true),
            ("Mutant_Jump_Attack", "JumpAttack", false),
            ("Mutant_Swiping", "Swiping", false),
            ("Mutant_Punch", "Punch", false),
            ("Mutant_Roaring", "Roaring", false),
            ("Mutant_Dying", "Dying", false),
            ("Mutant_Left_Turn_45", "TurnLeft", true),
            ("Mutant_Right_Turn_45", "TurnRight", true),
            ("Mutant_Right_Turn_90", "TurnRight90", false),
        };

        // mixamorig:<name> -> Unity's human bone (HumanTrait names).
        private static readonly Dictionary<string, string> HumanMap = BuildHumanMap();

        private static Dictionary<string, string> BuildHumanMap()
        {
            var map = new Dictionary<string, string>
            {
                ["Hips"] = "Hips", ["Spine"] = "Spine", ["Spine1"] = "Chest", ["Spine2"] = "UpperChest", ["Neck"] = "Neck", ["Head"] = "Head",
            };
            foreach (string side in new[] { "Left", "Right" })
            {
                map[side + "Shoulder"] = side + "Shoulder";
                map[side + "Arm"] = side + "UpperArm";
                map[side + "ForeArm"] = side + "LowerArm";
                map[side + "Hand"] = side + "Hand";
                map[side + "UpLeg"] = side + "UpperLeg";
                map[side + "Leg"] = side + "LowerLeg";
                map[side + "Foot"] = side + "Foot";
                map[side + "ToeBase"] = side + "Toes";
                string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
                string[] unity = { "Thumb", "Index", "Middle", "Ring", "Little" };
                string[] parts = { "Proximal", "Intermediate", "Distal" };
                for (int f = 0; f < fingers.Length; f++)
                {
                    for (int p = 0; p < 3; p++)
                    {
                        map[$"{side}Hand{fingers[f]}{p + 1}"] = $"{side} {unity[f]} {parts[p]}";
                    }
                }
            }

            var spaced = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in map)
            {
                spaced[pair.Key] = pair.Value; // HumanTrait: body bones without spaces, fingers with
            }

            return spaced;
        }

        private static string Spaced(string name)
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                {
                    text.Append(' ');
                }

                text.Append(name[i]);
            }

            return text.ToString();
        }

        private sealed class Measured
        {
            public AnimationClip Clip;
            public float Length;
            public float HitTime;
            public float GroundSpeed;
            public AnimationCurve LeapCurve;
            public float LeapDistance;
            public float HandsReach;
        }

        [MenuItem("NAV/Characters/Bake Leshy Mutant Animations")]
        public static void Bake()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("LeshyMutantSetup: exit Play Mode first.");
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(LeshyModelSetup.ModelPrefabPath);
            if (model == null)
            {
                Debug.LogError($"LeshyMutantSetup: {LeshyModelSetup.ModelPrefabPath} not found.");
                return;
            }

            Dictionary<string, Vector3> reference = MutantReferenceDirections(Folder + Sources[0].File + ".fbx");
            Avatar human = reference != null ? BuildLeshyHumanAvatar(model, reference) : null;
            if (human == null)
            {
                return;
            }

            var baked = new Dictionary<string, Measured>();
            foreach (var source in Sources)
            {
                AnimationClip mixamo = ImportHumanoid(Folder + source.File + ".fbx", source.Loop);
                if (mixamo == null)
                {
                    continue;
                }

                Measured measured = BakeOnLeshy(model, human, mixamo, source.Clip, source.Loop);
                if (measured != null)
                {
                    baked[source.Clip] = measured;
                }
            }

            Object.DestroyImmediate(human, true);
            AssetDatabase.SaveAssets();
            if (baked.Count < Sources.Length)
            {
                Debug.LogError($"LeshyMutantSetup: only {baked.Count}/{Sources.Length} clips baked - controller not changed.");
                return;
            }

            BuildController();
            ApplyToBoss(baked);
            var report = new System.Text.StringBuilder("LeshyMutantSetup: baked");
            foreach (KeyValuePair<string, Measured> pair in baked)
            {
                report.Append($"\n  {pair.Key}: {pair.Value.Length:0.00} s, hit {pair.Value.HitTime:0.00} s, ground {pair.Value.GroundSpeed:0.00} m/s");
            }

            Debug.Log(report.ToString());
        }

        // ---- import ----

        private static AnimationClip ImportHumanoid(string path, bool loop)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            {
                Debug.LogError($"LeshyMutantSetup: {path} not found.");
                return null;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.loopTime = loop;
                clip.loopPose = loop;
                // In place: the root's travel and turn are taken out (and dropped - root motion is off),
                // its height stays in the pose (the jump, the fall).
                clip.lockRootRotation = false;
                clip.lockRootPositionXZ = false;
                clip.lockRootHeightY = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogError($"LeshyMutantSetup: no clip in {path}.");
            return null;
        }

        // ---- the Leshy as a humanoid (for retargeting only) ----

        private static Dictionary<string, Transform> ShortNames(Transform root)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                int colon = bone.name.IndexOf(':');
                bones[colon >= 0 ? bone.name.Substring(colon + 1) : bone.name] = bone;
            }

            return bones;
        }

        /// <summary>
        /// The pose Mixamo's clips are measured from: the Mutant avatar's reference (a hunched T-pose) - each
        /// segment's direction in the model's space. Humanoid retargeting carries over how far each bone moves
        /// from its reference, so the Leshy's reference has to stand the same way, or his own rest stance
        /// (arms lowered, legs wide, back straight) is added to every frame - the hunch lost, legs spread.
        /// </summary>
        private static Dictionary<string, Vector3> MutantReferenceDirections(string fbxPath)
        {
            if (ImportHumanoid(fbxPath, true) == null || AssetImporter.GetAtPath(fbxPath) is not ModelImporter importer)
            {
                return null;
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject instance = Object.Instantiate(fbx);
            try
            {
                var byName = new Dictionary<string, Transform>();
                foreach (Transform bone in instance.GetComponentsInChildren<Transform>(true))
                {
                    byName[bone.name] = bone;
                }

                foreach (SkeletonBone bone in importer.humanDescription.skeleton)
                {
                    if (byName.TryGetValue(bone.name, out Transform t) && t != instance.transform)
                    {
                        t.localPosition = bone.position;
                        t.localRotation = bone.rotation;
                    }
                }

                Dictionary<string, Transform> bones = ShortNames(instance.transform);
                var directions = new Dictionary<string, Vector3>();
                foreach (var (from, to) in Segments)
                {
                    if (bones.TryGetValue(from, out Transform a) && bones.TryGetValue(to, out Transform b))
                    {
                        directions[from + ">" + to] = instance.transform.InverseTransformDirection(b.position - a.position).normalized;
                    }
                }

                return directions;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Turns each segment of the Leshy (parent first) to point where the Mutant's points.</summary>
        private static void MatchReference(Transform root, Dictionary<string, Vector3> reference)
        {
            Dictionary<string, Transform> bones = ShortNames(root);
            foreach (var (from, to) in Segments)
            {
                if (!reference.TryGetValue(from + ">" + to, out Vector3 target)
                    || !bones.TryGetValue(from, out Transform a) || !bones.TryGetValue(to, out Transform b))
                {
                    continue;
                }

                Vector3 now = b.position - a.position;
                if (now.sqrMagnitude < 1e-8f)
                {
                    continue;
                }

                a.rotation = Quaternion.FromToRotation(now, root.TransformDirection(target)) * a.rotation;
            }
        }

        private static Avatar BuildLeshyHumanAvatar(GameObject modelPrefab, Dictionary<string, Vector3> reference)
        {
            GameObject instance = Object.Instantiate(modelPrefab);
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                Transform root = animator.transform;
                MatchReference(root, reference);
                var human = new List<HumanBone>();
                var skeleton = new List<SkeletonBone>();
                foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
                {
                    skeleton.Add(new SkeletonBone { name = bone.name, position = bone.localPosition, rotation = bone.localRotation, scale = bone.localScale });
                    string shortName = bone.name.StartsWith("mixamorig:") ? bone.name.Substring("mixamorig:".Length) : null;
                    if (shortName != null && HumanMap.TryGetValue(shortName, out string humanName))
                    {
                        human.Add(new HumanBone { boneName = bone.name, humanName = humanName, limit = new HumanLimit { useDefaultValues = true } });
                    }
                }

                var description = new HumanDescription
                {
                    human = human.ToArray(),
                    skeleton = skeleton.ToArray(),
                    upperArmTwist = 0.5f,
                    lowerArmTwist = 0.5f,
                    upperLegTwist = 0.5f,
                    lowerLegTwist = 0.5f,
                    armStretch = 0.05f,
                    legStretch = 0.05f,
                    feetSpacing = 0f,
                    hasTranslationDoF = false,
                };
                Avatar avatar = AvatarBuilder.BuildHumanAvatar(root.gameObject, description);
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                {
                    Debug.LogError($"LeshyMutantSetup: the Leshy's humanoid avatar is not valid ({human.Count} bones mapped).");
                    return null;
                }

                avatar.name = "LeshyHumanForBaking";
                return avatar;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // ---- bake ----

        private static Measured BakeOnLeshy(GameObject modelPrefab, Avatar human, AnimationClip mixamo, string name, bool loop)
        {
            GameObject instance = Object.Instantiate(modelPrefab);
            bool sampling = false;
            try
            {
                Animator animator = instance.GetComponentInChildren<Animator>();
                animator.runtimeAnimatorController = null;
                animator.avatar = human;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                Transform root = animator.transform;
                Transform leftHand = Bone(root, "LeftHand"), rightHand = Bone(root, "RightHand");
                Transform leftFoot = Bone(root, "LeftFoot"), rightFoot = Bone(root, "RightFoot");

                // Edit-mode sampling through the humanoid avatar (a PlayableGraph doesn't move the bones here).
                AnimationMode.StartAnimationMode();
                sampling = true;
                var recorder = new GameObjectRecorder(root.gameObject);
                recorder.BindComponentsOfType<Transform>(root.gameObject, true);

                int frames = Mathf.Max(2, Mathf.RoundToInt(mixamo.length * Fps));
                float dt = 1f / Fps;
                var hands = new List<(Vector3 left, Vector3 right)>();
                var feet = new List<(Vector3 left, Vector3 right)>();
                var toes = new List<float>();
                Transform leftToe = Bone(root, "LeftToeBase"), rightToe = Bone(root, "RightToeBase");
                for (int i = 0; i <= frames; i++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(animator.gameObject, mixamo, Mathf.Min(i * dt, mixamo.length));
                    AnimationMode.EndSampling();
                    recorder.TakeSnapshot(i == 0 ? 0f : dt);
                    hands.Add((root.InverseTransformPoint(leftHand.position), root.InverseTransformPoint(rightHand.position)));
                    feet.Add((root.InverseTransformPoint(leftFoot.position), root.InverseTransformPoint(rightFoot.position)));
                    toes.Add(Mathf.Min(root.InverseTransformPoint(leftToe.position).y, root.InverseTransformPoint(rightToe.position).y));
                }

                var clip = new AnimationClip { frameRate = Fps, name = "Leshy_M_" + name };
                recorder.SaveToClip(clip, Fps);
                recorder.ResetRecording();
                AnimationMode.StopAnimationMode();
                sampling = false;
                KeepBonesOnly(clip);
                AnimationCurve travel = null;
                if (name == "JumpAttack")
                {
                    LowerTheLeap(clip, Bone(root, "Hips"));
                    travel = ForwardTravel(mixamo, animator.humanScale);
                    TakeOutTravel(clip, Bone(root, "Hips"), root, travel);
                }

                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                string path = Folder + clip.name + ".anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (existing != null)
                {
                    // In place, so the controller and prefabs keep their reference.
                    EditorUtility.CopySerialized(clip, existing);
                    clip = existing;
                    EditorUtility.SetDirty(clip);
                }
                else
                {
                    AssetDatabase.CreateAsset(clip, path);
                }

                var measured = new Measured
                {
                    Clip = clip,
                    Length = frames * dt,
                    HitTime = name == "JumpAttack" ? LowestHands(hands, dt) : FastestHand(hands, dt),
                    GroundSpeed = PlantedFootSpeed(feet, dt),
                };
                if (travel != null)
                {
                    float total = travel.Evaluate(measured.Length);
                    measured.LeapDistance = Mathf.Max(0f, total);
                    var share = new AnimationCurve();
                    foreach (Keyframe key in travel.keys)
                    {
                        share.AddKey(key.time, total > 0.01f ? Mathf.Clamp01(key.value / total) : 0f);
                    }

                    measured.LeapCurve = share;
                    int hit = Mathf.Clamp(Mathf.RoundToInt(measured.HitTime / dt), 0, hands.Count - 1);
                    float handsZ = (hands[hit].left.z + hands[hit].right.z) * 0.5f;
                    measured.HandsReach = Mathf.Max(0.5f, handsZ - travel.Evaluate(measured.HitTime));
                }

                return measured;
            }
            finally
            {
                if (sampling)
                {
                    AnimationMode.StopAnimationMode();
                }

                Object.DestroyImmediate(instance);
            }
        }

        private static Transform Bone(Transform root, string shortName) => LeshyModelSetup.FindBone(root, shortName);

        /// <summary>Only the skeleton's rotations, and the hips' position - the rest are constants or not bones.</summary>
        private static void KeepBonesOnly(AnimationClip clip)
        {
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                string bone = binding.path.Contains("/") ? binding.path.Substring(binding.path.LastIndexOf('/') + 1) : binding.path;
                bool isBone = bone.StartsWith("mixamorig:");
                bool rotation = binding.propertyName.StartsWith("m_LocalRotation");
                bool hipsPosition = bone == "mixamorig:Hips" && binding.propertyName.StartsWith("m_LocalPosition");
                if (!isBone || !(rotation || hipsPosition))
                {
                    AnimationUtility.SetEditorCurve(clip, binding, null);
                }
            }
        }

        /// <summary>How far forward (m, his size) Mixamo's body has travelled at each moment of the clip - the
        /// humanoid root (RootT.z) from its start, sampled at Fps.</summary>
        private static AnimationCurve ForwardTravel(AnimationClip mixamo, float humanScale)
        {
            AnimationCurve rootZ = AnimationUtility.GetEditorCurve(mixamo, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.z"));
            var travel = new AnimationCurve();
            if (rootZ == null)
            {
                Debug.LogWarning("LeshyMutantSetup: the jump attack has no RootT.z curve - left in the clip.");
                travel.AddKey(0f, 0f);
                return travel;
            }

            float start = rootZ.Evaluate(0f);
            int frames = Mathf.Max(2, Mathf.RoundToInt(mixamo.length * Fps));
            for (int i = 0; i <= frames; i++)
            {
                float t = Mathf.Min(i / Fps, mixamo.length);
                travel.AddKey(new Keyframe(t, (rootZ.Evaluate(t) - start) * humanScale));
            }

            for (int i = 0; i < travel.length; i++)
            {
                travel.SmoothTangents(i, 0f);
            }

            return travel;
        }

        /// <summary>The body's forward travel taken out of the clip's hips (the clip then plays in place) - the boss
        /// moves him along it instead, towards his target; otherwise he flew 4 m on and snapped back when it ended.</summary>
        private static void TakeOutTravel(AnimationClip clip, Transform hips, Transform root, AnimationCurve travel)
        {
            if (hips == null || hips.parent == null)
            {
                return;
            }

            Vector3 perMetre = hips.parent.InverseTransformVector(root.forward); // the hips' local change per metre forward
            string[] axes = { "x", "y", "z" };
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (!binding.path.EndsWith("mixamorig:Hips") || !binding.propertyName.StartsWith("m_LocalPosition."))
                {
                    continue;
                }

                int axis = System.Array.IndexOf(axes, binding.propertyName.Substring("m_LocalPosition.".Length));
                if (axis < 0 || Mathf.Abs(perMetre[axis]) < 1e-6f)
                {
                    continue;
                }

                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                Keyframe[] keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value -= travel.Evaluate(keys[i].time) * perMetre[axis];
                }

                curve.keys = keys;
                for (int i = 0; i < curve.length; i++)
                {
                    curve.SmoothTangents(i, 0f);
                }

                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
        }

        /// <summary>The jump attack's leap at JumpHeightScale: the hips' rise above where they start is scaled
        /// (the crouch and the landing below it stay as they are).</summary>
        private static void LowerTheLeap(AnimationClip clip, Transform hips)
        {
            if (hips == null || hips.parent == null)
            {
                return;
            }

            // Which of the hips' local axes is up in the world (the armature may be turned).
            Vector3 up = hips.parent.InverseTransformDirection(Vector3.up);
            int axis = Mathf.Abs(up.x) > Mathf.Abs(up.y) ? (Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : 2) : (Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2);
            float sign = Mathf.Sign(up[axis]);
            string property = "m_LocalPosition." + "xyz"[axis];
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName != property || !binding.path.EndsWith("mixamorig:Hips"))
                {
                    continue;
                }

                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve == null || curve.length == 0)
                {
                    continue;
                }

                float start = curve.keys[0].value;
                Keyframe[] keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    float rise = (keys[i].value - start) * sign;
                    if (rise > 0f)
                    {
                        keys[i].value = start + rise * JumpHeightScale * sign;
                        keys[i].inTangent *= JumpHeightScale;
                        keys[i].outTangent *= JumpHeightScale;
                    }
                }

                curve.keys = keys;
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
        }

        /// <summary>The time the faster hand moves fastest (the blow lands), in the first 85 % of the clip.</summary>
        private static float FastestHand(List<(Vector3 left, Vector3 right)> hands, float dt)
        {
            float best = 0f, time = 0f;
            int end = Mathf.Max(2, Mathf.RoundToInt(hands.Count * 0.85f));
            for (int i = 1; i < end; i++)
            {
                float speed = Mathf.Max((hands[i].left - hands[i - 1].left).magnitude, (hands[i].right - hands[i - 1].right).magnitude) / dt;
                if (speed > best)
                {
                    best = speed;
                    time = i * dt;
                }
            }

            return time;
        }

        /// <summary>The time both hands are lowest (the jump attack lands), after the first quarter.</summary>
        private static float LowestHands(List<(Vector3 left, Vector3 right)> hands, float dt)
        {
            float best = float.MaxValue, time = 0f;
            for (int i = hands.Count / 4; i < hands.Count; i++)
            {
                float height = (hands[i].left.y + hands[i].right.y) * 0.5f;
                if (height < best)
                {
                    best = height;
                    time = i * dt;
                }
            }

            return time;
        }

        /// <summary>How fast the planted (lower) foot slides back under the in-place body - the ground speed the
        /// clip shows (m/s, in the Leshy's size).</summary>
        private static float PlantedFootSpeed(List<(Vector3 left, Vector3 right)> feet, float dt)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 1; i < feet.Count; i++)
            {
                bool leftPlanted = feet[i].left.y < feet[i].right.y;
                float now = leftPlanted ? feet[i].left.z : feet[i].right.z;
                float before = leftPlanted ? feet[i - 1].left.z : feet[i - 1].right.z;
                float back = (before - now) / dt;
                if (back > 0f)
                {
                    sum += back;
                    count++;
                }
            }

            return count > 0 ? sum / count : 0f;
        }

        // ---- controller ----

        /// <summary>True when the baked clips are there (LeshyAnimationSetup then leaves the controller to this).</summary>
        public static bool IsBaked => AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "Leshy_M_Idle.anim") != null;

        public static void BuildController()
        {
            AnimationClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "Leshy_M_" + name + ".anim");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"LeshyMutantSetup: {ControllerPath} not found (NAV > Characters > Build Leshy Animations).");
                return;
            }

            // Cleared in place - its GUID is held by Leshy_Model and the boss.
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                controller.RemoveParameter(parameter);
            }

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            {
                machine.RemoveAnyStateTransition(transition);
            }

            foreach (ChildAnimatorState child in machine.states)
            {
                machine.RemoveState(child.state);
            }

            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
            {
                if (sub is BlendTree)
                {
                    AssetDatabase.RemoveObjectFromAsset(sub);
                    Object.DestroyImmediate(sub, true);
                }
            }

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            foreach (string trigger in new[] { "Slam", "Sweep", "Punch", "Roar", "Hit", "Die" })
            {
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            }

            controller.AddParameter("TurnLeft", AnimatorControllerParameterType.Bool);
            controller.AddParameter("TurnRight", AnimatorControllerParameterType.Bool);

            // Thresholds in his own speeds (the clips' ground speeds are much higher at 4.6 m - LeshyAnimator plays
            // them slower to match): all walk at his patrol speed, all run at an enraged chase.
            BlendSpeeds(out float walk, out float run);

            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walk"), walk);
            tree.AddChild(Clip("Run"), run);
            machine.defaultState = locomotion;

            AddAction(machine, locomotion, Clip("JumpAttack"), "Attack_Slam", "Slam", 0.25f, true);
            AddAction(machine, locomotion, Clip("Swiping"), "Attack_Sweep", "Sweep", 0.25f, true);
            AddAction(machine, locomotion, Clip("Punch"), "Attack_Punch", "Punch", 0.2f, true);
            AddAction(machine, locomotion, Clip("Roaring"), "Roar", "Roar", 0.3f, true);
            AddAction(machine, locomotion, AssetDatabase.LoadAssetAtPath<AnimationClip>(OwnHitReact), "HitReact", "Hit", 0.15f, false);

            // Dying: only the lead-in to the ragdoll (LeshyAnimator hands the body over after a moment).
            AnimatorState die = machine.AddState("Die");
            die.motion = Clip("Dying");
            AnimatorStateTransition toDie = machine.AddAnyStateTransition(die);
            toDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            toDie.hasExitTime = false;
            toDie.duration = 0.2f;
            toDie.canTransitionToSelf = false;

            // Stepping on the spot while the agent swings him round.
            AddTurn(machine, locomotion, Clip("TurnLeft"), "TurnLeft");
            AddTurn(machine, locomotion, Clip("TurnRight"), "TurnRight");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private const string CreaturePath = "Assets/NAV/ScriptableObjects/Creatures/LeshyCreature.asset";
        private const float EnragedMove = 1.3f; // LeshyBoss._rageMoveSpeed default

        /// <summary>His patrol speed (all walk) and an enraged chase (all run), from LeshyCreature.</summary>
        internal static void BlendSpeeds(out float walk, out float run)
        {
            var creature = AssetDatabase.LoadAssetAtPath<NAV.Gameplay.AI.CreatureDefinition>(CreaturePath);
            walk = creature != null ? creature.MoveSpeed : 1.1f;
            run = creature != null ? creature.MoveSpeed * creature.ChaseSpeedMultiplier * EnragedMove : 2.15f;
            run = Mathf.Max(walk + 0.3f, run);
        }

        private static void AddAction(AnimatorStateMachine machine, AnimatorState locomotion, AnimationClip clip, string stateName, string trigger, float blendIn, bool fromAnyState)
        {
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            AnimatorStateTransition enter = fromAnyState ? machine.AddAnyStateTransition(state) : locomotion.AddTransition(state);
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.hasExitTime = false;
            enter.duration = blendIn;
            enter.hasFixedDuration = true;

            AnimatorStateTransition back = state.AddTransition(locomotion);
            back.hasExitTime = true;
            back.exitTime = 0.92f;
            back.duration = 0.35f;
            back.hasFixedDuration = true;
        }

        private static void AddTurn(AnimatorStateMachine machine, AnimatorState locomotion, AnimationClip clip, string flag)
        {
            AnimatorState state = machine.AddState(flag);
            state.motion = clip;
            AnimatorStateTransition enter = locomotion.AddTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, flag);
            enter.hasExitTime = false;
            enter.duration = 0.25f;
            AnimatorStateTransition back = state.AddTransition(locomotion);
            back.AddCondition(AnimatorConditionMode.IfNot, 0f, flag);
            back.hasExitTime = false;
            back.duration = 0.3f;
        }

        // ---- the boss ----

        /// <summary>The slam's leap and where its hands strike, on LeshyBoss (also used by LeshyBossSetup).</summary>
        internal static void ApplyLeap(SerializedObject boss, LeshyMutantSpeeds speeds)
        {
            boss.FindProperty("_slam.Reach").floatValue = speeds.SlamReach;
            boss.FindProperty("_leapCurve").animationCurveValue = speeds.LeapCurve;
            boss.FindProperty("_leapDistance").floatValue = speeds.LeapDistance;
        }

        private static void ApplyToBoss(Dictionary<string, Measured> baked)
        {
            LeshyMutantSpeeds speeds = AssetDatabase.LoadAssetAtPath<LeshyMutantSpeeds>(LeshyMutantSpeeds.Path);
            if (speeds == null)
            {
                speeds = ScriptableObject.CreateInstance<LeshyMutantSpeeds>();
                AssetDatabase.CreateAsset(speeds, LeshyMutantSpeeds.Path);
            }

            speeds.Walk = Mathf.Max(0.3f, baked["Walk"].GroundSpeed);
            speeds.Run = Mathf.Max(speeds.Walk + 0.5f, baked["Run"].GroundSpeed);
            speeds.SlamHit = baked["JumpAttack"].HitTime;
            speeds.SlamLength = baked["JumpAttack"].Length;
            speeds.SweepHit = baked["Swiping"].HitTime;
            speeds.SweepLength = baked["Swiping"].Length;
            speeds.PunchHit = baked["Punch"].HitTime;
            speeds.PunchLength = baked["Punch"].Length;
            speeds.RoarLength = baked["Roaring"].Length;
            speeds.LeapCurve = baked["JumpAttack"].LeapCurve ?? speeds.LeapCurve;
            speeds.LeapDistance = baked["JumpAttack"].LeapDistance;
            speeds.SlamReach = baked["JumpAttack"].HandsReach;
            EditorUtility.SetDirty(speeds);
            AssetDatabase.SaveAssets();

            // The blend tree's thresholds follow the measured speeds.
            BuildController();

            GameObject root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                LeshyBoss boss = root.GetComponent<LeshyBoss>();
                var so = new SerializedObject(boss);
                void Blow(string field, float hit, float length)
                {
                    SerializedProperty blow = so.FindProperty(field);
                    blow.FindPropertyRelative("HitDelay").floatValue = hit;
                    blow.FindPropertyRelative("Duration").floatValue = length;
                }

                Blow("_slam", speeds.SlamHit, speeds.SlamLength);
                Blow("_sweep", speeds.SweepHit, speeds.SweepLength);
                Blow("_punch", speeds.PunchHit, speeds.PunchLength);
                so.FindProperty("_roarSeconds").floatValue = speeds.RoarLength;
                ApplyLeap(so, speeds);
                so.ApplyModifiedPropertiesWithoutUndo();

                LeshyAnimator animator = root.GetComponentInChildren<LeshyAnimator>();
                var anim = new SerializedObject(animator);
                anim.FindProperty("_walkClipSpeed").floatValue = speeds.Walk;
                anim.FindProperty("_runClipSpeed").floatValue = speeds.Run;
                BlendSpeeds(out float walkBlend, out float runBlend);
                anim.FindProperty("_walkBlendSpeed").floatValue = walkBlend;
                anim.FindProperty("_runBlendSpeed").floatValue = runBlend;
                // The big clips at his slow speeds play at ~0.35 - allow it (feet planted rather than sliding).
                anim.FindProperty("_walkPlaybackRange").vector2Value = new Vector2(0.25f, 1.8f);
                anim.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
