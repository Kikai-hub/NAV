using System;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// Holds current/max HP and exposes TakeDamage/Heal/Revive for Combat to call. Fires Died
    /// once (guarded) the instant CurrentHealth reaches 0; PlayerDeath is the thing that
    /// actually reacts to it (freezing control, showing the death screen). Max health and
    /// regeneration can be raised by food (SetBonusMaxHealth/SetBonusRegenPerSecond, driven by
    /// PlayerFood) - this class doesn't know food exists. Regeneration pauses for
    /// Stats.RegenDelayAfterDamage after every hit. Mirrors PlayerStamina's shape (stats SO + a Changed event for UI to observe, per
    /// ARCHITECTURE_v0.1.md's "UI observes gameplay state" rule).
    ///
    /// Max health goes through the modifier pipeline (PlayerStats, MODIFIER_PIPELINE_PLAN step P4)
    /// when the player has one: food's bonus is the source "food.health" and perks add theirs;
    /// without PlayerStats the food bonus is added here as before.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        private const string FoodSource = "food.health";

        [SerializeField] private PlayerHealthStats _stats;

        private float _bonusMaxHealth;
        private float _bonusRegenPerSecond;
        private float _regenDelayTimer;
        private NAV.Gameplay.Stats.PlayerStats _playerStats;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => _playerStats != null
            ? _playerStats.Get(NAV.Gameplay.Stats.StatId.MaxHealth, _stats.MaxHealth)
            : _stats.MaxHealth + _bonusMaxHealth;
        public bool IsAlive => CurrentHealth > 0f;

        /// <summary>Max health before any modifier (the Stats asset) - the dev console's `stat` base.</summary>
        public float BaseMaxHealth => _stats.MaxHealth;

        /// <summary>Health per second before any modifier (the Stats asset + food).</summary>
        public float BaseRegenPerSecond => _stats.BaseRegenPerSecond + _bonusRegenPerSecond;

        public event Action Changed;
        public event Action Died;

        private void Awake()
        {
            if (_stats == null)
            {
                Debug.LogError($"{nameof(PlayerHealth)} on '{name}' is missing its Stats reference.", this);
                enabled = false;
                return;
            }

            _playerStats = GetComponent<NAV.Gameplay.Stats.PlayerStats>();
            if (_playerStats != null)
            {
                _playerStats.Changed += HandleStatsChanged;
            }

            CurrentHealth = _stats.MaxHealth;
        }

        private void OnDestroy()
        {
            if (_playerStats != null)
            {
                _playerStats.Changed -= HandleStatsChanged;
            }
        }

        // A smaller max (food ran out, a source removed) clamps current health down; a bigger one
        // leaves it to regenerate into the headroom (Valheim) - the old SetBonusMaxHealth rule.
        private void HandleStatsChanged()
        {
            if (CurrentHealth > MaxHealth)
            {
                CurrentHealth = MaxHealth;
            }

            Changed?.Invoke();
        }

        /// <summary>Developer console "god": takes no damage.</summary>
        public bool Invulnerable { get; set; }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || !IsAlive || Invulnerable)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            _regenDelayTimer = _stats.RegenDelayAfterDamage;
            Changed?.Invoke();

            if (CurrentHealth <= 0f)
            {
                Died?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }

            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            Changed?.Invoke();
        }

        /// <summary>Uses one healing remedy (ItemDefinition.IsHealing - a bandage) from an inventory slot. False if the
        /// slot holds none or health is already full (nothing is wasted).</summary>
        public bool TryUseHealing(NAV.Gameplay.Inventory.Inventory inventory, int slotIndex)
        {
            if (inventory == null || !IsAlive || CurrentHealth >= MaxHealth || slotIndex < 0 || slotIndex >= inventory.Slots.Count)
            {
                return false;
            }

            NAV.Gameplay.Items.ItemStack stack = inventory.Slots[slotIndex];
            if (stack == null || stack.IsEmpty || !stack.Definition.IsHealing)
            {
                return false;
            }

            NAV.Gameplay.Items.ItemDefinition remedy = stack.Definition;
            inventory.RemoveFromSlot(slotIndex, 1, out int removed);
            if (removed <= 0)
            {
                return false;
            }

            Heal(remedy.HealAmount);
            Debug.Log($"{name} used {remedy.DisplayName} (+{remedy.HealAmount} health).", this);
            return true;
        }

        private void Update()
        {
            float regen = NAV.Gameplay.Stats.PlayerStats.Read(_playerStats, NAV.Gameplay.Stats.StatId.HealthRegen, BaseRegenPerSecond);
            if (!IsAlive || regen <= 0f || CurrentHealth >= MaxHealth)
            {
                return;
            }

            if (_regenDelayTimer > 0f)
            {
                _regenDelayTimer -= Time.deltaTime;
                return;
            }

            Heal(regen * Time.deltaTime);
        }

        /// <summary>Extra max health on top of Stats.MaxHealth (food - see PlayerFood). When the
        /// bonus shrinks, current health is clamped down to the new max; when it grows, current
        /// health stays where it is and regenerates into the new headroom (Valheim behaviour).</summary>
        public void SetBonusMaxHealth(float bonus)
        {
            _bonusMaxHealth = Mathf.Max(0f, bonus);
            if (_playerStats != null)
            {
                // Food as a modifier source (replaced whole each time); Changed comes back
                // through HandleStatsChanged.
                _playerStats.SetSource(FoodSource, _bonusMaxHealth > 0f
                    ? new[] { NAV.Gameplay.Stats.StatModifier.Flat(NAV.Gameplay.Stats.StatId.MaxHealth, _bonusMaxHealth) }
                    : null);
                return;
            }

            if (CurrentHealth > MaxHealth)
            {
                CurrentHealth = MaxHealth;
            }

            Changed?.Invoke();
        }

        /// <summary>Extra health regeneration per second on top of Stats.BaseRegenPerSecond
        /// (food - see PlayerFood).</summary>
        public void SetBonusRegenPerSecond(float bonus)
        {
            _bonusRegenPerSecond = Mathf.Max(0f, bonus);
        }

        /// <summary>Resets health to full and clears the dead state - called by PlayerDeath on
        /// respawn. Deliberately unconditional (no IsAlive guard, unlike Heal/TakeDamage) since
        /// this is exactly how a dead character is meant to become alive again.</summary>
        public void Revive()
        {
            CurrentHealth = MaxHealth;
            Changed?.Invoke();
        }

        /// <summary>Directly sets current health to an arbitrary saved value (clamped to
        /// 0..MaxHealth) - used by SaveManager on load. Deliberately bypasses TakeDamage/Heal's
        /// IsAlive guard and Died-event firing, same "force state directly" precedent as
        /// Revive().</summary>
        public void SetHealth(float value)
        {
            CurrentHealth = Mathf.Clamp(value, 0f, MaxHealth);
            Changed?.Invoke();
        }
    }
}
