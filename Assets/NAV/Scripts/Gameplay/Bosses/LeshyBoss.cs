using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NAV.Gameplay.AI;
using NAV.Gameplay.Combat;

namespace NAV.Gameplay.Bosses
{
    public enum LeshyAction
    {
        Slam,
        Sweep,
        Roar,
        /// <summary>A quick straight blow at one target close in front (Mixamo "Mutant Punch", 2026-12-18).
        /// Last, so the numbers sent over the network keep their meaning.</summary>
        Punch,
    }

    /// <summary>
    /// The Leshy's fighting (boss 1, the developer's design 2026-11-06): a slow living tree
    /// with two telegraphed blows instead of a creature's instant bite (ICreatureAttack):
    ///  - Slam: both arms raised for a long shaking wind-up, then brought down in front of him -
    ///    everything in a circle there is hit;
    ///  - Sweep: the trunk winds up and an arm swings across - everything in an arc round him.
    /// The timings match his clips (LeshyAnimationSetup): the hit lands HitDelay seconds after
    /// the start, so stepping out of the circle/arc during the wind-up dodges it. He roars when
    /// he comes (PlayEntrance), when a peaceful Leshy is provoked, and once more at half health, after which he is enraged - he
    /// moves and acts faster. Movement, perception, health, loot and death stay Creature's;
    /// the animator listens to the events here (Presentation LeshyAnimator).
    /// </summary>
    [RequireComponent(typeof(Creature))]
    public class LeshyBoss : MonoBehaviour, ICreatureAttack, INetworkedActions
    {
        [Serializable]
        private class Blow
        {
            [Tooltip("Damage to each target in the area.")]
            public float Damage = 30f;
            [Tooltip("Seconds from the start of the attack to the hit (at normal speed) - matches the clip.")]
            public float HitDelay = 2f;
            [Tooltip("Seconds the whole attack takes (at normal speed) - he stands committed till then.")]
            public float Duration = 3f;
            [Tooltip("Where the area is centred: metres in front of him.")]
            public float Reach = 2.4f;
            [Tooltip("Radius of the area (m).")]
            public float Radius = 2.6f;
            [Tooltip("Width of the area as an arc round him (degrees, 360 = a full circle round the centre).")]
            [Range(10f, 360f)] public float Arc = 360f;
        }

        [SerializeField] private Blow _slam = new() { Damage = 40f, HitDelay = 2.15f, Duration = 3.6f, Reach = 2f, Radius = 1.7f, Arc = 360f };
        [SerializeField] private Blow _sweep = new() { Damage = 25f, HitDelay = 1.95f, Duration = 3.2f, Reach = 0f, Radius = 3.1f, Arc = 150f };
        [SerializeField] private Blow _punch = new() { Damage = 30f, HitDelay = 0.8f, Duration = 1.8f, Reach = 2f, Radius = 1.3f, Arc = 90f };
        [Tooltip("Chance a close blow (sweep range) is the punch instead of the sweep.")]
        [SerializeField, Range(0f, 1f)] private float _punchChance = 0.35f;
        [Tooltip("Chance a blow is a slam when the target is close enough for both.")]
        [SerializeField, Range(0f, 1f)] private float _slamChance = 0.5f;
        [Tooltip("Within this distance (m) he may sweep; farther only the slam reaches.")]
        [SerializeField, Min(0f)] private float _sweepMaxDistance = 2.8f;
        [Tooltip("How far above/below him a target can be and still be hit (m).")]
        [SerializeField, Min(0.5f)] private float _verticalReach = 3f;
        [Tooltip("Share of a blow's damage that building pieces in its reach take. 0 = he breaks nothing people have built.")]
        [SerializeField, Min(0f)] private float _buildingDamage = 1f;

        [Header("Leap (the slam - Mixamo Jump Attack, 2026-12-18: \"прыгал на игрока\")")]
        [Tooltip("The slam's travel: clip seconds -> share of the way (0..1) - the clip's own (LeshyMutantSetup takes it out of the clip).")]
        [SerializeField] private AnimationCurve _leapCurve = AnimationCurve.Linear(0.5f, 0f, 1.5f, 1f);
        [Tooltip("How far the clip itself carries him (m) - for reference; the leap goes where the target is.")]
        [SerializeField, Min(0f)] private float _leapDistance = 3f;
        [Tooltip("Farthest he leaps (m) - so his hands come down on the target.")]
        [SerializeField, Min(0f)] private float _leapMaxDistance = 7f;
        [Tooltip("While chasing, a target this close (m) may be leapt at instead of walked to.")]
        [SerializeField, Min(0f)] private float _leapFromDistance = 9f;
        [Tooltip("Seconds between leaps from a chase.")]
        [SerializeField, Min(0f)] private float _leapCooldown = 7f;

