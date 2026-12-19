using System;
using System.Collections.Generic;

namespace NAV.Story
{
    /// <summary>
    /// The world's story memory (VILLAGE_PLAN V5): named integer flags and counters set by
    /// dialogues and quests ("met_zhdan" = 1, "wood_brought" = 12). A flag that was never set
    /// reads 0. Saved with the world (SaveGameData.Flags). Plain C# - tested in Edit Mode.
    /// </summary>
    public sealed class WorldFlags
    {
        private readonly Dictionary<string, int> _values = new(StringComparer.Ordinal);

        /// <summary>A flag changed: key, new value.</summary>
        public event Action<string, int> Changed;

        public int Count => _values.Count;

        public int Get(string key) => !string.IsNullOrEmpty(key) && _values.TryGetValue(key, out int value) ? value : 0;

        public bool IsSet(string key) => Get(key) != 0;

        public void Set(string key, int value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A flag needs a key.", nameof(key));
            }

            if (_values.TryGetValue(key, out int old) && old == value)
            {
                return;
            }

            if (value == 0)
            {
                _values.Remove(key);
            }
            else
            {
                _values[key] = value;
            }

            Changed?.Invoke(key, value);
        }

        public void Add(string key, int amount) => Set(key, Get(key) + amount);

        public IEnumerable<KeyValuePair<string, int>> All => _values;

        public List<FlagSaveData> Save()
        {
            var list = new List<FlagSaveData>(_values.Count);
            foreach (KeyValuePair<string, int> pair in _values)
            {
                list.Add(new FlagSaveData { Key = pair.Key, Value = pair.Value });
            }

            list.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return list;
        }

        /// <summary>A loaded world's flags (null = a new world, nothing set).</summary>
        public void Restore(IEnumerable<FlagSaveData> saved)
        {
            _values.Clear();
            if (saved == null)
            {
                return;
            }

            foreach (FlagSaveData flag in saved)
            {
                if (flag != null && !string.IsNullOrEmpty(flag.Key) && flag.Value != 0)
                {
                    _values[flag.Key] = flag.Value;
                }
            }
        }
    }

    [Serializable]
    public class FlagSaveData
    {
        public string Key;
        public int Value;
    }
}
