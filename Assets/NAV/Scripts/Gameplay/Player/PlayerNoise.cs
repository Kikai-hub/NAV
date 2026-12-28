using NAV.Gameplay.AI;
using NAV.Gameplay.Building;
using NAV.Gameplay.Combat;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// How loud the player is (A3, 2026-12-28): the loudest of what they are doing, dying away afterwards
    /// (NoiseSettings). Creatures compare it with their distance (Creature.TickHearing).
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerNoise : MonoBehaviour, INoiseSource
    {
        private const float MovingSpeed = 0.3f;

        [SerializeField] private NoiseSettings _settings;

        private PlayerMotor _motor;
        private PlayerHealth _health;
        private PlayerCombat _combat;
        private PlayerDodge _dodge;
        private PlayerArchery _archery;
        private PlayerBuilding _building;

        public float NoiseRadius { get; private set; }
        public Transform Transform => transform;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _health = GetComponent<PlayerHealth>();
            _combat = GetComponent<PlayerCombat>();
            _dodge = GetComponent<PlayerDodge>();
            _archery = GetComponent<PlayerArchery>();
            _building = GetComponent<PlayerBuilding>();
            if (_settings == null)
            {
                Debug.LogError($"{nameof(PlayerNoise)} on '{name}' has no Noise Settings (NAV > Player > Set Up Noise).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            NoiseSources.All.Add(this);
            _motor.Jumped += HandleJumped;
            if (_dodge != null)
            {
                _dodge.Rolled += HandleRolled;
            }

            if (_combat != null)
            {
                _combat.AttackStarted += HandleSwing;
                _combat.HitLanded += HandleHit;
                _combat.BuildingStruck += HandleStruck;
            }

            if (_archery != null)
            {
                _archery.Loosed += HandleLoosed;
            }

            if (_building != null)
            {
                _building.PiecePlaced += HandleBuilt;
                _building.PieceDemolished += HandleBuilt;
                _building.PieceRepaired += HandleBuilt;
            }
        }

        private void OnDisable()
        {
            NoiseSources.All.Remove(this);
            NoiseRadius = 0f;
            _motor.Jumped -= HandleJumped;
            if (_dodge != null)
            {
                _dodge.Rolled -= HandleRolled;
            }

            if (_combat != null)
            {
                _combat.AttackStarted -= HandleSwing;
                _combat.HitLanded -= HandleHit;
                _combat.BuildingStruck -= HandleStruck;
            }

            if (_archery != null)
            {
                _archery.Loosed -= HandleLoosed;
            }

            if (_building != null)
            {
                _building.PiecePlaced -= HandleBuilt;
                _building.PieceDemolished -= HandleBuilt;
                _building.PieceRepaired -= HandleBuilt;
            }
        }

        private void HandleRolled(RollStyle style) => Make(_settings.Jump);
        private void HandleJumped() => Make(_settings.Jump);
        private void HandleSwing(WeaponDefinition weapon) => Make(_settings.Swing);
        private void HandleLoosed(WeaponDefinition bow) => Make(_settings.Shot);
        private void HandleBuilt(BuildingPieceDefinition piece) => Make(_settings.Build);

        private void HandleStruck(BuildingPiece piece) => Make(_settings.Chop);

        private void HandleHit(MeleeHitInfo hit)
        {
            // An arrow's hit is reported here too - it lands far from the player.
            if (hit.Weapon == null || hit.Weapon.WeaponClass != WeaponClass.Bow)
            {
                Make(hit.IsCombatant ? _settings.Hit : _settings.Chop);
            }
        }

        /// <summary>A noise heard this far (m) away, unless something louder is still ringing.</summary>
        public void Make(float radius) => NoiseRadius = Mathf.Max(NoiseRadius, radius);

        private void Update()
        {
            if (_health != null && !_health.IsAlive)
            {
                NoiseRadius = 0f;
                return;
            }

            NoiseRadius = Mathf.Max(MovingNoise(), NoiseRadius - _settings.FadePerSecond * Time.deltaTime);
        }

        private float MovingNoise()
        {
            if (_motor.CurrentSpeed < MovingSpeed)
            {
                return 0f;
            }

            if (_motor.IsSwimming)
            {
                return _settings.Swim;
            }

            // Sneaking gets quieter with the skill, as it gets harder to see.
            return _motor.IsCrouching ? _settings.Crouch * _motor.Visibility / _motor.BaseCrouchVisibility
                : _motor.IsSprinting ? _settings.Sprint : _settings.Walk;
        }
    }
}
