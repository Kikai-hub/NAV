using System.Collections.Generic;
using UnityEngine;

namespace NAV.Core
{
    /// <summary>
    /// Circles in which no creature may be spawned (village plan V3, developer 2026-12-06: enemies
    /// never appear inside a village's fence). A plain registry like GrassBlockers, so world
    /// generation (World) needn't know about settlements (Gameplay): the settlement adds its circle,
    /// WorldGenerator's creature spawning asks IsExcluded.
    /// </summary>
    public static class SpawnExclusionZones
    {
        private struct Zone
        {
            public Object Owner;
            public Vector3 Centre;
            public float Radius;
        }

        private static readonly List<Zone> _zones = new();

        /// <summary>Adds or moves owner's circle (one circle per owner).</summary>
        public static void Set(Object owner, Vector3 centre, float radius)
        {
            Remove(owner);
            _zones.Add(new Zone { Owner = owner, Centre = centre, Radius = radius });
        }

        public static void Remove(Object owner)
        {
            _zones.RemoveAll(zone => zone.Owner == owner);
        }

        /// <summary>True if position (flat distance) is inside any circle, widened by margin.</summary>
        public static bool IsExcluded(Vector3 position, float margin = 0f)
        {
            foreach (Zone zone in _zones)
            {
                float dx = position.x - zone.Centre.x;
                float dz = position.z - zone.Centre.z;
                float radius = zone.Radius + margin;
                if (dx * dx + dz * dz <= radius * radius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
