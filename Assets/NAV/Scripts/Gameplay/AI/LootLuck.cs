using System.Collections.Generic;
using NAV.Gameplay.Items;
using UnityEngine;

namespace NAV.Gameplay.AI
{
    /// <summary>
    /// Whether a drop falls, without long bad streaks (2026-12-29): for chances up to SmoothedUpTo it is decided
    /// beforehand on which kill the next one falls - an even draw from 1 to twice the average wait - instead of a roll
    /// on every kill. The average stays exactly the chance; the longest wait is 2 / chance - 1 kills (a chance of
    /// 0.1: 19 kills; with plain rolls every eighth player still had nothing after 20). Counted per kind of creature and item for
    /// this session; higher chances are rolled as before.
    /// </summary>
    public static class LootLuck
    {
        public const float SmoothedUpTo = 0.5f;

        private static readonly Dictionary<(Object kind, ItemDefinition item), int> KillsLeft = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => KillsLeft.Clear();

        public static bool Falls(Object kind, ResourceNodeDrop drop)
        {
            float chance = drop.Chance;
            if (chance <= 0f)
            {
                return false;
            }

            if (chance > SmoothedUpTo)
            {
                return Random.value <= chance;
            }

            (Object, ItemDefinition) key = (kind, drop.Item);
            if (!KillsLeft.TryGetValue(key, out int left))
            {
                left = Wait(chance);
            }

            left--;
            KillsLeft[key] = left > 0 ? left : Wait(chance);
            return left <= 0;
        }

        /// <summary>Kills until the next one falls, 1 / chance on average: even between 1 and 2 / chance - 1, a
        /// fraction of the upper end settled by chance.</summary>
        private static int Wait(float chance)
        {
            float mean = 1f / chance;
            float longest = 2f * mean - 1f;
            int whole = Mathf.FloorToInt(longest);
            // Even draws from 1..n average (n + 1) / 2: mixing n and n + 1 gives exactly the mean.
            int last = Random.value < longest - whole ? whole + 1 : whole;
            return Random.Range(1, last + 1);
        }
    }
}
