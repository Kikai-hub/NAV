using System;
using System.Globalization;
using UnityEngine;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// One change to one stat: "+8 % damage with swords", "-15 % sprint stamina", "+2 armour".
    /// Perks, food and armour hand lists of these to a StatContainer under their own source key.
    /// Percent values are fractions (0.08 = +8 %).
    /// </summary>
    [Serializable]
    public struct StatModifier
    {
        [SerializeField] private StatId _stat;
        [SerializeField] private ModifierOperation _operation;
        [SerializeField] private float _value;
        [SerializeField] private StatScope _scope;

        public StatModifier(StatId stat, ModifierOperation operation, float value, StatScope scope = default)
        {
            _stat = stat;
            _operation = operation;
            _value = value;
            _scope = scope;
        }

        public static StatModifier Flat(StatId stat, float value, StatScope scope = default) => new(stat, ModifierOperation.Flat, value, scope);

        public static StatModifier Percent(StatId stat, float fraction, StatScope scope = default) => new(stat, ModifierOperation.Percent, fraction, scope);

        public StatId Stat => _stat;
        public ModifierOperation Operation => _operation;
        public float Value => _value;
        public StatScope Scope => _scope;

        public override string ToString()
        {
            string amount = _operation == ModifierOperation.Percent
                ? (_value * 100f).ToString("+0.##;-0.##", CultureInfo.InvariantCulture) + "%"
                : _value.ToString("+0.###;-0.###", CultureInfo.InvariantCulture);
            return $"{_stat} {amount} ({_scope})";
        }
    }
}
