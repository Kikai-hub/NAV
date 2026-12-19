using UnityEngine;
using UnityEngine.AI;
using NAV.Gameplay.AI;
using NAV.Gameplay.Bosses;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// Plays the Leshy's own clips (Leshy.controller, LeshyAnimationSetup) from what LeshyBoss
    /// and his Creature do:
    ///  - "Speed" follows the agent's ground speed (blend Idle -> Walk), and the walk is played
    ///    at the speed that keeps his feet on the ground;
    ///  - his blows and roars (LeshyBoss.ActionStarted) fire their triggers and play at
    ///    LeshyBoss.ActionSpeed (faster once enraged);
    ///  - a hit that lands while he is free makes him flinch (not more often than HitCooldown -
    ///    a tree doesn't stagger under every swing);
    ///  - death hands the body to its Ragdoll (CLAUDE.md "Death Rule"), a frame later so the
    ///    killing blow's direction is known.
    /// Presentation only.
    /// </summary>
    public class LeshyAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int SlamHash = Animator.StringToHash("Slam");
        private static readonly int SweepHash = Animator.StringToHash("Sweep");
        private static readonly int RoarHash = Animator.StringToHash("Roar");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        // Mixamo "Mutant" clips (2026-12-18): a punch, stepping on the spot while he turns, a death lead-in.
        private static readonly int PunchHash = Animator.StringToHash("Punch");
        private static readonly int TurnLeftHash = Animator.StringToHash("TurnLeft");
        private static readonly int TurnRightHash = Animator.StringToHash("TurnRight");
        private static readonly int DieHash = Animator.StringToHash("Die");

        [SerializeField] private Creature _creature;
        [SerializeField] private LeshyBoss _boss;
        [SerializeField] private Animator _animator;
        [Tooltip("Optional - the small peaceful form's model (LeshyForm): it plays the same clips, fed the same.")]
        [SerializeField] private Animator _smallAnimator;
        [Tooltip("Ground speed (m/s) the walk clip shows (LeshyAnimationSetup.WalkSpeed).")]
        [SerializeField, Min(0.05f)] private float _walkClipSpeed = 1.05f;
        [Tooltip("Ground speed (m/s) the run clip shows; 0 = no run clip (the walk just plays faster).")]
        [SerializeField, Min(0f)] private float _runClipSpeed;
        [Tooltip("His speed (m/s) where the blend tree is all walk - the controller's Walk threshold (his patrol speed).")]
        [SerializeField, Min(0.05f)] private float _walkBlendSpeed = 1.1f;
        [Tooltip("His speed (m/s) where the blend tree is all run - the controller's Run threshold (an enraged chase).")]
        [SerializeField, Min(0.1f)] private float _runBlendSpeed = 2.15f;
        [SerializeField] private Vector2 _walkPlaybackRange = new(0.6f, 1.8f);
        [Tooltip("Turning faster than this (deg/s) while standing plays the stepping-on-the-spot clips.")]
        [SerializeField, Min(1f)] private float _turnRate = 25f;
        [Tooltip("How fast Speed follows the agent (m/s per second).")]
        [SerializeField, Min(0.1f)] private float _speedBlendRate = 3f;
        [SerializeField, Min(0f)] private float _hitCooldown = 4f;

        [Header("Death")]
        [Tooltip("The body's ragdoll (NAV > Animation > Build Ragdolls).")]
        [SerializeField] private Ragdoll _ragdoll;
        [SerializeField, Min(0f)] private float _deathPush = 1.5f;
        [Tooltip("Seconds of the dying clip before the body goes limp into the ragdoll (0 = at once). The clip only leads into the ragdoll (Death Rule).")]
        [SerializeField, Min(0f)] private float _deathLeadIn = 0.6f;

        private NavMeshAgent _agent;
        private float _speed;
        private float _lastHealth;
        private float _nextHitTime;
        private bool _ragdollPending;
        private Vector3 _lastVelocity;
        private float _lastYaw;
        private float _ragdollAt;
        private bool _hasTurns;
        private bool _hasDie;

        private void Awake()
        {
            if (_creature == null || _boss == null || _animator == null)
            {
                Debug.LogError($"{nameof(LeshyAnimator)} on '{name}' is missing its Creature, LeshyBoss or Animator.", this);
                enabled = false;
                return;
            }

            _agent = _creature.GetComponent<NavMeshAgent>();
            _lastHealth = _creature.MaxHealth;
            // animator.parameters allocates - asked once, not every frame.
            _hasTurns = HasParameter(_animator, TurnLeftHash) && HasParameter(_animator, TurnRightHash);
            _hasDie = HasParameter(_animator, DieHash);
        }

        private void OnEnable()
        {
            if (_boss == null || _creature == null)
            {
                return;
            }

            _boss.ActionStarted += HandleAction;
            _creature.Died += HandleDied;
        }

        private void OnDisable()
        {
            if (_boss == null || _creature == null)
            {
                return;
            }

            _boss.ActionStarted -= HandleAction;
            _creature.Died -= HandleDied;
        }

        private void HandleAction(LeshyAction action)
        {
            int trigger = action switch
            {
                LeshyAction.Slam => SlamHash,
                LeshyAction.Sweep => SweepHash,
                LeshyAction.Punch => PunchHash,
                _ => RoarHash,
            };
            _animator.ResetTrigger(HitHash);
            _animator.SetTrigger(trigger);
            if (_smallAnimator != null)
            {
                _smallAnimator.ResetTrigger(HitHash);
                _smallAnimator.SetTrigger(trigger);
            }
        }

        private void HandleDied()
        {
            _ragdollPending = _ragdoll != null;
            _ragdollAt = Time.time;
            if (_ragdoll != null && _deathLeadIn > 0f && _hasDie)
            {
                // A moment of the dying clip (he sags), then the ragdoll takes the body.
                _animator.speed = 1f;
                _animator.SetTrigger(DieHash);
                _ragdollAt = Time.time + _deathLeadIn;
            }

            if (_ragdoll == null)
            {
                Debug.LogWarning($"{name}: no Ragdoll - run NAV > Animation > Build Ragdolls (Death Rule).", this);
                _animator.speed = 0f;
            }
        }

        private static bool HasParameter(Animator animator, int hash)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == hash)
                {
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            if (!_creature.IsAlive)
            {
                if (_ragdollPending && Time.time >= _ragdollAt)
                {
                    _ragdollPending = false;
                    _ragdoll.Activate(_lastVelocity, _creature.LastHitDirection * _deathPush);
                }

                return;
            }

            Vector3 velocity = _creature.IsRemoteCopy ? _creature.RemoteVelocity
                : _agent != null && _agent.enabled ? _agent.velocity : Vector3.zero;
            velocity.y = 0f;
            _lastVelocity = velocity;
            _speed = Mathf.MoveTowards(_speed, velocity.magnitude, _speedBlendRate * Time.deltaTime);
            // The small form (LeshyForm) takes shorter steps: speeds are compared in his own size
            // (the Idle -> Walk blend and the clip's ground speed shrink with him), and he may
            // patter faster than the big one ever walks.
            float size = Mathf.Max(0.05f, transform.lossyScale.y);
            _animator.SetFloat(SpeedHash, _speed / size);

            if (_boss.IsBusy)
            {
                _animator.speed = _boss.ActionSpeed;
            }
            else
            {
                // Between the walk and the run the blend tree mixes the two clips - their ground speed too;
                // the clips are played slower or faster so the planted foot keeps pace with the ground.
                float speed = _speed / size;
                float clipSpeed = _runClipSpeed > 0f && speed > _walkBlendSpeed
                    ? Mathf.Lerp(_walkClipSpeed, _runClipSpeed, Mathf.InverseLerp(_walkBlendSpeed, _runBlendSpeed, speed))
                    : _walkClipSpeed;
                _animator.speed = _speed > 0.1f
                    ? Mathf.Clamp(speed / clipSpeed, _walkPlaybackRange.x, _walkPlaybackRange.y / Mathf.Sqrt(size))
                    : 1f;
            }

            // Turning on the spot (the agent swings him round while standing): step in place.
            float yaw = transform.eulerAngles.y;
            float yawRate = Time.deltaTime > 0f ? Mathf.DeltaAngle(_lastYaw, yaw) / Time.deltaTime : 0f;
            _lastYaw = yaw;
            bool turning = !_boss.IsBusy && _speed < 0.3f && Mathf.Abs(yawRate) > _turnRate;
            if (_hasTurns)
            {
                _animator.SetBool(TurnLeftHash, turning && yawRate < 0f);
                _animator.SetBool(TurnRightHash, turning && yawRate > 0f);
            }

            float health = _creature.CurrentHealth;
            if (health < _lastHealth - 0.01f && !_boss.IsBusy && Time.time >= _nextHitTime)
            {
                _nextHitTime = Time.time + _hitCooldown;
                _animator.SetTrigger(HitHash);
                if (_smallAnimator != null)
                {
                    _smallAnimator.SetTrigger(HitHash);
                }
            }

            _lastHealth = health;
            if (_smallAnimator != null)
            {
                _smallAnimator.SetFloat(SpeedHash, _speed / size);
                _smallAnimator.speed = _animator.speed;
            }
        }
    }
}
