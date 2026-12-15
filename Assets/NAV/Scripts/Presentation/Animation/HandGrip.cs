using UnityEngine;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// Closes the character's fingers around a held item's grip. The animator's hand layers
    /// (Kevin Iglesias "HandsClosed") were made for a five-fingered rig; on the hero's Mixamo
    /// rig - one finger chain per hand (Index1-3, which carries all four fingers; no thumb) -
    /// the same muscles over-curl that chain back into the wrist, a lump with no room for a
    /// handle, so weapons looked held in the air.
    ///
    /// Here, for the body worn (refitted whenever the avatar changes), the four fingers wrap from
    /// their rest (open) pose round a handle lying across the palm at their base, and the thumb
    /// closes over the index; HeldItemView's B-handProp sockets go to the handle's axis.
    /// NAV > Animation > Setup Hero Hand Grip captures the rest pose and the curl axis.
    /// The right hand grips whenever the animator's HoldingItem is on, the left one with
    /// HoldingLeftItem or a two-handed / polearm HoldStyle (both hands on the haft). Blended in
    /// and out, applied in LateUpdate after the Animator, so it wins over the hand layers.
    /// Rest rotations are captured from the model asset by the setup (the scene pose can be
    /// any animated frame).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HandGrip : MonoBehaviour
    {
        private static readonly int HoldingItemHash = Animator.StringToHash("HoldingItem");
        private static readonly int HoldingLeftItemHash = Animator.StringToHash("HoldingLeftItem");
        private static readonly int HoldStyleHash = Animator.StringToHash("HoldStyle");

        // WeaponAttackStyle values held with both hands (TwoHanded = 2, Polearm = 3).
        private const int TwoHandedStyle = 2;
        private const int PolearmStyle = 3;

        [Tooltip("Edit-mode only: the curl (degrees) NAV > Animation > Setup Hero Hand Grip uses to place the sockets in the scene. In play the fingers wrap the handle per body (see Grip shape).")]
        [SerializeField] private Vector3 _curl = new(15f, 80f, 95f);
        [Tooltip("How fast the grip closes/opens (weight per second).")]
        [SerializeField, Min(0.1f)] private float _blendSpeed = 10f;

        [Header("Support hand (two-handed weapons, polearms)")]
        [Tooltip("Pull the left hand onto the weapon's haft/handle (two-bone arm IK) - the stance clips were made for another body, so the left fist missed the haft.")]
        [SerializeField] private bool _supportHandIK = true;
        [Tooltip("The right hand's grip socket (B-handProp.R): the weapon's axis runs along its up.")]
        [SerializeField] private Transform _rightSocket;
        [Tooltip("The left hand's grip socket (B-handProp.L): the middle of the left fist's ring.")]
        [SerializeField] private Transform _leftSocket;
        [Tooltip("Least distance between the two fists along the haft (a fist is ~9 cm wide).")]
        [SerializeField, Min(0.05f)] private float _minHandGap = 0.1f;

        [Header("Rest pose (open hand) - filled by the setup from the model")]
        // Four finger chains (index, middle, ring, little) x 3 bones; 2026-12-06 - the developer's heroes have
        // five-fingered hands (the old Mixamo hero had one chain carrying all four fingers).
        [Tooltip("The curl axis in the hand's own space (from the little finger's knuckle to the index's, signed so a positive curl closes the hand) - filled by the setup.")]
        [SerializeField] private Vector3 _rightAxis = Vector3.right;
        [SerializeField] private Vector3 _leftAxis = Vector3.right;
        [SerializeField] private Quaternion[] _rightRest = new Quaternion[12];
        [SerializeField] private Quaternion[] _leftRest = new Quaternion[12];
        [Tooltip("The thumbs' rest rotations (proximal, intermediate, distal) - filled by the setup.")]
        [SerializeField] private Quaternion[] _rightThumbRest = new Quaternion[0];
        [SerializeField] private Quaternion[] _leftThumbRest = new Quaternion[0];

        [Header("Grip shape (fitted per body at runtime)")]
        [Tooltip("Half the thickness (m) of the handle the fingers wrap: the hero's weapons' handles are 4-5 cm thick.")]
        [SerializeField, Range(0.01f, 0.04f)] private float _handleRadius = 0.021f;
        [Tooltip("From a finger joint's centre to the skin on the palm side (m): the fingers stop that far off the handle.")]
        [SerializeField, Range(0f, 0.02f)] private float _fingerDepth = 0.008f;
        [Tooltip("From the knuckles' joint centres to the palm's skin under them (m): the handle lies on the palm that far below them.")]
        [SerializeField, Range(0f, 0.03f)] private float _palmDepth = 0.011f;

        private Animator _animator;
        private Transform _rightHand;
        private Transform _leftHand;
        private Transform[] _rightChain;
        private Transform[] _leftChain;
        private bool _hasHolding;
        private bool _hasHoldingLeft;
        private bool _hasHoldStyle;
        private float _rightWeight;
        private float _leftWeight;
        private readonly Quaternion[] _animated = new Quaternion[12];
        private Transform _leftUpperArm;
        private Transform _leftLowerArm;
        private bool _twoHanded;
        // The held item's reach along the right socket's up: where the left fist may go.
        private Transform _measuredItem;
        private float _hiltMin;
        private float _hiltMax;
        private Avatar _fittedAvatar;
        private readonly Quaternion[] _rightPose = new Quaternion[12];
        private readonly Quaternion[] _leftPose = new Quaternion[12];
        private Transform[] _rightThumb;
        private Transform[] _leftThumb;
        private readonly Quaternion[] _rightThumbPose = new Quaternion[3];
        private readonly Quaternion[] _leftThumbPose = new Quaternion[3];

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (!_animator.isHuman)
            {
                Debug.LogError($"{nameof(HandGrip)} on '{name}' needs a humanoid Animator.", this);
                enabled = false;
                return;
            }

            _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _rightChain = Fingers(true);
            _leftChain = Fingers(false);
            if (_rightChain == null || _leftChain == null || _rightRest == null || _rightRest.Length != _rightChain.Length || _leftRest == null || _leftRest.Length != _leftChain.Length)
            {
                Debug.LogError($"{nameof(HandGrip)} on '{name}': no index finger chain or no rest pose - run NAV > Animation > Setup Hero Hand Grip.", this);
                enabled = false;
                return;
            }

            _rightThumb = Bones(ThumbBones(true));
            _leftThumb = Bones(ThumbBones(false));
            if (_rightThumbRest == null || _rightThumbRest.Length != 3 || _leftThumbRest == null || _leftThumbRest.Length != 3)
            {
                _rightThumb = null;
                _leftThumb = null;
            }

            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _leftLowerArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            if (_supportHandIK && (_rightSocket == null || _leftSocket == null))
            {
                Debug.LogWarning($"{nameof(HandGrip)} on '{name}': no hand sockets assigned - the left hand won't be pulled onto two-handed weapons (run NAV > Animation > Setup Hero Hand Grip).", this);
                _supportHandIK = false;
            }

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                _hasHolding |= parameter.nameHash == HoldingItemHash;
                _hasHoldingLeft |= parameter.nameHash == HoldingLeftItemHash;
                _hasHoldStyle |= parameter.nameHash == HoldStyleHash;
            }
        }

        /// <summary>The four finger chains of a hand, 3 bones each (index, middle, ring, little), in that order.</summary>
        public static HumanBodyBones[] FingerBones(bool right) => right
            ? new[]
            {
                HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
                HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
                HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
                HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal,
            }
            : new[]
            {
                HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
                HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
                HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
                HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
            };

        /// <summary>The thumb chain of a hand: proximal, intermediate, distal.</summary>
        public static HumanBodyBones[] ThumbBones(bool right) => right
            ? new[] { HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal }
            : new[] { HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal };

        private Transform[] Fingers(bool right) => Bones(FingerBones(right));

        private Transform[] Bones(HumanBodyBones[] ids)
        {
            var bones = new Transform[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                bones[i] = _animator.GetBoneTransform(ids[i]);
                if (bones[i] == null)
                {
                    return null;
                }
            }

            return bones;
        }

        private void LateUpdate()
        {
            FitSocketsToBody();

            bool right = _hasHolding && _animator.GetBool(HoldingItemHash);
            int style = _hasHoldStyle ? _animator.GetInteger(HoldStyleHash) : 0;
            bool twoHanded = right && (style == TwoHandedStyle || style == PolearmStyle);
            bool left = (_hasHoldingLeft && _animator.GetBool(HoldingLeftItemHash)) || twoHanded;
            // Keeps reaching for the haft while the grip opens after letting go.
            _twoHanded = twoHanded || (_twoHanded && _leftWeight > 0f);

            float step = _blendSpeed * Time.deltaTime;
            _rightWeight = Mathf.MoveTowards(_rightWeight, right ? 1f : 0f, step);
            _leftWeight = Mathf.MoveTowards(_leftWeight, left ? 1f : 0f, step);
            if (_supportHandIK && _twoHanded && _leftWeight > 0f)
            {
                ReachForHaft(_leftWeight);
            }

            Apply(_rightHand, _rightChain, _rightPose, _rightWeight, _rightThumb, _rightThumbPose);
            Apply(_leftHand, _leftChain, _leftPose, _leftWeight, _leftThumb, _leftThumbPose);
        }

        /// <summary>2026-12-06 (the developer: "the grip is rubbish"): each body gets its own grip. The fixed curl
        /// shut both heroes' fingers into a fist ~3 cm across, round handles 4-5 cm thick, so the fingertips came
        /// out through the wood, the thumb stood up, and the warrior woman's hand - a quarter shorter than the
        /// hero's (knuckles 10.4 cm from the wrist, his 14.1 cm) - closed past the handle. Each time the avatar
        /// changes (CharacterAppearanceView swaps it with the body) both hands are fitted again.</summary>
        private void FitSocketsToBody()
        {
            if (_animator.avatar == _fittedAvatar)
            {
                return;
            }

            _fittedAvatar = _animator.avatar;
            Fit(_rightHand, _rightChain, _rightRest, _rightAxis, _rightSocket, _rightThumb, _rightThumbRest, _rightPose, _rightThumbPose);
            Fit(_leftHand, _leftChain, _leftRest, _leftAxis, _leftSocket, _leftThumb, _leftThumbRest, _leftPose, _leftThumbPose);
        }

        /// <summary>Fits one hand round a handle: a cylinder of <see cref="_handleRadius"/> lying across the palm at
        /// the base of the fingers (along the line from the index's knuckle to the little finger's). From the open
        /// rest pose each finger bone turns toward the palm until the next joint (or the fingertip) lies on the
        /// handle's surface, so the fingers wrap it whatever their length. The thumb swings over the index finger's
        /// middle bone. The socket (where the item hangs; its up along the handle) goes to the cylinder's axis.
        /// The poses are stored in hand space and put back the frame's animated pose.</summary>
        private void Fit(Transform hand, Transform[] chain, Quaternion[] rest, Vector3 localAxis, Transform socket,
            Transform[] thumb, Quaternion[] thumbRest, Quaternion[] pose, Quaternion[] thumbPose)
        {
            if (hand == null)
            {
                return;
            }

            bool hasThumb = thumb != null;
            var thumbAnimated = new Quaternion[3];
            for (int i = 0; i < chain.Length; i++)
            {
                _animated[i] = chain[i].localRotation;
                chain[i].localRotation = rest[i];
            }

            for (int i = 0; hasThumb && i < 3; i++)
            {
                thumbAnimated[i] = thumb[i].localRotation;
                thumb[i].localRotation = thumbRest[i];
            }

            Vector3 curlAxis = hand.TransformDirection(localAxis).normalized;
            Vector3 across = (chain[0].position - chain[9].position).normalized;
            Vector3 knuckles = Vector3.zero;
            Vector3 along = Vector3.zero;
            for (int f = 0; f < chain.Length; f += 3)
            {
                knuckles += chain[f].position * 0.25f;
                along += (chain[f + 1].position - chain[f].position).normalized;
            }

            along = (along - across * Vector3.Dot(along, across)).normalized;
            // Where a fingertip goes as the finger closes: the palm's side.
            Vector3 palm = Vector3.Cross(curlAxis, along).normalized;
            Vector3 centre = knuckles + palm * (_handleRadius + _palmDepth);
            float wrap = _handleRadius + _fingerDepth;

            for (int f = 0; f < chain.Length; f += 3)
            {
                for (int b = f; b < f + 3; b++)
                {
                    Transform next = b < f + 2 ? chain[b + 1] : null;
                    WrapBone(chain[b], () => next != null ? next.position : Tip(chain[b], chain[b - 1]), curlAxis, centre, across, wrap, MaxBend[b - f]);
                }
            }

            for (int i = 0; i < chain.Length; i++)
            {
                pose[i] = chain[i].localRotation;
            }

            if (hasThumb)
            {
                Vector3 joint = chain[1].position;
                Vector3 radial = joint - centre;
                radial -= across * Vector3.Dot(radial, across);
                FitThumb(thumb, thumbRest, thumbPose, joint + radial.normalized * _fingerDepth * 1.5f);
            }

            if (socket != null && socket.parent == hand)
            {
                socket.position = centre;
            }

            for (int i = 0; i < chain.Length; i++)
            {
                chain[i].localRotation = _animated[i];
            }

            for (int i = 0; hasThumb && i < 3; i++)
            {
                thumb[i].localRotation = thumbAnimated[i];
            }
        }

        // Most a finger's bones may bend (degrees): first, second, third.
        private static readonly float[] MaxBend = { 95f, 110f, 90f };

        /// <summary>Turns a finger bone toward the palm, a degree at a time, until the point it carries (the next
        /// joint or the tip) is on the handle's surface - or stops coming nearer to it.</summary>
        private static void WrapBone(Transform bone, System.Func<Vector3> carried, Vector3 axis, Vector3 centre, Vector3 across, float wrap, float maxBend)
        {
            float Distance()
            {
                Vector3 offset = carried() - centre;
                return (offset - across * Vector3.Dot(offset, across)).magnitude;
            }

            float last = Distance();
            for (float bent = 0f; bent < maxBend && last > wrap; bent += 1f)
            {
                Turn(bone, axis, 1f);
                float now = Distance();
                if (now > last + 1e-5f)
                {
                    Turn(bone, axis, -1f);
                    return;
                }

                last = now;
            }
        }

        private static Vector3 Tip(Transform distal, Transform before) => distal.childCount > 0
            ? distal.GetChild(0).position
            : distal.position + (distal.position - before.position) * 0.8f;

        /// <summary>Swings the thumb from its rest pose about the axis that carries its tip toward
        /// <paramref name="target"/> (just outside the index finger's middle bone: the thumb closes over the index,
        /// round the handle); the first bone takes the swing, the other two bend a little after it.</summary>
        private static void FitThumb(Transform[] thumb, Quaternion[] thumbRest, Quaternion[] thumbPose, Vector3 target)
        {
            PoseThumb(thumb, thumbRest, Vector3.up, 0f);
            Vector3 swingAxis = Vector3.Cross(Tip(thumb[2], thumb[1]) - thumb[0].position, target - thumb[0].position);
            float bestAngle = 0f;
            if (swingAxis.sqrMagnitude > 1e-10f)
            {
                swingAxis.Normalize();
                float best = float.MaxValue;
                for (float angle = 0f; angle <= 120f; angle += 2f)
                {
                    PoseThumb(thumb, thumbRest, swingAxis, angle);
                    float distance = Vector3.Distance(Tip(thumb[2], thumb[1]), target);
                    if (distance < best)
                    {
                        best = distance;
                        bestAngle = angle;
                    }
                }
            }

            PoseThumb(thumb, thumbRest, swingAxis, bestAngle);
            for (int i = 0; i < 3; i++)
            {
                thumbPose[i] = thumb[i].localRotation;
            }
        }

        private static void PoseThumb(Transform[] thumb, Quaternion[] thumbRest, Vector3 axis, float angle)
        {
            for (int i = 0; i < 3; i++)
            {
                thumb[i].localRotation = thumbRest[i];
            }

            if (angle == 0f)
            {
                return;
            }

            Turn(thumb[0], axis, angle);
            Turn(thumb[1], axis, angle * 0.25f);
            Turn(thumb[2], axis, angle * 0.35f);
        }

        /// <summary>Puts the left fist on the weapon's axis (the right socket's up line) where the
        /// animated left hand is nearest to it - kept a fist's width from the right hand, and off
        /// the blade/head (the held MeleeHitbox) and beyond the butt. The fist's ring turns to lie
        /// along the haft (keeping its roll); the arm reaches with two-bone IK.</summary>
        private void ReachForHaft(float weight)
        {
            if (_rightSocket.childCount == 0 || _leftUpperArm == null || _leftLowerArm == null)
            {
                return;
            }

            MeasureHeldItem(_rightSocket.GetChild(0));
            Vector3 origin = _rightSocket.position;
            Vector3 axis = _rightSocket.up;
            float along = Vector3.Dot(_leftSocket.position - origin, axis);
            float position;
            bool roomAbove = _hiltMax >= _minHandGap;
            bool roomBelow = -_hiltMin >= _minHandGap;
            if ((along >= 0f && roomAbove) || (along < 0f && !roomBelow && roomAbove))
            {
                position = Mathf.Clamp(along, _minHandGap, _hiltMax);
            }
            else if (roomBelow)
            {
                position = Mathf.Clamp(along, _hiltMin, -_minHandGap);
            }
            else
            {
                return;
            }

            Vector3 ringTarget = origin + axis * position;
            Quaternion handRotation = _leftHand.rotation;
            Vector3 ringAxis = _leftHand.TransformDirection(_leftAxis).normalized;
            Quaternion turn = Quaternion.FromToRotation(ringAxis, Vector3.Dot(ringAxis, axis) >= 0f ? axis : -axis);
            Quaternion targetRotation = turn * handRotation;
            Vector3 ringOffset = turn * (_leftSocket.position - _leftHand.position);
            Vector3 wristTarget = ringTarget - ringOffset;

            wristTarget = Vector3.Lerp(_leftHand.position, wristTarget, weight);
            SolveTwoBone(_leftUpperArm, _leftLowerArm, _leftHand, wristTarget);
            _leftHand.rotation = Quaternion.Slerp(handRotation, targetRotation, weight);
        }

        /// <summary>Once per held item: how far along the right socket's up the left fist may go -
        /// from just above the item's lowest point (butt / pommel) to just short of the striking
        /// part (its MeleeHitbox capsule start, or near the far end).</summary>
        private void MeasureHeldItem(Transform item)
        {
            if (item == _measuredItem)
            {
                return;
            }

            _measuredItem = item;
            float min = 0f;
            float max = 0f;
            foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                Bounds bounds = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(i % 2 == 0 ? bounds.min.x : bounds.max.x, (i / 2) % 2 == 0 ? bounds.min.y : bounds.max.y, i / 4 == 0 ? bounds.min.z : bounds.max.z);
                    float y = _rightSocket.InverseTransformPoint(filter.transform.TransformPoint(corner)).y;
                    min = Mathf.Min(min, y);
                    max = Mathf.Max(max, y);
                }
            }

            const float endMargin = 0.05f;
            _hiltMin = min + endMargin;
            _hiltMax = max - 0.1f;
            var hitbox = item.GetComponentInChildren<NAV.Gameplay.Combat.MeleeHitbox>();
            if (hitbox != null)
            {
                hitbox.GetWorldCapsule(out Vector3 start, out Vector3 end, out float radius);
                float strike = Mathf.Min(_rightSocket.InverseTransformPoint(start).y, _rightSocket.InverseTransformPoint(end).y);
                _hiltMax = Mathf.Min(_hiltMax, strike - radius - endMargin);
            }
        }

        /// <summary>Analytic two-bone IK: bends the elbow to the length the wrist needs (in the
        /// arm's current bend plane), then swings the arm so the wrist lands on the target.</summary>
        private static void SolveTwoBone(Transform upper, Transform lower, Transform end, Vector3 target)
        {
            Vector3 a = upper.position;
            Vector3 b = lower.position;
            Vector3 c = end.position;
            float upperLength = Vector3.Distance(a, b);
            float lowerLength = Vector3.Distance(b, c);
            float reach = Mathf.Clamp(Vector3.Distance(a, target), 0.01f, (upperLength + lowerLength) * 0.999f);

            Vector3 bendAxis = Vector3.Cross(c - a, b - a);
            if (bendAxis.sqrMagnitude < 1e-8f)
            {
                bendAxis = Vector3.Cross(c - a, upper.forward);
            }

            bendAxis.Normalize();
            float shoulderNow = Vector3.Angle(c - a, b - a) * Mathf.Deg2Rad;
            float elbowNow = Vector3.Angle(a - b, c - b) * Mathf.Deg2Rad;
            float shoulderWanted = Mathf.Acos(Mathf.Clamp((lowerLength * lowerLength - upperLength * upperLength - reach * reach) / (-2f * upperLength * reach), -1f, 1f));
            float elbowWanted = Mathf.Acos(Mathf.Clamp((reach * reach - upperLength * upperLength - lowerLength * lowerLength) / (-2f * upperLength * lowerLength), -1f, 1f));

            upper.rotation = Quaternion.AngleAxis((shoulderWanted - shoulderNow) * Mathf.Rad2Deg, bendAxis) * upper.rotation;
            lower.rotation = Quaternion.AngleAxis((elbowWanted - elbowNow) * Mathf.Rad2Deg, bendAxis) * lower.rotation;
            upper.rotation = Quaternion.FromToRotation(end.position - a, target - a) * upper.rotation;
        }

        /// <summary>Blends the hand from the animated pose to its fitted grip.</summary>
        private static void Apply(Transform hand, Transform[] chain, Quaternion[] pose, float weight, Transform[] thumb, Quaternion[] thumbPose)
        {
            if (weight <= 0f || hand == null)
            {
                return;
            }

            for (int i = 0; i < chain.Length; i++)
            {
                chain[i].localRotation = Quaternion.Slerp(chain[i].localRotation, pose[i], weight);
            }

            for (int i = 0; thumb != null && i < 3; i++)
            {
                thumb[i].localRotation = Quaternion.Slerp(thumb[i].localRotation, thumbPose[i], weight);
            }
        }

        private static void Turn(Transform bone, Vector3 axis, float degrees)
        {
            bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }

#if UNITY_EDITOR
        /// <summary>Editor setup: the open-hand rest rotations of both finger chains.</summary>
        public void EditorSetAxes(Vector3 right, Vector3 left)
        {
            _rightAxis = right;
            _leftAxis = left;
        }

        public void EditorSetRest(Quaternion[] right, Quaternion[] left)
        {
            _rightRest = right;
            _leftRest = left;
        }

        public void EditorSetThumbRest(Quaternion[] right, Quaternion[] left)
        {
            _rightThumbRest = right;
            _leftThumbRest = left;
        }

        /// <summary>Editor setup: the grip sockets (B-handProp.R/.L).</summary>
        public void EditorSetSockets(Transform right, Transform left)
        {
            _rightSocket = right;
            _leftSocket = left;
        }
#endif
    }
}
