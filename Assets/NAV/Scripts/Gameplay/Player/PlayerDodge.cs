using System;
using NAV.Gameplay.Combat;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// The dodge roll (C6, 2026-12-28, the developer's three clips): where the player is moving, or where the body
    /// faces when standing. Which roll depends on the pace: standing or crouched, walking, sprinting
    /// (RollStyle). Costs stamina; on the ground only, not in the middle of a swing, not overloaded. For the first part
    /// of it blows with HitInfo.CanBeDodged pass by (PlayerCombat.TakeHit). PlayerMotor carries the
    /// body, PlayerAnimator plays the clip.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerDodge : MonoBehaviour
    {
        [SerializeField] private DodgeSettings _settings;

        private PlayerInputHandler _input;
        private PlayerMotor _motor;
        private PlayerStamina _stamina;
        private PlayerHealth _health;
        private PlayerCombat _combat;
        private float _started = float.NegativeInfinity;
        private float _ends = float.NegativeInfinity;
        private float _wantedUntil = float.NegativeInfinity;

        public DodgeSettings Settings => _settings;
        public bool IsRolling => _motor != null && _motor.IsRolling;

        /// <summary>Blows that can be dodged miss now.</summary>
        public bool IsUntouchable => IsRolling && Time.time - _started <= (_ends - _started) * _settings.UntouchableShare;

        /// <summary>A roll began.</summary>
        public event Action<RollStyle> Rolled;

        private void Awake()
        {
            _input = GetComponent<PlayerInputHandler>();
            _motor = GetComponent<PlayerMotor>();
            _stamina = GetComponent<PlayerStamina>();
            _health = GetComponent<PlayerHealth>();
            _combat = GetComponent<PlayerCombat>();
            if (_settings == null || _input == null || _stamina == null)
            {
                Debug.LogError($"{nameof(PlayerDodge)} on '{name}' is missing its settings, input or stamina (NAV > Animation > Set Up Dodge Rolls).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_input != null)
            {
                _input.DodgePerformed += HandleDodge;
            }
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.DodgePerformed -= HandleDodge;
            }
        }

        private void HandleDodge()
        {
            _wantedUntil = Time.time + _settings.BufferSeconds;
            TryRoll();
        }

        private void Update()
        {
            if (Time.time <= _wantedUntil && !_input.MenuOpen)
            {
                TryRoll();
            }
        }

        private bool TryRoll()
        {
            if (IsRolling || Time.time < _ends + _settings.PauseSeconds || (_health != null && !_health.IsAlive)
                || !_motor.LooksGrounded || _motor.IsSwimming || _motor.IsOverloaded || (_combat != null && _combat.IsSwinging)
                || _stamina.CurrentStamina < _settings.StaminaCost)
            {
                return false;
            }

            Vector3 direction = _motor.MoveDirection;
            direction.y = 0f;
            bool moving = direction.sqrMagnitude > 0.01f;
            RollStyle style = !moving || _motor.IsCrouching ? RollStyle.Stand : _motor.IsSprinting ? RollStyle.Sprint : RollStyle.Run;
            DodgeSettings.Roll roll = _settings.Get(style);
            _wantedUntil = float.NegativeInfinity;
            _started = Time.time;
            _ends = Time.time + roll.Seconds;
            _stamina.Spend(_settings.StaminaCost);
            _motor.BeginRoll(moving ? direction.normalized : transform.forward, roll.Distance, roll.Seconds);
            Rolled?.Invoke(style);
            return true;
        }
    }
}
