using UnityEngine;
using UnityEngine.AI;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.AI
{
    public enum CreatureState
    {
        Patrol,
        Chase,
        Attack,
        Search,
        Return,
        Flee,
        Dead,
        /// <summary>In a fight, going round its target until it may attack again.</summary>
        Circle,
        /// <summary>Breaking through a building to a target it can't get at.</summary>
        Smash,
        /// <summary>Climbing out of the ground (Rise Seconds): it can be hit, but does nothing yet.</summary>
        Rising,
        /// <summary>Going back into the ground at dawn; gone when it is under.</summary>
        Sinking
    }

    /// <summary>
    /// Drives one creature's state machine on top of a baked NavMesh (first use of the
    /// com.unity.ai.navigation package in this project - the scene needs a baked NavMeshSurface,
    /// see UNITY_SETUP_NEXT_STEPS.md). Perception is trigger-based (a SphereCollider sized to
    /// DetectionRadius), same "physics event, not a per-frame scan" idiom Workbench/CombatDummy
    /// already use. Hostile creatures (CreatureDefinition.IsHostile) chase/attack anything
    /// IDamageable they notice: in range is only a candidate until it is inside their field of
    /// view with a clear line of sight (or close enough to be heard) - checked a few times a
    /// second (TickPerception). Noticing (or being hit) alerts creatures of the same kind within
    /// PackAlertRadius, so a pack attacks together. Neutral creatures ignore detection and only
    /// react to TakeDamage by fleeing (GDD 17: "Neutral creatures may flee when threatened").
    /// What it can do in a fight is data (CreatureDefinition.Attacks): it picks among the attacks that
    /// are ready, by weight, and closes in for one that needs it nearer.
    /// Between attacks some kinds circle their target (CreatureDefinition, Between Attacks), and a pack
    /// takes turns: a few go in, the rest go round. After one who runs away they all give chase.
    /// It also hears (TickHearing): a noise from someone it hasn't noticed brings it to look. Beasts that
    /// fear fire don't go near one - they circle at the edge of the light, until they are shot at from
    /// there or lose interest.
    /// Beasts hunt deer and the unclean go for both (Faction, Hunts), but people come first. One that can't
    /// get at its target breaks what stands in the way (Building Damage), or gives up after a while.
    /// Respawning and night-time numbers are the population manager's job
    /// (World CreaturePopulation), not this class's.
    ///
    /// A hunted target is remembered, not known: the creature keeps checking whether it still sees
    /// or hears it (TickPerception). Lost, it runs to where it last saw it, looks around there
    /// (Search) and gives up after ForgetSeconds. Leaving the detection trigger doesn't end a hunt.
    /// A hit that isn't expected turns it on the attacker (HitInfo.Attacker).
    ///
    /// Still out of scope: ranged attacks, creatures saved with the world (they're regenerated
    /// on load).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(SphereCollider))]
    public class Creature : MonoBehaviour, IDamageable, IHitReactive, IParryable, IHitSurface, IUncleanTarget
    {
        [SerializeField] private CreatureDefinition _definition;

        [Header("Loot")]
        [SerializeField] private float _lootScatterRadius = 1f;
        [SerializeField] private float _lootScatterForce = 1.5f;
        [SerializeField] private float _lootUpwardForce = 2f;

        [Header("Death")]
        [SerializeField] private float _despawnDelaySeconds = 5f;

        private NavMeshAgent _agent;
        private Vector3 _spawnPosition;
        private CreatureState _state;
        private IDamageable _target;
        private Transform _targetTransform;
        private Vector3 _lastKnownTargetPosition;
        // When it last saw or heard its target, and whether it is already on the way to where that was.
        private float _lastSensedTime;
        private bool _runningToLastKnown;
        private float _nextAttackTime;
        // The attack in progress: winding up until _leapStart, in the air (if it leaps) until
        // _strikeTime, then standing until _recoverUntil.
        private CreatureAttack _attack;
        private bool _windingUp;
        private bool _leaping;
        private float _windupStart;
        private float _leapStart;
        private float _strikeTime;
        // The attack it has settled on - kept for a whole approach: rolled again on the way, the leap would nearly always win.
        private CreatureAttack _picked;
        private float _pickedUntil;
        private float[] _attackReadyAt = System.Array.Empty<float>();
        private const float PickSeconds = 3f;
        // Its turn to attack (creatures that circle).
        private bool _hasTurn;
        private float _turnTakenAt;
        private float _turnEndedAt;
        private bool _attackDone;
        private float _circleStart;
        private float _circleUntil;
        private float _circleSide = 1f;
        private CircleMove _circleMove;
        private float _circleMoveUntil;
        private float _circleRadius;
        private float _circlePace;
        private float _nextCircleStep;
        private float _agentAcceleration;
        private float _runsAwaySince = -1f;
        // Kept off its target by a fire (HeldByFire).
        private bool _held;
        // Hunting other creatures.
        private float _nextHunt;
        private float _huntStarted;
        private const float HuntCheckSeconds = 3f;
        // A chase longer than this isn't worth it.
        private const float HuntSeconds = 25f;
        private const float LostHuntPauseSeconds = 30f;
        // Can't get at its target: since when, and the building piece it breaks through.
        private float _stuckSince = -1f;
        private NAV.Gameplay.Building.BuildingPiece _smash;
        private Vector3 _smashPoint;
        private float _smashStarted;
        private float _smashCheckAt;
        private const float StuckSeconds = 3f;
        private const float GiveUpSeconds = 40f;
        private const float BreachSeconds = 4f;
        private const float SmashReach = 0.7f;
        private const float SmashSearchRadius = 6f;
        private const float SmashWalkSeconds = 6f;
        private static readonly RaycastHit[] ObstacleHits = new RaycastHit[24];
        private static readonly Collider[] ObstacleOverlaps = new Collider[48];
        private Vector3 _fire;
        private float _heldSince;
        private float _heldFor;
        private float _braveUntil;
        private float _ignoreUntil;
        // The target counts as sitting by the fire within this share of Fire Distance; nearer the edge
        // it can be bitten from outside.
        private const float FireShelterShare = 0.75f;
        // Hurt while it waits at a fire, it forgets its fear this long.
        private const float BraveSeconds = 10f;
        // Bored of waiting, it leaves everyone alone this long.
        private const float IgnoreSeconds = 25f;
        // It places a noise only roughly: off by up to this share of the distance.
        private const float HearingError = 0.15f;
        private const float InvestigatePace = 1.5f;
        // A noise this near (m) to where it is already going changes nothing.
        private const float SameNoiseDistance = 2f;
        // Farther out than it circles by this much (m) it is still closing in, not waiting.
        private const float CircleMargin = 2.5f;
        // A turn not used in this long passes to the next.
        private const float TurnSeconds = 5f;
        private const float CircleStepSeconds = 0.25f;
        private const float CircleStepDegrees = 50f;
        // Going round it walks and turns softly; the chase keeps the prefab's acceleration.
        private const float CircleAcceleration = 5f;
        private const float WatchTurnSpeed = 160f;
        // Nearer than this (m) to another of the pack it moves apart.
        private const float CrowdDistance = 2.2f;
        // A step or two back isn't running away.
        private const float RunAwaySeconds = 0.6f;

        /// <summary>What it does while it waits: walks round, stands and watches, makes as if to come in.</summary>
        private enum CircleMove
        {
            Round,
            Watch,
            Feint,
        }
        private const float BackOffSeconds = 2f;
        // How fast an animal without a Turn Speed swings round to its target.
        private const float AnimalTurnSpeed = 540f;
        private float _recoverUntil;
        private float _windupPace;
        private Vector3 _windupVelocity;
        // How fast the target has been moving lately - see TrackTarget.
        private Vector3 _targetVelocity;
        private Vector3 _trackedPosition;
        private float _trackedAt = -1f;
        private const float MinWindupPace = 2.5f;
        private const float WindupGap = 1f;
        private const float ChaseLeadSeconds = 0.3f;
        // A little faster than the target, so the gap closes instead of just holding.
        private const float WindupPaceGain = 1.1f;
        private float _stateTimer;
        private bool _hasDroppedLoot;
        private float _staggerTimer;
        private Vector3 _knockbackVelocity;
        private float _knockbackTimer;
        private float _reelingUntil;
        private float _staggerBuildup;
        private float _staggerBuildupAt;
        // The last hit's weight, for the flinch and the push that follow it (ReactToHit).
        private float _lastHitPower = 1f;
        private float _exposedUntil;

        private const float SightCheckInterval = 0.2f;
        // Out of sight for less than this it still knows where the target is: a tree trunk passing
        // between them must not break off a chase.
        private const float BlindTrackingSeconds = 1f;
        private const float SearchPauseSeconds = 1.5f;
        // How far back along a blow from nobody it looks for whoever dealt it.
        private const float InvestigateDistance = 10f;
        private const float TargetChestHeight = 1.2f;
        private const float LootGroundClearance = 0.3f;
        private readonly RaycastHit[] _sightHits = new RaycastHit[8];

        // Something damageable inside the detection trigger, not (yet) noticed - see TickPerception.
        private IDamageable _candidate;
        private Transform _candidateTransform;
        private float _nextSightCheck;

        /// <summary>Every living, enabled creature - pack alerts and the population manager.</summary>
        public static readonly System.Collections.Generic.List<Creature> All = new();

        /// <summary>Any creature died on this machine (quests count kills - VILLAGE_PLAN V5).</summary>
        public static event System.Action<Creature> AnyDied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAnyDied()
        {
            AnyDied = null;
        }

        /// <summary>Who spawned it (the population manager's bookkeeping - e.g. a biome spawn
        /// entry). Opaque to the creature itself.</summary>
        public object SpawnSource { get; set; }

        /// <summary>Chasing or attacking something, or looking for a target it has just lost.</summary>
        public bool IsEngaged => IsRemoteCopy ? _remoteEngaged
            : InFight || (_state == CreatureState.Search && _target != null);

        private bool InFight => _state == CreatureState.Chase || _state == CreatureState.Attack || _state == CreatureState.Circle
            || _state == CreatureState.Smash;

        private bool _remoteEngaged;

        private float _groundSince;

        /// <summary>Climbing out of the ground or going back into it.</summary>
        public bool IsInGround => _state == CreatureState.Rising || _state == CreatureState.Sinking;

        /// <summary>How deep it still is: 1 = under the ground, 0 = out of it.</summary>
        public float BuriedShare
        {
            get
            {
                if (!IsInGround)
                {
                    return 0f;
                }

                float done = Mathf.Clamp01((Time.time - _groundSince) / Mathf.Max(0.01f, _definition.RiseSeconds));
                return _state == CreatureState.Rising ? 1f - done : done;
            }
        }

        /// <summary>The sun caught it in a fight: it falls to dust. Not a death: no body, no loot, no kill.</summary>
        public event System.Action Crumbled;

        /// <summary>The night is over (CreaturePopulation): a night creature goes back into the ground, one in a
        /// fight crumbles.</summary>
        public void LeaveForDay()
        {
            if (!IsAlive || IsRemoteCopy || _state == CreatureState.Sinking)
            {
                return;
            }

            SpawnSource = null;
            if (InFight || IsReeling)
            {
                CancelAttack();
                CurrentHealth = 0f;
                _state = CreatureState.Dead;
                _agent.enabled = false;
                Crumbled?.Invoke();
                Destroy(gameObject, CrumbleSeconds);
                return;
            }

            // Caught half-way out it goes back from where it is.
            float under = BuriedShare;
            EndTurn();
            ForgetTarget();
            _state = CreatureState.Sinking;
            _groundSince = Time.time - under * _definition.RiseSeconds;
            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
        }

        // The body shrinks away inside the dust (CreatureAnimator).
        public const float CrumbleSeconds = 0.6f;

        private void TickGround()
        {
            float left = _state == CreatureState.Rising ? BuriedShare : 1f - BuriedShare;
            if (left > 0f)
            {
                return;
            }

            if (_state == CreatureState.Sinking)
            {
                Destroy(gameObject);
                return;
            }

            EnterPatrol(); // whoever hit it on the way out is its target already
        }

        /// <summary>A copy's health and whether it is fighting, as its owner reports them (the
        /// boss health bar on the other machines).</summary>
        public void ApplyRemoteState(float health, bool engaged)
        {
            if (!IsRemoteCopy || !IsAlive)
            {
                return;
            }

            CurrentHealth = Mathf.Clamp(health, 0.01f, MaxHealth);
            _remoteEngaged = engaged;
        }

        public float CurrentHealth { get; private set; }

        /// <summary>What a hit on it sounds like - flesh for animals, wood for the Leshy.</summary>
        public HitSurface Surface => _definition != null ? _definition.Surface : HitSurface.Flesh;

        /// <summary>Multiplies every movement speed (a boss's rage). 1 = the definition's speeds.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>A hostile creature that, for now, leaves everyone alone (the Leshy while the
        /// forest isn't angry): it wanders and neither notices nor hunts anything until it is
        /// provoked - hit, or Provoke called (felling trees before its eyes).</summary>
        public bool IsPeaceful { get; private set; }

        /// <summary>A peaceful-until-provoked creature turns hostile now (a meeting's boar that has
        /// already wounded the hunter - VILLAGE_PLAN V6). No effect on others.</summary>
        public void Provoke()
        {
            if (IsPeaceful)
            {
                IsPeaceful = false;
                Provoked?.Invoke();
            }
        }

        /// <summary>A peaceful creature was provoked and turns hostile.</summary>
        public event System.Action Provoked;

        // Hostile right now: by its nature and not (still) peaceful.
        private bool Hostile => _definition.IsHostile && !IsPeaceful;

        /// <summary>Makes a hostile creature peaceful until provoked (it drops any hunt).</summary>
        public void MakePeaceful()
        {
            if (!_definition.IsHostile || !IsAlive)
            {
                return;
            }

            IsPeaceful = true;
            _target = null;
            _targetTransform = null;
            if (InFight)
            {
                EnterReturn();
            }
        }

        /// <summary>Ends the peace: it turns on the given target (or whoever is near it).</summary>
        public void Provoke(IDamageable target, Transform targetTransform)
        {
            if (!IsPeaceful || !IsAlive)
            {
                return;
            }

            IsPeaceful = false;
            Provoked?.Invoke();
            if (target != null && targetTransform != null && target.IsAlive)
            {
                Notice(target, targetTransform, false);
            }
            else if (_candidate != null && _candidateTransform != null && _candidate.IsAlive)
            {
                Notice(_candidate, _candidateTransform, false);
            }
        }

        // Optional ICreatureAttack on the same object (bosses) - replaces the instant bite.
        private ICreatureAttack _customAttack;

        /// <summary>True for a moment after a melee hit - the creature neither moves on its own
        /// nor attacks (see ReactToHit).</summary>
        public bool IsStaggered => _staggerTimer > 0f;

        /// <summary>How close it is to being thrown off its feet by hits (0..1).</summary>
        public float StaggerFraction => StaggerLimit > 0f ? Mathf.Clamp01(CurrentStaggerBuildup / StaggerLimit) : 0f;

        private float StaggerLimit => _definition != null ? MaxHealth * _definition.StaggerThreshold : 0f;

        // Drains evenly, a full one in StaggerDrainSeconds.
        private float CurrentStaggerBuildup => Mathf.Max(0f,
            _staggerBuildup - (Time.time - _staggerBuildupAt) * StaggerLimit / _definition.StaggerDrainSeconds);

        /// <summary>Thrown off by a parry or by enough heavy hits: it stands reeling
        /// (CreatureAnimator shows it).</summary>
        public bool IsReeling => IsAlive && Time.time < _reelingUntil;

        /// <summary>Open after a parry: hits on it do ExposedDamageMultiplier more damage.</summary>
        public bool IsExposed => IsAlive && Time.time < _exposedUntil;
        public float MaxHealth => _definition != null ? _definition.MaxHealth * Level : 0f;

        /// <summary>1 = ordinary, 2 and 3 = raised (CreatureDefinition Levels).</summary>
        public int Level { get; private set; } = 1;

        /// <summary>A creature's level was set (CreatureLevelLook shows it).</summary>
        public static event System.Action<Creature> AnyLevelChanged;

        private const float DamagePerLevel = 0.5f;

        private float LevelDamage => 1f + DamagePerLevel * (Level - 1);

        /// <summary>Makes a newly spawned creature this strong, with full health (WorldGenerator).</summary>
        public void SetLevel(int level)
        {
            if (!IsAlive || _definition == null)
            {
                return;
            }

            Level = Mathf.Clamp(level, 1, Mathf.Max(1, _definition.MaxLevel));
            CurrentHealth = MaxHealth;
            AnyLevelChanged?.Invoke(this);
        }
        public bool IsAlive => CurrentHealth > 0f;
        public CreatureState State => _state;

        /// <summary>It sees or hears its target, or did a moment ago. False while it only
        /// remembers where the target was.</summary>
        public bool KnowsTargetPosition => _target != null && Time.time - _lastSensedTime <= BlindTrackingSeconds;

        /// <summary>What it is after now (chasing, attacking or looking for it) - null when none.
        /// It may not know where that is: KnowsTargetPosition.</summary>
        public Transform TargetTransform => _target != null ? _targetTransform : null;
        public IDamageable Target => _target;
        public CreatureDefinition Definition => _definition;
        public bool IsUnclean => _definition != null && _definition.IsUnclean;

        /// <summary>How the last blow's kind suited it: above 1 it is weak to it, below 1 it resists
        /// (CreatureDefinition Resistances) - HitFeedback shows it.</summary>
        public float LastHitFactor { get; private set; } = 1f;

        /// <summary>Horizontal direction of the last hit that reached ReactToHit (zero if none) -
        /// the death ragdoll falls away from the killing blow.</summary>
        public Vector3 LastHitDirection { get; private set; }

        // ---- Multiplayer (NAV.Network.NetworkCreatureSync) ----

        /// <summary>Which creature this is across the network (owner's actor * 100000 + count); 0 offline.</summary>
        public int NetworkId { get; set; }

        /// <summary>True for a copy of a creature another machine runs: no AI, no NavMesh agent;
        /// moved by the network; hits on it go to its owner (RemoteDamageRequested).</summary>
        public bool IsRemoteCopy { get; private set; }

        /// <summary>A copy's ground velocity as its owner reports it (CreatureAnimator's walk/run).</summary>
        public Vector3 RemoteVelocity { get; set; }

        /// <summary>Who dealt the killing blow when it wasn't this machine's player (the network
        /// sets it with TakeDamageFrom) - then no loot drops here; the killer's machine drops it.</summary>
        public object KilledBy { get; private set; }

        /// <summary>A hit landed on a copy - the network sends it to the owner.</summary>
        public event System.Action<Creature, float> RemoteDamageRequested;

        private object _damageSource;

        /// <summary>Turns this instance into a copy of another machine's creature.</summary>
        public void MakeRemoteCopy(int networkId)
        {
            NetworkId = networkId;
            IsRemoteCopy = true;
            _agent.enabled = false;
            GetComponent<SphereCollider>().enabled = false;
            All.Remove(this);
        }

        /// <summary>Damage from another machine's player (the owner side of a copy's hit).</summary>
        public void TakeDamageFrom(float amount, object source) => TakeHitFrom(HitInfo.Untyped(amount), source);

        /// <summary>A blow whose kill is credited to source (KilledBy) instead of this machine's
        /// player - a village hunter's arrow.</summary>
        public void TakeHitFrom(in HitInfo hit, object source)
        {
            _damageSource = source;
            TakeHit(hit);
            _damageSource = null;
        }

        /// <summary>The owner says this copy died: the same death here (ragdoll), loot only if
        /// this machine's player killed it.</summary>
        public void DieAsCopy(bool dropLoot)
        {
            if (!IsAlive)
            {
                return;
            }

            CurrentHealth = 0f;
            _state = CreatureState.Dead;
            Died?.Invoke();
            if (dropLoot && !_hasDroppedLoot)
            {
                _hasDroppedLoot = true;
                SpawnLoot();
            }

            Destroy(gameObject, _despawnDelaySeconds);
        }

        /// <summary>The owner's creature attacked - the copy plays the same lunge.</summary>
        public void PlayAttackAsCopy()
        {
            AttackPerformed?.Invoke();
        }

        /// <summary>An ordinary attack began: it lands after its wind-up and leap, unless cancelled
        /// (IsWindingUp turns false). Not raised for a boss's own attacks or on network copies.</summary>
        public event System.Action<CreatureAttack> AttackWindupStarted;

        /// <summary>How fast it is really moving over the ground - the animator's walk/run.</summary>
        public Vector3 Velocity => IsRemoteCopy ? RemoteVelocity
            : _windingUp ? _windupVelocity
            : _agent != null && _agent.enabled ? _agent.velocity : Vector3.zero;

        /// <summary>In an attack that hasn't landed yet: gathering itself or leaping.</summary>
        public bool IsWindingUp => _windingUp;

        /// <summary>In the air on a leaping attack; LeapProgress is how far along (0..1).</summary>
        public bool IsLeaping => _leaping;
        public float LeapProgress => _leaping ? Mathf.InverseLerp(_leapStart, _strikeTime, Time.time) : 0f;

        /// <summary>Fires at the moment an attack lands, hit or miss (a boss: when it begins) - for
        /// the attack animation/sound.</summary>
        public event System.Action AttackPerformed;

        /// <summary>Fires once, the moment health reaches 0 - for the death animation.</summary>
        public event System.Action Died;

        private void Awake()
        {
            if (_definition == null)
            {
                Debug.LogError($"{nameof(Creature)} on '{name}' has no Definition assigned.", this);
                enabled = false;
                return;
            }

            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = _definition.MoveSpeed;
            _agentAcceleration = _agent.acceleration;
            _customAttack = GetComponent<ICreatureAttack>();
            _ignoresFence = GetComponent<NAV.Gameplay.Bosses.BossActor>() != null;
            if (_definition.PeacefulUntilProvoked && _definition.IsHostile)
            {
                IsPeaceful = true;
            }

            SphereCollider detector = GetComponent<SphereCollider>();
            detector.isTrigger = true;
            detector.radius = _definition.DetectionRadius;

            CurrentHealth = _definition.MaxHealth;
            _spawnPosition = transform.position;
            _nextHunt = Time.time + Random.Range(10f, 60f);
            if (CreatingRemoteCopy)
            {
                // A network copy: no AI, and its agent never touches this machine's NavMesh.
                IsRemoteCopy = true;
                _agent.enabled = false;
                detector.enabled = false;
                return;
            }

            if (_definition.RiseSeconds > 0f)
            {
                _state = CreatureState.Rising;
                _groundSince = Time.time;
                return;
            }

            EnterPatrol();
        }

        /// <summary>Set by the network while it instantiates a copy of another machine's
        /// creature, so Awake starts it as a copy (no patrol, no agent).</summary>
        public static bool CreatingRemoteCopy { get; set; }

        private Vector3 _outsidePosition;
        private bool _hasOutside;
        private bool _ignoresFence;

        /// <summary>The village fence and its shut gates stop ordinary beasts (not a boss - the angry forest breaks in).</summary>
        private void LateUpdate()
        {
            if (!IsAlive || IsRemoteCopy || _ignoresFence || _agent == null || !_agent.isActiveAndEnabled)
            {
                return;
            }

            Vector3 position = transform.position;
            NAV.Gameplay.Settlements.Settlement village = NAV.Gameplay.Settlements.Settlement.Instance;
            // Only steps: a jump of metres is a spawn or a teleport, not walking through the fence.
            if (_hasOutside && (position - _outsidePosition).sqrMagnitude < 4f
                && (NAV.Gameplay.Building.BuildingDoor.ShutDoorBetween(_outsidePosition, position, _agent.radius)
                    || (village != null && village.KeepsBeastOut(_outsidePosition, position))))
            {
                _agent.Warp(_outsidePosition); // back where it was; the path goes with it
                return;
            }

            _outsidePosition = position;
            _hasOutside = true;
        }

        private void Update()
        {
            // A copy of another machine's creature is moved by the network, not by its own AI.
            if (!IsAlive || IsRemoteCopy)
            {
                return;
            }

            if (_staggerTimer > 0f)
            {
                TickStagger();
                return;
            }

            if (IsInGround)
            {
                TickGround();
                return;
            }

            // Committed to its own action (a boss's blow or roar): it stands where it is.
            if (_customAttack != null && _customAttack.IsBusy)
            {
                if (_agent.hasPath)
                {
                    _agent.ResetPath();
                }

                return;
            }

            TickPerception();

            // Whatever took it out of the fight (made peaceful, fleeing) also ends the attack.
            if (_state != CreatureState.Attack && _state != CreatureState.Smash)
            {
                CancelAttack();
            }

            // Softly only once it has slowed down: out of a chase it would coast on for metres.
            _agent.acceleration = _state == CreatureState.Circle && _agent.velocity.magnitude <= _agent.speed + 0.5f
                ? CircleAcceleration : _agentAcceleration;

            switch (_state)
            {
                case CreatureState.Patrol: TickPatrol(); break;
                case CreatureState.Chase: TickChase(); break;
                case CreatureState.Attack: TickAttack(); break;
                case CreatureState.Circle: TickCircle(); break;
                case CreatureState.Smash: TickSmash(); break;
                case CreatureState.Search: TickSearch(); break;
                case CreatureState.Return: TickReturn(); break;
                case CreatureState.Flee: TickFlee(); break;
            }
        }

        private void OnEnable()
        {
            // Copies aren't this machine's creatures - population counts and pack alerts skip them.
            if (!IsRemoteCopy)
            {
                All.Add(this);
            }
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private void OnTriggerEnter(Collider other)
        {
            IDamageable damageable = other.GetComponentInParent<IDamageable>();

            // Other creatures are ignored entirely: with several spawned per biome, a wolf's
            // detection radius would otherwise pull it into fights with every wolf/boar nearby.
            // Remote players' avatars are fair game (their bites go to their owner); copies of
            // creatures run on another machine (IsRemoteCopy) don't hunt at all.
            if (damageable == null || damageable is Creature || IsRemoteCopy)
            {
                return;
            }

            // In range is not yet noticed: a hostile creature still has to see it (CanSee, checked
            // in Update). A neutral one only needs to know where the threat is, to flee from it.
            _candidate = damageable;
            _candidateTransform = other.transform;
            if (!Hostile)
            {
                _target = damageable;
                _targetTransform = other.transform;
                _lastKnownTargetPosition = _targetTransform.position;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (ReferenceEquals(damageable, _candidate))
            {
                _candidate = null;
                _candidateTransform = null;
            }

            // A hunt goes on past the detection radius - it ends when the target is lost
            // (TickPerception). Only a creature that isn't hunting forgets who was near it.
            if (!Hostile && ReferenceEquals(damageable, _target))
            {
                _target = null;
                _targetTransform = null;
            }
        }

        // ---- Perception: line of sight + field of view, or close enough to hear. ----

        private bool CanStartChase => _state == CreatureState.Patrol || _state == CreatureState.Search || _state == CreatureState.Return;

        private void TickPerception()
        {
            if (Time.time < _nextSightCheck)
            {
                return;
            }

            _nextSightCheck = Time.time + SightCheckInterval;
            if (!Hostile)
            {
                if (!_definition.IsHostile && _state != CreatureState.Flee && NearestHunter(false) is Creature hunter)
                {
                    EnterFlee(hunter.transform.position);
                }

                return;
            }

            if (IsEngaged && _target != null)
            {
                // People before game.
                if (_target is Creature && _candidate != null && _candidateTransform != null && _candidate.IsAlive
                    && !Ignores(_candidateTransform) && CanSee(_candidateTransform, false))
                {
                    Notice(_candidate, _candidateTransform, true);
                    return;
                }

                if (_targetTransform != null && _target.IsAlive && (CanSee(_targetTransform, true) || Hears(_targetTransform)))
                {
                    _lastSensedTime = Time.time;
                    return;
                }

                // Its own target is out of sight: somebody else in plain view will do.
                if (KnowsTargetPosition || ReferenceEquals(_candidate, _target))
                {
                    return;
                }
            }
            else if (_target != null || !CanStartChase)
            {
                return;
            }

            if (_candidate != null && _candidateTransform != null && _candidate.IsAlive && !Ignores(_candidateTransform) && CanSee(_candidateTransform, false))
            {
                Notice(_candidate, _candidateTransform, true);
            }
            else if (_target == null && Time.time >= _ignoreUntil)
            {
                TickHearing();
                if (CanStartChase && _state != CreatureState.Search)
                {
                    LookForGame();
                }
            }
        }

        // ---- Other creatures: hunting and being hunted. ----

        private bool Hunts(Creature other) => other != this && other != null && other.IsAlive && other._definition != null
            && (_definition.Hunts & other._definition.Faction) != 0;

        private void LookForGame()
        {
            if (_definition.Hunts == CreatureFaction.None || Time.time < _nextHunt)
            {
                return;
            }

            _nextHunt = Time.time + HuntCheckSeconds;
            Creature nearest = null;
            float best = float.MaxValue;
            foreach (Creature other in All)
            {
                float distance = Vector3.Distance(transform.position, other.transform.position);
                if (distance < best && Hunts(other) && CanSee(other.transform, true))
                {
                    best = distance;
                    nearest = other;
                }
            }

            if (nearest != null)
            {
                Notice(nearest, nearest.transform, true);
            }
        }

        /// <summary>The nearest creature after its kind: one it sees or hears coming, or - far - any within twice the
        /// distance it runs.</summary>
        private Creature NearestHunter(bool far)
        {
            Creature nearest = null;
            float best = far ? _definition.FleeDistance : _definition.DetectionRadius * 1.5f;
            foreach (Creature other in All)
            {
                float distance = Vector3.Distance(transform.position, other.transform.position);
                if (distance < best && other.Hostile && other.Hunts(this) && (far || distance <= _definition.AlwaysNoticeDistance || SeesAt(other.transform)))
                {
                    best = distance;
                    nearest = other;
                }
            }

            return nearest;
        }

        private bool SeesAt(Transform other) => CanSee(other, false);

        /// <summary>The game got away, or it has been fed.</summary>
        private void EndHunt(float pause)
        {
            _nextHunt = Time.time + pause;
            ForgetTarget();
        }

        // It lost interest a while ago (a fire) - unless they come right up to it.
        private bool Ignores(Transform target) => Time.time < _ignoreUntil
            && Vector3.Distance(transform.position, target.position) > _definition.AlwaysNoticeDistance;

        // ---- Hearing: a noise tells where somebody is, not who - it goes there to look. ----

        private float HearingDistance(INoiseSource source) => source.NoiseRadius * _definition.Hearing;

        private bool Hears(Transform target)
        {
            foreach (INoiseSource source in NoiseSources.All)
            {
                if (target.IsChildOf(source.Transform) && Vector3.Distance(transform.position, source.Transform.position) <= HearingDistance(source))
                {
                    return true;
                }
            }

            return false;
        }

        private void TickHearing()
        {
            foreach (INoiseSource source in NoiseSources.All)
            {
                float distance = Vector3.Distance(transform.position, source.Transform.position);
                if (distance > HearingDistance(source))
                {
                    continue;
                }

                if (_state == CreatureState.Search && (source.Transform.position - _lastKnownTargetPosition).sqrMagnitude
                    <= Mathf.Pow(SameNoiseDistance + distance * HearingError, 2f))
                {
                    return; // on its way there already
                }

                Vector2 error = Random.insideUnitCircle * (distance * HearingError);
                _lastKnownTargetPosition = source.Transform.position + new Vector3(error.x, 0f, error.y);
                EnterSearch();
                _agent.speed *= InvestigatePace;
                return;
            }
        }

        /// <summary>Within AlwaysNoticeDistance: yes (heard). Otherwise the target must be inside
        /// the field of view and nothing solid between the eyes and its chest. Hunting it looks
        /// all around and farther (HuntSightMultiplier).</summary>
        private bool CanSee(Transform target, bool hunting)
        {
            Vector3 eye = transform.position + Vector3.up * _definition.EyeHeight;
            Vector3 aim = target.position + Vector3.up * TargetChestHeight;
            Vector3 toTarget = aim - eye;
            float distance = toTarget.magnitude;
            // A crouching player (IStealthTarget) is heard and seen only from closer.
            IStealthTarget stealthy = target.GetComponentInParent<IStealthTarget>();
            float visibility = stealthy != null ? UnityEngine.Mathf.Clamp01(stealthy.Visibility) : 1f;
            if (distance <= _definition.AlwaysNoticeDistance * visibility)
            {
                return true;
            }

            // Unaware, it only looks at what is inside the detection trigger, so the full radius
            // needs no check of its own.
            float range = _definition.DetectionRadius * (hunting ? _definition.HuntSightMultiplier : 1f);
            if ((hunting || visibility < 1f) && distance > range * visibility)
            {
                return false;
            }

            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
            if (!hunting && flat.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, flat) > _definition.ViewAngle * 0.5f)
            {
                return false;
            }

            // Anything solid in between (terrain, trees, rocks, walls) blocks the view; its own
            // colliders, the target's and other creatures' (the rest of the pack) don't count.
            int hits = Physics.RaycastNonAlloc(eye, toTarget / distance, _sightHits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                Transform hit = _sightHits[i].transform;
                if (!hit.IsChildOf(transform) && !hit.IsChildOf(target.root) && hit.GetComponentInParent<Creature>() == null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Starts hunting a target. alertPack: tell creatures of the same kind nearby
        /// (PackAlertRadius) - they join in without needing to see it themselves.</summary>
        private void Notice(IDamageable target, Transform targetTransform, bool alertPack)
        {
            _target = target;
            _targetTransform = targetTransform;
            _lastKnownTargetPosition = targetTransform.position;
            _lastSensedTime = Time.time;
            _huntStarted = Time.time;
            _stuckSince = -1f;
            if (IsInGround)
            {
                return; // it comes for them once it is out
            }

            EnterChase();

            if (!alertPack || _definition.PackAlertRadius <= 0f)
            {
                return;
            }

            foreach (Creature other in All)
            {
                if (other != this && other.IsAlive && other._definition == _definition
                    && Vector3.Distance(other.transform.position, transform.position) <= _definition.PackAlertRadius)
                {
                    other.Alert(target, targetTransform);
                }
            }
        }

        /// <summary>A packmate spotted something: join the hunt if not busy already.</summary>
        public void Alert(IDamageable target, Transform targetTransform)
        {
            if (!IsAlive || !Hostile || !CanStartChase || Time.time < _ignoreUntil || target == null || !target.IsAlive)
            {
                return;
            }

            Notice(target, targetTransform, false);
        }

        // ---- Patrol: wander to a random point within PatrolRadius of spawn, wait, repeat. ----

        private void EnterPatrol()
        {
            _state = CreatureState.Patrol;
            PickPatrolDestination();
        }

        private void PickPatrolDestination()
        {
            Vector2 offset = Random.insideUnitCircle * _definition.PatrolRadius;
            Vector3 destination = _spawnPosition + new Vector3(offset.x, 0f, offset.y);
            _agent.speed = _definition.MoveSpeed * SpeedMultiplier;
            _agent.SetDestination(destination);
            _stateTimer = 0f;
        }

        private void TickPatrol()
        {
            if (HuntIfTargeted())
            {
                return;
            }

            if (HasArrived())
            {
                _stateTimer += Time.deltaTime;
                if (_stateTimer >= _definition.PatrolWaitSeconds)
                {
                    PickPatrolDestination();
                }
            }
        }

        /// <summary>Provoked with someone already beside it (Provoke): it goes for them.</summary>
        private bool HuntIfTargeted()
        {
            if (!Hostile || _target == null || TargetGone())
            {
                return false;
            }

            Notice(_target, _targetTransform, false);
            return true;
        }

        // ---- Chase: hostile only, follows the target until within AttackRange. Out of sight: runs
        // to where it last saw it, then Search. ----

        private void EnterChase()
        {
            _state = CreatureState.Chase;
            _runningToLastKnown = false;
            _agent.speed = _definition.MoveSpeed * _definition.ChaseSpeedMultiplier * SpeedMultiplier;
        }

        // 2026-12-06 (developer: enemies kept hunting the player after he died and came back 300 m away): a dead
        // target is forgotten - not kept for when it is alive again - and a target that got this far away is lost.
        private float LoseTargetDistance => Mathf.Max(40f, _definition.DetectionRadius * 4f);

        private void DropTarget()
        {
            if (ReferenceEquals(_candidate, _target))
            {
                _candidate = null;
                _candidateTransform = null;
            }

            _target = null;
            _targetTransform = null;
        }

        /// <summary>Gives up a target it can't find. If that is still near, it can be noticed again.</summary>
        private void ForgetTarget()
        {
            _target = null;
            _targetTransform = null;
        }

        private bool HasForgotten => Time.time - _lastSensedTime > _definition.ForgetSeconds;

        private bool TargetGone()
        {
            if (_target == null || _targetTransform == null || !_target.IsAlive)
            {
                if (_target is Creature)
                {
                    _nextHunt = Time.time + Random.Range(_definition.HuntPauseSeconds.x, _definition.HuntPauseSeconds.y);
                }

                DropTarget();
                return true;
            }

            if (_target is Creature && Time.time - _huntStarted > HuntSeconds && !_windingUp)
            {
                EndHunt(LostHuntPauseSeconds);
                return true;
            }

            if (Vector3.Distance(transform.position, _targetTransform.position) > LoseTargetDistance)
            {
                DropTarget();
                return true;
            }

            return false;
        }

        private void TickChase()
        {
            if (TargetGone())
            {
                EnterSearch();
                return;
            }

            if (!KnowsTargetPosition)
            {
                if (!_runningToLastKnown)
                {
                    _runningToLastKnown = true;
                    _agent.SetDestination(_lastKnownTargetPosition);
                }
                else if (HasArrived() || HasForgotten)
                {
                    EnterSearch();
                }

                return;
            }

            _runningToLastKnown = false;
            _lastKnownTargetPosition = _targetTransform.position;
            TrackTarget();
            if (CantGetThere() && BreakThroughOrGiveUp())
            {
                return;
            }

            // A little ahead of a running target: the agent brakes near its destination, so aimed at
            // the target itself it trailed just out of attack range for ever.
            _agent.SetDestination(_lastKnownTargetPosition + _targetVelocity * ChaseLeadSeconds);

            if (!MayAttack() || WallBetween())
            {
                return;
            }

            // An attack is ready and reaches: use it. Beside the target with none ready: stop there -
            // unless they run, then keep after them.
            float distance = Vector3.Distance(transform.position, _lastKnownTargetPosition);
            bool ready = _customAttack != null ? distance <= _definition.AttackRange && Time.time >= _nextAttackTime
                : AttackInReach(distance) != null;
            if (ready || (distance <= _definition.AttackRange && FleeingSpeed() <= 0f))
            {
                // Begin at once: EnterAttack stops it dead, and by the next frame a running target
                // is out of range again.
                EnterAttack();
                TickAttack();
            }
        }

        // ---- Can't get at the target: through the building in the way, or give up. ----

        /// <summary>For a while now there has been no way to the target, or it stands as near as it gets
        /// and that isn't near enough (a roof).</summary>
        private bool CantGetThere()
        {
            if (_customAttack != null || _held || _agent.pathPending)
            {
                return false;
            }

            bool stopped = _agent.velocity.sqrMagnitude < 0.05f
                && (Vector3.Distance(transform.position, _lastKnownTargetPosition) > _definition.AttackRange + 0.5f || WallBetween());
            if (_agent.pathStatus == NavMeshPathStatus.PathComplete && !stopped)
            {
                _stuckSince = -1f;
                return false;
            }

            if (_stuckSince < 0f)
            {
                _stuckSince = Time.time;
            }

            return Time.time - _stuckSince > StuckSeconds;
        }

        /// <summary>A building piece stands between it and its target: teeth don't go through walls. Only looked
        /// up close by; the Leshy's blows are his own affair.</summary>
        private bool WallBetween()
        {
            return _customAttack == null && WallBetween(transform.position + Vector3.up * _definition.EyeHeight);
        }

        private bool WallBetween(Vector3 eye)
        {
            Vector3 toTarget = _lastKnownTargetPosition + Vector3.up * TargetChestHeight - eye;
            float distance = toTarget.magnitude;
            if (distance > WallCheckDistance || distance < 0.01f)
            {
                return false;
            }

            int count = Physics.RaycastNonAlloc(eye, toTarget / distance, ObstacleHits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (ObstacleHits[i].collider.GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>() is { IsPlaced: true })
                {
                    return true;
                }
            }

            return false;
        }

        private const float WallCheckDistance = 9f;

        private bool BreakThroughOrGiveUp()
        {
            if (_target is Creature)
            {
                EndHunt(LostHuntPauseSeconds);
                EnterReturn();
                return true;
            }

            if (_definition.BuildingDamage > 0f && FindObstacle(out NAV.Gameplay.Building.BuildingPiece piece, out Vector3 point))
            {
                EndTurn(); // the others may come too
                _smash = piece;
                _smashPoint = point;
                _smashStarted = Time.time;
                _smashCheckAt = Time.time + 1f;
                _state = CreatureState.Smash;
                _agent.SetDestination(point);
                return true;
            }

            if (Time.time - _stuckSince > GiveUpSeconds)
            {
                LoseInterest();
                return true;
            }

            return false;
        }

        /// <summary>The building piece to break: the first on the straight line to the target, else the one
        /// nearest to it of those within reach.</summary>
        private bool FindObstacle(out NAV.Gameplay.Building.BuildingPiece piece, out Vector3 point)
        {
            piece = null;
            point = default;
            Vector3 eye = transform.position + Vector3.up * _definition.EyeHeight;
            Vector3 toTarget = _lastKnownTargetPosition + Vector3.up * 0.6f - eye;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(eye, toTarget.normalized, ObstacleHits, toTarget.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = ObstacleHits[i].collider.GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>();
                if (hit != null && hit.IsPlaced && hit.CanBeDamaged && ObstacleHits[i].distance < best && ObstacleHits[i].point.y - transform.position.y < SmashHeight)
                {
                    best = ObstacleHits[i].distance;
                    piece = hit;
                    point = ObstacleHits[i].point;
                }
            }

            if (piece != null)
            {
                return true;
            }

            count = Physics.OverlapSphereNonAlloc(transform.position, SmashSearchRadius, ObstacleOverlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var near = ObstacleOverlaps[i].GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>();
                if (near == null || !near.IsPlaced || !near.CanBeDamaged)
                {
                    continue;
                }

                Vector3 at = ObstacleOverlaps[i].ClosestPointOnBounds(eye);
                float distance = Vector3.Distance(at, _lastKnownTargetPosition);
                if (at.y - transform.position.y < SmashHeight && distance < best)
                {
                    best = distance;
                    piece = near;
                    point = at;
                }
            }

            return piece != null;
        }

        // Nothing higher than this (m) above its feet can be bitten.
        private const float SmashHeight = 2f;

        private void TickSmash()
        {
            if (TargetGone() || HasForgotten)
            {
                CancelAttack();
                _smash = null;
                EnterSearch();
                return;
            }

            if (KnowsTargetPosition)
            {
                _lastKnownTargetPosition = _targetTransform.position;
            }

            if (_windingUp)
            {
                FaceTowards(_smashPoint);
                if (Time.time < _strikeTime)
                {
                    return;
                }

                _windingUp = false;
                _recoverUntil = Time.time + _attack.RecoverySeconds;
                if (_smash != null)
                {
                    _smash.TakeBlow(_attack.Damage * _definition.BuildingDamage, _smashPoint);
                }

                AttackPerformed?.Invoke();
                return;
            }

            if (Time.time < _recoverUntil)
            {
                return;
            }

            bool reachable = false;
            if (Time.time >= _smashCheckAt)
            {
                _smashCheckAt = Time.time + 1f;
                reachable = IsReachable(_lastKnownTargetPosition);
            }

            Vector3 flat = _smashPoint - transform.position;
            flat.y = 0f;
            bool there = flat.magnitude <= _definition.AttackRange + SmashReach;
            if (_smash == null || !_smash.IsPlaced || reachable || (!there && Time.time - _smashStarted > SmashWalkSeconds))
            {
                // Through: the way shows on the NavMesh a few seconds later - don't start on the next piece at once.
                bool through = _smash == null || !_smash.IsPlaced;
                _smash = null;
                EnterChase();
                _stuckSince = through ? Time.time + BreachSeconds : -1f;
                return;
            }

            if (!there)
            {
                return; // on its way
            }

            _agent.ResetPath();
            FaceTowards(_smashPoint);
            if (Time.time >= _nextAttackTime && IsFacing(_smashPoint, 35f))
            {
                _attack = _definition.Attacks[0];
                _windingUp = true;
                _windupStart = Time.time;
                _strikeTime = Time.time + _attack.WindupSeconds;
                _nextAttackTime = Time.time + Mathf.Max(_attack.Cooldown, _attack.CommittedSeconds);
                AttackWindupStarted?.Invoke(_attack);
            }
        }

        private NavMeshPath _reachPath;

        private bool IsReachable(Vector3 position)
        {
            _reachPath ??= new NavMeshPath();
            // The nearest ground to someone by a wall may be on the wrong side of it.
            return NavMesh.SamplePosition(position, out NavMeshHit hit, 1f, _agent.areaMask)
                && !WallBetween(hit.position + Vector3.up * _definition.EyeHeight)
                && NavMesh.CalculatePath(transform.position, hit.position, _agent.areaMask, _reachPath)
                && _reachPath.status == NavMeshPathStatus.PathComplete;
        }

        // ---- Attack: stand and swing on cooldown while the target stays in range. An ordinary
        // attack (CreatureAttack) is a wind-up, for some a leap, the moment it lands (only on a target
        // still in reach and in front) and a short recovery; once begun it is finished, even at empty air. It winds up standing,
        // unless the target was already running away: then on the run, at the target's pace (no
        // faster than it chases), or nobody who runs could ever be bitten. ----

        private void EnterAttack()
        {
            _state = CreatureState.Attack;
            _agent.ResetPath();
            // Stop on the spot: coasting from a 6 m/s chase would slide it a metre into the
            // target. The attack lunge (CreatureAnimator) supplies the forward motion instead.
            _agent.velocity = Vector3.zero;
        }

        private void TickAttack()
        {
            if (TargetGone())
            {
                CancelAttack();
                EnterSearch();
                return;
            }

            if (KnowsTargetPosition)
            {
                _lastKnownTargetPosition = _targetTransform.position;
            }

            TrackTarget();
            if (_windingUp)
            {
                TickWindup();
                return;
            }

            if (Time.time < _recoverUntil)
            {
                return;
            }

            if (_attackDone)
            {
                _attackDone = false;
                if (BacksOff())
                {
                    EnterCircle(Random.Range(_definition.CircleSeconds.x, _definition.CircleSeconds.y));
                    return;
                }
            }

            if (KnowsTargetPosition && !MayAttack())
            {
                return;
            }

            if (WallBetween())
            {
                EnterChase();
                return;
            }

            float distance = Vector3.Distance(transform.position, _lastKnownTargetPosition);
            CreatureAttack attack = _customAttack == null ? AttackInReach(distance) : null;
            if (attack == null && (!KnowsTargetPosition || distance > _definition.AttackRange))
            {
                EnterChase();
                return;
            }

            FaceTowards(_lastKnownTargetPosition);

            if (_customAttack != null)
            {
                // Its own telegraphed blow - once it has turned to face the target.
                if (Time.time >= _nextAttackTime && IsFacing(_lastKnownTargetPosition, CustomAttackFacingDegrees)
                    && _customAttack.TryBeginAttack(_target, _targetTransform))
                {
                    _nextAttackTime = Time.time + _definition.AttackCooldown;
                    AttackPerformed?.Invoke();
                }

                return;
            }

            // One that turns slowly has to come round first.
            if (attack != null && IsFacing(_lastKnownTargetPosition, attack.Arc * 0.5f))
            {
                BeginAttack(attack);
            }
        }

        private void BeginAttack(CreatureAttack attack)
        {
            _attack = attack;
            _picked = null;
            _turnTakenAt = Time.time;
            _attackReadyAt[IndexOf(attack)] = Time.time + attack.Cooldown;
            _nextAttackTime = Time.time + attack.CommittedSeconds + _definition.AttackPauseSeconds;
            _windingUp = true;
            _leaping = false;
            _windupStart = Time.time;
            _leapStart = Time.time + attack.WindupSeconds;
            _strikeTime = _leapStart + attack.LeapSeconds;
            float chaseSpeed = _definition.MoveSpeed * _definition.ChaseSpeedMultiplier * SpeedMultiplier;
            _windupPace = Mathf.Min(FleeingSpeed() * WindupPaceGain, chaseSpeed);
            AttackWindupStarted?.Invoke(attack);
        }

        // ---- Circling and taking turns ----

        private bool Circles => _definition.CircleDistance > 0f && _customAttack == null;

        /// <summary>It may go for its target now. If others are at it, it starts to circle instead.</summary>
        private bool MayAttack()
        {
            if (HeldByFire())
            {
                EndTurn();
                if (Vector3.Distance(transform.position, CircleCentre) <= CircleBase + CircleMargin)
                {
                    EnterCircle(0f);
                }
                else if (_state == CreatureState.Attack)
                {
                    EnterChase();
                }

                return false;
            }

            if (!Circles)
            {
                return true;
            }

            if (_hasTurn && Time.time - _turnTakenAt > TurnSeconds)
            {
                EndTurn(); // couldn't get at the target - someone else's go
            }

            // One who runs away is everybody's.
            if (_hasTurn || RunsAway)
            {
                return true;
            }

            if (Vector3.Distance(transform.position, _lastKnownTargetPosition) > _definition.CircleDistance + CircleMargin)
            {
                return true; // still on the way
            }

            if (TryTakeTurn())
            {
                return true;
            }

            EnterCircle(0f);
            return false;
        }

        // What it goes round, and at about what distance: its target, or the fire that one sits by.
        private Vector3 CircleCentre => _held ? _fire : _lastKnownTargetPosition;
        private float CircleBase => _held ? _definition.FireDistance : _definition.CircleDistance;

        /// <summary>Its target is by a fire it is afraid of.</summary>
        private bool HeldByFire()
        {
            bool held = _definition.FireDistance > 0f && Time.time >= _braveUntil
                && NAV.Gameplay.Environment.HeatSource.TryNearest(_lastKnownTargetPosition, _definition.FireDistance * FireShelterShare, out _fire);
            if (held && !_held)
            {
                _heldSince = Time.time;
                _heldFor = Random.Range(_definition.FireWaitSeconds.x, _definition.FireWaitSeconds.y);
            }

            _held = held;
            return held;
        }

        private void LoseInterest()
        {
            _held = false;
            _ignoreUntil = Time.time + IgnoreSeconds;
            ForgetTarget();
            EnterReturn();
        }

        private bool TryTakeTurn()
        {
            int attacking = 0;
            foreach (Creature other in All)
            {
                if (!SharesTarget(other))
                {
                    continue;
                }

                if (other._hasTurn)
                {
                    attacking++;
                }
                else if (other._state == CreatureState.Circle && Time.time >= other._circleUntil && other._turnEndedAt < _turnEndedAt)
                {
                    return false; // has waited longer
                }
            }

            if (attacking >= _definition.PackAttackers)
            {
                return false;
            }

            _hasTurn = true;
            _turnTakenAt = Time.time;
            return true;
        }

        private void EndTurn()
        {
            if (_hasTurn)
            {
                _hasTurn = false;
                _turnEndedAt = Time.time;
            }
        }

        /// <summary>Another of its kind in the same fight.</summary>
        private bool SharesTarget(Creature other) => other != this && other != null && other.IsAlive && other.InFight
            && other._definition == _definition && ReferenceEquals(other._target, _target);

        /// <summary>After an attack: make room for the others, or just now and then.</summary>
        private bool BacksOff()
        {
            if (!Circles || RunsAway)
            {
                return false;
            }

            int inFight = 1;
            foreach (Creature other in All)
            {
                if (SharesTarget(other))
                {
                    inFight++;
                }
            }

            return inFight > _definition.PackAttackers && inFight > 1 || Random.value < _definition.CircleChance;
        }

        private void EnterCircle(float seconds)
        {
            EndTurn();
            _state = CreatureState.Circle;
            _circleStart = Time.time;
            _circleUntil = Time.time + seconds;
            _circleSide = SideAwayFromPack();
            GoRound();
        }

        // Another of the pack is right beside it.
        private bool Crowded()
        {
            foreach (Creature other in All)
            {
                if (SharesTarget(other) && (other.transform.position - transform.position).sqrMagnitude < CrowdDistance * CrowdDistance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The way round that leads away from the nearest of the pack, so they spread out
        /// about the target; alone, either.</summary>
        private float SideAwayFromPack()
        {
            Vector3 mine = transform.position - CircleCentre;
            float nearest = 180f;
            float side = Random.value < 0.5f ? -1f : 1f;
            foreach (Creature other in All)
            {
                if (!SharesTarget(other))
                {
                    continue;
                }

                // How far round the ring from me to it, + clockwise.
                Vector3 theirs = other.transform.position - CircleCentre;
                float angle = Vector3.SignedAngle(new Vector3(mine.x, 0f, mine.z), new Vector3(theirs.x, 0f, theirs.z), Vector3.up);
                if (Mathf.Abs(angle) < nearest)
                {
                    nearest = Mathf.Abs(angle);
                    side = angle > 0f ? -1f : 1f;
                }
            }

            return nearest < 100f || Random.value < 0.7f ? side : -side;
        }

        // Each stretch at its own distance and pace - no two wolves on the same ring.
        private void GoRound()
        {
            _circleMove = CircleMove.Round;
            _circleMoveUntil = Time.time + Random.Range(1.2f, 3.2f);
            _circleRadius = CircleBase * Random.Range(_held ? 1.05f : 0.8f, 1.35f);
            _circlePace = Random.Range(0.75f, 1.35f);
            _nextCircleStep = 0f;
        }

        private void Watch(float from, float to)
        {
            _circleMove = CircleMove.Watch;
            _circleMoveUntil = Time.time + Random.Range(from, to);
            _agent.ResetPath();
        }

        /// <summary>A few quick steps at the target, as if to attack, and stops short.</summary>
        private void Feint()
        {
            _circleMove = CircleMove.Feint;
            _circleMoveUntil = Time.time + Random.Range(0.5f, 0.9f);
            _agent.speed = _definition.MoveSpeed * 2f * SpeedMultiplier;
            _agent.SetDestination(_lastKnownTargetPosition);
        }

        private void NextCircleMove(float distance)
        {
            float roll = Random.value;
            switch (_circleMove)
            {
                case CircleMove.Round when roll < 0.55f:
                    Watch(0.7f, 1.8f);
                    break;
                case CircleMove.Round when roll < 0.75f && !_held && distance > _definition.CircleDistance * 0.8f:
                    Feint();
                    break;
                case CircleMove.Feint:
                    Watch(0.3f, 0.8f);
                    break;
                default:
                    if (Random.value < 0.4f)
                    {
                        _circleSide = SideAwayFromPack();
                    }

                    GoRound();
                    break;
            }
        }

        private void TickCircle()
        {
            if (TargetGone())
            {
                EnterSearch();
                return;
            }

            if (!KnowsTargetPosition)
            {
                EnterChase();
                return;
            }

            _lastKnownTargetPosition = _targetTransform.position;
            TrackTarget();
            bool wasHeld = _held;
            if (HeldByFire())
            {
                if (Time.time - _heldSince > _heldFor)
                {
                    LoseInterest();
                    return;
                }
            }
            else if (wasHeld || !Circles)
            {
                EnterChase(); // out of the firelight, or it has got over its fear
                return;
            }

            float distance = Vector3.Distance(transform.position, CircleCentre);
            if ((RunsAway && !_held) || distance > CircleBase + CircleMargin + 1f)
            {
                EnterChase();
                return;
            }

            // Walked up to: it doesn't wait for its turn to defend itself.
            // (Not while it is still backing off from its own attack.)
            bool pressed = distance <= _definition.AttackRange && Time.time >= _circleUntil && Time.time - _circleStart > BackOffSeconds;
            if (!_held && (pressed || (Time.time >= _circleUntil && TryTakeTurn())))
            {
                if (!_hasTurn)
                {
                    _hasTurn = true;
                    _turnTakenAt = Time.time;
                }

                EnterChase();
                return;
            }

            // Standing still is no good with the target right on it or walking off.
            bool outOfPlace = distance < CircleBase * (_held ? 0.9f : 0.5f) || distance > _circleRadius * 1.4f;
            if (_circleMove == CircleMove.Watch && (outOfPlace || Crowded()))
            {
                GoRound();
            }
            else if (Time.time >= _circleMoveUntil || (_circleMove == CircleMove.Feint && distance < _definition.CircleDistance * 0.6f))
            {
                NextCircleMove(distance);
            }

            if (_circleMove == CircleMove.Watch)
            {
                TurnTowards(_lastKnownTargetPosition, WatchTurnSpeed);
            }
            else if (_circleMove == CircleMove.Round && Time.time >= _nextCircleStep)
            {
                _nextCircleStep = Time.time + CircleStepSeconds;
                // Brisker while it gets out of the target's reach.
                _agent.speed = _definition.MoveSpeed * (distance < _circleRadius * (_held ? 0.8f : 0.6f) ? 1.9f : _circlePace) * SpeedMultiplier;
                StepRound();
            }
        }

        /// <summary>Walks on along the ring round its target; turns back where the ground ends.</summary>
        private void StepRound()
        {
            if (Crowded())
            {
                _circleSide = SideAwayFromPack();
            }

            Vector3 outward = transform.position - CircleCentre;
            outward.y = 0f;
            outward = outward.sqrMagnitude > 0.01f ? outward.normalized : -transform.forward;
            // Aimed at the ring itself it would cut the corner and end up well inside; aimed this far out, it
            // is going straight along the ring once it is on it.
            float radius = _circleRadius / Mathf.Cos(CircleStepDegrees * Mathf.Deg2Rad);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Vector3 point = CircleCentre
                    + Quaternion.Euler(0f, CircleStepDegrees * _circleSide, 0f) * outward * radius;
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1.5f, _agent.areaMask)
                    || NavMesh.Raycast(transform.position, hit.position, out _, _agent.areaMask))
                {
                    _circleSide = -_circleSide;
                    continue;
                }

                _agent.SetDestination(hit.position);
                return;
            }
        }

        // ---- Choosing an attack ----

        /// <summary>The attack to begin now, or null: none is ready, or the one it has settled on
        /// needs the target closer.</summary>
        private CreatureAttack AttackInReach(float distance)
        {
            if (Time.time < _nextAttackTime || !KnowsTargetPosition)
            {
                return null;
            }

            if (_attackReadyAt.Length != _definition.Attacks.Count)
            {
                System.Array.Resize(ref _attackReadyAt, _definition.Attacks.Count);
            }

            if (_picked == null || Time.time >= _pickedUntil || !CanUse(_picked, distance))
            {
                _picked = PickAttack(distance);
                _pickedUntil = Time.time + PickSeconds;
            }

            return _picked != null && distance <= _picked.MaxDistance ? _picked : null;
        }

        /// <summary>One in reach marked Priority; otherwise any that is ready, by weight - also one
        /// that needs the target closer.</summary>
        private CreatureAttack PickAttack(float distance)
        {
            float total = 0f;
            foreach (CreatureAttack attack in _definition.Attacks)
            {
                if (!CanUse(attack, distance))
                {
                    continue;
                }

                if (attack.Priority && distance <= attack.MaxDistance)
                {
                    return attack;
                }

                total += attack.Weight;
            }

            float roll = Random.value * total;
            CreatureAttack last = null;
            foreach (CreatureAttack attack in _definition.Attacks)
            {
                if (attack.Weight <= 0f || !CanUse(attack, distance))
                {
                    continue;
                }

                last = attack;
                roll -= attack.Weight;
                if (roll <= 0f)
                {
                    break;
                }
            }

            return last;
        }

        private bool CanUse(CreatureAttack attack, float distance)
        {
            int index = IndexOf(attack);
            if (index < 0 || Time.time < _attackReadyAt[index] || distance < attack.MinDistance || !attack.FitsHealth(CurrentHealth / MaxHealth))
            {
                return false;
            }

            // A leap needs open ground all the way: no tree, fence or ditch between them.
            return !attack.IsLeap || distance > attack.MaxDistance
                || !NavMesh.Raycast(transform.position, _lastKnownTargetPosition, out _, _agent.areaMask);
        }

        private int IndexOf(CreatureAttack attack)
        {
            for (int i = 0; i < _definition.Attacks.Count; i++)
            {
                if (ReferenceEquals(_definition.Attacks[i], attack))
                {
                    return i;
                }
            }

            return -1;
        }

        private void TickWindup()
        {
            if (Time.time < _windupStart + _attack.WindupSeconds * _attack.TrackingShare)
            {
                FaceTowards(_lastKnownTargetPosition);
            }

            if (_attack.IsLeap && !_leaping && Time.time >= _leapStart)
            {
                // Off the ground: where it comes down is settled now, a step aside gets away.
                _leaping = true;
                Vector3 toTarget = _lastKnownTargetPosition - transform.position;
                toTarget.y = 0f;
                float length = Mathf.Clamp(toTarget.magnitude - _attack.LeapStopShort, 0f, _attack.LeapDistance);
                _windupVelocity = transform.forward * (length / _attack.LeapSeconds);
                _leapStart = Time.time;
                _strikeTime = Time.time + _attack.LeapSeconds;
                return; // it moves from the next frame on, or it would fly a frame too far
            }

            if (!_leaping)
            {
                // Straight ahead: turning aside once the direction is fixed still gets away.
                bool closing = _windupPace > 0f && Vector3.Distance(transform.position, _lastKnownTargetPosition) > WindupGap;
                _windupVelocity = closing ? transform.forward * _windupPace : Vector3.zero;
            }

            // Agent.Move, not its velocity: without a path the agent brakes, and falls behind. The
            // last step of a leap only as long as what is left of it.
            float step = _leaping ? Mathf.Min(Time.deltaTime, Mathf.Max(0f, _strikeTime - (Time.time - Time.deltaTime))) : Time.deltaTime;
            _agent.Move(_windupVelocity * step);

            if (Time.time >= _strikeTime)
            {
                _windingUp = false;
                _leaping = false;
                _windupVelocity = Vector3.zero;
                _recoverUntil = Time.time + _attack.RecoverySeconds;
                _attackDone = true;
                Strike();
                AttackPerformed?.Invoke();
            }
        }

        /// <summary>How fast the target runs straight away from it; 0 unless it really runs.</summary>
        private float FleeingSpeed()
        {
            Vector3 toTarget = _lastKnownTargetPosition - transform.position;
            toTarget.y = 0f;
            float speed = Vector3.Dot(_targetVelocity, toTarget.normalized);
            return speed >= MinWindupPace ? speed : 0f;
        }

        /// <summary>The target has been running from it for a moment, not just stepped back.</summary>
        private bool RunsAway => _runsAwaySince >= 0f && Time.time - _runsAwaySince >= RunAwaySeconds;

        /// <summary>Keeps _targetVelocity up to date (smoothed over about a tenth of a second); a
        /// break in the tracking or a teleport starts it over.</summary>
        private void TrackTarget()
        {
            float elapsed = Time.time - _trackedAt;
            Vector3 moved = _lastKnownTargetPosition - _trackedPosition;
            moved.y = 0f;
            if (_trackedAt < 0f || elapsed > 0.25f || moved.sqrMagnitude > 4f)
            {
                _targetVelocity = Vector3.zero;
            }
            else if (elapsed > 0f)
            {
                _targetVelocity = Vector3.Lerp(_targetVelocity, moved / elapsed, 1f - Mathf.Exp(-elapsed * 10f));
            }
            else
            {
                return;
            }

            _trackedPosition = _lastKnownTargetPosition;
            _trackedAt = Time.time;
            _runsAwaySince = FleeingSpeed() <= 0f ? -1f : _runsAwaySince >= 0f ? _runsAwaySince : Time.time;
        }

        private void CancelAttack()
        {
            _windingUp = false;
            _leaping = false;
            _windupVelocity = Vector3.zero;
            _recoverUntil = 0f;
        }

        /// <summary>The attack lands: on its target if that is still in reach and in front.</summary>
        private void Strike()
        {
            // Where the target really is, even if it slipped out of sight during the wind-up.
            _lastKnownTargetPosition = _targetTransform.position;
            float distance = Vector3.Distance(transform.position, _lastKnownTargetPosition);
            if (distance > _attack.Reach || !IsFacing(_lastKnownTargetPosition, _attack.Arc * 0.5f) || WallBetween())
            {
                Debug.Log($"{name} missed with {_attack.Name} (target {distance:0.0} m away).", this);
                return;
            }

            float healthBefore = _target.CurrentHealth;
            if (_target is IRemoteProxy remotePlayer)
            {
                // Another machine's player: its owner takes the bite (and the poison).
                remotePlayer.TakeCreatureDamage(_attack.Damage * LevelDamage, _attack.PoisonDamage, _attack.PoisonSeconds);
            }
            else if (_target is Creature game)
            {
                // Killed by it: no loot and no quest kill for the player (KilledBy).
                Vector3 push = _lastKnownTargetPosition - transform.position;
                game.TakeHitFrom(new HitInfo(_attack.Damage * LevelDamage, _attack.DamageType, transform, _lastKnownTargetPosition + Vector3.up * 0.6f, push), this);
                game.ReactToHit(push);
            }
            else
            {
                _target.TakeHit(new HitInfo(_attack.Damage * LevelDamage, _attack.DamageType, transform,
                    _lastKnownTargetPosition + Vector3.up * TargetChestHeight, _lastKnownTargetPosition - transform.position));
            }

            if (_attack.HealShare > 0f && IsAlive)
            {
                float taken = Mathf.Max(0f, healthBefore - _target.CurrentHealth);
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + taken * _attack.HealShare);
            }

            // A poisonous bite: the poison works whether or not the hit was blocked - a
            // shield stops teeth, not venom on them (keeps it simple; revisit with real fights).
            if (!(_target is IRemoteProxy) && _attack.PoisonDamage > 0f && _targetTransform != null && _targetTransform.GetComponentInParent<IPoisonable>() is IPoisonable poisonable)
            {
                poisonable.ApplyPoison(_attack.PoisonDamage, _attack.PoisonSeconds);
            }

            Debug.Log($"{name} landed {_attack.Name} for {_attack.Damage}.", this);
        }

        // ---- Search: hostile only. A lost target: walks from point to point around where it last
        // saw it until it sees it again or forgets it. A dead or far gone one: goes there and waits. ----

        private void EnterSearch()
        {
            _state = CreatureState.Search;
            EndTurn();
            _agent.speed = _definition.MoveSpeed * SpeedMultiplier;
            _agent.SetDestination(_lastKnownTargetPosition);
            _stateTimer = 0f;
        }

        private void TickSearch()
        {
            if (_target != null && !TargetGone())
            {
                if (KnowsTargetPosition)
                {
                    EnterChase();
                }
                else if (HasForgotten)
                {
                    ForgetTarget();
                    EnterReturn();
                }
                else if (HasArrived())
                {
                    _stateTimer += Time.deltaTime;
                    if (_stateTimer >= SearchPauseSeconds)
                    {
                        Vector2 offset = Random.insideUnitCircle * _definition.SearchRadius;
                        _agent.SetDestination(_lastKnownTargetPosition + new Vector3(offset.x, 0f, offset.y));
                        _stateTimer = 0f;
                    }
                }

                return;
            }

            if (HasArrived())
            {
                _stateTimer += Time.deltaTime;
                if (_stateTimer >= _definition.SearchWaitSeconds)
                {
                    EnterReturn();
                }
            }
        }

        // ---- Return: walk back to spawn, then resume patrolling. ----

        private void EnterReturn()
        {
            _state = CreatureState.Return;
            EndTurn();
            // A boar that lost the one who hit it calms down again.
            if (_definition.PeacefulUntilProvoked && _definition.IsHostile && _target == null)
            {
                IsPeaceful = true;
            }

            _agent.speed = _definition.MoveSpeed * SpeedMultiplier;
            _agent.SetDestination(_spawnPosition);
        }

        private void TickReturn()
        {
            if (HuntIfTargeted())
            {
                return;
            }

            if (HasArrived())
            {
                EnterPatrol();
            }
        }

        // ---- Flee: neutral only, run away from the threat, then Return. ----

        private void EnterFlee(Vector3 threatPosition)
        {
            _state = CreatureState.Flee;
            _agent.speed = _definition.MoveSpeed * _definition.ChaseSpeedMultiplier * SpeedMultiplier;

            Vector3 away = transform.position - threatPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
            {
                Vector2 random = Random.insideUnitCircle;
                away = new Vector3(random.x, 0f, random.y);
            }
            away.Normalize();

            Vector3 fleeTarget = transform.position + away * _definition.FleeDistance;
            if (NavMesh.SamplePosition(fleeTarget, out NavMeshHit hit, _definition.FleeDistance, NavMesh.AllAreas))
            {
                fleeTarget = hit.position;
            }

            _agent.SetDestination(fleeTarget);
        }

        private void TickFlee()
        {
            if (HasArrived())
            {
                if (NearestHunter(true) is Creature hunter)
                {
                    EnterFlee(hunter.transform.position); // still after it
                    return;
                }

                EnterReturn();
            }
        }

        private bool HasArrived()
        {
            return !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance;
        }

        private const float CustomAttackFacingDegrees = 25f;

        /// <summary>Turns to face a point - quickly, or at the definition's TurnSpeed (a heavy
        /// boss swings round slowly, so a target can get behind it).</summary>
        private void FaceTowards(Vector3 worldPosition) =>
            TurnTowards(worldPosition, _definition.TurnSpeed > 0f ? _definition.TurnSpeed * SpeedMultiplier : AnimalTurnSpeed);

        private void TurnTowards(Vector3 worldPosition, float degreesPerSecond)
        {
            Vector3 facing = worldPosition - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Quaternion look = Quaternion.LookRotation(facing);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, degreesPerSecond * Time.deltaTime);
        }

        private bool IsFacing(Vector3 worldPosition, float degrees)
        {
            Vector3 facing = worldPosition - transform.position;
            facing.y = 0f;
            return facing.sqrMagnitude <= 0.001f || Vector3.Angle(transform.forward, facing) <= degrees;
        }

        /// <summary>A bare amount (console, scripted damage) - see HitInfo.Untyped.</summary>
        public void TakeDamage(float amount) => TakeHit(HitInfo.Untyped(amount));

        public void TakeHit(in HitInfo hit)
        {
            float amount = hit.Amount;
            if (amount <= 0f || !IsAlive)
            {
                return;
            }

            if (IsRemoteCopy)
            {
                // Its owner's machine decides (and answers with DieAsCopy).
                RemoteDamageRequested?.Invoke(this, amount);
                return;
            }

            // Before everything else: what kind of blow it is (the stagger it builds up follows).
            LastHitFactor = _definition.DamageTaken(hit.DamageType);
            amount *= LastHitFactor;

            bool exposed = IsExposed;
            if (exposed)
            {
                amount *= _definition.ExposedDamageMultiplier;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            Debug.Log($"{name} took {hit}{(exposed ? $", exposed: {amount:0.##}" : "")} ({CurrentHealth}/{MaxHealth} HP left).", this);

            if (CurrentHealth <= 0f)
            {
                Die();
                return;
            }

            // A peaceful creature that is hit is provoked - it turns on whoever is near it.
            if (IsPeaceful)
            {
                IsPeaceful = false;
                Provoked?.Invoke();
            }

            if (_held)
            {
                _braveUntil = Time.time + BraveSeconds; // no shooting it at leisure from the fireside
            }

            if (Hostile)
            {
                bool byPerson = AttackerOf(hit, out IDamageable who) && who is not Creature;
                if (!KnowsTargetPosition || !InFight || (_target is Creature && byPerson))
                {
                    // Hit by something it hadn't noticed (from behind, from afar): it turns on it
                    // and calls the pack. Attacker unknown - whoever is in its detection range.
                    if (AttackerOf(hit, out IDamageable attacker))
                    {
                        Notice(attacker, hit.Attacker, true);
                    }
                    else if (_candidate != null && _candidateTransform != null && _candidate.IsAlive)
                    {
                        Notice(_candidate, _candidateTransform, true);
                    }
                    else if (_target == null && !IsInGround)
                    {
                        // Nobody in sight: it goes to look where the blow came from.
                        _lastKnownTargetPosition = transform.position - hit.Direction * InvestigateDistance;
                        EnterSearch();
                    }
                }
            }
            else if (_state != CreatureState.Flee)
            {
                Vector3 threatPosition = AttackerOf(hit, out _) ? hit.Attacker.position
                    : _targetTransform != null ? _targetTransform.position : transform.position - transform.forward;
                EnterFlee(threatPosition);
            }

            BuildUpStagger(amount * hit.StaggerPower);
            _lastHitPower = hit.StaggerPower > 0f ? hit.StaggerPower : 1f;
        }

        /// <summary>Whoever dealt the blow, if it is someone a creature can turn on (not a trap).</summary>
        private static bool AttackerOf(in HitInfo hit, out IDamageable attacker)
        {
            attacker = null;
            if (hit.Attacker == null)
            {
                return false;
            }

            attacker = hit.Attacker.GetComponentInParent<IDamageable>() ?? hit.Attacker.GetComponentInChildren<IDamageable>();
            return attacker != null && attacker.IsAlive;
        }

        /// <summary>Hits add up until it is thrown off its feet: it reels, and an attack it was
        /// winding up is lost. While it reels nothing adds up, so it always gets to act between two.</summary>
        private void BuildUpStagger(float amount)
        {
            if (amount <= 0f || StaggerLimit <= 0f || IsReeling)
            {
                return;
            }

            _staggerBuildup = CurrentStaggerBuildup + amount;
            _staggerBuildupAt = Time.time;
            if (_staggerBuildup >= StaggerLimit)
            {
                Debug.Log($"{name} is staggered.", this);
                Reel(_definition.FullStaggerSeconds);
            }
        }

        private void Reel(float seconds)
        {
            EndTurn(); // the others needn't wait for it
            _staggerBuildup = 0f;
            _reelingUntil = Time.time + seconds;
            Stagger(seconds);
        }

        /// <summary>Stagger + knockback: the agent stops (its path is kept - TakeHit has
        /// already switched to Chase/Flee, which resumes when the stagger ends), the body slides
        /// KnockbackDistance along the swing, and the next attack waits until it's over. Both follow
        /// the weapon's weight. A creature already winding up an attack doesn't flinch: a fast
        /// weapon would otherwise keep it from ever finishing one (a full stagger does stop it -
        /// BuildUpStagger).</summary>
        public void ReactToHit(Vector3 direction)
        {
            direction.y = 0f;
            LastHitDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            if (!IsAlive || _definition.StaggerSeconds <= 0f || _windingUp || IsInGround)
            {
                return;
            }

            Knock(LastHitDirection * Mathf.Clamp(_lastHitPower, 0.4f, 1.6f));
            Stagger(_definition.StaggerSeconds * Mathf.Clamp(_lastHitPower, 0.5f, 1.3f));
        }

        /// <summary>The player met its blow with a perfect parry: it reels for
        /// ParriedStaggerSeconds and is exposed. A boss with 0 reeling is only exposed. It isn't
        /// pushed back: a wolf bites from as far as a sword reaches, so any push would put it out
        /// of reach of the counter-blow.</summary>
        public void OnParried()
        {
            if (!IsAlive || IsRemoteCopy)
            {
                return;
            }

            _exposedUntil = Time.time + _definition.ExposedSeconds;
            if (_definition.ParriedStaggerSeconds <= 0f)
            {
                return;
            }

            Reel(_definition.ParriedStaggerSeconds);
        }

        // Never shortens a longer stagger already running (a hit on a creature reeling from a parry).
        private void Stagger(float seconds)
        {
            CancelAttack();
            _staggerTimer = Mathf.Max(_staggerTimer, seconds);
            _nextAttackTime = Mathf.Max(_nextAttackTime, Time.time + seconds);
            _agent.isStopped = true;
        }

        private void Knock(Vector3 direction)
        {
            if (_definition.StaggerSeconds <= 0f)
            {
                return;
            }

            _knockbackVelocity = direction * (2f * _definition.KnockbackDistance / _definition.StaggerSeconds);
            _knockbackTimer = _definition.StaggerSeconds;
        }

        private void TickStagger()
        {
            // Velocity falls linearly to 0 over StaggerSeconds, so the slide covers KnockbackDistance
            // (that's what the 2x in Knock is for). Agent.Move keeps the body on the NavMesh.
            if (_knockbackTimer > 0f)
            {
                float fraction = _knockbackTimer / _definition.StaggerSeconds;
                _agent.Move(_knockbackVelocity * (fraction * Time.deltaTime));
                _knockbackTimer -= Time.deltaTime;
            }

            _staggerTimer -= Time.deltaTime;
            if (_staggerTimer <= 0f)
            {
                _staggerTimer = 0f;
                _knockbackTimer = 0f; // what is left of a longer slide must not wait for the next stagger
                _agent.isStopped = false;
            }
        }

        private void Die()
        {
            _staggerTimer = 0f;
            CancelAttack();
            _state = CreatureState.Dead;
            _agent.ResetPath();
            _agent.enabled = false;
            Debug.Log($"{name} defeated.", this);
            KilledBy = _damageSource;
            Died?.Invoke();
            AnyDied?.Invoke(this);

            // Killed by another machine's player: the loot drops on their machine instead.
            if (!_hasDroppedLoot && KilledBy == null)
            {
                _hasDroppedLoot = true;
                SpawnLoot();
            }

            Destroy(gameObject, _despawnDelaySeconds);
        }

        /// <summary>Same independent-chance roll + physical-ItemPickup scatter path
        /// ResourceNode.SpawnDrops/CombatDummy.SpawnLoot already use, reusing ResourceNodeDrop
        /// as-is - "item + amount + chance" means the same thing for a defeated creature.</summary>
        private void SpawnLoot()
        {
            foreach (ResourceNodeDrop drop in _definition.LootDrops)
            {
                if (drop.Item == null || !LootLuck.Falls(_definition, drop))
                {
                    continue;
                }

                Vector2 offset = Random.insideUnitCircle * _lootScatterRadius;
                Vector3 spawnPosition = transform.position + new Vector3(offset.x, 0.5f, offset.y);

                // On a slope the scattered point can be inside the hill - small drops (fangs)
                // would then fall through the terrain. Start them just above the ground there.
                Terrain terrain = TerrainUnder(spawnPosition);
                if (terrain != null)
                {
                    float ground = terrain.transform.position.y + terrain.SampleHeight(spawnPosition) + LootGroundClearance;
                    spawnPosition.y = Mathf.Max(spawnPosition.y, ground);
                }

                Vector3 outward = new Vector3(offset.x, 0f, offset.y);
                Vector3 impulse = (outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.forward) * _lootScatterForce + Vector3.up * _lootUpwardForce;

                ItemPickup.SpawnInWorld(drop.Item, drop.Amount * Level, spawnPosition, Quaternion.identity, impulse);
            }
        }

        // The ground is several terrain tiles - the one whose square holds the point.
        private static Terrain TerrainUnder(Vector3 point)
        {
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                Vector3 origin = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (point.x >= origin.x && point.z >= origin.z && point.x < origin.x + size.x && point.z < origin.z + size.z)
                {
                    return terrain;
                }
            }

            return null;
        }

        private void OnValidate()
        {
            _despawnDelaySeconds = Mathf.Max(0f, _despawnDelaySeconds);
            _lootScatterRadius = Mathf.Max(0f, _lootScatterRadius);
            _lootScatterForce = Mathf.Max(0f, _lootScatterForce);
            _lootUpwardForce = Mathf.Max(0f, _lootUpwardForce);
        }
    }
}
