using System;
using UnityEngine;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// The player's modifier pipeline (MODIFIER_PIPELINE_PLAN_v0.1.md, step P3): owns a
    /// StatContainer with the stat limits from data, and is where every hook reads a final
    /// number - Get(stat, the game's own value, context). Sources (skills, perks, food, armour)
    /// call SetSource / RemoveSource. Nothing is saved: modifiers are rebuilt from skill levels,
    /// chosen perks, food and armour. With no modifiers every Get returns its base unchanged, so
    /// the game behaves exactly as before.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerStats : MonoBehaviour
    {
        [Tooltip("Limits of each stat (StatDefinitions asset, NAV > Stats > Build Stat Definitions). Empty = no limits.")]
        [SerializeField] private StatDefinitionSet _definitions;

        private StatContainer _container;
        private readonly FractionalHits _gatherCarry = new();

        /// <summary>The gather-hit carry per tool (see FractionalHits).</summary>
        public FractionalHits GatherCarry => _gatherCarry;

        /// <summary>
        /// Whole hits a swing at a resource counts: the node's own count (1 + tool tier bonus)
        /// through GatherDamage, the fraction carried to later swings of the same tool. With no
        /// modifiers it returns baseHits unchanged.
        /// </summary>
        public int GatherHits(NAV.Gameplay.Items.ToolType tool, int baseHits, in StatQuery query)
        {
            return _gatherCarry.Take(tool, Get(StatId.GatherDamage, baseHits, query));
        }

        /// <summary>Raised after any source changed (max health/stamina listeners re-read).</summary>
        public event Action Changed;

        public StatContainer Container
        {
            get
            {
                EnsureContainer();
                return _container;
            }
        }

        private void Awake()
        {
            EnsureContainer();
        }

        public float Get(StatId stat, float baseValue, in StatQuery query = default) => Container.Get(stat, baseValue, query);

        public void SetSource(string key, System.Collections.Generic.IReadOnlyList<StatModifier> modifiers) => Container.SetSource(key, modifiers);

        public void RemoveSource(string key) => Container.RemoveSource(key);

        /// <summary>For a hook whose PlayerStats is optional: the stat through the pipeline, or
        /// the base when the player has none.</summary>
        public static float Read(PlayerStats stats, StatId stat, float baseValue, in StatQuery query = default) =>
            stats != null ? stats.Get(stat, baseValue, query) : baseValue;

        private void EnsureContainer()
        {
            if (_container != null)
            {
                return;
            }

            _container = new StatContainer(_definitions != null ? _definitions.Stats : null);
            _container.Changed += () => Changed?.Invoke();
        }
    }
}
