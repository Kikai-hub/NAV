using UnityEngine;

namespace NAV.Gameplay.Player
{
    [CreateAssetMenu(fileName = "PlayerStaminaStats", menuName = "NAV/Player/Stamina Stats")]
    public class PlayerStaminaStats : ScriptableObject
    {
        [Header("Capacity")]
        [SerializeField] private float _maxStamina = 100f;

        [Header("Sprint Drain")]
        [SerializeField] private float _sprintDrainPerSecond = 20f;

        [Header("Regeneration")]
        [SerializeField] private float _regenPerSecond = 15f;
        [SerializeField] private float _regenDelay = 1f;
        [SerializeField] private float _minStaminaToResumeSprint = 15f;

        [Header("Overload")]
        [SerializeField] private float _overloadDrainPerSecond = 5f;

        [Header("Swimming (2026-11-14)")]
        [Tooltip("Stamina per second while swimming along. No regeneration in deep water; at 0 the player starts to drown (PlayerDrowning).")]
        [SerializeField] private float _swimDrainPerSecond = 3f;
        [Tooltip("Stamina per second while just keeping afloat.")]
        [SerializeField] private float _swimIdleDrainPerSecond = 1f;

        [Header("Jumping (2026-12-11, GDD §7.4a)")]
        [Tooltip("Stamina one jump costs; with less the player can't jump (Valheim-like). 0 = free jumps.")]
        [SerializeField] private float _jumpStaminaCost = 6f;

        public float JumpStaminaCost => _jumpStaminaCost;

        public float SwimDrainPerSecond => _swimDrainPerSecond;
        public float SwimIdleDrainPerSecond => _swimIdleDrainPerSecond;

        public float MaxStamina => _maxStamina;
        public float SprintDrainPerSecond => _sprintDrainPerSecond;
        public float RegenPerSecond => _regenPerSecond;
        public float RegenDelay => _regenDelay;
        public float MinStaminaToResumeSprint => _minStaminaToResumeSprint;

        /// <summary>Passive stamina drain per second while overloaded and not sprinting (see
        /// Inventory.IsOverloaded). Sprinting while overloaded still uses SprintDrainPerSecond
        /// instead - the two drains don't stack.</summary>
        public float OverloadDrainPerSecond => _overloadDrainPerSecond;

        private void OnValidate()
        {
            _maxStamina = Mathf.Max(1f, _maxStamina);
            _sprintDrainPerSecond = Mathf.Max(0f, _sprintDrainPerSecond);
            _regenPerSecond = Mathf.Max(0f, _regenPerSecond);
            _regenDelay = Mathf.Max(0f, _regenDelay);
            _minStaminaToResumeSprint = Mathf.Clamp(_minStaminaToResumeSprint, 0f, _maxStamina);
            _overloadDrainPerSecond = Mathf.Max(0f, _overloadDrainPerSecond);
            _jumpStaminaCost = Mathf.Max(0f, _jumpStaminaCost);
        }
    }
}
