using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// One body of a ragdoll: a skeleton bone that gets a Rigidbody, a capsule and (unless it
    /// is the root) a CharacterJoint to the nearest part above it. Shapes are in the bone's
    /// local space; filled by NAV > Animation > Build Ragdolls from the skinned mesh.
    /// </summary>
    [Serializable]
    public class RagdollPart
    {
        public Transform Bone;
        [Tooltip("Index of the part this one hangs from (-1 = the root body, the pelvis).")]
        public int Parent = -1;
        public Vector3 Center;
        public float Radius = 0.05f;
        public float Height = 0.2f;
        [Tooltip("Capsule axis in the bone's space: 0 = X, 1 = Y, 2 = Z (also the joint's twist axis).")]
        public int Direction = 1;
        public float Mass = 1f;
        [Tooltip("Twist about the capsule axis allowed either way (degrees).")]
        public float TwistLimit = 20f;
        [Tooltip("Swing away from the capsule axis allowed (degrees).")]
        public float SwingLimit = 30f;
    }

    /// <summary>
    /// The death rule (CLAUDE.md "Death Rule"): every creature and the player die into a physics
    /// ragdoll. The parts are only described while the body lives - no rigidbodies or colliders
    /// cost anything until Activate, which turns the Animator (and whatever else poses the bones)
    /// off, builds the bodies in the pose of that very frame, gives them the body's momentum plus
    /// the killing push, and lets gravity have them. Deactivate (the player's respawn) removes the
    /// bodies again and hands the bones back to the Animator.
    /// </summary>
    public class Ragdoll : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private List<RagdollPart> _parts = new();
        [Tooltip("Scripts that pose the bones after the Animator (spine twist, hand grip, foot IK...) - off while the body is a ragdoll.")]
        [SerializeField] private Behaviour[] _disableWhileActive = Array.Empty<Behaviour>();
        [Tooltip("The living body's own colliders (the creature's hit box, the player's CharacterController) - off while the ragdoll lies, so the bones don't spawn inside them.")]
        [SerializeField] private Collider[] _collidersOffWhileActive = Array.Empty<Collider>();
        [SerializeField] private PhysicsMaterial _material;
        [SerializeField] private string _layerName = "Ragdoll";
        [Tooltip("Damping keeps a heavy corpse from rolling on forever after it lands.")]
        [SerializeField, Min(0f)] private float _linearDamping = 0.1f;
        [SerializeField, Min(0f)] private float _angularDamping = 0.8f;

        // A part is at least this share of the one it hangs from: a spine link of 0.5 kg between a pelvis of 19 and a chest
        // of 8 couldn't hold them, and the deer folded in two (2026-12-28).
        private const float MinShareOfParent = 0.25f;
        // Thin capsules spin up about their long axis and never come to rest.
        private const float MinInertiaShare = 0.3f;
        private const float SleepThreshold = 0.03f;
        // Fourteen parts in chains: with 12 the spine bent to 70 degrees, twice its limits. A carcass sleeps after seconds.
        private const int SolverIterations = 40;
        private const int SolverVelocityIterations = 12;
        // It falls and rolls freely this long, then comes to rest over the next seconds instead of twitching on.
        private const float FreeSeconds = 3f;
        private const float SettleSeconds = 2f;
        private const float RestLinearDamping = 1f;
        private const float RestAngularDamping = 3f;

        private readonly List<Rigidbody> _bodies = new();
        private readonly List<CapsuleCollider> _capsules = new();
        private readonly List<(Transform bone, Transform parent, int index)> _moved = new();
        private readonly List<int> _savedLayers = new();

        public bool IsActive { get; private set; }
        public IReadOnlyList<RagdollPart> Parts => _parts;

        /// <summary>The root body (the pelvis) while active, else null.</summary>
        public Rigidbody RootBody => IsActive && _bodies.Count > 0 ? _bodies[0] : null;

        private void Awake()
        {
            if (_animator == null || _parts.Count == 0)
            {
                Debug.LogError($"{nameof(Ragdoll)} on '{name}' has no Animator or no parts - run NAV > Animation > Build Ragdolls.", this);
                enabled = false;
            }
        }

        /// <summary>Makes the body a ragdoll from its current pose. Velocity: how the body was
        /// moving (it keeps going); push: the killing blow, added on top.</summary>
        public void Activate(Vector3 velocity, Vector3 push)
        {
            if (IsActive || !enabled)
            {
                return;
            }

            IsActive = true;
            _animator.enabled = false;
            foreach (Behaviour behaviour in _disableWhileActive)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = false;
                }
            }

            foreach (Collider body in _collidersOffWhileActive)
            {
                if (body != null)
                {
                    body.enabled = false;
                }
            }

            CarryStrayBones();
            int layer = LayerMask.NameToLayer(_layerName);
            _bodies.Clear();
            _capsules.Clear();
            _savedLayers.Clear();
            foreach (RagdollPart part in _parts)
            {
                _savedLayers.Add(part.Bone.gameObject.layer);
                if (layer >= 0)
                {
                    part.Bone.gameObject.layer = layer;
                }

                var body = part.Bone.gameObject.AddComponent<Rigidbody>();
                float parentMass = part.Parent >= 0 && part.Parent < _bodies.Count ? _bodies[part.Parent].mass : 0f;
                body.mass = Mathf.Max(0.1f, part.Mass, parentMass * MinShareOfParent);
                body.linearDamping = _linearDamping;
                body.angularDamping = _angularDamping;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.solverIterations = SolverIterations;
                body.solverVelocityIterations = SolverVelocityIterations;
                body.maxDepenetrationVelocity = 2f;
                body.sleepThreshold = SleepThreshold;

                var capsule = part.Bone.gameObject.AddComponent<CapsuleCollider>();
                capsule.center = part.Center;
                capsule.radius = part.Radius;
                capsule.height = Mathf.Max(part.Height, part.Radius * 2f);
                capsule.direction = part.Direction;
                capsule.sharedMaterial = _material;
                _bodies.Add(body);
                _capsules.Add(capsule);
                Vector3 inertia = body.inertiaTensor;
                float least = Mathf.Max(inertia.x, inertia.y, inertia.z) * MinInertiaShare;
                body.inertiaTensor = Vector3.Max(inertia, Vector3.one * least);
            }

            IgnoreOverlaps();

            for (int i = 0; i < _parts.Count; i++)
            {
                RagdollPart part = _parts[i];
                if (part.Parent < 0 || part.Parent >= _bodies.Count)
                {
                    continue;
                }

                var joint = part.Bone.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = _bodies[part.Parent];
                joint.axis = Axis(part.Direction);
                joint.swingAxis = Axis((part.Direction + 1) % 3);
                joint.lowTwistLimit = new SoftJointLimit { limit = -part.TwistLimit };
                joint.highTwistLimit = new SoftJointLimit { limit = part.TwistLimit };
                joint.swing1Limit = new SoftJointLimit { limit = part.SwingLimit };
                joint.swing2Limit = new SoftJointLimit { limit = part.SwingLimit * 0.7f };
                // No projection: it kept snapping the parts of a lying carcass into place, and they twitched on. The solver
                // iterations hold the joints instead (2026-12-28).
                joint.enableProjection = false;
                joint.enablePreprocessing = false;
            }

            // The body keeps going; the blow lands on its highest part (the shoulders / the back),
            // so it topples over away from the attacker instead of sliding off whole.
            Rigidbody highest = _bodies[0];
            foreach (Rigidbody body in _bodies)
            {
                body.linearVelocity = velocity + push * 0.4f;
                if (body.worldCenterOfMass.y > highest.worldCenterOfMass.y)
                {
                    highest = body;
                }
            }

            highest.AddForce(push * 1.5f, ForceMode.VelocityChange);
            StartCoroutine(Settle());
        }

        private IEnumerator Settle()
        {
            yield return new WaitForSeconds(FreeSeconds);
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < 1f && IsActive; t += Time.fixedDeltaTime / SettleSeconds)
            {
                foreach (Rigidbody body in _bodies)
                {
                    // In mid-air (off a cliff) it still falls: only the spin and the slide of slow parts are held.
                    if (body != null && body.linearVelocity.sqrMagnitude < 4f)
                    {
                        body.linearDamping = Mathf.Lerp(_linearDamping, RestLinearDamping, t);
                        body.angularDamping = Mathf.Lerp(_angularDamping, RestAngularDamping, t);
                    }
                }

                yield return step;
            }
        }

        /// <summary>Bones that carry skin but hang under no part (the deer's root, above its pelvis) would stay where the
        /// beast died, the skin stretched for metres between them and the body (2026-12-28). The parts above which they sit
        /// are taken out from under them, then they follow the pelvis.</summary>
        private void CarryStrayBones()
        {
            _moved.Clear();
            var partBones = new HashSet<Transform>();
            foreach (RagdollPart part in _parts)
            {
                partBones.Add(part.Bone);
            }

            bool UnderPart(Transform bone)
            {
                for (Transform t = bone; t != null && t != transform; t = t.parent)
                {
                    if (partBones.Contains(t))
                    {
                        return true;
                    }
                }

                return false;
            }

            var strays = new HashSet<Transform>();
            foreach (SkinnedMeshRenderer skin in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                foreach (Transform bone in skin.bones)
                {
                    if (bone != null && bone != transform && bone.IsChildOf(transform) && !UnderPart(bone))
                    {
                        strays.Add(bone);
                    }
                }
            }

            if (strays.Count == 0)
            {
                return;
            }

            foreach (RagdollPart part in _parts)
            {
                if (!UnderPart(part.Bone.parent))
                {
                    Move(part.Bone, transform);
                }
            }

            foreach (Transform stray in strays)
            {
                bool carried = false;
                for (Transform t = stray.parent; t != null && t != transform; t = t.parent)
                {
                    carried |= strays.Contains(t);
                }

                if (!carried)
                {
                    Move(stray, _parts[0].Bone);
                }
            }
        }

        private void Move(Transform bone, Transform parent)
        {
            _moved.Add((bone, bone.parent, bone.GetSiblingIndex()));
            bone.SetParent(parent, true);
        }

        /// <summary>Parts that already overlap when the body falls (thighs and belly, shoulders and neck) don't push each
        /// other: it threw the carcass about or propped it up. The joints keep them in place.</summary>
        private void IgnoreOverlaps()
        {
            for (int i = 0; i < _capsules.Count; i++)
            {
                for (int j = i + 1; j < _capsules.Count; j++)
                {
                    Transform a = _capsules[i].transform, b = _capsules[j].transform;
                    if (Physics.ComputePenetration(_capsules[i], a.position, a.rotation, _capsules[j], b.position, b.rotation, out _, out _))
                    {
                        Physics.IgnoreCollision(_capsules[i], _capsules[j]);
                    }
                }
            }
        }

        /// <summary>Back to the animated body (the player's respawn): the bodies go, the bones
        /// return to their layers and the Animator poses them again.</summary>
        public void Deactivate()
        {
            if (!IsActive)
            {
                return;
            }

            StopAllCoroutines();
            for (int i = 0; i < _parts.Count; i++)
            {
                GameObject bone = _parts[i].Bone.gameObject;
                Destroy(bone.GetComponent<CharacterJoint>());
                Destroy(bone.GetComponent<CapsuleCollider>());
            }

            // Joints must be gone before their bodies.
            foreach (Rigidbody body in _bodies)
            {
                if (body != null)
                {
                    Destroy(body);
                }
            }

            for (int i = 0; i < _parts.Count && i < _savedLayers.Count; i++)
            {
                _parts[i].Bone.gameObject.layer = _savedLayers[i];
            }

            _bodies.Clear();
            _capsules.Clear();
            for (int i = _moved.Count - 1; i >= 0; i--)
            {
                _moved[i].bone.SetParent(_moved[i].parent, true);
                _moved[i].bone.SetSiblingIndex(_moved[i].index);
            }

            _moved.Clear();
            foreach (Collider body in _collidersOffWhileActive)
            {
                if (body != null)
                {
                    body.enabled = true;
                }
            }

            foreach (Behaviour behaviour in _disableWhileActive)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = true;
                }
            }

            _animator.enabled = true;
            _animator.Rebind();
            IsActive = false;
        }

        private static Vector3 Axis(int direction) => direction == 0 ? Vector3.right : direction == 1 ? Vector3.up : Vector3.forward;

#if UNITY_EDITOR
        /// <summary>Editor setup (NAV > Animation > Build Ragdolls).</summary>
        public void EditorConfigure(Animator animator, List<RagdollPart> parts, Behaviour[] disableWhileActive, Collider[] collidersOff, PhysicsMaterial material)
        {
            _animator = animator;
            _parts = parts;
            _disableWhileActive = disableWhileActive;
            _collidersOffWhileActive = collidersOff;
            _material = material;
        }
#endif
    }
}
