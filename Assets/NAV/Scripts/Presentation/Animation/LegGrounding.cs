using System;
using UnityEngine;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// Foot IK for a Generic-rig biped (the Leshy) - what FootGrounding does for the humanoid
    /// player, done by hand because a Generic Animator has no IK goals. After the Animator
    /// (LateUpdate), each foot casts down from above its animated position:
    ///  - the whole model is moved up/down so the foot over the LOWER ground lands on it - this
    ///    also takes out the gap between the NavMesh (which the agent stands on) and the real
    ///    ground, so the body never hovers;
    ///  - the other foot is lifted onto its higher ground by a two-bone IK (thigh, shin), the
    ///    animation's own lift during a step kept;
    ///  - a planted sole is turned to the surface normal.
    /// The sole is found from several points (the foot, the toe, the toe tip - each with its height
    /// above the sole in the bind pose): whichever is lowest is the contact, so a heel-up or a
    /// toes-up step still stands on the ground (one foot bone alone read a tipped foot as lifted -
    /// he walked in the air, 2026-12-18). The sole sits SoleSink into the ground.
    /// Everything is smoothed. Off while the Animator is off (the death ragdoll has the body).
    /// Presentation only - the agent's movement is untouched.
    /// </summary>
    public class LegGrounding : MonoBehaviour
    {
        [Serializable]
        public class Leg
        {
            public Transform UpperLeg;
            public Transform LowerLeg;
            public Transform Foot;
            [Tooltip("Optional: the toe joint and the toe tip - more points the sole can rest on.")]
            public Transform Toe;
            public Transform ToeEnd;
            [HideInInspector] public float SoleHeight;
            [HideInInspector] public float ToeHeight;
            [HideInInspector] public float ToeEndHeight;
            // The sole's lowest mesh points (bind pose), skinned as the mesh is: per point up to four
            // bones (SoleBones[4 * i + k]), the point in each one's space and its weight.
            [HideInInspector] public Transform[] SoleBones = Array.Empty<Transform>();
            [HideInInspector] public Vector3[] SolePoints = Array.Empty<Vector3>();
            [HideInInspector] public float[] SoleWeights = Array.Empty<float>();
            [NonSerialized] public float Contact;
            [NonSerialized] public float Lift;
            [HideInInspector] public float Offset;
            [NonSerialized] public bool Hit;
            [NonSerialized] public bool Raised;
            [NonSerialized] public Vector3 LastFoot;
            [NonSerialized] public float GroundSpeed;
            [NonSerialized] public RaycastHit Ground;
        }

        [Tooltip("The model's Animator (its object is the model root that gets moved up/down).")]
        [SerializeField] private Animator _animator;
        [SerializeField] private Leg _left = new();
        [SerializeField] private Leg _right = new();
        [SerializeField] private LayerMask _groundLayers = ~0;

        [Header("Raycast")]
        [SerializeField, Min(0.1f)] private float _rayStartHeight = 1.5f;
        [SerializeField, Min(0.1f)] private float _rayDepth = 2f;

        [Header("Feel")]
        [Tooltip("Largest distance (m) the body may drop below the agent to reach lower ground.")]
        [SerializeField, Min(0f)] private float _maxBodyDrop = 0.9f;
        [Tooltip("Largest distance (m) the body may rise above the agent (the NavMesh lies a little off the ground).")]
        [SerializeField, Min(0f)] private float _maxBodyRise = 0.35f;
        [SerializeField, Range(0f, 60f)] private float _maxFootAngle = 35f;
        [Tooltip("Animated foot lift (m) above which the sole stops aligning to the ground.")]
        [SerializeField, Min(0.01f)] private float _liftForFreeFoot = 0.3f;
        [SerializeField, Min(0f)] private float _footSmoothing = 14f;
        [SerializeField, Min(0f)] private float _bodySmoothing = 8f;
        [Tooltip("How deep (m) a planted sole is pressed into the ground - never a gap under it.")]
        [SerializeField, Min(0f)] private float _soleSink = 0.003f;
        [Tooltip("Contact height (m, full size) under which a foot still counts as standing - the clips' small lifts of a planted foot.")]
        [SerializeField, Min(0f)] private float _plantedTolerance = 0.08f;

        // A foot counts as lifted above RaisedLift and as set down again below PlantedLift.
        private const float RaisedLift = 0.12f;
        private const float PlantedLift = 0.05f;
        // Low is not enough: his right foot drags just over the ground for half its swing, and the step sounded 0.7 s early
        // (2026-12-29). It is down when it has also stopped: slower than this share of his own speed, or than this (m/s, full size).
        private const float PlantedSpeedShare = 0.6f;
        private const float PlantedSpeed = 0.6f;

        /// <summary>A foot was set down on the ground (its position) - footsteps, dust.</summary>
        public event Action<Vector3> FootPlanted;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private Transform _model;
        private Transform _owner;
        private float _bodyOffset;
        private Vector3 _lastBody;
        private float _plantedSpeed;

        private sealed class OtherFoot
        {
            public Transform Foot;
            public Vector3 Last;
            public bool Swung;
        }

        private const float SwingSpeedShare = 1.4f;
        private GameObject _otherModel;
        private OtherFoot _otherLeft;
        private OtherFoot _otherRight;
        private bool _ready;

        // The creature's size (LeshyForm shrinks the whole object): the sole heights and lifts
        // were measured at full size.
        private float _size = 1f;

        /// <summary>Setup (LeshyBossSetup): the leg bones; sole heights are read from the bind pose.</summary>
        public void EditorConfigure(Animator animator, Transform[] left, Transform[] right)
        {
            _animator = animator;
            _left = MakeLeg(animator, left);
            _right = MakeLeg(animator, right);
            _groundLayers = ~(1 << LayerMask.NameToLayer("Ragdoll"));
        }

        /// <summary>Thigh, shin, foot [, toe [, toe tip]]: each point's height above the sole in the bind pose.</summary>
        private static Leg MakeLeg(Animator animator, Transform[] bones)
        {
            float rootY = animator.transform.position.y;
            Transform At(int i) => bones.Length > i ? bones[i] : null;
            var leg = new Leg { UpperLeg = bones[0], LowerLeg = bones[1], Foot = bones[2], Toe = At(3), ToeEnd = At(4) };
            leg.SoleHeight = leg.Foot.position.y - rootY;
            leg.ToeHeight = leg.Toe != null ? leg.Toe.position.y - rootY : 0f;
            leg.ToeEndHeight = leg.ToeEnd != null ? leg.ToeEnd.position.y - rootY : 0f;
            return leg;
        }

        /// <summary>Setup: the lowest vertices of each foot (heel, ball, claws - the bottom SoleBand of it in the
        /// bind pose), up to MaxSolePoints a foot, kept in the bone that moves each most.</summary>
        public void EditorFindSoles(SkinnedMeshRenderer body)
        {
            var mesh = new Mesh();
            body.BakeMesh(mesh, true);
            Vector3[] vertices = mesh.vertices;
            BoneWeight[] weights = body.sharedMesh.boneWeights;
            Transform[] bones = body.bones;
            Matrix4x4 toWorld = body.transform.localToWorldMatrix;
            foreach (Leg leg in new[] { _left, _right })
            {
                var points = new System.Collections.Generic.List<(float y, int vertex, Vector3 world)>();
                for (int i = 0; i < vertices.Length && i < weights.Length; i++)
                {
                    Transform bone = bones[weights[i].boneIndex0];
                    if (bone == null || !bone.IsChildOf(leg.Foot))
                    {
                        continue;
                    }

                    Vector3 world = toWorld.MultiplyPoint3x4(vertices[i]);
                    points.Add((world.y, i, world));
                }

                if (points.Count == 0)
                {
                    continue;
                }

                points.Sort((a, b) => a.y.CompareTo(b.y));
                float bottom = points[0].y;
                int band = points.FindIndex(p => p.y > bottom + SoleBand);
                if (band < 0)
                {
                    band = points.Count;
                }

                int count = Mathf.Min(MaxSolePoints, band);
                leg.SoleBones = new Transform[count * 4];
                leg.SolePoints = new Vector3[count * 4];
                leg.SoleWeights = new float[count * 4];
                for (int k = 0; k < count; k++)
                {
                    var point = points[k * band / count]; // spread over the band, not just the very lowest
                    BoneWeight w = weights[point.vertex];
                    int[] index = { w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3 };
                    float[] weight = { w.weight0, w.weight1, w.weight2, w.weight3 };
                    for (int b = 0; b < 4; b++)
                    {
                        Transform bone = weight[b] > 0f ? bones[index[b]] : null;
                        leg.SoleBones[k * 4 + b] = bone;
                        leg.SolePoints[k * 4 + b] = bone != null ? bone.InverseTransformPoint(point.world) : Vector3.zero;
                        leg.SoleWeights[k * 4 + b] = bone != null ? weight[b] : 0f;
                    }
                }
            }

            DestroyImmediate(mesh);
        }

        private const float SoleBand = 0.12f;
        private const int MaxSolePoints = 24;

        private void Awake()
        {
            _ready = _animator != null && _left.Foot != null && _right.Foot != null && _left.UpperLeg != null && _right.UpperLeg != null;
            if (!_ready)
            {
                Debug.LogError($"{nameof(LegGrounding)} on '{name}' is missing its Animator or leg bones (re-run the setup).", this);
                enabled = false;
                return;
            }

            _model = _animator.transform;
            _owner = transform.root;
            // Off the screen the legs would stand still, and he would walk up behind the player without a step to be heard.
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (Animator other in GetComponentsInChildren<Animator>(true))
            {
                if (other == _animator)
                {
                    continue;
                }

                var left = new OtherFoot { Foot = FindBone(other.transform, _left.Foot.name) };
                var right = new OtherFoot { Foot = FindBone(other.transform, _right.Foot.name) };
                if (left.Foot != null && right.Foot != null)
                {
                    other.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    _otherModel = other.gameObject;
                    _otherLeft = left;
                    _otherRight = right;
                    break;
                }
            }
        }

        private void LateUpdate()
        {
            if (!_animator.enabled)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector3 up = Vector3.up;
            _size = Mathf.Max(0.05f, transform.lossyScale.y);
            float agentY = _model.parent != null ? _model.parent.position.y : _model.position.y;
            float baseY = _model.position.y;
            float bodySpeed = FlatSpeed(transform.position, ref _lastBody, dt);
            _plantedSpeed = Mathf.Max(PlantedSpeed * _size, bodySpeed * PlantedSpeedShare);
            _left.GroundSpeed = FlatSpeed(_left.Foot.position, ref _left.LastFoot, dt);
            _right.GroundSpeed = FlatSpeed(_right.Foot.position, ref _right.LastFoot, dt);
            if (_otherModel != null && _otherModel.activeInHierarchy && !_model.gameObject.activeInHierarchy)
            {
                StepOther(_otherLeft, bodySpeed, dt);
                StepOther(_otherRight, bodySpeed, dt);
            }

            // Where each foot wants to be: its sole on the ground + the animation's own lift.
            float leftAnim = _left.Foot.position.y - baseY;
            float rightAnim = _right.Foot.position.y - baseY;
            float leftWant = Want(_left, leftAnim, baseY);
            float rightWant = Want(_right, rightAnim, baseY);

            // The body so the foot over the lower ground lands on it without stretching.
            float target = 0f;
            if (_left.Hit || _right.Hit)
            {
                // Only a standing foot sets the body (a foot in its step would pull it down); in a jump - both up.
                bool anyPlanted = (_left.Hit && _left.Lift <= 0f) || (_right.Hit && _right.Lift <= 0f);
                float leftBase = _left.Hit && (!anyPlanted || _left.Lift <= 0f) ? leftWant - leftAnim : float.MaxValue;
                float rightBase = _right.Hit && (!anyPlanted || _right.Lift <= 0f) ? rightWant - rightAnim : float.MaxValue;
                target = Mathf.Clamp(Mathf.Min(leftBase, rightBase) - agentY, -_maxBodyDrop, _maxBodyRise);
            }

            _bodyOffset = Mathf.Lerp(_bodyOffset, target, 1f - Mathf.Exp(-_bodySmoothing * dt));
            Vector3 local = _model.localPosition;
            local.y = _bodyOffset / _size; // the model sits under the (maybe scaled) root
            _model.localPosition = local;
            baseY = _model.position.y;

            Place(_left, leftWant, baseY + leftAnim, leftAnim, up, dt);
            Place(_right, rightWant, baseY + rightAnim, rightAnim, up, dt);
        }

        // The small form is another model, without the leg IK: its foot is down when it stops after a swing.
        private void StepOther(OtherFoot foot, float bodySpeed, float dt)
        {
            float speed = FlatSpeed(foot.Foot.position, ref foot.Last, dt);
            if (speed > Mathf.Max(PlantedSpeed * _size, bodySpeed) * SwingSpeedShare)
            {
                foot.Swung = true;
            }
            else if (foot.Swung && speed < _plantedSpeed)
            {
                foot.Swung = false;
                FootPlanted?.Invoke(TryGround(foot.Foot.position, out RaycastHit ground) ? ground.point : foot.Foot.position);
            }
        }

        private static Transform FindBone(Transform root, string bone)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == bone)
                {
                    return child;
                }
            }

            return null;
        }

        private static float FlatSpeed(Vector3 position, ref Vector3 last, float dt)
        {
            Vector3 moved = position - last;
            last = position;
            moved.y = 0f;
            return dt > 0f ? moved.magnitude / dt : 0f;
        }

        /// <summary>How high (above the model root) the lowest point of the sole is in the animated pose.</summary>
        private float Contact(Leg leg, float baseY)
        {
            if (leg.SolePoints.Length > 0 && leg.SoleWeights.Length == leg.SolePoints.Length)
            {
                float lowest = float.MaxValue;
                for (int i = 0; i < leg.SolePoints.Length; i += 4)
                {
                    float y = 0f;
                    for (int b = i; b < i + 4; b++)
                    {
                        if (leg.SoleBones[b] != null)
                        {
                            y += leg.SoleBones[b].TransformPoint(leg.SolePoints[b]).y * leg.SoleWeights[b];
                        }
                    }

                    lowest = Mathf.Min(lowest, y);
                }

                return lowest - baseY;
            }

            float contact = leg.Foot.position.y - baseY - leg.SoleHeight * _size;
            if (leg.Toe != null)
            {
                contact = Mathf.Min(contact, leg.Toe.position.y - baseY - leg.ToeHeight * _size);
            }

            if (leg.ToeEnd != null)
            {
                contact = Mathf.Min(contact, leg.ToeEnd.position.y - baseY - leg.ToeEndHeight * _size);
            }

            return contact;
        }

        private float Want(Leg leg, float animatedHeight, float baseY)
        {
            leg.Hit = TryGround(leg.Foot.position, out leg.Ground);
            leg.Contact = Contact(leg, baseY);
            // A standing foot's small lift in the clip is taken out (the sole goes onto the ground);
            // above the tolerance the step's lift is kept.
            leg.Lift = Mathf.Max(0f, leg.Contact - _plantedTolerance * _size);
            return leg.Hit ? leg.Ground.point.y - _soleSink + (animatedHeight - leg.Contact) + leg.Lift : 0f;
        }

        private void Place(Leg leg, float want, float current, float animatedHeight, Vector3 up, float dt)
        {
            float need = leg.Hit ? want - current : 0f;
            leg.Offset = Mathf.Lerp(leg.Offset, need, 1f - Mathf.Exp(-_footSmoothing * dt));
            Quaternion footRotation = leg.Foot.rotation;
            if (Mathf.Abs(leg.Offset) > 0.005f)
            {
                SolveTwoBone(leg.UpperLeg, leg.LowerLeg, leg.Foot, leg.Foot.position + up * leg.Offset);
            }

            leg.Foot.rotation = footRotation;
            if (!leg.Hit)
            {
                return;
            }

            // A planted sole follows the slope; a raised one keeps the animation's angle.
            float lift = leg.Lift;
            if (lift > RaisedLift * _size)
            {
                leg.Raised = true;
            }
            else if (leg.Raised && lift < PlantedLift * _size && leg.GroundSpeed < _plantedSpeed && _model.gameObject.activeInHierarchy)
            {
                leg.Raised = false;
                FootPlanted?.Invoke(leg.Ground.point);
            }

            float weight = 1f - Mathf.Clamp01(lift / (_liftForFreeFoot * _size));
            float slope = Vector3.Angle(leg.Ground.normal, up);
            Vector3 normal = slope <= _maxFootAngle ? leg.Ground.normal : Vector3.Slerp(up, leg.Ground.normal, _maxFootAngle / slope);
            leg.Foot.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(up, normal), weight) * footRotation;
        }

        /// <summary>Bends the knee so the hip-to-foot distance matches the target's, then turns
        /// the thigh so the foot lands on it - the knee stays in the animation's bend plane.</summary>
        private static void SolveTwoBone(Transform hip, Transform knee, Transform foot, Vector3 target)
        {
            Vector3 a = hip.position;
            Vector3 b = knee.position;
            Vector3 c = foot.position;
            float upper = Vector3.Distance(a, b);
            float lower = Vector3.Distance(b, c);
            float reach = Mathf.Clamp(Vector3.Distance(a, target), Mathf.Abs(upper - lower) + 0.01f, upper + lower - 0.01f);

            Vector3 axis = Vector3.Cross(a - b, c - b);
            if (axis.sqrMagnitude > 1e-8f)
            {
                float now = Vector3.Angle(a - b, c - b);
                float cos = (upper * upper + lower * lower - reach * reach) / (2f * upper * lower);
                float wanted = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg;
                // Rotating the shin about cross(thigh, shin) by + opens the knee.
                knee.rotation = Quaternion.AngleAxis(wanted - now, axis.normalized) * knee.rotation;
            }

            Vector3 toFoot = foot.position - a;
            Vector3 toTarget = target - a;
            if (toFoot.sqrMagnitude > 1e-8f && toTarget.sqrMagnitude > 1e-8f)
            {
                hip.rotation = Quaternion.FromToRotation(toFoot, toTarget) * hip.rotation;
            }
        }

        /// <summary>The nearest solid ground below a point - not this creature, not a
        /// character (the player's capsule), not loose physics objects (items, logs).</summary>
        private bool TryGround(Vector3 point, out RaycastHit ground)
        {
            ground = default;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * _rayStartHeight, Vector3.down, _hits, _rayStartHeight + _rayDepth,
                _groundLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i].collider;
                if (_hits[i].distance >= best || collider.transform.IsChildOf(_owner) || collider is CharacterController
                    || (collider.attachedRigidbody != null && !collider.attachedRigidbody.isKinematic)
                    || (collider is not TerrainCollider && collider.GetComponentInParent<NAV.Gameplay.Combat.IDamageable>() != null))
                {
                    continue;
                }

                best = _hits[i].distance;
                ground = _hits[i];
            }

            return best < float.MaxValue;
        }
    }
}