        [Header("Roar")]
        [SerializeField, Min(0.5f)] private float _roarSeconds = 4.4f;

        [Header("Rage")]
        [Tooltip("At or below this share of health he roars and is enraged.")]
        [SerializeField, Range(0f, 1f)] private float _rageHealthFraction = 0.5f;
        [Tooltip("Enraged: his blows and roar play this much faster.")]
        [SerializeField, Min(1f)] private float _rageActionSpeed = 1.25f;
        [Tooltip("Enraged: he walks this much faster.")]
        [SerializeField, Min(1f)] private float _rageMoveSpeed = 1.3f;

        private const int MaxOverlaps = 128;
        private readonly Collider[] _overlaps = new Collider[MaxOverlaps];
        private readonly HashSet<IDamageable> _struck = new();
        private readonly HashSet<NAV.Gameplay.Building.BuildingPiece> _struckPieces = new();

        private Creature _creature;
        private float _busyUntil;
        private bool _enraged;
        private bool _rageRoarPending;
        private Coroutine _pendingBlow;
        private Coroutine _leap;
        private NavMeshAgent _agent;
        private float _nextLeapTime;

        /// <summary>A blow or roar began - the animator plays it at ActionSpeed.</summary>
        public event Action<LeshyAction> ActionStarted;

        /// <summary>A blow landed now (centre and radius of its area) - dust, shake, sound.</summary>
        public event Action<LeshyAction, Vector3, float> Struck;

        /// <summary>Multiplayer: an action began on the owner's machine (INetworkedActions).</summary>
        public event Action<int> ActionForNetwork;

        public bool IsBusy => Time.time < _busyUntil;
        public bool IsEnraged => _enraged;

        /// <summary>How fast his actions play (1, faster when enraged).</summary>
        public float ActionSpeed => _enraged ? _rageActionSpeed : 1f;

        /// <summary>Seconds from the start of an action to its moment (a blow's hit, the roar's
        /// cry) at the current speed - sounds are timed to it.</summary>
        public float MomentOf(LeshyAction action)
        {
            Blow blow = BlowOf(action);
            float seconds = blow != null ? blow.HitDelay : _roarSeconds * 0.22f; // the cry after the inhale
            return seconds / ActionSpeed;
        }

        private void Awake()
        {
            _creature = GetComponent<Creature>();
            _agent = GetComponent<NavMeshAgent>();
        }

        private void OnEnable()
        {
            _creature.Died += HandleDied;
            _creature.Provoked += HandleProvoked;
        }

        private void OnDisable()
        {
            _creature.Died -= HandleDied;
            _creature.Provoked -= HandleProvoked;
        }

        private void Update()
        {
            if (!_creature.IsAlive)
            {
                return;
            }

            if (_creature.IsRemoteCopy)
            {
                // A copy: its rage follows the health its owner reports (faster clips, red bar).
                bool rage = _creature.CurrentHealth <= _creature.MaxHealth * _rageHealthFraction;
                if (rage != _enraged && TryGetComponent(out BossActor copyActor))
                {
                    copyActor.IsEnraged = rage;
                }

                _enraged = rage;
                return;
            }

            if (!_enraged && _creature.CurrentHealth <= _creature.MaxHealth * _rageHealthFraction)
            {
                _enraged = true;
                _rageRoarPending = true;
                _creature.SpeedMultiplier = _rageMoveSpeed;
                if (TryGetComponent(out BossActor actor))
                {
                    actor.IsEnraged = true;
                }
            }

            if (_rageRoarPending && !IsBusy)
            {
                _rageRoarPending = false;
                Roar();
            }

            TryLeapFromChase();
        }

        /// <summary>Chasing a target a few strides off: now and then he leaps at it (the slam) instead of walking up.</summary>
        private void TryLeapFromChase()
        {
            if (IsBusy || _creature.State != CreatureState.Chase || Time.time < _nextLeapTime)
            {
                return;
            }

            Transform target = _creature.TargetTransform;
            if (target == null || !_creature.KnowsTargetPosition)
            {
                return;
            }

            Vector3 offset = target.position - transform.position;
            float vertical = Mathf.Abs(offset.y);
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > _leapFromDistance || distance > _slam.Reach + _leapMaxDistance || vertical > _verticalReach
                || Vector3.Angle(transform.forward, offset) > 45f)
            {
                return;
            }

