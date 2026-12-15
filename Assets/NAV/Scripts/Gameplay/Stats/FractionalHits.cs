using System;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// Gathering counts whole hits (ResourceNode, and the network sends a whole number), but a
    /// perk gives "+12 % gather damage" (MODIFIER_PIPELINE_PLAN finding 2). The fraction of every
    /// swing is kept here, per tool kind, and each time it adds up to a whole one the swing counts
    /// one hit more - no randomness, so over many swings the bonus is exact. A whole value (no
    /// modifiers) passes through untouched.
    /// </summary>
    public sealed class FractionalHits
    {
        // A sum like 0.12 x 25 lands a hair under 3.0 in floats - count it as whole.
        private const float Tolerance = 0.0001f;

        private readonly float[] _carry = new float[Enum.GetValues(typeof(ToolType)).Length];

        /// <summary>The whole hits this swing counts for a value (e.g. 1.12), carrying the rest.</summary>
        public int Take(ToolType tool, float value)
        {
            if (value <= 0f)
            {
                return 0;
            }

            int whole = (int)Math.Floor(value + Tolerance);
            float fraction = value - whole;
            if (fraction <= Tolerance)
            {
                return whole;
            }

            int index = (int)tool;
            if (index < 0 || index >= _carry.Length)
            {
                return whole;
            }

            _carry[index] += fraction;
            if (_carry[index] >= 1f - Tolerance)
            {
                whole++;
                _carry[index] = Math.Max(0f, _carry[index] - 1f);
            }

            return whole;
        }

        /// <summary>What is carried for this tool so far (0..1) - for the dev console.</summary>
        public float Carried(ToolType tool)
        {
            int index = (int)tool;
            return index >= 0 && index < _carry.Length ? _carry[index] : 0f;
        }
    }
}
