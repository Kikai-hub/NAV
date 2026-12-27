using System;
using NAV.World.Biomes;
using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>How strongly the structure thins the trees of one biome.</summary>
    [Serializable]
    public struct ForestStructureBiome
    {
        public BiomeDefinition Biome;
        [Range(0f, 1f)] public float Strength;
    }

    /// <summary>
    /// The shape of the woods (visual rework 1.3, variant B, 2026-12-27): groups of trees with passages and
    /// small glades between them, neighbours of a like height, and an edge that thins out towards the meadow.
    /// Only leaves out trees the seed had placed (their saved ids stay taken) and sizes them; what is added -
    /// the filling of the groups, lone spruces on the meadow - are Late entries of the biomes. Assigned in
    /// WorldGenerationSettings; empty = the even forest of before.
    /// </summary>
    [CreateAssetMenu(fileName = "ForestStructure", menuName = "NAV/World/Forest Structure")]
    public class ForestStructureProfile : ScriptableObject
    {
        [Tooltip("Biomes that count as woods when looking for the edge, and how much their trees are thinned.")]
        [SerializeField] private ForestStructureBiome[] _woods = new ForestStructureBiome[0];
        [Tooltip("Size (m) of the groups.")]
        [SerializeField, Min(5f)] private float _groupSize = 34f;
        [Tooltip("Share of the trees left between the groups.")]
        [SerializeField, Range(0f, 1f)] private float _betweenGroups = 0.62f;
        [Tooltip("Size (m) of the pattern of glades, and the noise below which there is one (higher = more, larger).")]
        [SerializeField, Min(10f)] private float _gladeSize = 75f;
        [SerializeField, Range(0f, 0.5f)] private float _gladeBelow = 0.2f;
        [Tooltip("Share of the trees left at the very edge of the woods.")]
        [SerializeField, Range(0f, 1f)] private float _atEdge = 0.6f;
        [Tooltip("Size (m) of the areas of like height, and how much the area decides (0 = each tree its own height).")]
        [SerializeField, Min(5f)] private float _ageSize = 50f;
        [SerializeField, Range(0f, 1f)] private float _ageShare = 0.7f;

        // The noise sits near 0.5: about two thirds of the woods are groups.
        private const float GroupFrom = 0.36f;
        private const float GroupTo = 0.48f;
        private const int Salt = (1 << 22) + 77;

        /// <summary>0 = not woods, else 1.</summary>
        public float IsWoods(BiomeDefinition biome) => StrengthIn(biome) >= 0f ? 1f : 0f;

        /// <summary>The thinning in a biome, -1 when it isn't woods.</summary>
        public float StrengthIn(BiomeDefinition biome)
        {
            foreach (ForestStructureBiome entry in _woods)
            {
                if (ReferenceEquals(entry.Biome, biome))
                {
                    return entry.Strength;
                }
            }

            return -1f;
        }

        /// <summary>0 between the groups .. 1 in the middle of one; 0 in a glade.</summary>
        public float Group(int seed, float x, float z)
        {
            return Smooth(GroupFrom, GroupTo, Noise(seed, 0, _groupSize, x, z)) * Glade(seed, x, z);
        }

        private float Glade(int seed, float x, float z) => Smooth(_gladeBelow, _gladeBelow + 0.05f, Noise(seed, 1, _gladeSize, x, z));

        /// <summary>The chance that a tree the seed placed stays. share = woods around (0..1), path = 0 on a passage.</summary>
        public float Keep(int seed, float x, float z, float strength, float share, float path)
        {
            float keep = Mathf.Lerp(_betweenGroups, 1f, Smooth(GroupFrom, GroupTo, Noise(seed, 0, _groupSize, x, z)));
            keep *= Glade(seed, x, z) * path * Mathf.Lerp(_atEdge, 1f, Inside(share));
            return Mathf.Lerp(1f, keep, strength);
        }

        /// <summary>Where in the entry's size range a tree is (0..1): like its neighbours, lower at the edge.</summary>
        public float Size(int seed, float x, float z, float own, float share)
        {
            float age = Smooth(0.32f, 0.68f, Noise(seed, 2, _ageSize, x, z));
            return Mathf.Lerp(own, age, _ageShare) * Mathf.Lerp(0.45f, 1f, Inside(share));
        }

        /// <summary>1 on the strip where woods meet open land, 0 away from it on both sides.</summary>
        public static float EdgeBand(float share) => Smooth(0.18f, 0.42f, share) * (1f - Smooth(0.6f, 0.9f, share));

        /// <summary>The same strip, but only as seen from the open land.</summary>
        public static float EdgeOutside(float share) => Smooth(0.03f, 0.35f, share);

        private static float Inside(float share) => Smooth(0.5f, 0.95f, share);

        private static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        private static float Noise(int seed, int which, float size, float x, float z)
        {
            return Mathf.PerlinNoise(x / size + WorldHash.Value(seed, Salt, which, 0, 0) * 4096f, z / size + WorldHash.Value(seed, Salt, which, 0, 1) * 4096f);
        }
    }
}
