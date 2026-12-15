using System;
using System.Collections.Generic;
using System.Text;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// The modifier pipeline's core (MODIFIER_PIPELINE_PLAN_v0.1.md, step P1) - plain C#, no
    /// MonoBehaviour, no Unity state. Holds modifier lists by source ("skill:Swords", "food",
    /// "armor") and answers result = (base + sum of Flat) x (1 + sum of Percent), clamped by the
    /// stat's StatDefinition. Read at the moment of use (pull): Get(stat, base, query).
    ///
    /// Rules: no modifiers for a stat -> the base comes back unchanged (no limits either);
    /// SetSource replaces a source whole; Changed fires after every change. Modifiers without a
    /// scope are summed once per change, so Get only walks the scoped ones and allocates nothing.
    /// </summary>
    public sealed class StatContainer
    {
        private static readonly int StatCount = MaxStatValue() + 1;

        private readonly Dictionary<string, StatModifier[]> _sources = new();
        private readonly StatDefinition[] _limits = new StatDefinition[StatCount];

        // Rebuilt on change: per stat, the summed unscoped flat/percent and the scoped modifiers.
        private readonly float[] _flat = new float[StatCount];
        private readonly float[] _percent = new float[StatCount];
        private readonly bool[] _hasAny = new bool[StatCount];
        private readonly List<StatModifier>[] _scoped = new List<StatModifier>[StatCount];
        private bool _dirty;

        public StatContainer(IEnumerable<StatDefinition> limits = null)
        {
            for (int i = 0; i < StatCount; i++)
            {
                _scoped[i] = new List<StatModifier>();
            }

            if (limits != null)
            {
                foreach (StatDefinition definition in limits)
                {
                    if (definition != null)
                    {
                        _limits[(int)definition.Stat] = definition;
                    }
                }
            }
        }

        /// <summary>Raised after a source was set or removed.</summary>
        public event Action Changed;

        public IEnumerable<string> SourceKeys => _sources.Keys;

        public bool HasSource(string key) => _sources.ContainsKey(key);

        /// <summary>Replaces everything source <paramref name="key"/> gives (an empty list removes it).</summary>
        public void SetSource(string key, IReadOnlyList<StatModifier> modifiers)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A modifier source needs a key.", nameof(key));
            }

            if (modifiers == null || modifiers.Count == 0)
            {
                RemoveSource(key);
                return;
            }

            var copy = new StatModifier[modifiers.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = modifiers[i];
            }

            _sources[key] = copy;
            MarkChanged();
        }

        public void RemoveSource(string key)
        {
            if (key != null && _sources.Remove(key))
            {
                MarkChanged();
            }
        }

        public void Clear()
        {
            if (_sources.Count > 0)
            {
                _sources.Clear();
                MarkChanged();
            }
        }

        /// <summary>True when anything modifies <paramref name="stat"/>.</summary>
        public bool HasModifiers(StatId stat)
        {
            Rebuild();
            return _hasAny[(int)stat];
        }

        /// <summary>The stat's value for this base and context.</summary>
        public float Get(StatId stat, float baseValue, in StatQuery query = default)
        {
            Rebuild();
            int index = (int)stat;
            if (!_hasAny[index])
            {
                return baseValue;
            }

            float flat = _flat[index];
            float percent = _percent[index];
            List<StatModifier> scoped = _scoped[index];
            for (int i = 0; i < scoped.Count; i++)
            {
                StatModifier modifier = scoped[i];
                if (!modifier.Scope.Matches(query))
                {
                    continue;
                }

                if (modifier.Operation == ModifierOperation.Flat)
                {
                    flat += modifier.Value;
                }
                else
                {
                    percent += modifier.Value;
                }
            }

            // A pile of minus-percents never turns a value negative through the multiplier.
            float result = (baseValue + flat) * Math.Max(0f, 1f + percent);
            StatDefinition limit = _limits[index];
            return limit != null ? limit.Apply(result) : result;
        }

        /// <summary>Human-readable breakdown (for the dev console's `stat` command, step P6).</summary>
        public string Explain(StatId stat, float baseValue, in StatQuery query = default)
        {
            var text = new StringBuilder();
            text.Append(stat).Append(": base ").Append(baseValue.ToString("0.###")).Append(", query ").Append(query).AppendLine();
            foreach (KeyValuePair<string, StatModifier[]> source in _sources)
            {
                foreach (StatModifier modifier in source.Value)
                {
                    if (modifier.Stat != stat)
                    {
                        continue;
                    }

                    text.Append("  ").Append(source.Key).Append(": ").Append(modifier)
                        .Append(modifier.Scope.Matches(query) ? "" : "  (not here)").AppendLine();
                }
            }

            StatDefinition limit = _limits[(int)stat];
            if (limit != null)
            {
                text.Append("  limits ").Append(Bound(limit.Min)).Append(" .. ").Append(Bound(limit.Max))
                    .Append(limit.RoundToWhole ? ", whole" : "").AppendLine();
            }

            text.Append("  = ").Append(Get(stat, baseValue, query).ToString("0.###"));
            return text.ToString();
        }

        private static string Bound(float value) =>
            value >= 1e30f ? "no max" : value <= -1e30f ? "no min" : value.ToString("0.###");

        private void MarkChanged()
        {
            _dirty = true;
            Changed?.Invoke();
        }

        private void Rebuild()
        {
            if (!_dirty)
            {
                return;
            }

            _dirty = false;
            Array.Clear(_flat, 0, StatCount);
            Array.Clear(_percent, 0, StatCount);
            Array.Clear(_hasAny, 0, StatCount);
            for (int i = 0; i < StatCount; i++)
            {
                _scoped[i].Clear();
            }

            foreach (StatModifier[] modifiers in _sources.Values)
            {
                foreach (StatModifier modifier in modifiers)
                {
                    int index = (int)modifier.Stat;
                    if (index < 0 || index >= StatCount)
                    {
                        continue;
                    }

                    _hasAny[index] = true;
                    if (!modifier.Scope.IsEmpty)
                    {
                        _scoped[index].Add(modifier);
                    }
                    else if (modifier.Operation == ModifierOperation.Flat)
                    {
                        _flat[index] += modifier.Value;
                    }
                    else
                    {
                        _percent[index] += modifier.Value;
                    }
                }
            }
        }

        private static int MaxStatValue()
        {
            int max = 0;
            foreach (StatId value in Enum.GetValues(typeof(StatId)))
            {
                max = Math.Max(max, (int)value);
            }

            return max;
        }
    }
}
