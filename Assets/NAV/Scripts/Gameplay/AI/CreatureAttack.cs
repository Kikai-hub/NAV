using System;
using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.AI
{
    /// <summary>
    /// One attack of an ordinary creature, as data: when it is chosen, how long it is telegraphed,
    /// what it does when it lands. Creature runs them all the same way, so a new attack needs no
    /// code. The creature's plain bite is the Attack section of its CreatureDefinition; everything
    /// else it can do is in the More Attacks list. (The Leshy still has his own - ICreatureAttack.)
    /// </summary>
    [Serializable]
    public class CreatureAttack
    {
        [SerializeField] private string _name = "Attack";

        [Header("When")]
        [Tooltip("Not used on a target closer than this (m).")]
        [SerializeField, Min(0f)] private float _minDistance;
        [Tooltip("Begun when the target is this close (m).")]
        [SerializeField, Min(0.1f)] private float _maxDistance = 2f;
        [Tooltip("Seconds before this same attack can be used again, from its start.")]
        [SerializeField, Min(0f)] private float _cooldown = 5f;
        [Tooltip("How often it is chosen, against the weights of the creature's other attacks that are ready. One that needs the target closer counts too: chosen, it means running on.")]
        [SerializeField, Min(0f)] private float _weight = 1f;
        [Tooltip("Goes before all attacks without this mark, whenever it is ready and in reach.")]
        [SerializeField] private bool _priority;
        [Tooltip("Used only while the creature's health is between these shares of full (0..1) - phases of a fight.")]
        [SerializeField] private Vector2 _healthShare = new(0f, 1f);

        [Header("Timing")]
        [Tooltip("Seconds it visibly gathers itself.")]
        [SerializeField, Min(0f)] private float _windupSeconds = 0.6f;
        [Tooltip("Share of the wind-up during which it still turns after its target.")]
        [SerializeField, Range(0f, 1f)] private float _trackingShare = 0.5f;
        [Tooltip("Seconds it stands still afterwards, whether it hit or missed.")]
        [SerializeField, Min(0f)] private float _recoverySeconds = 0.3f;

        [Header("Leap")]
        [Tooltip("Seconds in the air between the wind-up and the blow. 0 = it doesn't leap.")]
        [SerializeField, Min(0f)] private float _leapSeconds;
        [Tooltip("Farthest it can carry itself (m).")]
        [SerializeField, Min(0f)] private float _leapDistance;
        [Tooltip("Comes down this far (m) short of where the target was at take-off.")]
        [SerializeField, Min(0f)] private float _leapStopShort = 1.2f;
        [Tooltip("Top of the arc (m). Looks only.")]
        [SerializeField, Min(0f)] private float _leapHeight = 0.8f;

        [Header("Blow")]
        [SerializeField, Min(0f)] private float _damage = 10f;
        [SerializeField] private DamageType _damageType = DamageType.Pierce;
        [Tooltip("How far (m) it reaches when it lands.")]
        [SerializeField, Min(0.1f)] private float _reach = 2f;
        [Tooltip("Width (degrees) of the front it covers when it lands.")]
        [SerializeField, Range(10f, 360f)] private float _arc = 70f;
        [Tooltip("Poison it leaves (damage over Poison Seconds). 0 = none.")]
        [SerializeField, Min(0f)] private float _poisonDamage;
        [SerializeField, Min(0f)] private float _poisonSeconds = 8f;

        [Tooltip("Share of the health it takes from its target that it gets back itself (drinks blood). A blow that is blocked gives nothing.")]
        [SerializeField, Range(0f, 2f)] private float _healShare;

        [Header("Look")]
        [Tooltip("How deep it crouches in the wind-up, against the bite's (CreatureAnimator) - so the player can tell them apart.")]
        [SerializeField, Min(0f)] private float _windupDepth = 1f;

        public string Name => _name;
        public float MinDistance => _minDistance;
        public float MaxDistance => _maxDistance;
        public float Cooldown => _cooldown;
        public float Weight => _weight;
        public bool Priority => _priority;
        public float WindupSeconds => _windupSeconds;
        public float TrackingShare => _trackingShare;
        public float RecoverySeconds => _recoverySeconds;
        public bool IsLeap => _leapSeconds > 0f && _leapDistance > 0f;
        public float LeapSeconds => IsLeap ? _leapSeconds : 0f;
        public float LeapDistance => _leapDistance;
        public float LeapStopShort => _leapStopShort;
        public float LeapHeight => _leapHeight;
        public float Damage => _damage;
        public DamageType DamageType => _damageType;
        public float Reach => _reach;
        public float Arc => _arc;
        public float PoisonDamage => _poisonDamage;
        public float PoisonSeconds => _poisonSeconds;
        public float HealShare => _healShare;
        public float WindupDepth => _windupDepth;

        /// <summary>From the start to the end of the recovery.</summary>
        public float CommittedSeconds => _windupSeconds + LeapSeconds + _recoverySeconds;

        public bool FitsHealth(float share) => share >= _healthShare.x && share <= _healthShare.y;

        /// <summary>The plain attack from CreatureDefinition's Attack section.</summary>
        internal static CreatureAttack Plain(float range, float cooldown, float weight, float windup, float trackingShare, float recovery,
            float damage, DamageType type, float reach, float arc, float poisonDamage, float poisonSeconds) => new()
        {
            _name = "Bite",
            _maxDistance = range,
            _cooldown = cooldown,
            _weight = weight,
            _windupSeconds = windup,
            _trackingShare = trackingShare,
            _recoverySeconds = recovery,
            _damage = damage,
            _damageType = type,
            _reach = reach,
            _arc = arc,
            _poisonDamage = poisonDamage,
            _poisonSeconds = poisonSeconds,
        };
    }
}
