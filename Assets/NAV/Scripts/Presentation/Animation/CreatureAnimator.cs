using UnityEngine;
using UnityEngine.AI;
using NAV.Gameplay.AI;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// Drives an animal model's Animator from what the Creature actually does. Made for the
    /// ithappy Animals pack controllers (one blend tree: "Vert" 0 = idle .. 1 = moving, "State"
    /// 0 = walk .. 1 = run) - the movement itself stays the NavMeshAgent's, the model only shows it:
    ///  - Vert/State follow the agent's real speed, and the playback speed is scaled so the feet
    ///    match the ground (Walk/Run Clip Speed = how fast each clip moves at this model's scale);
    ///  - the pack has no attack clips, so an attack is procedural: the model draws back and lowers
    ///    its head while the creature winds up (Creature.AttackWindupStarted), then lunges so that
    ///    it is farthest forward the moment the attack lands (Creature.AttackPerformed);
    ///  - a leaping attack (CreatureAttack.IsLeap) crouches deeper, then the body is carried along an
    ///    arc, nose up at take-off and down at landing, the legs held in a slowed gallop;
    ///  - thrown off by a parry (Creature.IsReeling), it rears back and sways, again procedurally;
    ///  - death (Creature.Died) hands the body to its Ragdoll (CLAUDE.md "Death Rule"): it keeps
    ///    the speed it had and falls away from the killing blow. Activated a frame later, so the
    ///    blow's direction (ReactToHit comes after TakeHit) is known. Without a Ragdoll the
    ///    old fallback rolls the model onto its side - add the prefab to Build Ragdolls instead.
    /// Presentation only - HitFeedback leaves the death fall of such a creature to this.
    /// </summary>
    public class CreatureAnimator : MonoBehaviour
    {
        private static readonly int VertHash = Animator.StringToHash("Vert");
        private static readonly int StateHash = Animator.StringToHash("State");
        // Share of the lunge spent going out; the rest is coming back.
        private const float LungeOutShare = 0.35f;
        // Share of a charge along the ground after which the body springs forward, and how fast (m/s) a broken-off attack takes it back.
        private const float ChargeSpringFrom = 0.6f;
        private const float AlongReturn = 2.5f;
        // How far (m) the wind-up, the charge or the leap holds the body ahead of (+) or behind (-) its place.
        private float _along;

        [SerializeField] private Creature _creature;
        [SerializeField] private Animator _animator;
        [Tooltip("The model's root (child of the creature) - moved by the lunge and the death roll.")]
        [SerializeField] private Transform _model;

        [Header("Locomotion")]
        [Tooltip("Ground speed (m/s) the walk clip shows at this model's scale.")]
        [SerializeField, Min(0.05f)] private float _walkClipSpeed = 1f;
        [Tooltip("Ground speed (m/s) the run clip shows at this model's scale.")]
        [SerializeField, Min(0.05f)] private float _runClipSpeed = 4f;
        [Tooltip("How fast Vert/State follow the speed (units per second) - same as the pack's own mover.")]
        [SerializeField, Min(0.1f)] private float _blendRate = 4.5f;
        [SerializeField] private Vector2 _playbackSpeedRange = new(0.6f, 1.8f);

        [Header("Attack Lunge")]
        [SerializeField, Min(0f)] private float _lungeDistance = 0.4f;
        [SerializeField, Min(0.05f)] private float _lungeSeconds = 0.35f;
        [Tooltip("Head-down pitch at the middle of the lunge (degrees).")]
        [SerializeField] private float _lungePitch = 8f;

        [Header("Attack Wind-up")]
        [Tooltip("How far (m) the body draws back before the lunge.")]
        [SerializeField, Min(0f)] private float _windupPullBack = 0.35f;
        [Tooltip("How far (m) it crouches.")]
        [SerializeField, Min(0f)] private float _windupCrouch = 0.1f;
        [Tooltip("Head-down pitch (degrees) while it gathers itself.")]
        [SerializeField] private float _windupPitch = 7f;

        [Header("Attack Leap")]
        [Tooltip("Nose up (degrees) at take-off, and as far down at landing.")]
        [SerializeField] private float _leapPitch = 16f;
        [Tooltip("Playback speed of the gallop while it is in the air.")]
        [SerializeField, Min(0f)] private float _leapPlayback = 0.5f;

        [Header("Reeling (its blow was parried)")]
        [Tooltip("How far the head is thrown up (degrees).")]
        [SerializeField] private float _reelPitch = 14f;
        [Tooltip("How far it sways from side to side (degrees).")]
        [SerializeField] private float _reelRoll = 7f;
        [SerializeField, Min(0.1f)] private float _reelSwaysPerSecond = 1.6f;

        [Header("Ground Tilt")]
        [Tooltip("Largest pitch/roll (degrees) the body takes from the slope under it.")]
        [SerializeField, Range(0f, 45f)] private float _maxTilt = 30f;
        [Tooltip("Share of the side slope the body leans into - animals keep their back flatter sideways than along.")]
        [SerializeField, Range(0f, 1f)] private float _rollShare = 0.5f;
        [Tooltip("How quickly the body follows the slope (per second).")]
        [SerializeField, Min(0.1f)] private float _tiltRate = 8f;
        [Tooltip("Largest distance (m) the model is moved down (or up) to meet the real ground under the NavMesh.")]
        [SerializeField, Min(0f)] private float _maxGroundDrop = 0.6f;
        [Tooltip("How quickly the model follows the ground height (per second) - fast, so feet don't sink or float on bumps.")]
        [SerializeField, Min(0.1f)] private float _groundRate = 15f;

        [Header("Attack Clips (a body that has its own)")]
        [Tooltip("Attacks shown by a state of the Animator instead of the lunge. Played so that the clip's blow comes when the attack lands.")]
        [SerializeField] private AttackClip[] _attackClips = System.Array.Empty<AttackClip>();

        [Header("In the Ground (creatures with Rise Seconds)")]
        [Tooltip("How deep (m) the model is when it is under the ground.")]
        [SerializeField, Min(0f)] private float _buriedDepth = 1.9f;
        [Tooltip("Bent forward (degrees) while it climbs out.")]
        [SerializeField] private float _climbPitch = 32f;

        [Header("Death")]
        [Tooltip("The body's ragdoll (NAV > Animation > Build Ragdolls). Empty = the old side roll.")]
        [SerializeField] private Ragdoll _ragdoll;
        [Tooltip("Speed (m/s) the killing blow pushes the corpse with, away from the attacker.")]
        [SerializeField, Min(0f)] private float _deathPush = 2.5f;
        [SerializeField, Min(0.05f)] private float _deathRollSeconds = 0.6f;

        [System.Serializable]
        private struct AttackClip
        {
            [Tooltip("CreatureAttack's name (the plain attack is called Bite).")]
            public string Attack;
            [Tooltip("State of the Animator's first layer.")]
            public string State;
            [Tooltip("Seconds into the clip when the blow lands.")]
            public float HitTime;
        }

        private const float AttackFadeSeconds = 0.12f;
        private static readonly int LocomotionHash = Animator.StringToHash("Locomotion");
        // The clip in progress: its playback speed until the blow; 0 = none.
        private float _clipSpeed;
        private float _crumbleStart = -1f;
        private Vector3 _crumbleScale;

        private NavMeshAgent _agent;
        private float _vert;
        private float _state;
        private Vector3 _modelBasePosition;
        private Quaternion _modelBaseRotation;
        private float _lungeStart = -1f;
        private float _windupStart = -1f;
        private float _windupSeconds;
        private CreatureAttack _attack;
        // How high the model is off the ground in a leap.
        private float _leapHeight;
        private float _windup;
        private float _reel;
        private float _reelStart;
        private bool _dead;
        private float _deathStart;
        private float _deathRolled;
        private float _halfWidth;
        private float _rollSide = 1f;
        private Vector3 _lastVelocity;
        private bool _ragdollPending;
        private float _halfLength;
        private float _halfSide;
        private Quaternion _groundTilt = Quaternion.identity;
        // How far the root (on the NavMesh) is above the real ground under the body - the model is lowered by it.
        private float _groundDrop;
        private readonly RaycastHit[] _groundHits = new RaycastHit[12];
        // What stands higher than this (m) over where it walks is a thing beside it (a table, a stump), not ground.
        private const float StepHeight = 0.45f;

        // 2026-12-18 ("животные ... ровно по земле"): lowering the model by the ground under its middle left the
        // deer 0.1-0.25 m in the air (their walk clips only rotate bones, so legs bent = hooves up) and sank
        // the wolves a little. Now the lowest toe is put on the ground under it: the toe bones and how high
        // each sits above the sole in the rest pose (measured once from the baked mesh).
        private Transform[] _toes;
        private float[] _toeSoles;

        private void Awake()
        {
            if (_creature == null || _animator == null || _model == null)
            {
                Debug.LogError($"{nameof(CreatureAnimator)} on '{name}' is missing its Creature, Animator or Model.", this);
                enabled = false;
                return;
            }

            _agent = _creature.GetComponent<NavMeshAgent>();
            _modelBasePosition = _model.localPosition;
            _modelBaseRotation = _model.localRotation;

            var renderer = _model.GetComponentInChildren<Renderer>();
            _halfWidth = renderer != null ? renderer.bounds.extents.x : 0.3f;

            // Where the feet roughly are, for the ground tilt: the body's long and short half-extents
            // (the prefab may face any way here, so the longer horizontal extent is taken as its length).
            Vector3 extents = renderer != null ? renderer.bounds.extents : new Vector3(0.3f, 0.5f, 0.6f);
            _halfLength = Mathf.Max(0.2f, Mathf.Max(extents.x, extents.z) * 0.75f);
            _halfSide = Mathf.Max(0.1f, Mathf.Min(extents.x, extents.z) * 0.8f);
            FindToes();
            // Under the ground from its first frame on, not standing on it for one.
            TickBuried();
        }

        /// <summary>The toe bones (names with "toe", "hoof" or "paw") and their height above the lowest
        /// point of the body in the prefab's rest pose - all feet stand on the floor there.</summary>
        private void FindToes()
        {
            var toes = new System.Collections.Generic.List<Transform>();
            foreach (Transform bone in _model.GetComponentsInChildren<Transform>())
            {
                string lower = bone.name.ToLowerInvariant();
                // "toe.L" (ithappy), "Back_Leg_Tip_L" (the developer's rigged wolf, 2026-12-18).
                bool toe = (lower.Contains("toe") || lower.Contains("hoof") || lower.Contains("paw")) && !lower.Contains("end");
                if (toe || (lower.Contains("leg") && lower.Contains("tip")))
                {
                    toes.Add(bone);
                }
            }

            var skin = _model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (toes.Count < 2 || skin == null)
            {
                return; // no feet to stand on - the middle of the body is used
            }

            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            Matrix4x4 toWorld = skin.transform.localToWorldMatrix;
            float lowest = float.MaxValue;
            foreach (Vector3 vertex in baked.vertices)
            {
                lowest = Mathf.Min(lowest, toWorld.MultiplyPoint3x4(vertex).y);
            }

            Destroy(baked);
            _toes = toes.ToArray();
            _toeSoles = new float[_toes.Length];
            for (int i = 0; i < _toes.Length; i++)
            {
                _toeSoles[i] = Mathf.Max(0f, _toes[i].position.y - lowest);
            }
        }

        /// <summary>How far the lowest sole is above (+) or below (-) the ground under it; false when no toe found ground.</summary>
        private bool LowestSoleGap(out float gap)
        {
            gap = float.MaxValue;
            bool any = false;
            for (int i = 0; i < _toes.Length; i++)
            {
                Vector3 toe = _toes[i].position;
                if (GroundHeight(toe, out float ground))
                {
                    gap = Mathf.Min(gap, toe.y - _toeSoles[i] - ground);
                    any = true;
                }
            }

            return any;
        }

        private void OnEnable()
        {
            if (_creature == null)
            {
                return;
            }

            _creature.AttackPerformed += HandleAttack;
            _creature.AttackWindupStarted += HandleWindup;
            _creature.Died += HandleDied;
            _creature.Crumbled += HandleCrumbled;
        }

        private void OnDisable()
        {
            if (_creature == null)
            {
                return;
            }

            _creature.AttackPerformed -= HandleAttack;
            _creature.AttackWindupStarted -= HandleWindup;
            _creature.Died -= HandleDied;
            _creature.Crumbled -= HandleCrumbled;
        }

        /// <summary>Dust, not a body: it shrinks away in the cloud (UndeadEffects).</summary>
        private void HandleCrumbled()
        {
            _crumbleStart = Time.time;
            _crumbleScale = _model.localScale;
        }

        private bool TryPlayClip(CreatureAttack attack)
        {
            foreach (AttackClip clip in _attackClips)
            {
                if (clip.Attack == attack.Name)
                {
                    _clipSpeed = clip.HitTime / Mathf.Max(0.1f, attack.WindupSeconds + attack.LeapSeconds);
                    _animator.CrossFadeInFixedTime(clip.State, AttackFadeSeconds, 0, 0f);
                    return true;
                }
            }

            return false;
        }

        private void HandleAttack()
        {
            if (_clipSpeed > 0f)
            {
                _clipSpeed = 0f; // the rest of the clip at its own speed
                return;
            }

            // After a wind-up the way out has been shown already (TickWindup): carry on from the
            // farthest point. Without one (a network copy) the whole lunge plays.
            _lungeStart = _windupStart >= 0f ? Time.time - LungeOutShare * _lungeSeconds : Time.time;
            _windupStart = -1f;
            _windup = 0f;
            _along = 0f;
        }

        private void HandleWindup(CreatureAttack attack)
        {
            if (TryPlayClip(attack))
            {
                return;
            }

            _windupStart = Time.time;
            _attack = attack;
            _windupSeconds = attack.WindupSeconds;
        }

        private void HandleDied()
        {
            _dead = true;
            _deathStart = Time.time;
            _lungeStart = -1f;
            _windupStart = -1f;
            if (_ragdoll != null)
            {
                // The pose of the moment (mid-lunge too) goes into the ragdoll - next frame.
                _ragdollPending = true;
                return;
            }

            _model.localPosition = _modelBasePosition;
            _model.localRotation = _modelBaseRotation;
            _rollSide = Random.value < 0.5f ? -1f : 1f;
            // Standing pose for the fall; the Animator is frozen once it lies down.
            _animator.SetFloat(VertHash, 0f);
            _animator.speed = 1f;
        }

        private void Update()
        {
            if (_crumbleStart >= 0f)
            {
                float gone = Mathf.Clamp01((Time.time - _crumbleStart) / Creature.CrumbleSeconds);
                _model.localScale = Vector3.Scale(_crumbleScale, new Vector3(1f - 0.4f * gone, 1f - gone, 1f - 0.4f * gone));
                return;
            }

            if (_dead)
            {
                if (_ragdollPending)
                {
                    _ragdollPending = false;
                    _ragdoll.Activate(_lastVelocity, _creature.LastHitDirection * _deathPush);
                }
                else if (_ragdoll == null)
                {
                    TickDeath();
                }

                return;
            }

            TickLocomotion();
            TickGroundTilt();
            TickLunge();
            TickWindup();
            TickReel();
            TickBuried();
        }

        /// <summary>Climbs out bent forward, working itself from side to side, and straightens up at the end.</summary>
        private void TickBuried()
        {
            float buried = _creature.BuriedShare;
            if (buried <= 0f)
            {
                return;
            }

            float depth = Mathf.SmoothStep(0f, 1f, buried);
            float effort = Mathf.Sin(Time.time * 5f) * Mathf.Min(1f, buried * 3f);
            _model.localPosition += Vector3.down * (_buriedDepth * depth + 0.04f * effort);
            _model.localRotation *= Quaternion.Euler(_climbPitch * Mathf.Min(1f, buried * 1.6f), 0f, 5f * effort);
        }

        /// <summary>Draws back over most of the wind-up, holds a moment, then springs forward to
        /// arrive as the attack lands. A cancelled wind-up eases back to standing.</summary>
        private void TickWindup()
        {
            float forward = 0f;
            if (_windupStart >= 0f && Airborne)
            {
                TickLeap();
                return;
            }

            // Back on the ground, or thrown out of the air: down at once, but not in one frame.
            _leapHeight = Mathf.MoveTowards(_leapHeight, 0f, Time.deltaTime * 6f);
            if (_windupStart >= 0f && _creature.IsWindingUp)
            {
                float left = _windupStart + _windupSeconds - Time.time;
                // A leap springs as it takes off, not before.
                float spring = _attack.IsLeap ? 0f : Mathf.Min(LungeOutShare * _lungeSeconds, _windupSeconds * 0.4f);
                float draw = Mathf.Max(0.01f, (_windupSeconds - spring) * 0.7f);
                forward = spring > 0f ? 1f - Mathf.Clamp01(left / spring) : 0f;
                if (_creature.IsLeaping)
                {
                    // A charge along the ground springs over its last stretch: it stayed drawn back to the very blow, and the
                    // boar's body jumped 0.75 m forward in one frame (2026-12-29).
                    forward = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ChargeSpringFrom, 1f, _creature.LeapProgress));
                }

                _windup = Mathf.SmoothStep(0f, 1f, (Time.time - _windupStart) / draw) * (1f - forward);
                _along = _lungeDistance * forward - _windupPullBack * _windup;
            }
            else
            {
                _windupStart = -1f;
                _windup = Mathf.MoveTowards(_windup, 0f, Time.deltaTime * 6f);
                // Cut short, in the spring or in the air too: back from where the body is, not in one frame.
                _along = Mathf.MoveTowards(_along, 0f, Time.deltaTime * AlongReturn);
            }

            if (_windup <= 0f && forward <= 0f && Mathf.Approximately(_along, 0f))
            {
                _model.localPosition += Vector3.up * _leapHeight;
                return;
            }

            float pitch = _lungePitch * forward + _windupPitch * _windup;
            _model.localPosition = GroundedBase + Vector3.forward * _along + Vector3.down * CrouchDrop + Vector3.up * _leapHeight;
            _model.localRotation = _groundTilt * _modelBaseRotation * Quaternion.Euler(pitch, 0f, 0f);
        }

        // A leap without height is a charge along the ground: it gallops, head down.
        private bool Airborne => _creature.IsLeaping && _attack != null && _attack.LeapHeight > 0.05f;

        /// <summary>How far (m) the wind-up has lowered the body.</summary>
        private float CrouchDrop => _attack != null ? _windupCrouch * _attack.WindupDepth * _windup : 0f;

        /// <summary>In the air: along an arc, out of the crouch and into the lunge's farthest point,
        /// where HandleAttack carries on.</summary>
        private void TickLeap()
        {
            float progress = _creature.LeapProgress;
            float crouch = 1f - Mathf.Clamp01(progress * 4f);
            _windup = 0f;
            _leapHeight = 4f * _attack.LeapHeight * progress * (1f - progress);
            _along = Mathf.Lerp(-_windupPullBack, _lungeDistance, progress);
            float pitch = Mathf.Lerp(-_leapPitch, _leapPitch, progress) * (1f - crouch) + _windupPitch * crouch;
            _model.localPosition = GroundedBase + Vector3.forward * _along + Vector3.up * _leapHeight + Vector3.down * (_windupCrouch * _attack.WindupDepth * crouch);
            _model.localRotation = _groundTilt * _modelBaseRotation * Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Eases in fast and out slower, over whatever pose the lunge and the slope left.</summary>
        private void TickReel()
        {
            bool reeling = _creature.IsReeling;
            if (!reeling && _reel <= 0f)
            {
                return;
            }

            if (_reel <= 0f)
            {
                _reelStart = Time.time;
            }

            _reel = Mathf.MoveTowards(_reel, reeling ? 1f : 0f, Time.deltaTime * (reeling ? 8f : 3f));
            float sway = Mathf.Sin((Time.time - _reelStart) * _reelSwaysPerSecond * 2f * Mathf.PI);
            _model.localRotation *= Quaternion.Euler(-_reelPitch * _reel, 0f, _reelRoll * _reel * sway);
        }

        /// <summary>
        /// 2026-11-16: the NavMeshAgent only turns the creature about the vertical, so on a hill the
        /// body stayed level and its legs sank into the uphill side and hung over the downhill one.
        /// Now the model pitches with the ground under its front and back feet and rolls with part of
        /// the side slope (four short rays, its own colliders skipped), eased so steps don't jitter.
        /// </summary>
        private void TickGroundTilt()
        {
            Transform root = _model.parent;
            Vector3 forward = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 centre = root.position;

            float pitch = 0f;
            float roll = 0f;
            if (GroundHeight(centre + forward * _halfLength, out float front) && GroundHeight(centre - forward * _halfLength, out float back))
            {
                pitch = Mathf.Atan2(back - front, 2f * _halfLength) * Mathf.Rad2Deg;
            }

            if (GroundHeight(centre + right * _halfSide, out float rightHeight) && GroundHeight(centre - right * _halfSide, out float leftHeight))
            {
                roll = Mathf.Atan2(rightHeight - leftHeight, 2f * _halfSide) * Mathf.Rad2Deg * _rollShare;
            }

            Quaternion target = Quaternion.Euler(Mathf.Clamp(pitch, -_maxTilt, _maxTilt), 0f, Mathf.Clamp(roll, -_maxTilt, _maxTilt));
            float ease = 1f - Mathf.Exp(-_tiltRate * Time.deltaTime);
            _groundTilt = Quaternion.Slerp(_groundTilt, target, ease);

            // The NavMesh is baked ~0.05-0.3 m above the terrain (measured 2026-11-16, ~0.2 on average), so
            // an agent walked on air. The model is lowered to the ground under its middle instead.
            // With toes: the lowest one is set on the ground under it (the model already sits _groundDrop down).
            // Not in a leap: the feet are meant to be off the ground.
            bool airborne = Airborne || _leapHeight > 0f;
            // Nor under the ground: the toes would be hauled up to it.
            if (!airborne && !_creature.IsInGround && _toes != null && LowestSoleGap(out float gap))
            {
                // A crouch lowers the toes on purpose - without this the body was lifted straight back up.
                gap += CrouchDrop;
                float drop = Mathf.Clamp(_groundDrop + gap, -_maxGroundDrop, _maxGroundDrop);
                _groundDrop = Mathf.Lerp(_groundDrop, drop, 1f - Mathf.Exp(-_groundRate * Time.deltaTime));
            }
            else if (!airborne && GroundHeight(centre, out float ground))
            {
                float drop = Mathf.Clamp(centre.y - ground, -_maxGroundDrop, _maxGroundDrop);
                _groundDrop = Mathf.Lerp(_groundDrop, drop, 1f - Mathf.Exp(-_groundRate * Time.deltaTime));
            }

            if (_lungeStart < 0f)
            {
                _model.localRotation = _groundTilt * _modelBaseRotation;
                _model.localPosition = GroundedBase;
            }
        }

        /// <summary>The model's rest position put down on the ground (the root turns only about the vertical,
        /// so its local down is the world's).</summary>
        private Vector3 GroundedBase => _modelBasePosition + Vector3.down * _groundDrop;

        /// <summary>The highest solid surface (not this creature, not a trigger) under a point.</summary>
        private bool GroundHeight(Vector3 point, out float height)
        {
            height = 0f;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 2f, Vector3.down, _groundHits, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _groundHits[i].collider;
                // Nobody is ground: a wolf beside another used to be lifted onto its back.
                if (hit.attachedRigidbody != null || hit.transform.IsChildOf(_creature.transform)
                    || (hit is not TerrainCollider && (_groundHits[i].point.y > _creature.transform.position.y + StepHeight
                        || hit.GetComponentInParent<NAV.Gameplay.Combat.IDamageable>() != null)))
                {
                    continue;
                }

                if (!found || _groundHits[i].point.y > height)
                {
                    height = _groundHits[i].point.y;
                    found = true;
                }
            }

            return found;
        }

        private void TickLocomotion()
        {
            Vector3 velocity = _creature.Velocity;
            velocity.y = 0f;
            _lastVelocity = velocity;
            float speed = velocity.magnitude;
            bool moving = speed > 0.1f;

            float targetVert = moving ? 1f : 0f;
            float targetState = Mathf.InverseLerp(_walkClipSpeed, _runClipSpeed, speed);
            float step = _blendRate * Time.deltaTime;
            _vert = Mathf.MoveTowards(_vert, targetVert, step);
            _state = Mathf.MoveTowards(_state, targetState, step);
            _animator.SetFloat(VertHash, _vert);
            _animator.SetFloat(StateHash, _state);

            // Feet match the ground: play the blended clip at the agent's speed over its own.
            float clipSpeed = Mathf.Lerp(_walkClipSpeed, _runClipSpeed, _state);
            if (_clipSpeed > 0f)
            {
                if (_creature.IsWindingUp)
                {
                    _animator.speed = _clipSpeed;
                    return;
                }

                // Thrown out of it (staggered) before the blow.
                _clipSpeed = 0f;
                _animator.CrossFadeInFixedTime(LocomotionHash, AttackFadeSeconds);
            }

            _animator.speed = Airborne ? _leapPlayback : moving ? Mathf.Clamp(speed / clipSpeed, _playbackSpeedRange.x, _playbackSpeedRange.y) : 1f;
        }

        private void TickLunge()
        {
            if (_lungeStart < 0f)
            {
                return;
            }

            float progress = (Time.time - _lungeStart) / _lungeSeconds;
            if (progress >= 1f)
            {
                _lungeStart = -1f;
                _model.localPosition = GroundedBase;
                _model.localRotation = _groundTilt * _modelBaseRotation;
                return;
            }

            // Fast out, slower back.
            float amount = progress < LungeOutShare ? progress / LungeOutShare : 1f - (progress - LungeOutShare) / (1f - LungeOutShare);
            amount = Mathf.SmoothStep(0f, 1f, amount);
            _model.localPosition = GroundedBase + Vector3.forward * (_lungeDistance * amount);
            _model.localRotation = _groundTilt * _modelBaseRotation * Quaternion.Euler(_lungePitch * amount, 0f, 0f);
        }

        private void TickDeath()
        {
            if (_deathRolled >= 90f)
            {
                return;
            }

            float progress = Mathf.Clamp01((Time.time - _deathStart) / _deathRollSeconds);
            // Accelerating, like toppling under gravity; rolls about the edge of its feet.
            float angle = 90f * progress * progress;
            Vector3 pivot = _model.parent.position + _model.parent.right * (_halfWidth * _rollSide);
            _model.RotateAround(pivot, _model.parent.forward, -(angle - _deathRolled) * _rollSide);
            _deathRolled = angle;

            if (progress >= 1f)
            {
                _animator.speed = 0f;
            }
        }
    }
}