            _nextLeapTime = Time.time + _leapCooldown;
            Begin(LeshyAction.Slam, target);
        }

        /// <summary>His entrance: a roar before he goes for anyone.</summary>
        public void PlayEntrance()
        {
            Roar();
        }

        private Blow BlowOf(LeshyAction action) => action switch
        {
            LeshyAction.Slam => _slam,
            LeshyAction.Sweep => _sweep,
            LeshyAction.Punch => _punch,
            _ => null,
        };

        public bool TryBeginAttack(IDamageable target, Transform targetTransform)
        {
            if (IsBusy || !_creature.IsAlive || targetTransform == null)
            {
                return false;
            }

            Vector3 offset = targetTransform.position - transform.position;
            offset.y = 0f;
            bool slam = offset.magnitude > _sweepMaxDistance || UnityEngine.Random.value < _slamChance;
            LeshyAction action = slam ? LeshyAction.Slam : UnityEngine.Random.value < _punchChance ? LeshyAction.Punch : LeshyAction.Sweep;
            Begin(action, targetTransform);
            return true;
        }

        private void Begin(LeshyAction action, Transform target)
        {
            Blow blow = BlowOf(action);
            float speed = ActionSpeed;
            _busyUntil = Time.time + blow.Duration / speed;
            ActionStarted?.Invoke(action);
            ActionForNetwork?.Invoke((int)action);
            _pendingBlow = StartCoroutine(StrikeAfter(blow, action, blow.HitDelay / speed));
            if (action == LeshyAction.Slam)
            {
                _nextLeapTime = Mathf.Max(_nextLeapTime, Time.time + _leapCooldown * 0.5f);
                if (_leap != null)
                {
                    StopCoroutine(_leap);
                }

                _leap = StartCoroutine(Leap(target, speed));
            }
        }

        /// <summary>
        /// The slam is a leap (Mixamo's travel is taken out of the clip): along _leapCurve he is carried to where his
        /// hands come down on the target - he keeps turning to it until he leaves the ground; up to _leapMaxDistance,
        /// along the NavMesh (an edge or an obstacle stops him short).
        /// </summary>
        private IEnumerator Leap(Transform target, float speed)
        {
            float started = Time.time;
            float takeoff = TakeoffTime();
            Vector3 from = transform.position;
            Vector3 direction = transform.forward;
            float distance = 0f;
            Vector3 to = from;
            float end = _leapCurve.length > 0 ? _leapCurve.keys[_leapCurve.length - 1].time : 0f;
            while (true)
            {
                if (!_creature.IsAlive || _agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                {
                    break;
                }

                float clipTime = (Time.time - started) * speed;
                if (clipTime <= takeoff && target != null)
                {
                    // Still on the ground: aim at where the target is now.
                    Vector3 flat = target.position - from;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.01f)
                    {
                        direction = Vector3.RotateTowards(direction, flat.normalized, 2f * Time.deltaTime, 0f);
                        transform.rotation = Quaternion.LookRotation(direction);
                    }

                    distance = Mathf.Clamp(flat.magnitude - _slam.Reach, 0f, _leapMaxDistance);
                    to = from + direction * distance;
                    if (NavMesh.Raycast(from, to, out NavMeshHit edge, _agent.areaMask))
                    {
                        to = edge.position;
                    }
                }

                Vector3 want = Vector3.Lerp(from, to, _leapCurve.Evaluate(clipTime));
                Vector3 step = want - transform.position;
                step.y = 0f;
                _agent.Move(step);
                if (clipTime >= end)
                {
                    break;
                }

                yield return null;
            }

            _leap = null;
        }

        /// <summary>Clip seconds when the travel really begins (2 % of the way).</summary>
        private float TakeoffTime()
        {
            foreach (Keyframe key in _leapCurve.keys)
            {
                if (key.value > 0.02f)
                {
                    return key.time;
                }
            }

            return 0f;
        }

        private void Roar()
        {
            _busyUntil = Time.time + _roarSeconds / ActionSpeed;
            ActionStarted?.Invoke(LeshyAction.Roar);
            ActionForNetwork?.Invoke((int)LeshyAction.Roar);
        }

