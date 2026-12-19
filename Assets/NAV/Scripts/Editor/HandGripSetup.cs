using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NAV.Presentation.Animation;
using NAV.Presentation.Equipment;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Animation > Setup Hero Hand Grip: adds HandGrip to the character (the object with
    /// HeldItemView), stores the open-hand rest rotations of both index chains from the model
    /// asset, and moves the B-handProp.R/.L sockets into the middle of the ring the curled
    /// fingers make (a circle fitted through the second and third finger joints and the tip, in
    /// the hand's own up/forward plane - the grip runs along the hand's right axis). Re-run
    /// after changing HandGrip's curl. Saves the scene.
    /// </summary>
    internal static class HandGripSetup
    {
        [MenuItem("NAV/Animation/Setup Hero Hand Grip")]
        private static void Setup()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("HandGripSetup: exit Play Mode first.");
                return;
            }

            HeldItemView view = Object.FindAnyObjectByType<HeldItemView>(FindObjectsInactive.Include);
            Animator character = view != null ? view.GetComponent<Animator>() : null;
            GameObject source = character != null ? PrefabUtility.GetCorrespondingObjectFromSource(character.gameObject) : null;
            if (character == null || !character.isHuman || source == null)
            {
                Debug.LogError("HandGripSetup: no humanoid character with HeldItemView (an instance of its model) in the open scene.");
                return;
            }

            HandGrip grip = character.GetComponent<HandGrip>() ?? character.gameObject.AddComponent<HandGrip>();
            if (!FitGrip(grip, character, source))
            {
                return;
            }

            EditorSceneManager.MarkSceneDirty(character.gameObject.scene);
            EditorSceneManager.SaveScene(character.gameObject.scene);
            Debug.Log($"HandGripSetup: HandGrip on '{character.name}', hand sockets moved into the grip. Scene saved.");
        }

        /// <summary>Fits a HandGrip to a humanoid character from its model asset (source - the FBX root with the
        /// Animator, open T-pose): the fingers' rest rotations, the curl axes, and the B-handProp.R/.L sockets under the
        /// hands moved into the curled fist's ring. Used for the hero and the village residents (NpcToolsSetup).</summary>
        internal static bool FitGrip(HandGrip grip, Animator character, GameObject source)
        {
            Vector3 curl = new SerializedObject(grip).FindProperty("_curl").vector3Value;

            // The model asset in its own (open, T-pose) pose: rest rotations and the ring centres.
            GameObject model = Object.Instantiate(source);
            model.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var animator = model.GetComponent<Animator>();
                Quaternion[] rightRest = Rest(animator, HandGrip.FingerBones(true));
                Quaternion[] leftRest = Rest(animator, HandGrip.FingerBones(false));
                if (rightRest == null || leftRest == null)
                {
                    Debug.LogError("HandGripSetup: the model has no index finger chains (Proximal/Intermediate/Distal) in its avatar.");
                    return false;
                }

                Undo.RecordObject(grip, "Setup Hand Grip");
                grip.EditorSetRest(rightRest, leftRest);
                // The thumbs close over the index finger (HandGrip fits their swing per body at runtime).
                Quaternion[] rightThumb = Rest(animator, HandGrip.ThumbBones(true));
                Quaternion[] leftThumb = Rest(animator, HandGrip.ThumbBones(false));
                grip.EditorSetThumbRest(rightThumb ?? new Quaternion[0], leftThumb ?? new Quaternion[0]);
                EditorUtility.SetDirty(grip);

                Vector3 rightAxis = GripAxis(animator, true);
                Vector3 leftAxis = GripAxis(animator, false);
                grip.EditorSetAxes(rightAxis, leftAxis);
                PlaceSocket(character, animator, true, curl, rightAxis);
                PlaceSocket(character, animator, false, curl, leftAxis);
                grip.EditorSetSockets(
                    character.GetBoneTransform(HumanBodyBones.RightHand).Find("B-handProp.R"),
                    character.GetBoneTransform(HumanBodyBones.LeftHand).Find("B-handProp.L"));
            }
            finally
            {
                Object.DestroyImmediate(model);
            }


            return true;
        }

        private static Quaternion[] Rest(Animator animator, HumanBodyBones[] bones)
        {
            var rest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Transform bone = animator.GetBoneTransform(bones[i]);
                if (bone == null)
                {
                    return null;
                }

                rest[i] = bone.localRotation;
            }

            return rest;
        }

        /// <summary>The grip axis of a hand in its own space: from the little finger's knuckle to the index's (the line a
        /// handle lies along across the palm), signed so that turning the fingers about it by a positive angle closes
        /// them toward the thumb (2026-12-06: the developer's heroes - the old Mixamo hand curled about its right axis).</summary>
        internal static Vector3 GripAxis(Animator model, bool right)
        {
            Transform hand = model.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform index = model.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            Transform little = model.GetBoneTransform(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
            Transform tip = model.GetBoneTransform(right ? HumanBodyBones.RightIndexDistal : HumanBodyBones.LeftIndexDistal);
            Vector3 axis = (index.position - little.position).normalized;
            // Which way closes (2026-12-07, developer: "the hand takes the handle from the outside"): the old test - the
            // fingertip turned +30 deg should come nearer the thumb's base - picked the wrong sign on these hands, so the
            // fingers bent back over the knuckles and the handle lay on the back of the hand. Now the avatar's own
            // finger muscle says it: the index tip's move from stretched (+1) to curled (-1), across the finger, is the
            // palm's side; a positive turn about the axis must move the tip that way.
            Vector3 palm = PalmSide(model, right);
            Vector3 finger = (tip.position - index.position).normalized;
            if (palm != Vector3.zero && Vector3.Dot(Vector3.Cross(axis, finger), palm) < 0f)
            {
                axis = -axis;
            }

            return hand.InverseTransformDirection(axis);
        }

        /// <summary>The palm's side of the hand in world space (the model as it stands): where the index fingertip goes
        /// when the avatar's "Index Stretched" muscles go from open to curled, across the finger. Posed on a copy.</summary>
        private static Vector3 PalmSide(Animator model, bool right)
        {
            GameObject copy = Object.Instantiate(model.gameObject);
            copy.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                copy.transform.SetPositionAndRotation(model.transform.position, model.transform.rotation);
                var animator = copy.GetComponent<Animator>();
                Transform hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                Transform index = animator.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
                Transform tip = animator.GetBoneTransform(right ? HumanBodyBones.RightIndexDistal : HumanBodyBones.LeftIndexDistal);
                string side = right ? "Right" : "Left";
                int first = System.Array.IndexOf(HumanTrait.MuscleName, $"{side} Index 1 Stretched");
                int second = System.Array.IndexOf(HumanTrait.MuscleName, $"{side} Index 2 Stretched");
                if (first < 0 || second < 0)
                {
                    return Vector3.zero;
                }

                var handler = new HumanPoseHandler(animator.avatar, copy.transform);
                var pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                pose.muscles[first] = 1f;
                pose.muscles[second] = 1f;
                handler.SetHumanPose(ref pose);
                Vector3 open = hand.InverseTransformPoint(tip.position);
                Vector3 finger = hand.InverseTransformDirection(tip.position - index.position).normalized;
                pose.muscles[first] = -1f;
                pose.muscles[second] = -1f;
                handler.SetHumanPose(ref pose);
                Vector3 move = hand.InverseTransformPoint(tip.position) - open;
                handler.Dispose();
                Vector3 across = move - finger * Vector3.Dot(move, finger);
                // Back into the model's hand space, then world.
                Transform modelHand = model.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                return modelHand.TransformDirection(across).normalized;
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        /// <summary>Curls the model's four fingers as HandGrip does, fits the ring of the index chain (across the grip
        /// axis) and moves the scene character's socket (B-handProp.R/.L) to its centre, midway across the knuckles, turned
        /// so its up (the weapon's axis) runs along the grip axis toward the index (the blade leaves the fist on the
        /// thumb's side).</summary>
        private static void PlaceSocket(Animator character, Animator model, bool right, Vector3 curl, Vector3 localAxis)
        {
            Transform hand = model.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform index = model.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            Transform little = model.GetBoneTransform(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
            Transform b1 = index;
            Transform b2 = model.GetBoneTransform(right ? HumanBodyBones.RightIndexIntermediate : HumanBodyBones.LeftIndexIntermediate);
            Transform b3 = model.GetBoneTransform(right ? HumanBodyBones.RightIndexDistal : HumanBodyBones.LeftIndexDistal);
            if (b3.childCount == 0)
            {
                Debug.LogWarning($"HandGripSetup: the {(right ? "right" : "left")} finger chain has no end bone - socket left where it was.");
                return;
            }

            Vector3 across = (index.position - little.position).normalized;
            Vector3 middle = (index.position + little.position) * 0.5f;
            Vector3 axis = hand.TransformDirection(localAxis).normalized;
            b1.rotation = Quaternion.AngleAxis(curl.x, axis) * b1.rotation;
            b2.rotation = Quaternion.AngleAxis(curl.y, axis) * b2.rotation;
            b3.rotation = Quaternion.AngleAxis(curl.z, axis) * b3.rotation;

            // A plane across the grip axis: u, v; the ring through the 2nd and 3rd joints and the tip.
            Vector3 u = Vector3.Cross(across, hand.up).sqrMagnitude > 1e-6f ? Vector3.Cross(across, hand.up).normalized : Vector3.Cross(across, hand.forward).normalized;
            Vector3 v = Vector3.Cross(across, u);
            Vector2 P(Vector3 p) => new Vector2(Vector3.Dot(p - middle, u), Vector3.Dot(p - middle, v));
            Vector2 centre = Circumcentre(P(b2.position), P(b3.position), P(b3.GetChild(0).position));
            Vector3 ringCentre = middle + u * centre.x + v * centre.y;

            Transform sceneHand = character.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Transform socket = sceneHand.Find(right ? "B-handProp.R" : "B-handProp.L");
            if (socket == null)
            {
                Debug.LogWarning($"HandGripSetup: no {(right ? "B-handProp.R" : "B-handProp.L")} under {sceneHand.name} - socket not moved.");
                return;
            }

            Undo.RecordObject(socket, "Setup Hand Grip");
            // Model hand space -> the scene hand (same skeleton).
            socket.localPosition = hand.InverseTransformPoint(ringCentre);
            Vector3 upLocal = hand.InverseTransformDirection(across);
            Quaternion localRotation = socket.localRotation;
            socket.localRotation = Quaternion.FromToRotation(localRotation * Vector3.up, upLocal) * localRotation;
        }

        private static Vector2 Circumcentre(Vector2 a, Vector2 b, Vector2 c)
        {
            float d = 2f * (a.x * (b.y - c.y) + b.x * (c.y - a.y) + c.x * (a.y - b.y));
            if (Mathf.Abs(d) < 1e-8f)
            {
                return (a + b + c) / 3f;
            }

            float a2 = a.sqrMagnitude;
            float b2 = b.sqrMagnitude;
            float c2 = c.sqrMagnitude;
            return new Vector2(
                (a2 * (b.y - c.y) + b2 * (c.y - a.y) + c2 * (a.y - b.y)) / d,
                (a2 * (c.x - b.x) + b2 * (a.x - c.x) + c2 * (b.x - a.x)) / d);
        }
    }
}
