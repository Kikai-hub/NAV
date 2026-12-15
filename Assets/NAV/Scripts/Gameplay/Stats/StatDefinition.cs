using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// Limits of one stat (MODIFIER_PIPELINE_PLAN §2): the result of base + modifiers is
    /// clamped to [Min, Max] and optionally rounded, so no stack of perks can make a block
    /// stop 100 % or an attack cost nothing. Applied only when the stat has modifiers - with
    /// none, the game's own value is used untouched (§3 rule 1).
    /// </summary>
    [Serializable]
    public class StatDefinition
    {
        [SerializeField] private StatId _stat;
        [SerializeField] private float _min = float.MinValue;
        [SerializeField] private float _max = float.MaxValue;
        [Tooltip("Round the result to a whole number (armour, health).")]
        [SerializeField] private bool _roundToWhole;

        public StatDefinition(StatId stat, float min, float max, bool roundToWhole = false)
        {
            _stat = stat;
            _min = min;
            _max = max;
            _roundToWhole = roundToWhole;
        }

        public StatId Stat => _stat;
        public float Min => _min;
        public float Max => _max;
        public bool RoundToWhole => _roundToWhole;

        public float Apply(float value)
        {
            value = Mathf.Clamp(value, _min, _max);
            return _roundToWhole ? Mathf.Round(value) : value;
        }
    }

    /// <summary>The limits of every stat that has any (one asset, read by PlayerStats).</summary>
    [CreateAssetMenu(fileName = "StatDefinitions", menuName = "NAV/Stats/Stat Definitions")]
    public class StatDefinitionSet : ScriptableObject
    {
        [SerializeField] private List<StatDefinition> _stats = new();

        public IReadOnlyList<StatDefinition> Stats => _stats;

        /// <summary>For editor setup scripts: replaces the whole list.</summary>
        public void EditorAssign(List<StatDefinition> stats) => _stats = stats;
    }
}
