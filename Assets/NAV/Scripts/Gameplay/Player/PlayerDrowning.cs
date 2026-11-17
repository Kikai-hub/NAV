using System;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// Drowning, as in Valheim (2026-11-14): swimming spends stamina (PlayerStamina.TickSwim);
    /// once it is gone the player chokes and loses health every second until they reach ground
    /// they can stand on (or die). The HUD shows "Drowning!" (IsDrowning, Changed). Not saved.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerDrowning : MonoBehaviour
    {
        [Tooltip("Health lost per choke while out of stamina in deep water.")]
        [SerializeField, Min(0f)] private float _damagePerChoke = 6f;
        [Tooltip("Seconds between chokes.")]
        [SerializeField, Min(0.1f)] private float _chokeInterval = 1f;

        private PlayerHealth _health;
        private PlayerMotor _motor;
        private PlayerStamina _stamina;
        private float _nextChoke;

        public bool IsDrowning { get; private set; }

        /// <summary>Raised when drowning starts or stops.</summary>
        public event Action Changed;

        /// <summary>Raised on every choke (a gasp sound, a camera shake could listen).</summary>
        public event Action Choked;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _motor = GetComponent<PlayerMotor>();
            _stamina = GetComponent<PlayerStamina>();
            if (_motor == null || _stamina == null)
            {
                Debug.LogError($"{nameof(PlayerDrowning)} on '{name}' needs PlayerMotor and PlayerStamina on the same object.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            bool drowning = _health.IsAlive && _motor.IsSwimming && _stamina.CurrentStamina <= 0f;
            if (drowning != IsDrowning)
            {
                IsDrowning = drowning;
                // The first choke comes a moment after the stamina runs out, not on the same frame.
                _nextChoke = Time.time + _chokeInterval;
                Changed?.Invoke();
            }

            if (IsDrowning && Time.time >= _nextChoke)
            {
                _nextChoke = Time.time + _chokeInterval;
                _health.TakeDamage(_damagePerChoke);
                Choked?.Invoke();
            }
        }
    }
}
