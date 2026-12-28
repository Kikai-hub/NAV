using System.Collections.Generic;
using System.Threading.Tasks;
using NAV.World.Biomes;
using NAV.World.Generation.Hybrid;
using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>
    /// The ground of the hybrid world as square Unity Terrains (tiles) around the player - one
    /// Terrain can't hold a 30 km world. A tile's heights, biomes, ground textures and grass are
    /// computed from HybridWorldShape on a worker thread; the main thread then only builds the
    /// TerrainData (one tile per frame). Neighbouring tiles share their edge samples, so there are
    /// no seams. Tiles far behind the player are destroyed.
    ///
    /// The computed samples are kept while a tile exists: HeightAt/BiomeAt answer from them
    /// (grid-exact, like the terrain itself) and fall back to sampling the shape where no tile is
    /// ready yet - so everything placed on the ground agrees with the ground.
    /// Sea level is world Y 0.
    /// </summary>
    internal sealed class TerrainTiles
    {
        public const float TileSize = 512f;
        // A sample every 2 m (the old single terrain had one every 2.5 m).
        private const int HeightResolution = 257;
        private const int GroundResolution = 256;
        // Past this (m) the ground is one baked texture instead of every layer with its normal and mask maps.
        private const float BasemapDistance = 200f;
        private const int BasemapResolution = 512;
        private const int DetailPatchSize = 32;
        private const float CellSize = TileSize / (HeightResolution - 1);
        private const float GroundCellSize = TileSize / GroundResolution;
        // Grass as on the old terrain: up to 6 tufts per ~2 m cell at Grass Density 1, thinned
        // and thickened by a patch noise about 30 m across.
        private const int MaxGrassPerCell = 6;
        private const float GrassReferenceCell = 1000f / 512f;
        private const float GrassPatchScale = 32f;
        private const int DetailSalt = 301;
        // Biome borders blend over ±4 ground cells (±8 m) - see ComputeGround.
        private const int BorderBlendCells = 4;
        private const int MaxAppliesPerFrame = 1;
        private const int MaxRemovalsPerFrame = 1;

        private sealed class Tile
        {
            public Task<TileData> Job;
            public TileData Data;
            public Terrain Terrain;
            public bool Failed;
            // Detail plants cleared under buildings (NAV.Core.GrassBlockers): the version applied and the cells cleared.
            public int MaskVersion = -1;
            public RectInt Masked;
        }

        private sealed class TileData
        {
            public float[,] Heights01;
            public float[] Heights;
            public BiomeDefinition[] Biomes;
            public TerrainLayer[] Layers;
            public float[,,] Alphamap;
            public int[][,] Details;
            // Per ground cell, 0..1: how much bare rock the slope shows (v15 cliffs).
            public float[] Rock;
            // Per ground cell, 0..1: GPU grass density (biomes drawn by GpuGrassRenderer instead of
            // detail grass); null when the tile has none.
            public float[] GpuGrass;
            // Per ground cell, 0..1: how much of the area around is a GPU-grass biome - the grass
            // thins out towards a border instead of stopping at it.
            public float[] GpuGrassShare;
        }

        private readonly HybridWorldShape _shape;
        // Biomes whose grass GpuGrassRenderer draws (read-only, also read on worker threads).
        private readonly ISet<BiomeDefinition> _gpuGrassBiomes;
        private readonly int _seed;
        private readonly Terrain _template;
        private readonly TerrainData _baseData;
        private readonly Transform _parent;
        private readonly DetailPrototype[] _detailPrototypes;
        private readonly bool[] _isFlower;
        private readonly int _grassKinds;
        private readonly int _flowerKinds;
        private readonly float _detailDistance;
        private readonly NoiseField _grassPatch;
        // One noise per ground of a biome (main + variants), compared per texel - see AddGround.
        private readonly NoiseField[] _variantNoise;
        private readonly float _worldReach;
        private readonly Dictionary<Vector2Int, Tile> _tiles = new();
        private readonly List<Vector2Int> _remove = new();

        public TerrainTiles(HybridWorldShape shape, int seed, Terrain template, TerrainData baseData, Transform parent,
            DetailPrototype[] detailPrototypes, bool[] isFlower, float detailDistance, ISet<BiomeDefinition> gpuGrassBiomes = null)
        {
            _gpuGrassBiomes = gpuGrassBiomes != null && gpuGrassBiomes.Count > 0 ? gpuGrassBiomes : null;
            _shape = shape;
            _seed = seed;
            _template = template;
            _baseData = baseData;
            _parent = parent;
            _detailPrototypes = detailPrototypes;
            _isFlower = isFlower;
            foreach (bool flower in isFlower)
            {
                if (flower)
                {
                    _flowerKinds++;
                }
                else
                {
                    _grassKinds++;
                }
            }

            _detailDistance = detailDistance;
            _grassPatch = new NoiseField(new NoiseLayer(GrassPatchScale, 1), seed, DetailSalt);
            _variantNoise = new NoiseField[MaxGroundVariants + 1];
            for (int k = 0; k < _variantNoise.Length; k++)
            {
                _variantNoise[k] = new NoiseField(new NoiseLayer(VariantNoiseScale, 3), seed, VariantSalt + k);
            }
            BaseY = shape.MinHeight;
            HeightRange = shape.MaxHeight - shape.MinHeight;
            // Nothing but deep sea floor past the rim - no tiles there.
            _worldReach = shape.Radius + TileSize;
        }

        /// <summary>World Y of the tiles' lowest possible ground.</summary>
        public float BaseY { get; }
        public float HeightRange { get; }
        public int TileCount => _tiles.Count;
        public int PendingCount
        {
            get
            {
                int pending = 0;
                foreach (Tile tile in _tiles.Values)
                {
                    if (tile.Terrain == null && !tile.Failed)
                    {
                        pending++;
                    }
                }

                return pending;
            }
        }

        /// <summary>Starts the tiles within radius of centre that don't exist yet and marks those
        /// beyond radius + a tile for removal (Update removes them a few per frame).</summary>
        public void Request(Vector3 centre, float radius)
        {
            Vector2Int here = KeyAt(centre.x, centre.z);
            int reach = Mathf.CeilToInt(radius / TileSize) + 1;
            for (int dz = -reach; dz <= reach; dz++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    var key = new Vector2Int(here.x + dx, here.y + dz);
                    if (!_tiles.ContainsKey(key) && IsInWorld(key) && DistanceTo(key, centre) <= radius)
                    {
                        Start(key);
                    }
                }
            }

            _remove.Clear();
            foreach (Vector2Int key in _tiles.Keys)
            {
                if (DistanceTo(key, centre) > radius + TileSize)
                {
                    _remove.Add(key);
                }
            }
        }

        /// <summary>Requests the tiles around centre and waits until all of them stand - for the
        /// start of a world and teleports.</summary>
        public void CompleteAround(Vector3 centre, float radius)
        {
            Request(centre, radius);
            foreach (KeyValuePair<Vector2Int, Tile> pair in _tiles)
            {
                if (DistanceTo(pair.Key, centre) <= radius)
                {
                    Apply(pair.Key, pair.Value, true);
                }
            }

            RemoveAll();
        }

        /// <summary>Builds finished tiles and removes far ones, a few per frame.</summary>
        public void Update()
        {
            int applied = 0;
            foreach (KeyValuePair<Vector2Int, Tile> pair in _tiles)
            {
                if (applied >= MaxAppliesPerFrame)
                {
                    break;
                }

                if (pair.Value.Terrain == null && !pair.Value.Failed && pair.Value.Job.IsCompleted)
                {
                    Apply(pair.Key, pair.Value, false);
                    applied++;
                }
            }

            for (int i = 0; i < MaxRemovalsPerFrame && _remove.Count > 0; i++)
            {
                Remove(_remove[_remove.Count - 1]);
                _remove.RemoveAt(_remove.Count - 1);
            }

            MaskDetailsUnderBuildings();
        }

        // ---- no terrain plants through floors (developer, 2026-12-19) ----

        // A detail cell is 2 m and its plants stand anywhere in it, so every cell a building piece touches is cleared.
        private const float BlockerMargin = 0.3f;

        private readonly List<Bounds> _blockerBounds = new();
        private int _blockerBoundsVersion = -1;

        /// <summary>One tile a frame whose buildings changed: its detail cells under them are emptied, the ones freed
        /// by a demolished piece get their plants back.</summary>
        private void MaskDetailsUnderBuildings()
        {
            int version = NAV.Core.GrassBlockers.Version;
            foreach (KeyValuePair<Vector2Int, Tile> pair in _tiles)
            {
                Tile tile = pair.Value;
                if (tile.Terrain == null || tile.Data == null || tile.MaskVersion == version)
                {
                    continue;
                }

                if (_blockerBoundsVersion != version)
                {
                    CollectBlockerBounds();
                    _blockerBoundsVersion = version;
                }

                ApplyMask(pair.Key, tile);
                tile.MaskVersion = version;
                return;
            }
        }

        private void CollectBlockerBounds()
        {
            _blockerBounds.Clear();
            foreach (Transform blocker in NAV.Core.GrassBlockers.All)
            {
                if (blocker == null)
                {
                    continue;
                }

                bool any = false;
                Bounds bounds = default;
                foreach (Collider collider in blocker.GetComponentsInChildren<Collider>())
                {
                    if (collider.isTrigger || !collider.enabled)
                    {
                        continue;
                    }

                    if (!any)
                    {
                        bounds = collider.bounds;
                        any = true;
                    }
                    else
                    {
                        bounds.Encapsulate(collider.bounds);
                    }
                }

                if (any)
                {
                    _blockerBounds.Add(bounds);
                }
            }
        }

        private void ApplyMask(Vector2Int key, Tile tile)
        {
            int[][,] details = tile.Data.Details;
            if (details == null || tile.Terrain.terrainData.detailPrototypes.Length == 0)
            {
                return;
            }

            // The cells under each piece in this tile.
            var cells = new List<RectInt>();
            float originX = key.x * TileSize, originZ = key.y * TileSize;
            foreach (Bounds bounds in _blockerBounds)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((bounds.min.x - BlockerMargin - originX) / GroundCellSize));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((bounds.min.z - BlockerMargin - originZ) / GroundCellSize));
                int x1 = Mathf.Min(GroundResolution - 1, Mathf.FloorToInt((bounds.max.x + BlockerMargin - originX) / GroundCellSize));
                int z1 = Mathf.Min(GroundResolution - 1, Mathf.FloorToInt((bounds.max.z + BlockerMargin - originZ) / GroundCellSize));
                if (x1 >= x0 && z1 >= z0)
                {
                    cells.Add(new RectInt(x0, z0, x1 - x0 + 1, z1 - z0 + 1));
                }
            }

            RectInt now = default;
            foreach (RectInt cell in cells)
            {
                now = Union(now, cell);
            }

            // Rewrite what was masked before and what is now from the generated plants, then empty the covered cells.
            RectInt dirty = Union(tile.Masked, now);
            tile.Masked = now;
            if (dirty.width <= 0 || dirty.height <= 0)
            {
                return;
            }

            for (int layer = 0; layer < details.Length; layer++)
            {
                if (details[layer] == null)
                {
                    continue;
                }

                var patch = new int[dirty.height, dirty.width];
                for (int z = 0; z < dirty.height; z++)
                {
                    for (int x = 0; x < dirty.width; x++)
                    {
                        patch[z, x] = details[layer][dirty.y + z, dirty.x + x];
                    }
                }

                foreach (RectInt cell in cells)
                {
                    for (int z = cell.yMin; z < cell.yMax; z++)
                    {
                        for (int x = cell.xMin; x < cell.xMax; x++)
                        {
                            patch[z - dirty.y, x - dirty.x] = 0;
                        }
                    }
                }

                tile.Terrain.terrainData.SetDetailLayer(dirty.x, dirty.y, layer, patch);
            }
        }

        private static RectInt Union(RectInt a, RectInt b)
        {
            if (a.width <= 0 || a.height <= 0)
            {
                return b;
            }

            if (b.width <= 0 || b.height <= 0)
            {
                return a;
            }

            int x0 = Mathf.Min(a.xMin, b.xMin), z0 = Mathf.Min(a.yMin, b.yMin);
            return new RectInt(x0, z0, Mathf.Max(a.xMax, b.xMax) - x0, Mathf.Max(a.yMax, b.yMax) - z0);
        }

        public void Clear()
        {
            foreach (Tile tile in _tiles.Values)
            {
                DestroyTile(tile);
            }

            _tiles.Clear();
            _remove.Clear();
        }

        /// <summary>Ground height (world Y) at a point - from the tile's samples when computed,
        /// else straight from the shape (the same grid, interpolated the same way).</summary>
        public float HeightAt(float x, float z)
        {
            Vector2Int key = KeyAt(x, z);
            float gx = (x - key.x * TileSize) / CellSize;
            float gz = (z - key.y * TileSize) / CellSize;
            int ix = Mathf.Clamp(Mathf.FloorToInt(gx), 0, HeightResolution - 2);
            int iz = Mathf.Clamp(Mathf.FloorToInt(gz), 0, HeightResolution - 2);
            float tx = gx - ix;
            float tz = gz - iz;

            float h00, h10, h01, h11;
            TileData data = DataAt(key);
            if (data != null)
            {
                h00 = data.Heights[iz * HeightResolution + ix];
                h10 = data.Heights[iz * HeightResolution + ix + 1];
                h01 = data.Heights[(iz + 1) * HeightResolution + ix];
                h11 = data.Heights[(iz + 1) * HeightResolution + ix + 1];
            }
            else
            {
                float x0 = key.x * TileSize + ix * CellSize;
                float z0 = key.y * TileSize + iz * CellSize;
                h00 = _shape.Sample(x0, z0).Height;
                h10 = _shape.Sample(x0 + CellSize, z0).Height;
                h01 = _shape.Sample(x0, z0 + CellSize).Height;
                h11 = _shape.Sample(x0 + CellSize, z0 + CellSize).Height;
            }

            // Same split of the cell into two triangles as Unity's terrain mesh.
            float height = tx + tz <= 1f
                ? h00 + (h10 - h00) * tx + (h01 - h00) * tz
                : h11 + (h01 - h11) * (1f - tx) + (h10 - h11) * (1f - tz);
            return Mathf.Max(height, BaseY);
        }

        /// <summary>GPU grass density (0..1) of the ground cell at a point; -1 while the tile isn't
        /// computed yet (ask again later), 0 where there is none.</summary>
        public float GpuGrassAt(float x, float z)
        {
            Vector2Int key = KeyAt(x, z);
            TileData data = DataAt(key);
            if (data == null)
            {
                return -1f;
            }

            if (data.GpuGrass == null)
            {
                return 0f;
            }

            int ix = Mathf.Clamp(Mathf.FloorToInt((x - key.x * TileSize) / GroundCellSize), 0, GroundResolution - 1);
            int iz = Mathf.Clamp(Mathf.FloorToInt((z - key.y * TileSize) / GroundCellSize), 0, GroundResolution - 1);
            return data.GpuGrass[iz * GroundResolution + ix];
        }

        /// <summary>The ground texture's colour at a point (2026-12-15, GPU grass takes the colour of
        /// the ground it grows on): the tile's layer weights there (bilinear between ground cells)
        /// times each layer's colour from colourOf. False while the tile isn't computed or has no layers.</summary>
        public bool GroundColorAt(float x, float z, System.Func<TerrainLayer, Color> colourOf, out Color colour)
        {
            colour = default;
            Vector2Int key = KeyAt(x, z);
            TileData data = DataAt(key);
            if (data == null || data.Alphamap == null || data.Layers == null || data.Layers.Length == 0)
            {
                return false;
            }

            // Alphamap texels span the tile edge to edge (texel i at i / (res - 1) of the tile).
            float gx = Mathf.Clamp((x - key.x * TileSize) / TileSize * (GroundResolution - 1), 0f, GroundResolution - 1);
            float gz = Mathf.Clamp((z - key.y * TileSize) / TileSize * (GroundResolution - 1), 0f, GroundResolution - 1);
            int ix = Mathf.Min((int)gx, GroundResolution - 2);
            int iz = Mathf.Min((int)gz, GroundResolution - 2);
            float tx = gx - ix;
            float tz = gz - iz;
            float total = 0f;
            for (int l = 0; l < data.Layers.Length; l++)
            {
                float w = Mathf.Lerp(
                    Mathf.Lerp(data.Alphamap[iz, ix, l], data.Alphamap[iz, ix + 1, l], tx),
                    Mathf.Lerp(data.Alphamap[iz + 1, ix, l], data.Alphamap[iz + 1, ix + 1, l], tx), tz);
                if (w <= 0.001f || data.Layers[l] is null)
                {
                    continue;
                }

                colour += colourOf(data.Layers[l]) * w;
                total += w;
            }

            if (total <= 0f)
            {
                return false;
            }

            colour /= total;
            colour.a = 1f;
            return true;
        }

        /// <summary>The tile's ground layers at a point and their weights (bilinear between ground
        /// cells), appended to the lists; false while the tile isn't computed or has no layers.</summary>
        public bool LayerWeightsAt(float x, float z, List<TerrainLayer> layers, List<float> weights)
        {
            Vector2Int key = KeyAt(x, z);
            TileData data = DataAt(key);
            if (data == null || data.Alphamap == null || data.Layers == null || data.Layers.Length == 0)
            {
                return false;
            }

            float gx = Mathf.Clamp((x - key.x * TileSize) / TileSize * (GroundResolution - 1), 0f, GroundResolution - 1);
            float gz = Mathf.Clamp((z - key.y * TileSize) / TileSize * (GroundResolution - 1), 0f, GroundResolution - 1);
            int ix = Mathf.Min((int)gx, GroundResolution - 2);
            int iz = Mathf.Min((int)gz, GroundResolution - 2);
            float tx = gx - ix;
            float tz = gz - iz;
            bool any = false;
            for (int l = 0; l < data.Layers.Length; l++)
            {
                float w = Mathf.Lerp(
                    Mathf.Lerp(data.Alphamap[iz, ix, l], data.Alphamap[iz, ix + 1, l], tx),
                    Mathf.Lerp(data.Alphamap[iz + 1, ix, l], data.Alphamap[iz + 1, ix + 1, l], tx), tz);
                if (w > 0.001f && !(data.Layers[l] is null))
                {
                    layers.Add(data.Layers[l]);
                    weights.Add(w);
                    any = true;
                }
            }

            return any;
        }

        /// <summary>The biome at a point: the nearest sample of its tile, else the shape's.</summary>
        public BiomeDefinition BiomeAt(float x, float z)
        {
            Vector2Int key = KeyAt(x, z);
            TileData data = DataAt(key);
            if (data == null)
            {
                return _shape.Sample(x, z).Biome;
            }

            int ix = Mathf.Clamp(Mathf.RoundToInt((x - key.x * TileSize) / CellSize), 0, HeightResolution - 1);
            int iz = Mathf.Clamp(Mathf.RoundToInt((z - key.y * TileSize) / CellSize), 0, HeightResolution - 1);
            return data.Biomes[iz * HeightResolution + ix];
        }

        private static Vector2Int KeyAt(float x, float z) => new(Mathf.FloorToInt(x / TileSize), Mathf.FloorToInt(z / TileSize));

        private static float DistanceTo(Vector2Int key, Vector3 point)
        {
            float dx = (key.x + 0.5f) * TileSize - point.x;
            float dz = (key.y + 0.5f) * TileSize - point.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private bool IsInWorld(Vector2Int key) => DistanceTo(key, Vector3.zero) <= _worldReach;

        private TileData DataAt(Vector2Int key)
        {
            if (!_tiles.TryGetValue(key, out Tile tile) || tile.Failed)
            {
                return null;
            }

            if (tile.Data == null && tile.Job.IsCompleted)
            {
                Collect(key, tile);
            }

            return tile.Data;
        }

        private void Start(Vector2Int key)
        {
            _tiles[key] = new Tile { Job = Task.Run(() => Compute(key)) };
        }

        // Takes a finished job's result (or reports its failure once).
        private void Collect(Vector2Int key, Tile tile)
        {
            if (tile.Job.IsFaulted || tile.Job.IsCanceled)
            {
                tile.Failed = true;
                Debug.LogError($"{nameof(TerrainTiles)}: tile {key} failed to generate - the ground there falls back to sampling.");
                if (tile.Job.Exception != null)
                {
                    Debug.LogException(tile.Job.Exception);
                }

                return;
            }

            tile.Data = tile.Job.Result;
        }

        private void Apply(Vector2Int key, Tile tile, bool wait)
        {
            if (tile.Terrain != null || tile.Failed)
            {
                return;
            }

            if (wait)
            {
                // Faults are reported by Collect.
                ((System.IAsyncResult)tile.Job).AsyncWaitHandle.WaitOne();
            }

            if (tile.Data == null)
            {
                Collect(key, tile);
                if (tile.Data == null)
                {
                    return;
                }
            }

            tile.Terrain = BuildTerrain(key, tile.Data);
        }

        private void Remove(Vector2Int key)
        {
            if (_tiles.TryGetValue(key, out Tile tile))
            {
                DestroyTile(tile);
                _tiles.Remove(key);
            }
        }

        private void RemoveAll()
        {
            foreach (Vector2Int key in _remove)
            {
                Remove(key);
            }

            _remove.Clear();
        }

        private static void DestroyTile(Tile tile)
        {
            // A job still running just finishes into nothing.
            if (tile.Terrain == null)
            {
                return;
            }

            TerrainData data = tile.Terrain.terrainData;
            if (Application.isPlaying)
            {
                Object.Destroy(tile.Terrain.gameObject);
                Object.Destroy(data);
            }
            else
            {
                Object.DestroyImmediate(tile.Terrain.gameObject);
                Object.DestroyImmediate(data);
            }
        }

        // Worker thread: no engine calls in here.
        private TileData Compute(Vector2Int key)
        {
            float originX = key.x * TileSize;
            float originZ = key.y * TileSize;
            const int n = HeightResolution;
            var data = new TileData
            {
                Heights01 = new float[n, n],
                Heights = new float[n * n],
                Biomes = new BiomeDefinition[n * n],
            };

            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    WorldPoint point = _shape.Sample(originX + x * CellSize, originZ + z * CellSize);
                    int i = z * n + x;
                    data.Heights[i] = point.Height;
                    data.Heights01[z, x] = Mathf.Clamp01((point.Height - BaseY) / HeightRange);
                    data.Biomes[i] = point.Biome;
                }
            }

            ComputeGround(data, originX, originZ);
            ComputeDetails(data, key, originX, originZ);
            return data;
        }

        // The biome's ground layer per cell, blended with the neighbouring biomes' over the borders
        // (BorderBlendCells), only the layers this tile uses; steep cells blend into the cliff layer
        // (bare rock on any biome's slopes, v15). Heights and biomes are not touched.
        private void ComputeGround(TileData data, float originX, float originZ)
        {
            const int g = GroundResolution;
            var layers = new List<TerrainLayer>();
            var cellLayer = new int[g * g];
            TerrainLayer cliff = _shape.Settings.CliffLayer;
            Vector2 cliffSlope = _shape.Settings.CliffSlope;
            int cliffIndex = -1;
            if (!(cliff is null))
            {
                // tan of the slope angles, compared with rise / run - no trig per cell.
                float from = Mathf.Tan(Mathf.Clamp(cliffSlope.x, 1f, 89f) * Mathf.Deg2Rad);
                float to = Mathf.Tan(Mathf.Clamp(Mathf.Max(cliffSlope.y, cliffSlope.x + 1f), 1f, 89f) * Mathf.Deg2Rad);
                data.Rock = new float[g * g];
                bool any = false;
                for (int z = 0; z < g; z++)
                {
                    for (int x = 0; x < g; x++)
                    {
                        int i = z * HeightResolution + x;
                        float dx = (data.Heights[i + 1] - data.Heights[i]) / CellSize;
                        float dz = (data.Heights[i + HeightResolution] - data.Heights[i]) / CellSize;
                        float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, Mathf.Sqrt(dx * dx + dz * dz)));
                        data.Rock[z * g + x] = rock;
                        any |= rock > 0f;
                    }
                }

                if (any)
                {
                    layers.Add(cliff);
                    cliffIndex = 0;
                }
                else
                {
                    data.Rock = null;
                }
            }
            // The biome of every cell plus a margin of BorderBlendCells around the tile (from the
            // shape there), so the blend below runs across tile edges without seams.
            const int r = BorderBlendCells;
            const int e = g + 2 * r;
            var extLayer = new int[e * e];
            // Main layer index -> the biome's other grounds (2026-12-15, mixed in below).
            var variantsOf = new Dictionary<int, IReadOnlyList<TerrainLayer>>();
            float[] extGpu = _gpuGrassBiomes != null ? new float[e * e] : null;
            for (int ez = 0; ez < e; ez++)
            {
                for (int ex = 0; ex < e; ex++)
                {
                    int x = ex - r;
                    int z = ez - r;
                    BiomeDefinition biome = x >= 0 && x < g && z >= 0 && z < g
                        ? data.Biomes[z * HeightResolution + x]
                        : _shape.Sample(originX + x * CellSize, originZ + z * CellSize).Biome;
                    int index = LayerIndex(layers, biome is null ? null : biome.TerrainLayer);
                    extLayer[ez * e + ex] = index;
                    if (index >= 0 && !(biome is null) && biome.GroundVariants.Count > 0 && !variantsOf.ContainsKey(index))
                    {
                        variantsOf[index] = biome.GroundVariants;
                    }
                    if (x >= 0 && x < g && z >= 0 && z < g)
                    {
                        cellLayer[z * g + x] = index;
                    }

                    if (extGpu != null && !(biome is null) && _gpuGrassBiomes.Contains(biome))
                    {
                        extGpu[ez * e + ex] = 1f;
                    }
                }
            }

            if (extGpu != null)
            {
                data.GpuGrassShare = BlurMargin(extGpu, g, r);
            }

            if (layers.Count == 0)
            {
                data.Layers = layers.ToArray();
                return;
            }

            int mainCount = layers.Count;

            // Biome borders blend over ~2*r cells (2026-11-18, developer's "мягкие границы лес ↔
            // равнина" - the forest's brown floor used to stop dead at the meadow): each layer's
            // share of the cells around, a box blur of the one-layer-per-cell map.
            var shares = new float[mainCount][];
            var indicator = new float[e * e];
            for (int l = 0; l < mainCount; l++)
            {
                if (l == cliffIndex && !System.Array.Exists(extLayer, i => i == cliffIndex))
                {
                    continue; // the cliff layer only comes from slopes here
                }

                for (int i = 0; i < indicator.Length; i++)
                {
                    indicator[i] = extLayer[i] == l ? 1f : 0f;
                }

                shares[l] = BlurMargin(indicator, g, r);
            }

            // Each main layer's variants (its own index first), added to the tile's layers.
            var split = new int[mainCount][];
            foreach (KeyValuePair<int, IReadOnlyList<TerrainLayer>> pair in variantsOf)
            {
                var indices = new List<int> { pair.Key };
                foreach (TerrainLayer variant in pair.Value)
                {
                    if (!(variant is null) && indices.Count < MaxGroundVariants + 1)
                    {
                        indices.Add(LayerIndex(layers, variant));
                    }
                }

                if (indices.Count > 1)
                {
                    split[pair.Key] = indices.ToArray();
                }
            }

            var alphamap = new float[g, g, layers.Count];
            var weights = new float[MaxGroundVariants + 1];
            for (int z = 0; z < g; z++)
            {
                for (int x = 0; x < g; x++)
                {
                    int cell = z * g + x;
                    float rock = data.Rock != null ? data.Rock[cell] : 0f;
                    int own = Mathf.Max(0, cellLayer[cell]);
                    if (own == cliffIndex)
                    {
                        rock = 1f;
                    }

                    float total = 0f;
                    for (int l = 0; l < mainCount; l++)
                    {
                        total += shares[l] != null ? shares[l][cell] : 0f;
                    }

                    // World position of this alphamap texel (texels span the tile edge to edge, so
                    // neighbouring tiles get the same variant mix on their shared edge).
                    float wx = originX + x * (TileSize / (g - 1));
                    float wz = originZ + z * (TileSize / (g - 1));
                    if (total <= 0f)
                    {
                        AddGround(alphamap, z, x, own, 1f - rock, split, weights, wx, wz);
                    }
                    else
                    {
                        for (int l = 0; l < mainCount; l++)
                        {
                            if (shares[l] != null && shares[l][cell] > 0f)
                            {
                                AddGround(alphamap, z, x, l, shares[l][cell] / total * (1f - rock), split, weights, wx, wz);
                            }
                        }
                    }

                    if (cliffIndex >= 0)
                    {
                        alphamap[z, x, cliffIndex] += rock;
                    }
                }
            }

            DropUnusedLayers(data, layers, alphamap);
        }

        // Up to this many other grounds per biome (each extra layer in a tile is terrain shading).
        private const int MaxGroundVariants = 3;
        // Variant patches: noise about this many metres across; the higher the sharpness, the
        // shorter the soft transition between two grounds.
        private const float VariantNoiseScale = 30f;
        // Perlin values sit near 0.5 (spread ~0.1), so a low sharpness averaged all grounds into one
        // even mix - 45 gives distinct patches with a soft edge of a few metres.
        private const float VariantSharpness = 45f;
        // The main ground keeps a little more of the area than each variant.
        private const float MainGroundBias = 0.05f;
        private const int VariantSalt = 401;

        /// <summary>Adds amount of a main layer to a texel - split between the layer and its biome's
        /// variants by world noise (a soft "winner takes most" of one noise field per ground).</summary>
        private void AddGround(float[,,] alphamap, int z, int x, int main, float amount, int[][] split, float[] weights, float wx, float wz)
        {
            int[] indices = split[main];
            if (indices == null)
            {
                alphamap[z, x, main] += amount;
                return;
            }

            float best = float.MinValue;
            for (int k = 0; k < indices.Length; k++)
            {
                weights[k] = _variantNoise[k].Sample(wx, wz) + (k == 0 ? MainGroundBias : 0f);
                best = Mathf.Max(best, weights[k]);
            }

            float sum = 0f;
            for (int k = 0; k < indices.Length; k++)
            {
                weights[k] = Mathf.Exp((weights[k] - best) * VariantSharpness);
                sum += weights[k];
            }

            for (int k = 0; k < indices.Length; k++)
            {
                alphamap[z, x, indices[k]] += amount * weights[k] / sum;
            }
        }

        /// <summary>Keeps only the layers a tile really shows (a variant whose patches miss the tile
        /// would still cost a shading pass); the few hundredths dropped go to the rest of the texel.</summary>
        private static void DropUnusedLayers(TileData data, List<TerrainLayer> layers, float[,,] alphamap)
        {
            const int g = GroundResolution;
            const float minUse = 0.02f;
            var keep = new List<int>();
            for (int l = 0; l < layers.Count; l++)
            {
                float most = 0f;
                for (int z = 0; z < g && most < minUse; z++)
                {
                    for (int x = 0; x < g; x++)
                    {
                        if (alphamap[z, x, l] > most)
                        {
                            most = alphamap[z, x, l];
                            if (most >= minUse) break;
                        }
                    }
                }

                if (most >= minUse)
                {
                    keep.Add(l);
                }
            }

            if (keep.Count == layers.Count || keep.Count == 0)
            {
                data.Layers = layers.ToArray();
                data.Alphamap = alphamap;
                return;
            }

            data.Layers = new TerrainLayer[keep.Count];
            data.Alphamap = new float[g, g, keep.Count];
            for (int k = 0; k < keep.Count; k++)
            {
                data.Layers[k] = layers[keep[k]];
            }

            for (int z = 0; z < g; z++)
            {
                for (int x = 0; x < g; x++)
                {
                    float sum = 0f;
                    for (int k = 0; k < keep.Count; k++)
                    {
                        sum += alphamap[z, x, keep[k]];
                    }

                    if (sum <= 0f)
                    {
                        data.Alphamap[z, x, 0] = 1f;
                        continue;
                    }

                    for (int k = 0; k < keep.Count; k++)
                    {
                        data.Alphamap[z, x, k] = alphamap[z, x, keep[k]] / sum;
                    }
                }
            }
        }

        private static int LayerIndex(List<TerrainLayer> layers, TerrainLayer layer)
        {
            if (layer is null)
            {
                return -1;
            }

            for (int l = 0; l < layers.Count; l++)
            {
                if (ReferenceEquals(layers[l], layer))
                {
                    return l;
                }
            }

            layers.Add(layer);
            return layers.Count - 1;
        }

        /// <summary>Box blur (2r+1 cells each way, two separable passes with running sums) of a
        /// (g+2r)² map with a margin of r around the tile, returning the tile's g² cells.</summary>
        private static float[] BlurMargin(float[] ext, int g, int r)
        {
            int e = g + 2 * r;
            float window = 2 * r + 1;
            var rows = new float[e * g]; // horizontal pass: every margin row, the tile's columns
            for (int z = 0; z < e; z++)
            {
                float sum = 0f;
                for (int x = 0; x < window; x++)
                {
                    sum += ext[z * e + x];
                }

                for (int x = 0; x < g; x++)
                {
                    rows[z * g + x] = sum / window;
                    if (x + 1 < g)
                    {
                        sum += ext[z * e + x + 2 * r + 1] - ext[z * e + x];
                    }
                }
            }

            var result = new float[g * g];
            for (int x = 0; x < g; x++)
            {
                float sum = 0f;
                for (int z = 0; z < window; z++)
                {
                    sum += rows[z * g + x];
                }

                for (int z = 0; z < g; z++)
                {
                    result[z * g + x] = sum / window;
                    if (z + 1 < g)
                    {
                        sum += rows[(z + 2 * r + 1) * g + x] - rows[z * g + x];
                    }
                }
            }

            return result;
        }

        private void ComputeDetails(TileData data, Vector2Int key, float originX, float originZ)
        {
            int kinds = _detailPrototypes.Length;
            data.Details = new int[kinds][,];
            if (kinds == 0)
            {
                return;
            }

            const int g = GroundResolution;
            float cellArea = GroundCellSize * GroundCellSize / (GrassReferenceCell * GrassReferenceCell);
            for (int z = 0; z < g; z++)
            {
                for (int x = 0; x < g; x++)
                {
                    int i = z * HeightResolution + x;
                    BiomeDefinition biome = data.Biomes[i];
                    if (biome is null || data.Heights[i] <= 0.1f)
                    {
                        continue;
                    }

                    // Global cell numbers: the same cell gets the same grass from any tile build.
                    int cellX = key.x * g + x;
                    int cellZ = key.y * g + z;
                    // Bare rock on steep slopes grows next to nothing.
                    float bare = data.Rock != null ? data.Rock[z * g + x] : 0f;
                    if (bare >= 0.95f)
                    {
                        continue;
                    }

                    if (_gpuGrassBiomes != null && biome.GrassDensity > 0f && _gpuGrassBiomes.Contains(biome))
                    {
                        // Drawn by GpuGrassRenderer: only the density is kept (same patchiness).
                        // 2026-12-15: thinnest patches 0.65 (was 0.35 - the meadow looked sparse).
                        float gpuPatch = Mathf.Lerp(0.65f, 1.35f,_grassPatch.Sample(originX + x * GroundCellSize, originZ + z * GroundCellSize));
                        data.GpuGrass ??= new float[g * g];
                        // Thinner towards the border with a non-GPU biome (the forest floor).
                        float share = data.GpuGrassShare != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, data.GpuGrassShare[z * g + x])) : 1f;
                        data.GpuGrass[z * g + x] = Mathf.Clamp01(biome.GrassDensity * gpuPatch * (1f - bare) * share);
                    }
                    else if (_grassKinds > 0 && biome.GrassDensity > 0f)
                    {
                        float patch = Mathf.Lerp(0.35f, 1.35f, _grassPatch.Sample(originX + x * GroundCellSize, originZ + z * GroundCellSize));
                        float tufts = biome.GrassDensity * patch * MaxGrassPerCell * cellArea * (1f - bare);
                        int count = Mathf.FloorToInt(tufts) + (WorldHash.Value(_seed, DetailSalt, cellX, cellZ, 0) < tufts - Mathf.Floor(tufts) ? 1 : 0);
                        if (count > 0)
                        {
                            int kind = PrototypeOfKind(false, (int)(WorldHash.Value(_seed, DetailSalt, cellX, cellZ, 1) * _grassKinds));
                            Layer(data, kind)[z, x] = Mathf.Min(count, 16);
                        }
                    }

                    if (_flowerKinds > 0 && bare < 0.3f && WorldHash.Value(_seed, DetailSalt, cellX, cellZ, 2) < biome.FlowerDensity * cellArea)
                    {
                        int kind = PrototypeOfKind(true, (int)(WorldHash.Value(_seed, DetailSalt, cellX, cellZ, 3) * _flowerKinds));
                        Layer(data, kind)[z, x] = 1;
                    }
                }
            }
        }

        private static int[,] Layer(TileData data, int kind)
        {
            return data.Details[kind] ??= new int[GroundResolution, GroundResolution];
        }

        // The n-th grass (or flower) prototype's index in the shared prototype array.
        private int PrototypeOfKind(bool flower, int n)
        {
            for (int i = 0; i < _isFlower.Length; i++)
            {
                if (_isFlower[i] == flower && n-- == 0)
                {
                    return i;
                }
            }

            return 0;
        }

        // Main thread: the TerrainData and its GameObject, settings copied from the template.
        private Terrain BuildTerrain(Vector2Int key, TileData tile)
        {
            // Cloned from an editor-made asset: new TerrainData() draws grass as white quads in
            // player builds (fine in the editor).
            TerrainData data = UnityEngine.Object.Instantiate(_baseData);
            data.heightmapResolution = HeightResolution;
            data.baseMapResolution = BasemapResolution;
            data.size = new Vector3(TileSize, HeightRange, TileSize);
            data.SetHeights(0, 0, tile.Heights01);

            if (tile.Layers.Length > 0)
            {
                data.alphamapResolution = GroundResolution;
                data.terrainLayers = tile.Layers;
                data.SetAlphamaps(0, 0, tile.Alphamap);
            }

            if (_detailPrototypes.Length > 0)
            {
                data.SetDetailResolution(GroundResolution, DetailPatchSize);
                // The layers hold instance counts per cell, not 0-255 coverage.
                data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                data.detailPrototypes = _detailPrototypes;
                data.wavingGrassTint = Color.white;
                data.wavingGrassStrength = 0.35f;
                data.wavingGrassAmount = 0.4f;
                data.wavingGrassSpeed = 0.4f;
                for (int i = 0; i < tile.Details.Length; i++)
                {
                    if (tile.Details[i] != null)
                    {
                        data.SetDetailLayer(0, 0, i, tile.Details[i]);
                    }
                }
            }

            GameObject tileObject = Terrain.CreateTerrainGameObject(data);
            tileObject.name = $"Terrain Tile {key.x},{key.y}";
            tileObject.layer = _template.gameObject.layer;
            tileObject.transform.SetParent(_parent, false);
            tileObject.transform.position = new Vector3(key.x * TileSize, BaseY, key.y * TileSize);

            var terrain = tileObject.GetComponent<Terrain>();
            terrain.materialTemplate = _template.materialTemplate;
            terrain.heightmapPixelError = _template.heightmapPixelError;
            terrain.basemapDistance = Mathf.Min(_template.basemapDistance, BasemapDistance);
            terrain.drawInstanced = _template.drawInstanced;
            terrain.shadowCastingMode = _template.shadowCastingMode;
            terrain.reflectionProbeUsage = _template.reflectionProbeUsage;
            terrain.groupingID = _template.groupingID;
            terrain.allowAutoConnect = true;
            terrain.detailObjectDistance = _detailDistance;
            terrain.detailObjectDensity = 1f;

            var templateCollider = _template.GetComponent<TerrainCollider>();
            if (templateCollider != null)
            {
                tileObject.GetComponent<TerrainCollider>().sharedMaterial = templateCollider.sharedMaterial;
            }

            return terrain;
        }
    }
}
