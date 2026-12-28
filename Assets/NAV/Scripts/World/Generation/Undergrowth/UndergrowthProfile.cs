using System;
using System.Collections.Generic;
using NAV.World.Biomes;
using UnityEngine;

namespace NAV.World.Generation.Undergrowth
{
    /// <summary>How thickly a layer grows in one biome.</summary>
    [Serializable]
    public struct UndergrowthBiome
    {
        public BiomeDefinition Biome;
        [Range(0f, 1f)] public float Density;
    }

    /// <summary>One kind of undergrowth (ferns, bushes, young spruces): its meshes and where it grows.</summary>
    [Serializable]
    public class UndergrowthLayer
    {
        public string Name;
        [Tooltip("Variants, picked at random per plant. All use the same materials (one per submesh).")]
        public Mesh[] Meshes = new Mesh[0];
        [Tooltip("The same variants with about half the leaves, wider ones, drawn past the near patches (NAV > Visual > Thin Far Undergrowth). Empty = the near ones.")]
        public Mesh[] FarMeshes = new Mesh[0];
        public Material[] Materials = new Material[0];
        public UndergrowthBiome[] Biomes = new UndergrowthBiome[0];
        [Tooltip("Metres between candidate points; the density is the chance at each.")]
        [Min(0.3f)] public float Spacing = 1.5f;
        public Vector2 Scale = new(0.8f, 1.3f);
        [Tooltip("Size (m) of the clumps it grows in.")]
        [Min(1f)] public float ClumpSize = 16f;
        [Tooltip("World noise (0..1) where a clump begins and where it is at full density. Higher = rarer clumps.")]
        public Vector2 ClumpRange = new(0.45f, 0.65f);
        [Tooltip("Density on the strip where the woods meet open land, whatever the clumps say (bushes along the edge). 0 = as elsewhere.")]
        [Range(0f, 1f)] public float EdgeDensity;
        [Tooltip("Leaves the winding passages through the thickets free.")]
        public bool KeepsPaths = true;
        [Tooltip("How far it leans with the slope: 0 = upright, 1 = square to the ground.")]
        [Range(0f, 1f)] public float FollowSlope = 0.6f;
        [Min(5f)] public float DrawDistance = 45f;
        public bool CastShadows;
        [Tooltip("Low plants: gone once snow lies, like the terrain's own tufts and flowers.")]
        public bool HiddenBySnow;
        [Tooltip("Dies in autumn, back in spring (ferns, herbs, heather).")]
        public bool DiesInAutumn;
    }

    /// <summary>
    /// The plants between the grass and the trees (visual rework stage 1, 2026-12-27). Built by
    /// NAV > Visual > Set Up Undergrowth, assigned in WorldGenerationSettings; empty = none.
    /// Scenery only: not saved, not gathered, walk-through; it doesn't touch world generation.
    /// </summary>
    [CreateAssetMenu(fileName = "UndergrowthProfile", menuName = "NAV/World/Undergrowth Profile")]
    public class UndergrowthProfile : ScriptableObject
    {
        [SerializeField] private List<UndergrowthLayer> _layers = new();
        [Tooltip("Size (m) of the pattern of free passages.")]
        [SerializeField, Min(5f)] private float _pathScale = 38f;
        [Tooltip("Half-width of a passage in the pattern's noise (0.05 = about 2-4 m).")]
        [SerializeField, Range(0f, 0.2f)] private float _pathWidth = 0.035f;

        public List<UndergrowthLayer> Layers => _layers;
        public float PathScale => _pathScale;
        public float PathWidth => _pathWidth;
    }
}
