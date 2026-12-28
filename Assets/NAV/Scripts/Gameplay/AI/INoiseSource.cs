using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.AI
{
    /// <summary>
    /// Someone creatures can hear (A3, 2026-12-28: the player, PlayerNoise). Noise is one number - how far
    /// away (m) they are heard right now; walls don't stop it. Sources put themselves on the list while
    /// enabled; a creature that hasn't noticed anybody goes to look where the noise came from.
    /// </summary>
    public interface INoiseSource
    {
        float NoiseRadius { get; }
        Transform Transform { get; }
    }

    public static class NoiseSources
    {
        public static readonly List<INoiseSource> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll() => All.Clear();
    }
}
