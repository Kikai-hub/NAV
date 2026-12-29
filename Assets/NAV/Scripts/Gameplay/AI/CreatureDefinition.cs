using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.AI
{
    /// <summary>
    /// Static data for a creature: stats, perception/attack ranges, and loot. IsHostile decides
    /// which half of Creature's state machine is reachable from Patrol - hostile creatures chase
    /// anything IDamageable that enters DetectionRadius (GDD: "Idle/Patrol -> Detect Player ->
    /// Chase -> Attack -> Search/Return"), neutral creatures never initiate a chase and only
    /// react to actually being attacked (GDD: "Neutral creatures may flee when threatened").
    /// </summary>
    [CreateAssetMenu(fileName = "CreatureDefinition", menuName = "NAV/AI/Creature Definition")]
    public class CreatureDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _displayName;
        [SerializeField] private bool _isHostile;
        [Tooltip("Hostile, but leaves everyone alone until hit (the wild boar, 2026-12-06): it wanders, and turns on whoever strikes it.")]
        [SerializeField] private bool _peacefulUntilProvoked;
        [Tooltip("Нечисть (the unclean): silver weapons hurt it more (WeaponDefinition.UncleanDamageMultiplier).")]
        [SerializeField] private bool _isUnclean;
        [Tooltip("What a hit on it sounds and looks like (flesh for animals, wood for a living tree).")]
        [SerializeField] private HitSurface _surface = HitSurface.Flesh;

        [Header("Stats")]
        [SerializeField] private float _maxHealth = 30f;
        [SerializeField] private float _moveSpeed = 3.5f;
        [SerializeField] private float _chaseSpeedMultiplier = 1.4f;
        [Tooltip("How fast it turns to face its target when attacking (degrees/s). 0 = as quick as an animal (540); a heavy boss turns slowly.")]
        [SerializeField, Min(0f)] private float _turnSpeed;

        [Header("Perception")]
        [SerializeField] private float _detectionRadius = 8f;
        [Tooltip("Field of view (degrees, centred on where it faces). A hostile creature only notices what is inside it and in line of sight.")]
        [SerializeField, Range(10f, 360f)] private float _viewAngle = 220f;
        [Tooltip("Closer than this (m) it notices you anyway - it hears you, whatever is in the way.")]
        [SerializeField, Min(0f)] private float _alwaysNoticeDistance = 3f;
        [Tooltip("Height (m) of its eyes above its feet, where the line of sight starts.")]
        [SerializeField, Min(0.1f)] private float _eyeHeight = 0.8f;
        [Tooltip("When it notices a target, creatures of the same kind within this distance (m) join in - a pack. 0 = alone.")]
        [SerializeField, Min(0f)] private float _packAlertRadius;

        [Tooltip("Multiplies how far it hears a noise (PlayerNoise): 1 = as far as the noise says. It goes to look where a noise came from.")]
        [SerializeField, Min(0f)] private float _hearing = 1f;

        [Header("Fire")]
        [Tooltip("Stays this far (m) from a fire, and off a target sitting by one, circling at the edge of the light. 0 = isn't afraid (the unclean, the Leshy).")]
        [SerializeField, Min(0f)] private float _fireDistance;
        [Tooltip("Seconds it waits there before it loses interest and goes away (from - to).")]
        [SerializeField] private Vector2 _fireWaitSeconds = new(25f, 40f);

        [Header("Other Creatures")]
        [Tooltip("What it is to other creatures.")]
        [SerializeField] private CreatureFaction _faction = CreatureFaction.Beast;
        [Tooltip("Which kinds it goes for when it sees them and there are no people about. A neutral creature runs from whoever hunts its kind.")]
        [SerializeField] private CreatureFaction _hunts;
        [Tooltip("Seconds after a kill before it hunts again (from - to). What it kills leaves no loot.")]
        [SerializeField] private Vector2 _huntPauseSeconds = new(90f, 200f);

        [Header("Buildings")]
        [Tooltip("Share of its attack's damage a building piece takes when one stands between it and its target. 0 = it doesn't break anything.")]
        [SerializeField, Min(0f)] private float _buildingDamage;

        [Header("Night")]
        [Tooltip("Lives only at night (the upyr): with the dawn it goes back into the ground, or crumbles to dust if it is in a fight.")]
        [SerializeField] private bool _nightOnly;
        [Tooltip("Seconds it takes to climb out of the ground where it appears (and to go back into it). It can be hit meanwhile, but does nothing. 0 = it is simply there.")]
        [SerializeField, Min(0f)] private float _riseSeconds;

        [Header("Memory")]
        [Tooltip("How much farther than Detection Radius it still sees a target it is already hunting. Beyond that it loses sight of it.")]
        [SerializeField, Min(1f)] private float _huntSightMultiplier = 2f;
        [Tooltip("Seconds it remembers a target it no longer sees or hears: it runs to where it last saw it and looks around there, then gives up.")]
        [SerializeField, Min(0f)] private float _forgetSeconds = 12f;
        [Tooltip("How far (m) around the last known place it looks for a lost target.")]
        [SerializeField, Min(0f)] private float _searchRadius = 6f;

        [Header("Attack (the plain bite)")]
        [SerializeField] private float _attackDamage = 10f;
        [Tooltip("What kind of wound its attack makes: teeth, fangs and tusks pierce, claws slash, hooves and fists crush.")]
        [SerializeField] private NAV.Gameplay.Stats.DamageType _attackDamageType = NAV.Gameplay.Stats.DamageType.Pierce;
        [SerializeField] private float _attackRange = 2f;
        [Tooltip("Seconds from the start of one attack to the start of the next (never less than the wind-up and the recovery together).")]
        [SerializeField] private float _attackCooldown = 1.5f;
        [Tooltip("Seconds it visibly gathers itself before the attack lands - the time to step away, block or parry. Not used by bosses with their own attacks.")]
        [SerializeField, Min(0f)] private float _attackWindupSeconds = 0.6f;
        [Tooltip("Share of the wind-up during which it still turns after its target. After that the direction is fixed.")]
        [SerializeField, Range(0f, 1f)] private float _attackTrackingShare = 0.5f;
        [Tooltip("How much farther than Attack Range (m) the attack itself reaches when it lands. A target beyond that has got away.")]
        [SerializeField, Min(0f)] private float _attackExtraReach = 0.15f;
        [Tooltip("Width (degrees) of the front the attack covers when it lands.")]
        [SerializeField, Range(10f, 360f)] private float _attackArc = 70f;
        [Tooltip("Seconds it stands still after the attack, whether it hit or missed.")]
        [SerializeField, Min(0f)] private float _attackRecoverySeconds = 0.3f;
        [Tooltip("Poison a bite leaves (damage over Poison Seconds, on top of Attack Damage). 0 = not poisonous.")]
        [SerializeField, Min(0f)] private float _poisonDamage;
        [SerializeField, Min(0.5f)] private float _poisonSeconds = 8f;

        [Tooltip("How often the plain attack is chosen, against the weights in More Attacks.")]
        [SerializeField, Min(0f)] private float _attackWeight = 1f;

        [Header("More Attacks")]
        [Tooltip("Shortest pause (s) after any attack before the next one, whichever it is - the rhythm of the fight.")]
        [SerializeField, Min(0f)] private float _attackPauseSeconds = 0.25f;
        [Tooltip("What else it can do. Not used by bosses with their own attacks.")]
        [SerializeField] private List<CreatureAttack> _moreAttacks = new();

        [Header("Between Attacks")]
        [Tooltip("How far (m) from its target it circles between attacks. 0 = it doesn't: it stays beside the target (the boar, the bog lurker, bosses).")]
        [SerializeField, Min(0f)] private float _circleDistance;
        [Tooltip("Seconds it circles before it comes in again (from - to).")]
        [SerializeField] private Vector2 _circleSeconds = new(1.5f, 3.2f);
        [Tooltip("Chance that it backs off to circle after an attack instead of attacking on. With others of its kind waiting for their turn it always does.")]
        [SerializeField, Range(0f, 1f)] private float _circleChance = 0.6f;
        [Tooltip("How many of its kind go for one target at a time while the rest circle.")]
        [SerializeField, Min(1)] private int _packAttackers = 1;

        [Header("Resistances")]
        [Tooltip("What a blow of each kind does to it: 1 = its damage, 1.3 = weak to it, 0.7 = resists. Silver against the unclean is separate and multiplies on top.")]
        [SerializeField, Min(0f)] private float _slashTaken = 1f;
        [SerializeField, Min(0f)] private float _pierceTaken = 1f;
        [SerializeField, Min(0f)] private float _bluntTaken = 1f;

        [Header("Hit Reaction")]
        [Tooltip("Seconds the creature flinches (stops, can't attack) after an ordinary hit. Lighter weapons make it shorter, heavier longer. 0 = never flinches.")]
        [SerializeField] private float _staggerSeconds = 0.35f;
        [Tooltip("Metres the creature is pushed along the swing direction by a melee hit (by a sword; lighter weapons less, heavier more).")]
        [SerializeField] private float _knockbackDistance = 0.5f;

        [Header("Stagger")]
        [Tooltip("Share of its full health that hits must add up to (damage x the weapon's stagger power) to throw it off its feet, even in the middle of an attack. 0 = can't be (a boss).")]
        [SerializeField, Min(0f)] private float _staggerThreshold = 0.6f;
        [Tooltip("Seconds in which a full build-up drains away between hits.")]
        [SerializeField, Min(0.1f)] private float _staggerDrainSeconds = 5f;
        [Tooltip("Seconds it reels once the build-up is full.")]
        [SerializeField, Min(0f)] private float _fullStaggerSeconds = 1.2f;

        [Header("Parried")]
        [Tooltip("Seconds it reels, unable to move or attack, when its blow is parried. 0 = it isn't thrown off (a boss).")]
        [SerializeField, Min(0f)] private float _parriedStaggerSeconds = 1.5f;
        [Tooltip("Seconds after a parry during which every hit on it does more damage.")]
        [SerializeField, Min(0f)] private float _exposedSeconds = 1.5f;
        [Tooltip("Damage multiplier while it is exposed by a parry.")]
        [SerializeField, Min(1f)] private float _exposedDamageMultiplier = 1.5f;

        [Header("Patrol")]
        [SerializeField] private float _patrolRadius = 6f;
        [SerializeField] private float _patrolWaitSeconds = 3f;

        [Header("Search / Flee")]
        [SerializeField] private float _searchWaitSeconds = 4f;
        [SerializeField] private float _fleeDistance = 10f;

        [Header("Levels")]
        [Tooltip("Strongest it can come: 1 = always ordinary (bosses, deer), 3 = up to twice raised. A level above the first: its health once more, +50 % damage, its loot once more; bigger and darker.")]
        [SerializeField, Range(1, 3)] private int _maxLevel = 1;
        [Tooltip("Chance of each level above the first.")]
        [SerializeField, Range(0f, 1f)] private float _levelChance = 0.1f;

        [Header("Loot")]
        [SerializeField] private List<ResourceNodeDrop> _lootDrops = new();

        public string DisplayName => NAV.Core.Localization.Loc.T(_displayName);

        /// <summary>Hostile creatures chase/attack on sight; neutral creatures only flee once
        /// actually damaged.</summary>
        public bool IsHostile => _isHostile;
        public bool PeacefulUntilProvoked => _peacefulUntilProvoked;
        public bool IsUnclean => _isUnclean;
        public HitSurface Surface => _surface;
        public float TurnSpeed => _turnSpeed;
        public float MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float ChaseSpeedMultiplier => _chaseSpeedMultiplier;
        public float DetectionRadius => _detectionRadius;
        public float ViewAngle => _viewAngle;
        public float AlwaysNoticeDistance => _alwaysNoticeDistance;
        public float EyeHeight => _eyeHeight;
        public float PackAlertRadius => _packAlertRadius;
        public float Hearing => _hearing;

        /// <summary>Multiplier of a blow of this kind; 1 when the kind isn't known.</summary>
        public float DamageTaken(NAV.Gameplay.Stats.DamageType type) => type switch
        {
            NAV.Gameplay.Stats.DamageType.Slash => _slashTaken,
            NAV.Gameplay.Stats.DamageType.Pierce => _pierceTaken,
            NAV.Gameplay.Stats.DamageType.Blunt => _bluntTaken,
            _ => 1f,
        };

        public CreatureFaction Faction => _faction;
        public CreatureFaction Hunts => _hunts;
        public Vector2 HuntPauseSeconds => _huntPauseSeconds;
        public float BuildingDamage => _buildingDamage;
        public bool NightOnly => _nightOnly;
        public float RiseSeconds => _riseSeconds;
        public float FireDistance => _fireDistance;
        public Vector2 FireWaitSeconds => _fireWaitSeconds;
        public float HuntSightMultiplier => _huntSightMultiplier;
        public float ForgetSeconds => _forgetSeconds;
        public float SearchRadius => _searchRadius;
        public float AttackRange => _attackRange;
        public float AttackCooldown => _attackCooldown;
        public float AttackPauseSeconds => _attackPauseSeconds;
        public float CircleDistance => _circleDistance;
        public Vector2 CircleSeconds => _circleSeconds;
        public float CircleChance => _circleChance;
        public int PackAttackers => _packAttackers;

        // Put together from the fields above on first use; an edit in the Inspector drops it.
        [System.NonSerialized] private List<CreatureAttack> _attacks;

        /// <summary>Everything it can do: the plain attack first, then More Attacks.</summary>
        public IReadOnlyList<CreatureAttack> Attacks
        {
            get
            {
                if (_attacks == null)
                {
                    _attacks = new List<CreatureAttack>
                    {
                        CreatureAttack.Plain(_attackRange, _attackCooldown, _attackWeight, _attackWindupSeconds, _attackTrackingShare,
                            _attackRecoverySeconds, _attackDamage, _attackDamageType, _attackRange + _attackExtraReach, _attackArc,
                            _poisonDamage, _poisonSeconds),
                    };
                    _attacks.AddRange(_moreAttacks);
                }

                return _attacks;
            }
        }
        public float StaggerSeconds => _staggerSeconds;
        public float KnockbackDistance => _knockbackDistance;
        public float StaggerThreshold => _staggerThreshold;
        public float StaggerDrainSeconds => _staggerDrainSeconds;
        public float FullStaggerSeconds => _fullStaggerSeconds;
        public float ParriedStaggerSeconds => _parriedStaggerSeconds;
        public float ExposedSeconds => _exposedSeconds;
        public float ExposedDamageMultiplier => _exposedDamageMultiplier;
        public float PatrolRadius => _patrolRadius;
        public float PatrolWaitSeconds => _patrolWaitSeconds;
        public float SearchWaitSeconds => _searchWaitSeconds;
        public float FleeDistance => _fleeDistance;
        public int MaxLevel => _maxLevel;

        /// <summary>Which level a newly spawned one is.</summary>
        public int RollLevel()
        {
            int level = 1;
            while (level < _maxLevel && Random.value < _levelChance)
            {
                level++;
            }

            return level;
        }

        public IReadOnlyList<ResourceNodeDrop> LootDrops => _lootDrops;

        private void OnValidate()
        {
            _attacks = null;
            _maxHealth = Mathf.Max(1f, _maxHealth);
            _moveSpeed = Mathf.Max(0.1f, _moveSpeed);
            _chaseSpeedMultiplier = Mathf.Max(1f, _chaseSpeedMultiplier);
            _detectionRadius = Mathf.Max(0.1f, _detectionRadius);
            _attackDamage = Mathf.Max(0f, _attackDamage);
            _attackRange = Mathf.Max(0.1f, _attackRange);
            _attackCooldown = Mathf.Max(0.1f, _attackCooldown);
            _staggerSeconds = Mathf.Max(0f, _staggerSeconds);
            _knockbackDistance = Mathf.Max(0f, _knockbackDistance);
            _patrolRadius = Mathf.Max(0f, _patrolRadius);
            _patrolWaitSeconds = Mathf.Max(0f, _patrolWaitSeconds);
            _searchWaitSeconds = Mathf.Max(0f, _searchWaitSeconds);
            _fleeDistance = Mathf.Max(0.1f, _fleeDistance);

            if (string.IsNullOrWhiteSpace(_displayName))
            {
                _displayName = name;
            }
        }
    }
}
