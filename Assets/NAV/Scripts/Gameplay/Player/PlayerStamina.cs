using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// The player's stamina: sprint/overload/swim drains, one-off spends (attacks, blocks,
    /// jumps), regeneration after a delay. Max stamina, regeneration, sprint and swim drain and the
    /// jump cost go through the modifier pipeline (PlayerStats, MODIFIER_PIPELINE_PLAN step P4)
    /// when the player has one - food's bonus is the source "food.stamina"; without PlayerStats
    /// everything is the Stats asset's values, food added here as before.
    /// </summary>
    public class PlayerStamina : MonoBehaviour
    {
        private const string FoodSource = "food.stamina";

        [SerializeField] private PlayerStaminaStats _stats;

        private float _bonusMaxStamina;
        private PlayerStats _playerStats;

        public float CurrentStamina { get; private set; }
        public float MaxStamina => _playerStats != null
            ? _playerStats.Get(StatId.MaxStamina, _stats.MaxStamina)
            : _stats.MaxStamina + _bonusMaxStamina;

        /// <summary>The Stats asset's values before modifiers (the dev console's `stat` bases).</summary>
        public PlayerStaminaStats BaseStats => _stats;

        /// <summary>Stamina one jump costs (Stats Jump Stamina Cost after modifiers).</summary>
        public float JumpCost => PlayerStats.Read(_playerStats, StatId.JumpStamina, _stats.JumpStaminaCost);

        /// <summary>A jump: false (and nothing spent) when there isn't enough stamina for it.</summary>
        public bool TrySpendJump()
        {
            float cost = JumpCost;
            if (cost > 0f && CurrentStamina < cost)
            {
                return false;
            }

            Spend(cost);
            return true;
        }
        public bool CanSprint { get; private set; }

        /// <summary>True on any frame stamina is actually being spent (sprinting or the
        /// overload passive drain) - false while idle, walking normally, or regenerating.
        /// Exists for PlayerHudController: the stamina bar should only be visible while this is
        /// true.</summary>
        public bool IsDraining { get; private set; }

        private float _regenDelayTimer;

        private void Awake()
        {
            if (_stats == null)
            {
                Debug.LogError($"{nameof(PlayerStamina)} on '{name}' is missing its Stats reference.", this);
                enabled = false;
                return;
            }

            _playerStats = GetComponent<PlayerStats>();
            if (_playerStats != null)
            {
                _playerStats.Changed += HandleStatsChanged;
            }

            CurrentStamina = _stats.MaxStamina;
            CanSprint = true;
        }

        private void OnDestroy()
        {
            if (_playerStats != null)
            {
                _playerStats.Changed -= HandleStatsChanged;
            }
        }

        // A smaller max clamps current stamina down; a bigger one regenerates into the headroom.
        private void HandleStatsChanged()
        {
            CurrentStamina = Mathf.Min(CurrentStamina, MaxStamina);
        }

        /// <summary>
        /// Advances stamina drain/regen by one frame and returns whether sprint is actually
        /// active. isOverloaded (carried weight at/over MaxWeight) blocks sprint outright
        /// (an overloaded character can only walk) and drains stamina passively while moving
        /// - standing still overloaded costs nothing and still regenerates normally.
        /// </summary>
        public bool TickSprint(bool wantsToSprint, bool isMoving, bool isOverloaded, float deltaTime)
        {
            bool sprinting = !isOverloaded && wantsToSprint && isMoving && CanSprint && CurrentStamina > 0f;
            IsDraining = false;

            if (sprinting)
            {
                float drain = PlayerStats.Read(_playerStats, StatId.SprintStamina, _stats.SprintDrainPerSecond);
                CurrentStamina = Mathf.Max(0f, CurrentStamina - drain * deltaTime);
                _regenDelayTimer = _stats.RegenDelay;
                IsDraining = true;

                if (CurrentStamina <= 0f)
                {
                    CanSprint = false;
                }
            }
            else if (isOverloaded && isMoving)
            {
                CurrentStamina = Mathf.Max(0f, CurrentStamina - _stats.OverloadDrainPerSecond * deltaTime);
                _regenDelayTimer = _stats.RegenDelay;
                IsDraining = true;

                if (CurrentStamina <= 0f)
                {
                    CanSprint = false;
                }
            }
            else if (_regenDelayTimer > 0f)
            {
                _regenDelayTimer -= deltaTime;
            }
            else
            {
                float regen = PlayerStats.Read(_playerStats, StatId.StaminaRegen, _stats.RegenPerSecond);
                CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + regen * deltaTime);

                if (!CanSprint && CurrentStamina >= _stats.MinStaminaToResumeSprint)
                {
                    CanSprint = true;
                }
            }

            return sprinting;
        }

        /// <summary>One frame in deep water (instead of TickSprint): swimming costs stamina slowly
        /// (less while just keeping afloat) and nothing regenerates until the player is out.</summary>
        public void TickSwim(bool isMoving, float deltaTime)
        {
            float drain = PlayerStats.Read(_playerStats, StatId.SwimStamina, isMoving ? _stats.SwimDrainPerSecond : _stats.SwimIdleDrainPerSecond);
            CurrentStamina = Mathf.Max(0f, CurrentStamina - drain * deltaTime);
            _regenDelayTimer = _stats.RegenDelay;
            IsDraining = drain > 0f;
            if (CurrentStamina <= 0f)
            {
                CanSprint = false;
            }
        }

        /// <summary>Extra max stamina on top of Stats.MaxStamina (food - see PlayerFood). Current
        /// stamina is clamped down when the bonus shrinks and regenerates into new headroom when
        /// it grows - same rule as PlayerHealth.SetBonusMaxHealth.</summary>
        public void SetBonusMaxStamina(float bonus)
        {
            _bonusMaxStamina = Mathf.Max(0f, bonus);
            if (_playerStats != null)
            {
                // Food as a modifier source (replaced whole); HandleStatsChanged clamps.
                _playerStats.SetSource(FoodSource, _bonusMaxStamina > 0f
                    ? new[] { StatModifier.Flat(StatId.MaxStamina, _bonusMaxStamina) }
                    : null);
                return;
            }

            CurrentStamina = Mathf.Min(CurrentStamina, MaxStamina);
        }

        /// <summary>
        /// Immediately deducts stamina by amount (clamped at 0), for one-off costs like an
        /// attack swing or absorbing a blocked hit - unlike TickSprint's continuous per-second
        /// drain, this is a flat one-time spend. Still resets the regen delay timer, same as
        /// TickSprint's drain branches, so stamina doesn't start regenerating the instant after
        /// a costly action.
        /// </summary>
        public void Spend(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            _regenDelayTimer = _stats.RegenDelay;
        }
    }
}
