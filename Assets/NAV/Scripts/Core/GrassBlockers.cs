using System.Collections.Generic;
using UnityEngine;

namespace NAV.Core
{
    /// <summary>
    /// Things the GPU grass must not grow through (demo plan V22, 2026-12-06: grass stuck up through floors):
    /// placed building pieces register here, GpuGrassRenderer flattens the blades inside their solid colliders'
    /// bounds. A plain registry so the grass (World) needn't know about building (Gameplay).
    /// </summary>
    public static class GrassBlockers
    {
        private static readonly List<Transform> _all = new();

        /// <summary>Changes whenever a blocker is added or removed.</summary>
        public static int Version { get; private set; }

        public static IReadOnlyList<Transform> All => _all;

        public static void Add(Transform blocker)
        {
            if (blocker != null && !_all.Contains(blocker))
            {
                _all.Add(blocker);
                Version++;
            }
        }

        public static void Remove(Transform blocker)
        {
            if (_all.Remove(blocker))
            {
                Version++;
            }
        }
    }
}
