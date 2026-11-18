using System.Collections.Generic;
using NAV.World.Biomes;
using ProceduralGrass;
using UnityEngine;

namespace NAV.World.Generation.Grass
{
    /// <summary>
    /// Settings of the GPU grass (2026-11-18 pilot, the developer's "Procedural Grass GPU" pack by
    /// Aletuno): which biomes get it instead of the terrain's detail grass, what it looks like (the
    /// pack's decoration asset = material + compute shaders + colours, and two clump shapes: short
    /// meadow grass and tall patches), how dense and how far it is drawn, and how it moves with
    /// <see cref="NAV.Core.WorldWind"/>. Assigned in WorldGenerationSettings; empty = no GPU grass.
    /// </summary>
    [CreateAssetMenu(menuName = "NAV/World/GPU Grass Profile", fileName = "GpuGrassProfile")]
    public class GpuGrassProfile : ScriptableObject
    {
        [Header("Where")]
        [Tooltip("Biomes drawn with GPU grass; their terrain detail grass is not generated (flowers stay).")]
        [SerializeField] private List<BiomeDefinition> _biomes = new();

        [Header("Look (Procedural Grass pack assets)")]
        [Tooltip("The pack's TerrainDecorationSO: material, compute shaders and ProceduralGrassSettingsSO (colours, blades per point, segments).")]
        [SerializeField] private TerrainDecorationSO _decoration;
        [Tooltip("Ordinary grass.")]
        [SerializeField] private ClumpPorpertiesSO _baseClump;
        [Tooltip("Tall grass blended in where the patch noise is high (islands of tall grass).")]
        [SerializeField] private ClumpPorpertiesSO _tallClump;

        [Header("Density")]
        [Tooltip("Distance (m) between grass points at full density (each point grows the settings' blades per point).")]
        [SerializeField, Range(0.15f, 1f)] private float _spacing = 0.3f;
        [Tooltip("Random offset of the points, 0..1 of the spacing.")]
        [SerializeField, Range(0f, 1f)] private float _jitter = 0.8f;
        [Tooltip("Multiplies the biome's Grass Density (chance per point).")]
        [SerializeField, Range(0f, 4f)] private float _densityScale = 1.6f;

        [Header("Tall grass patches")]
        [Tooltip("Size (m) of the tall-grass noise.")]
        [SerializeField, Min(1f)] private float _tallNoiseScale = 14f;
        [Tooltip("Noise value where tall grass begins and where it is fully tall.")]
        [SerializeField] private Vector2 _tallRange = new(0.55f, 0.8f);

        [Header("Distance")]
        [Tooltip("Grass is drawn up to this distance (m) from the camera.")]
        [SerializeField, Range(20f, 200f)] private float _drawDistance = 90f;
        [Tooltip("Past this distance (m) only every N-th point is drawn.")]
        [SerializeField, Range(10f, 150f)] private float _thinningDistance = 45f;
        [SerializeField, Range(1, 8)] private int _thinningEvery = 2;

        [Header("Wind")]
        [Tooltip("The pack's wind noise texture (grayscale); scrolled along WorldWind.")]
        [SerializeField] private Texture2D _windTexture;
        [Tooltip("World size (m) of one wind texture tile.")]
        [SerializeField, Min(1f)] private float _windTextureScale = 70f;
        [Tooltip("Scroll speed of the gusts at wind strength 1.")]
        [SerializeField, Min(0f)] private float _windScroll = 0.06f;

        [Header("Player")]
        [Tooltip("Grass bends away from the player within this radius (m).")]
        [SerializeField, Min(0f)] private float _playerPushRadius = 0.9f;
        [SerializeField, Range(0f, 3f)] private float _playerPushForce = 1.2f;

        public IReadOnlyList<BiomeDefinition> Biomes => _biomes;
        public TerrainDecorationSO Decoration => _decoration;
        public ClumpPorpertiesSO BaseClump => _baseClump;
        public ClumpPorpertiesSO TallClump => _tallClump;
        public float Spacing => _spacing;
        public float Jitter => _jitter;
        public float DensityScale => _densityScale;
        public float TallNoiseScale => _tallNoiseScale;
        public Vector2 TallRange => _tallRange;
        public float DrawDistance => _drawDistance;
        public float ThinningDistance => _thinningDistance;
        public int ThinningEvery => _thinningEvery;
        public Texture2D WindTexture => _windTexture;
        public float WindTextureScale => _windTextureScale;
        public float WindScroll => _windScroll;
        public float PlayerPushRadius => _playerPushRadius;
        public float PlayerPushForce => _playerPushForce;

        /// <summary>True when everything needed to draw is assigned (else the terrain's own grass is used).</summary>
        public bool IsValid(out string problem)
        {
            problem = null;
            if (_decoration == null) problem = "no Decoration (TerrainDecorationSO)";
            else if (_decoration.proceduralMaterial == null || _decoration.computeShaderInit == null
                     || _decoration.computeShaderUpdate == null || _decoration.computeShaderInitArgs == null)
                problem = "the Decoration is missing its material or compute shaders";
            else if (_decoration.proceduralSettings is not ProceduralGrassSettingsSO) problem = "the Decoration's settings are not ProceduralGrassSettingsSO";
            else if (_baseClump == null) problem = "no Base Clump";
            else if (_biomes.Count == 0) problem = "no biomes";
            return problem == null;
        }
    }
}