        /// <summary>The owner's Leshy started an action - this copy plays it: the clip, the
        /// sounds, the slam's shake at the moment of the hit. Never any damage (the owner deals it).</summary>
        public void PlayActionAsCopy(int action)
        {
            if (!_creature.IsAlive || action < 0 || action > (int)LeshyAction.Punch)
            {
                return;
            }

            var leshyAction = (LeshyAction)action;
            Blow blow = BlowOf(leshyAction);
            _busyUntil = Time.time + (blow != null ? blow.Duration : _roarSeconds) / ActionSpeed;
            ActionStarted?.Invoke(leshyAction);
            if (blow != null)
            {
                _pendingBlow = StartCoroutine(StrikeLooksAfter(blow, leshyAction, blow.HitDelay / ActionSpeed));
            }
        }

        private IEnumerator StrikeLooksAfter(Blow blow, LeshyAction action, float delay)
        {
            yield return new WaitForSeconds(delay);
            _pendingBlow = null;
            if (_creature.IsAlive)
            {
                Struck?.Invoke(action, transform.position + transform.forward * blow.Reach, blow.Radius);
            }
        }

        private IEnumerator StrikeAfter(Blow blow, LeshyAction action, float delay)
        {
            yield return new WaitForSeconds(delay);
            _pendingBlow = null;
            if (_creature.IsAlive)
            {
                Strike(blow, action);
            }
        }

        /// <summary>Hits everything damageable in the blow's area once - players (a networked
        /// player's avatar passes it to its owner), not other creatures.</summary>
        private void Strike(Blow blow, LeshyAction action)
        {
            Vector3 centre = transform.position + transform.forward * blow.Reach;
            int count = Physics.OverlapSphereNonAlloc(centre + Vector3.up * 1f, blow.Radius + 0.5f, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            _struck.Clear();
            _struckPieces.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider hit = _overlaps[i];
                if (hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = hit.GetComponentInParent<IDamageable>();
                // What people have built is in the way of his blows too.
                var piece = target == null && _buildingDamage > 0f ? hit.GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>() : null;
                if (piece != null ? _struckPieces.Contains(piece) : target == null || target is Creature || !target.IsAlive || _struck.Contains(target))
                {
                    continue;
                }

                // ClosestPoint can't take a hollow mesh - its bounds do for a wall.
                Vector3 point = hit is MeshCollider mesh && !mesh.convex ? hit.ClosestPointOnBounds(centre) : hit.ClosestPoint(centre);
                Vector3 flat = point - centre;
                float vertical = Mathf.Abs(point.y - transform.position.y);
                flat.y = 0f;
                if (flat.magnitude > blow.Radius || vertical > _verticalReach)
                {
                    continue;
                }

                if (blow.Arc < 360f)
                {
                    Vector3 fromBody = point - transform.position;
                    fromBody.y = 0f;
                    if (fromBody.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, fromBody) > blow.Arc * 0.5f)
                    {
                        continue;
                    }
                }

                if (piece != null)
                {
                    _struckPieces.Add(piece);
                    piece.TakeBlow(blow.Damage * _buildingDamage, point);
                    continue;
                }

                _struck.Add(target);
                Vector3 away = point - transform.position;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                if (target is IRemoteProxy remote)
                {
                    remote.TakeCreatureDamage(blow.Damage, 0f, 0f);
                }
                else
                {
                    target.TakeHit(new HitInfo(blow.Damage, NAV.Gameplay.Stats.DamageType.Blunt, transform, point, away));
                }

                if (hit.GetComponentInParent<IHitReactive>() is IHitReactive reactive)
                {
                    reactive.ReactToHit(away);
                }

                Debug.Log($"{name}: {action} hit {hit.transform.root.name} for {blow.Damage}.", this);
            }

            Struck?.Invoke(action, centre, blow.Radius);
        }

        /// <summary>A peaceful Leshy was hit or angered: he roars before he goes for you.</summary>
        private void HandleProvoked()
        {
            if (IsBusy)
            {
                _rageRoarPending = true;
                return;
            }

            Roar();
        }

        private void HandleDied()
        {
            if (_pendingBlow != null)
            {
                StopCoroutine(_pendingBlow);
                _pendingBlow = null;
            }

            if (_leap != null)
            {
                StopCoroutine(_leap);
                _leap = null;
            }

            _busyUntil = 0f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + transform.forward * _slam.Reach, _slam.Radius);
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + transform.forward * _sweep.Reach, _sweep.Radius);
        }
    }
}
