using System.Collections.Generic;
using NAV.World.Biomes;
using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>The structure of the woods (ForestStructureProfile) applied to the placed nodes, and how much
    /// wood there is around a point.</summary>
    public partial class WorldGenerator
    {
        private const int ShareCells = 8;          // cells of 8 m across a chunk
        private const int ShareReach = 2;          // averaged over this many cells each way (16 m)
        private const int MaxShareGrids = 700;

        /// <summary>Development: worlds are made as before the structure (before/after shots).</summary>
        public static bool IgnoreForestStructure { get; set; }

        private readonly Dictionary<Vector2Int, float[]> _woodsShare = new();
        private readonly Dictionary<GameObject, bool> _isTree = new();

        private ForestStructureProfile Structure => IgnoreForestStructure || _settings == null ? null : _settings.ForestStructure;

        internal bool HasForestStructure => Structure != null;

        /// <summary>The share of woods within ~16 m of a point: 1 deep inside, 0 out on the meadow.</summary>
        internal float WoodsShare(float x, float z)
        {
            ForestStructureProfile structure = Structure;
            if (structure == null)
            {
                return 1f;
            }

            var chunk = new Vector2Int(Mathf.FloorToInt(x / ChunkSize), Mathf.FloorToInt(z / ChunkSize));
            if (!_woodsShare.TryGetValue(chunk, out float[] grid))
            {
                if (_woodsShare.Count >= MaxShareGrids)
                {
                    _woodsShare.Clear();
                }

                _woodsShare[chunk] = grid = BuildWoodsShare(structure, chunk);
            }

            const float step = ChunkSize / ShareCells;
            float gx = Mathf.Clamp((x - chunk.x * ChunkSize) / step, 0f, ShareCells - 0.001f);
            float gz = Mathf.Clamp((z - chunk.y * ChunkSize) / step, 0f, ShareCells - 0.001f);
            int i = (int)gx, j = (int)gz;
            const int row = ShareCells + 1;
            return Mathf.Lerp(
                Mathf.Lerp(grid[j * row + i], grid[j * row + i + 1], gx - i),
                Mathf.Lerp(grid[(j + 1) * row + i], grid[(j + 1) * row + i + 1], gx - i), gz - j);
        }

        private float[] BuildWoodsShare(ForestStructureProfile structure, Vector2Int chunk)
        {
            const float step = ChunkSize / ShareCells;
            const int row = ShareCells + 1;
            const int wide = row + ShareReach * 2;
            var woods = new float[wide * wide];
            for (int j = 0; j < wide; j++)
            {
                for (int i = 0; i < wide; i++)
                {
                    woods[j * wide + i] = structure.IsWoods(_tiles.BiomeAt(chunk.x * ChunkSize + (i - ShareReach) * step, chunk.y * ChunkSize + (j - ShareReach) * step));
                }
            }

            var grid = new float[row * row];
            const float weight = 1f / ((ShareReach * 2 + 1) * (ShareReach * 2 + 1));
            for (int j = 0; j < row; j++)
            {
                for (int i = 0; i < row; i++)
                {
                    float sum = 0f;
                    for (int b = 0; b <= ShareReach * 2; b++)
                    {
                        for (int a = 0; a <= ShareReach * 2; a++)
                        {
                            sum += woods[(j + b) * wide + i + a];
                        }
                    }

                    grid[j * row + i] = sum * weight;
                }
            }

            return grid;
        }

        /// <summary>0 on a passage through the thickets (the same ones the undergrowth keeps free), 1 off it.</summary>
        private float OffPath(float x, float z)
        {
            Undergrowth.UndergrowthProfile undergrowth = _settings.Undergrowth;
            return undergrowth == null ? 1f : Undergrowth.UndergrowthRenderer.OffPath(_seed, undergrowth, x, z);
        }

        /// <summary>Whether the structure leaves a node in place; size is where in its size range it is (0..1).</summary>
        private bool FitsStructure(BiomeDefinition biome, BiomeResourceSpawn spawn, float x, float z, float roll, ref float size)
        {
            ForestStructureProfile structure = Structure;
            if (structure == null)
            {
                return spawn.Pattern == SpawnPattern.Anywhere;
            }

            float strength = structure.StrengthIn(biome);
            switch (spawn.Pattern)
            {
                case SpawnPattern.ForestGroups:
                    size = structure.Size(_seed, x, z, size, WoodsShare(x, z));
                    return roll < structure.Group(_seed, x, z) * OffPath(x, z);
                case SpawnPattern.ForestEdge:
                    return roll < ForestStructureProfile.EdgeOutside(WoodsShare(x, z));
                default:
                    if (strength < 0f || !IsTree(spawn.Prefab))
                    {
                        return true;
                    }

                    float share = WoodsShare(x, z);
                    size = structure.Size(_seed, x, z, size, share);
                    return roll < structure.Keep(_seed, x, z, strength, share, OffPath(x, z));
            }
        }

        private bool IsTree(GameObject prefab)
        {
            if (!_isTree.TryGetValue(prefab, out bool tree))
            {
                var node = prefab.GetComponent<NAV.Gameplay.Items.ResourceNode>();
                tree = node != null && node.Definition != null && node.Definition.RequiredTool == NAV.Gameplay.Items.ToolType.Axe;
                _isTree[prefab] = tree;
            }

            return tree;
        }
    }
}
