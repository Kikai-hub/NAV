using System.Collections.Generic;
using UnityEngine;
using NAV.Core.Settings;
using NAV.World.Biomes;

namespace NAV.World.Generation
{
    /// <summary>
    /// Chunk streaming: trees, rocks, ore, bushes and decor exist only in the 64 m chunks around
    /// the player, loaded nearest-first a few milliseconds per frame and destroyed again once out
    /// of range. A chunk's content comes from WorldHash(seed, kind, cell) - not from one random
    /// sequence walked across the map - so it's the same whenever and in whatever order it loads.
    /// Each node's id is chunk index * MaxNodesPerChunk + its order within the chunk; a node that
    /// was gathered is remembered when its chunk unloads (and saved), and on reload only its
    /// leftover (a stump) comes back. Felled trunks and logs are children of the chunk (ResourceNode
    /// spawns its next stage under its own parent), so they go with it - they were never saved.
    /// The NavMesh follows the player too (LocalNavMesh), and creatures live around the player.
    /// </summary>
    public partial class WorldGenerator
    {
        private const float ChunkSize = 64f;
        private const int MaxNodesPerChunk = 4096;
        private const int StarterIdBase = int.MaxValue - 100000;
        private const int DecorKindOffset = 1 << 20;
        // Load radius limits (m) - beyond them stage 3's impostors draw the far trees.
        private const float MinStreamRadius = 120f;
        private const float MaxStreamRadius = 400f;
        private const float UnloadMargin = ChunkSize;
        private const float LoadBudgetMs = 3f;
        // After a teleport or a world's start, until everything in range stands: PrimeAround builds only PrimeRadius at once.
        private const float CatchUpBudgetMs = 8f;
        // Metres to a chunk's centre. Creatures are placed within CreatureAreaRadius and need the trees there.
        private const float PrimeRadius = 160f;
        // A slider being dragged changes the radius every frame - wait until it rests.
        private const float RadiusSettleSeconds = 0.3f;
        private const int MaxUnloadsPerFrame = 1;
        // Creatures stay within ~115 m of the player (CreaturePopulation's leash) and the player
        // within NavMeshRebuildDistance of the mesh centre, so the half-size must cover both.
        private const float NavMeshSize = 400f;
        private const float NavMeshRebuildDistance = 60f;
        /// <summary>Creatures are placed within this distance of the player.</summary>
        public const float CreatureAreaRadius = 100f;

        [Header("Streaming")]
        [Tooltip("Who the world streams around. Empty = the PlayerMotor in the scene (else Camera.main).")]
        [SerializeField] private Transform _streamTarget;

        private class Chunk
        {
            public GameObject Root;
            // Every tree stands - only then do the far trees of this chunk go (WorldGenerator.Impostors).
            public bool Filled;
            public readonly List<KeyValuePair<int, GameObject>> Nodes = new();
        }

        private readonly Dictionary<Vector2Int, Chunk> _chunks = new();
        private readonly HashSet<int> _depleted = new();
        private readonly List<Vector2Int> _loadQueue = new();
        private readonly List<Vector2Int> _unloadList = new();
        private readonly List<Vector2Int> _unloadQueue = new();
        // The chunk being filled across frames (one spawn entry per step) - a dense-forest chunk
        // is ~16 ms of instantiating, too much for one frame.
        private IEnumerator<bool> _loading;
        private Vector2Int _loadingChunk;
        private readonly List<GameObject> _starterResources = new();
        private int _seed;
        private int _resourceLayer = -1;
        private Vector3 _streamCentre;
        private bool _primed;
        private Vector2Int _queuedFrom = new(int.MinValue, int.MinValue);
        // The radii (x = chunks, y = ground) the queue was made for, those last seen, and since when.
        private Vector2 _queuedRadii;
        private Vector2 _seenRadii;
        private float _radiiSince;
        // Chunks around the last PrimeAround are still being loaded.
        private bool _catchingUp;
        private LocalNavMesh _localNav;

        // RequestNavMeshRebuild: a rebuild where the player is, as soon as no build runs and the
        // last requested one is NavRebuildMinInterval seconds ago (a village fence, later houses).
        private const float NavRebuildMinInterval = 20f;
        private bool _navRebuildRequested;
        // Built or taken down since the last build; a wall an enemy broke opens the way for it soon.
        private const float BrokenPieceNavInterval = 4f;
        // New walls keep nobody out before the NavMesh knows them.
        private const float BuiltNavInterval = 8f;
        private int _navPieces = -1;
        private bool _pieceBroken;

        private bool PiecesChanged() => _navPieces != NAV.Gameplay.Building.BuildingPiece.Version;

        private void HandlePieceBroken(NAV.Gameplay.Building.BuildingPiece piece) => _pieceBroken = true;
        private float _lastRequestedNavRebuild = float.NegativeInfinity;

        /// <summary>Asks for the local NavMesh to be rebuilt soon (debounced, at most every
        /// NavRebuildMinInterval s) - for things that change what is walkable near the player
        /// without the player moving away: the village fence (VILLAGE_PLAN 12.1).</summary>
        public void RequestNavMeshRebuild()
        {
            _navRebuildRequested = true;
        }

        /// <summary>How far around the player chunks are kept loaded: the object draw distance
        /// (0 = no limit -> the view distance), within MinStreamRadius..MaxStreamRadius.</summary>
        public float StreamRadius
        {
            get
            {
                GameSettingsData settings = GameSettings.Current;
                float objects = settings.ObjectDrawDistance > 0f
                    ? Mathf.Min(settings.ObjectDrawDistance, settings.DrawnDistance)
                    : settings.DrawnDistance;
                return Mathf.Clamp(objects, MinStreamRadius, MaxStreamRadius) + ChunkSize * 0.5f;
            }
        }

        public int LoadedChunkCount => _chunks.Count;

        /// <summary>Nothing in range is left to load: ground, chunks and far trees - for captures and measurements.</summary>
        public bool IsSettled => _primed && !_catchingUp && _loading == null && _loadQueue.Count == 0 && _farQueue.Count == 0 && PendingTerrainTiles == 0;

        /// <summary>Drops every loaded chunk and starts a new world's bookkeeping.</summary>
        private void PrepareChunks(int seed, ICollection<int> depletedIds)
        {
            foreach (Chunk chunk in _chunks.Values)
            {
                DestroyObject(chunk.Root);
            }

            _chunks.Clear();
            _loadQueue.Clear();
            _unloadQueue.Clear();
            _loading = null;
            _queuedFrom = new Vector2Int(int.MinValue, int.MinValue);
            _depleted.Clear();
            _woodsShare.Clear();
            if (depletedIds != null)
            {
                _depleted.UnionWith(depletedIds);
            }

            _seed = seed;
            _primed = false;
            if (_resourceContainer == null)
            {
                _resourceContainer = new GameObject("World Content (streamed)").transform;
            }

            _resourceLayer = LayerMask.NameToLayer(_settings.ResourceLayerName);
            if (_resourceLayer < 0)
            {
                Debug.LogError($"{nameof(WorldGenerator)}: Layer '{_settings.ResourceLayerName}' does not exist - create it in Project Settings > Tags and Layers. Spawned resources will stay on their prefab's default layer and won't be distance-culled.", this);
            }

            _localNav?.Clear();
            _localNav = new LocalNavMesh(_navMeshSurface, NavMeshSize);
            ResetImpostors();
        }

        // Chunk coordinates run from -ChunkOffset to ChunkOffset - 1 on both axes (the world is
        // centred on the origin); ids number them from 0.
        private int ChunkOffset => Mathf.CeilToInt(WorldRadius / ChunkSize) + 2;

        private int ChunkIndex(Vector2Int c) => (c.y + ChunkOffset) * (ChunkOffset * 2) + (c.x + ChunkOffset);

        private Vector2Int ChunkOfNode(int id)
        {
            int index = id / MaxNodesPerChunk;
            int side = ChunkOffset * 2;
            return new Vector2Int(index % side - ChunkOffset, index / side - ChunkOffset);
        }

        private static Vector2Int ChunkAt(Vector3 position) => new(Mathf.FloorToInt(position.x / ChunkSize), Mathf.FloorToInt(position.z / ChunkSize));

        // Nothing grows past the rim - deep sea.
        private bool IsInWorld(Vector2Int c) => FlatDistance(ChunkCentre(c), WorldCentre) <= WorldRadius + ChunkSize;

        private static Vector3 ChunkCentre(Vector2Int c) => new((c.x + 0.5f) * ChunkSize, 0f, (c.y + 0.5f) * ChunkSize);

        /// <summary>How far around the player terrain tiles stand: the view distance and a tile.</summary>
        private static float TileRadius => GameSettings.Current.DrawnDistance + TerrainTiles.TileSize;

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        /// <summary>Loads the chunk containing position and its 8 neighbours now - FindSpawnPoint
        /// checks for trees there with physics.</summary>
        private void EnsureChunksAround(Vector3 position)
        {
            Vector2Int centre = ChunkAt(position);
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    EnsureChunk(new Vector2Int(centre.x + dx, centre.y + dz));
                }
            }
        }

        private void EnsureChunk(Vector2Int c)
        {
            // One still being filled across frames is finished now.
            if (IsInWorld(c) && (!_chunks.ContainsKey(c) || _loading != null && c == _loadingChunk))
            {
                LoadChunk(c);
            }
        }

        /// <summary>Makes position ready at once - for the start of a world and for teleports (load,
        /// respawn): the ground and the far trees in full, chunks within PrimeRadius, the NavMesh and
        /// (in Play Mode) creatures. The other chunks in range follow over the next frames
        /// (_catchingUp), the far trees stand in for them; what's out of range is unloaded after that.
        /// 2026-12-28: all chunks at once were a frame of 4-6 s.</summary>
        public void PrimeAround(Vector3 position)
        {
            if (_tiles == null)
            {
                return;
            }

            var watch = System.Diagnostics.Stopwatch.StartNew();
            _streamCentre = position;
            _primed = true;
            _tiles.CompleteAround(position, TileRadius);
            double tilesMs = watch.Elapsed.TotalMilliseconds;
            // Only Play Mode has the frames to load the rest in.
            _catchingUp = Application.isPlaying;
            float radius = _catchingUp ? Mathf.Min(PrimeRadius, StreamRadius) : StreamRadius;
            Vector2Int centre = ChunkAt(position);
            int reach = Mathf.CeilToInt(radius / ChunkSize) + 1;
            for (int dz = -reach; dz <= reach; dz++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    var c = new Vector2Int(centre.x + dx, centre.y + dz);
                    if (FlatDistance(ChunkCentre(c), position) <= radius)
                    {
                        EnsureChunk(c);
                    }
                }
            }

            if (!_catchingUp)
            {
                UnloadFarChunks(position, radius);
                foreach (Vector2Int c in _unloadQueue)
                {
                    UnloadChunk(c);
                }
            }

            _unloadQueue.Clear();
            _queuedFrom = new Vector2Int(int.MinValue, int.MinValue);
            Physics.SyncTransforms();
            double chunksMs = watch.Elapsed.TotalMilliseconds;
            _localNav.Build(position, true);
            double navMs = watch.Elapsed.TotalMilliseconds;

            // The far plane at once too (one-off, like the rest of a teleport).
            RefreshFarChunks(position);
            while (_farQueue.Count > 0)
            {
                ComputeFarChunks();
            }

            _swapFarTrees = true;
            double farMs = watch.Elapsed.TotalMilliseconds;

            if (Application.isPlaying)
            {
                SpawnCreaturesAround(position);
            }

            PrimeCount++;
            LastPrimeReport = $"prime {PrimeCount} at {position.x:0},{position.z:0}: {watch.Elapsed.TotalMilliseconds:0} ms = ground {tilesMs:0} + chunks {chunksMs - tilesMs:0} + navmesh {navMs - chunksMs:0} + far trees {farMs - navMs:0} + creatures {watch.Elapsed.TotalMilliseconds - farMs:0}; {_chunks.Count} chunks, {_tiles.TileCount} tiles, {_farChunks.Count} far";
        }

        /// <summary>What PrimeAround did last and how often it ran - for performance checks.</summary>
        public string LastPrimeReport { get; private set; } = string.Empty;
        public int PrimeCount { get; private set; }
        /// <summary>The longest single layout of a chunk's nodes so far (ms) - it can't be split over frames.</summary>
        public float WorstPlaceNodesMs { get; set; }

        /// <summary>Milliseconds the last frame spent streaming (Update) and drawing the far
        /// plane (LateUpdate) - for performance checks.</summary>
        public float LastStreamMs { get; private set; }
        public float LastFarPlaneMs { get; private set; }

        private void Update()
        {
            float started = Time.realtimeSinceStartup;
            StreamUpdate();
            LastStreamMs = (Time.realtimeSinceStartup - started) * 1000f;
        }

        private void StreamUpdate()
        {
            if (!Application.isPlaying || _tiles == null || _localNav == null)
            {
                return;
            }

            if (_streamTarget == null)
            {
                // The player itself, not the camera: the camera catches up with a teleport only in
                // LateUpdate, after the player has already taken a step onto ground not built yet.
                var player = FindAnyObjectByType<NAV.Gameplay.Player.PlayerMotor>();
                _streamTarget = player != null ? player.transform
                    : UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform : null;
                if (_streamTarget == null)
                {
                    return;
                }
            }

            Vector3 position = _streamTarget.position;
            float radius = StreamRadius;

            // A teleport (load, respawn) - everything at once rather than a slow fill-in.
            if (!_primed || FlatDistance(position, _streamCentre) > radius)
            {
                PrimeAround(position);
                return;
            }

            _streamCentre = position;
            Vector2Int here = ChunkAt(position);
            if (here != _queuedFrom || RadiiSettledAnew(radius))
            {
                _queuedFrom = here;
                _queuedRadii = new Vector2(radius, TileRadius);
                RefreshFarChunks(position);
                RebuildLoadQueue(position, radius);
                UnloadFarChunks(position, radius);
                _tiles.Request(position, TileRadius);
            }

            _tiles.Update();

            // Loading and unloading share a few milliseconds per frame: a chunk fills in over
            // several frames, and a row of chunks left behind is destroyed a couple at a time.
            float start = Time.realtimeSinceStartup;
            // Destroy() returns at once and does the work at the end of the frame (~3 ms a
            // chunk), invisible to the time budget - so unloads are counted instead.
            int unloads = 0;
            float budget = _catchingUp ? CatchUpBudgetMs : LoadBudgetMs;
            while ((Time.realtimeSinceStartup - start) * 1000f < budget)
            {
                if (_loading != null)
                {
                    if (!_loading.MoveNext())
                    {
                        _loading = null;
                    }

                    continue;
                }

                if (_loadQueue.Count > 0)
                {
                    Vector2Int next = _loadQueue[0];
                    _loadQueue.RemoveAt(0);
                    if (IsInWorld(next) && !_chunks.ContainsKey(next))
                    {
                        _loadingChunk = next;
                        _loading = LoadChunkSteps(next);
                    }

                    continue;
                }

                if (_unloadQueue.Count > 0 && unloads++ < MaxUnloadsPerFrame)
                {
                    UnloadChunk(_unloadQueue[_unloadQueue.Count - 1]);
                    _unloadQueue.RemoveAt(_unloadQueue.Count - 1);
                    continue;
                }

                break;
            }

            ComputeFarChunks();

            if (_catchingUp && _loading == null && _loadQueue.Count == 0)
            {
                // The NavMesh made by PrimeAround doesn't know the trees that came since.
                _catchingUp = false;
                _lastRequestedNavRebuild = float.NegativeInfinity;
                RequestNavMeshRebuild();
            }

            if (!_localNav.IsBuilding && FlatDistance(position, _localNav.Centre) > NavMeshRebuildDistance)
            {
                _localNav.Build(position, false);
                _navRebuildRequested = false;
            }
            else if ((_navRebuildRequested || PiecesChanged()) && !_localNav.IsBuilding && _localNav.HasMesh
                && Time.time - _lastRequestedNavRebuild >= (_pieceBroken ? BrokenPieceNavInterval : PiecesChanged() ? BuiltNavInterval : NavRebuildMinInterval))
            {
                _navRebuildRequested = false;
                _pieceBroken = false;
                _navPieces = NAV.Gameplay.Building.BuildingPiece.Version;
                _lastRequestedNavRebuild = Time.time;
                _localNav.Build(position, false);
            }
        }

        /// <summary>True once when a distance setting changed and has rested for RadiusSettleSeconds - the world
        /// follows it without the player moving to another chunk (2026-12-28). Real time: it works in the pause menu.</summary>
        private bool RadiiSettledAnew(float radius)
        {
            var now = new Vector2(radius, TileRadius);
            if ((now - _seenRadii).sqrMagnitude > 1f)
            {
                _seenRadii = now;
                _radiiSince = Time.unscaledTime;
            }

            return (now - _queuedRadii).sqrMagnitude > 1f && Time.unscaledTime - _radiiSince >= RadiusSettleSeconds;
        }

        private void RebuildLoadQueue(Vector3 position, float radius)
        {
            _loadQueue.Clear();
            Vector2Int centre = ChunkAt(position);
            int reach = Mathf.CeilToInt(radius / ChunkSize) + 1;
            for (int dz = -reach; dz <= reach; dz++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    var c = new Vector2Int(centre.x + dx, centre.y + dz);
                    if (IsInWorld(c) && !_chunks.ContainsKey(c) && FlatDistance(ChunkCentre(c), position) <= radius)
                    {
                        _loadQueue.Add(c);
                    }
                }
            }

            _loadQueue.Sort((a, b) => FlatDistance(ChunkCentre(a), position).CompareTo(FlatDistance(ChunkCentre(b), position)));
        }

        /// <summary>Queues the chunks now out of range for unloading (Update destroys them within
        /// its frame budget; PrimeAround all at once).</summary>
        private void UnloadFarChunks(Vector3 position, float radius)
        {
            _unloadQueue.Clear();
            foreach (KeyValuePair<Vector2Int, Chunk> pair in _chunks)
            {
                if (FlatDistance(ChunkCentre(pair.Key), position) > radius + UnloadMargin)
                {
                    _unloadQueue.Add(pair.Key);
                }
            }
        }

        private void UnloadChunk(Vector2Int c)
        {
            if (!_chunks.TryGetValue(c, out Chunk chunk))
            {
                return;
            }

            if (_loading != null && c == _loadingChunk)
            {
                _loading = null;
            }

            bool gathered = false;
            foreach (KeyValuePair<int, GameObject> node in chunk.Nodes)
            {
                if (node.Value == null)
                {
                    gathered |= _depleted.Add(node.Key);
                }
            }

            if (gathered)
            {
                RecomputeFarChunk(c);
            }

            // Destroyed at the end of this frame's updates; the far trees are drawn from this frame on.
            DestroyObject(chunk.Root);
            _chunks.Remove(c);
            _swapFarTrees = true;
        }

        private void LoadChunk(Vector2Int c)
        {
            if (_loading != null && c == _loadingChunk)
            {
                // Already being filled across frames - finish it now.
                while (_loading.MoveNext())
                {
                }

                _loading = null;
                return;
            }

            IEnumerator<bool> steps = LoadChunkSteps(c);
            while (steps.MoveNext())
            {
            }
        }

        /// <summary>Where one resource node of a chunk stands - the same for the real node
        /// (LoadChunkSteps) and its far-away impostor (WorldGenerator.Impostors).</summary>
        private struct NodePlacement
        {
            public BiomeResourceSpawn Spawn;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Scale;
            public int Id;
        }

        private readonly List<NodePlacement> _placements = new();

        // Nodes with a clearance already placed in the chunk being laid out: (x, z, clearance).
        // Per chunk only - two trees either side of a chunk border may still stand close (2026-11-30).
        private readonly List<Vector3> _crowd = new();
        private readonly List<Vector3> _keptCrowd = new();

        /// <summary>True if a node with this clearance would stand closer than the larger of the
        /// two clearances to one already placed in this chunk (0 = never crowded).</summary>
        private bool TooCrowded(float x, float z, float clearance)
        {
            if (clearance <= 0f)
            {
                return false;
            }

            foreach (Vector3 other in _crowd)
            {
                float distance = Mathf.Max(clearance, other.z);
                float dx = other.x - x;
                float dz = other.y - z;
                if (dx * dx + dz * dz < distance * distance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every resource node of chunk c in a fixed order (ids are that order): for
        /// each biome and spawn entry, the entry's MinSpacing grid cells whose corner lies in the
        /// chunk, each jittered, density-rolled and kept only on its own biome and height band -
        /// all from WorldHash, so the same every time. Gathered ones are included (Id tells).</summary>
        private void PlaceNodes(Vector2Int c, List<NodePlacement> results)
        {
            float started = Time.realtimeSinceStartup;
            results.Clear();
            _crowd.Clear();
            _keptCrowd.Clear();
            float minX = c.x * ChunkSize;
            float minZ = c.y * ChunkSize;
            int chunkIndex = ChunkIndex(c);
            int localIndex = 0;
            // Late entries (added once saves existed) go last, after all biomes, round by round: a chunk on a border has nodes
            // of several, and ids are saved.
            PlaceNodes(c, results, 0, minX, minZ, chunkIndex, ref localIndex);
            // They keep clear of the trees that are really there, not of those the structure left out.
            _crowd.Clear();
            _crowd.AddRange(_keptCrowd);
            int rounds = 1;
            foreach (BiomeDefinition biome in Biomes)
            {
                if (biome == null)
                {
                    continue;
                }

                foreach (BiomeResourceSpawn spawn in biome.ResourceSpawns)
                {
                    rounds = Mathf.Max(rounds, spawn.Round);
                }
            }

            for (int round = 1; round <= rounds; round++)
            {
                PlaceNodes(c, results, round, minX, minZ, chunkIndex, ref localIndex);
            }

            WorstPlaceNodesMs = Mathf.Max(WorstPlaceNodesMs, (Time.realtimeSinceStartup - started) * 1000f);
        }

        private void PlaceNodes(Vector2Int c, List<NodePlacement> results, int round, float minX, float minZ, int chunkIndex, ref int localIndex)
        {
            int biomeIndex = 0;
            foreach (BiomeDefinition biome in Biomes)
            {
                biomeIndex++;
                if (biome == null)
                {
                    continue;
                }

                for (int e = 0; e < biome.ResourceSpawns.Count; e++)
                {
                    BiomeResourceSpawn spawn = biome.ResourceSpawns[e];
                    if (spawn.Round != round || spawn.Prefab == null || spawn.Density <= 0f || spawn.MinSpacing <= 0f)
                    {
                        continue;
                    }

                    int kind = biomeIndex * 256 + e;
                    float cell = spawn.MinSpacing;
                    int ix0 = Mathf.CeilToInt(minX / cell);
                    int ix1 = Mathf.CeilToInt((minX + ChunkSize) / cell);
                    int iz0 = Mathf.CeilToInt(minZ / cell);
                    int iz1 = Mathf.CeilToInt((minZ + ChunkSize) / cell);
                    for (int iz = iz0; iz < iz1; iz++)
                    {
                        for (int ix = ix0; ix < ix1; ix++)
                        {
                            float middleX = (ix + WorldHash.Value(_seed, kind, ix, iz, 0)) * cell;
                            float middleZ = (iz + WorldHash.Value(_seed, kind, ix, iz, 1)) * cell;
                            if (WorldHash.Value(_seed, kind, ix, iz, 2) > spawn.Density)
                            {
                                continue;
                            }

                            int group = spawn.GroupSize(WorldHash.Value(_seed, kind, ix, iz, 6));
                            for (int member = 0; member < group; member++)
                            {
                                // The first stands in the middle and rolls as a single one always has; the others in a ring round it.
                                int salt = member * 10;
                                float x = middleX;
                                float z = middleZ;
                                if (member > 0)
                                {
                                    float angle = (member + 0.6f * WorldHash.Value(_seed, kind, ix, iz, salt)) * Mathf.PI * 2f / (group - 1);
                                    float fromMiddle = spawn.GroupRadius * Mathf.Lerp(0.55f, 1f, WorldHash.Value(_seed, kind, ix, iz, salt + 1));
                                    x += Mathf.Cos(angle) * fromMiddle;
                                    z += Mathf.Sin(angle) * fromMiddle;
                                }

                                if (!ReferenceEquals(_tiles.BiomeAt(x, z), biome)
                                    || IsClearedForPoi(c, x, z, false))
                                {
                                    continue;
                                }

                                var position = new Vector3(x, GroundHeight(x, z), z);
                                float aboveWater = position.y - SeaLevel;
                                if (aboveWater < spawn.HeightAboveWater.x || aboveWater > spawn.HeightAboveWater.y || TooSteep(x, z)
                                    || TooCrowded(x, z, spawn.Clearance))
                                {
                                    continue;
                                }

                                if (spawn.Clearance > 0f)
                                {
                                    _crowd.Add(new Vector3(x, z, spawn.Clearance));
                                }

                                // The id is taken before the demo's filter, so the nodes it keeps have the
                                // same ids (and saved depletion) as in the full game.
                                int id = chunkIndex * MaxNodesPerChunk + localIndex++;
                                // Likewise the structure of the woods: a tree it leaves out still has had its id.
                                float size = WorldHash.Value(_seed, kind, ix, iz, salt + 4);
                                if (!FitsStructure(biome, spawn, x, z, WorldHash.Value(_seed, kind, ix, iz, salt + 5), ref size))
                                {
                                    continue;
                                }

                                if (spawn.Clearance > 0f)
                                {
                                    _keptCrowd.Add(new Vector3(x, z, spawn.Clearance));
                                }

                                // Likewise a place of interest added to worlds with saves (2026-12-28). After the line above: the
                                // tree still keeps its room, or a young spruce would take it and shift the ids behind it.
                                if (IsClearedForPoi(c, x, z, true))
                                {
                                    continue;
                                }

                                if (!NAV.Gameplay.Demo.DemoMode.AllowsSpawn(biome, spawn.Prefab))
                                {
                                    continue;
                                }

                                Quaternion rotation = Quaternion.Euler(0f, WorldHash.Value(_seed, kind, ix, iz, salt + 3) * 360f, 0f);
                                if (LiesOnGround(spawn.Prefab))
                                {
                                    SettleOnSlope(ref position, ref rotation, x, z);
                                }

                                results.Add(new NodePlacement
                                {
                                    Spawn = spawn,
                                    Position = position,
                                    Rotation = rotation,
                                    Scale = Mathf.Lerp(spawn.MinScale, spawn.MaxScale, size),
                                    Id = id,
                                });
                            }
                        }
                    }
                }
            }
        }

        // Instantiations per loading step (~1-2 ms) - Update runs steps until its budget is spent.
        private const int NodesPerStep = 12;

        /// <summary>Fills a chunk a few nodes per step (Update spreads the steps over frames).
        /// The chunk counts as loaded from the first step.</summary>
        private IEnumerator<bool> LoadChunkSteps(Vector2Int c)
        {
            var chunk = new Chunk { Root = new GameObject($"Chunk {c.x},{c.y}") };
            chunk.Root.transform.SetParent(_resourceContainer, false);
            _chunks[c] = chunk;

            var placements = new List<NodePlacement>();
            PlaceNodes(c, placements);
            SpawnPointsOfInterest(c, chunk.Root.transform);
            yield return true;

            int sinceYield = 0;
            foreach (NodePlacement placement in placements)
            {
                if (_depleted.Contains(placement.Id))
                {
                    SpawnLeftover(placement.Spawn.Prefab, placement.Position, placement.Rotation, placement.Scale, chunk.Root.transform);
                    chunk.Nodes.Add(new KeyValuePair<int, GameObject>(placement.Id, null));
                    continue;
                }

                GameObject instance = Instantiate(placement.Spawn.Prefab, placement.Position, placement.Rotation, chunk.Root.transform);
                instance.transform.localScale *= placement.Scale;
                if (placement.Spawn.Late && !instance.TryGetComponent(out YieldToBuildings _))
                {
                    instance.AddComponent<YieldToBuildings>();
                }

                SetLayer(instance);
                chunk.Nodes.Add(new KeyValuePair<int, GameObject>(placement.Id, instance));
                if (++sinceYield >= NodesPerStep)
                {
                    sinceYield = 0;
                    yield return true;
                }
            }

            chunk.Filled = true;
            _swapFarTrees = true;

            int biomeIndex = 0;
            float minX = c.x * ChunkSize;
            float minZ = c.y * ChunkSize;
            foreach (BiomeDefinition biome in Biomes)
            {
                biomeIndex++;
                if (biome == null)
                {
                    continue;
                }

                for (int e = 0; e < biome.DecorSpawns.Count; e++)
                {
                    LoadDecor(c, biome, biome.DecorSpawns[e], DecorKindOffset + biomeIndex * 256 + e, minX, minZ, chunk.Root.transform);
                    yield return true;
                }
            }
        }

        /// <summary>Decor (bushes, mushrooms, stumps, logs, pebbles) the same way, no ids - not
        /// gatherable, not saved. Walk-through unless Keep Colliders.</summary>
        // Bare-rock slopes (v15 cliffs, about 34 degrees and steeper) grow no trees, bushes or nodes.
        private const float MaxSpawnSlope = 0.67f;

        private bool TooSteep(float x, float z)
        {
            const float d = 1.5f;
            float dx = (GroundHeight(x + d, z) - GroundHeight(x - d, z)) / (2f * d);
            float dz = (GroundHeight(x, z + d) - GroundHeight(x, z - d)) / (2f * d);
            return dx * dx + dz * dz > MaxSpawnSlope * MaxSpawnSlope;
        }

        // How far a lying object (rock, ore, log) is pushed into the ground after tilting, so the
        // bumps of the terrain between height samples don't leave a gap under its edges.
        private const float SettleDepth = 0.12f;

        private readonly Dictionary<GameObject, bool> _liesOnGround = new();

        /// <summary>Things that lie on the ground rather than grow from it: pickaxe nodes (rock, flint,
        /// ore - ResourceNode.Surface is Stone) and rock/log scenery; never pickups (loose stones and
        /// branches keep their own placement). They follow the slope; trees,
        /// bushes, stumps and plants stay upright. 2026-11-16: boulders used to stand level on the
        /// slope with their downhill edge in the air.</summary>
        private bool LiesOnGround(GameObject prefab)
        {
            if (!_liesOnGround.TryGetValue(prefab, out bool lies))
            {
                var node = prefab.GetComponent<NAV.Gameplay.Items.ResourceNode>();
                string name = prefab.name;
                lies = prefab.GetComponent<NAV.Gameplay.Items.ItemPickup>() != null ? false
                    : node != null
                    ? node.Surface == NAV.Gameplay.Combat.HitSurface.Stone
                    : name.Contains("Rock") || name.Contains("Stone") || (name.Contains("Log") && !name.Contains("WoodNode"));
                _liesOnGround[prefab] = lies;
            }

            return lies;
        }

        /// <summary>Tilts a lying object to the ground's slope (its yaw kept) and sinks it a little.</summary>
        private void SettleOnSlope(ref Vector3 position, ref Quaternion rotation, float x, float z, float depth = SettleDepth)
        {
            const float d = 1f;
            float dx = (GroundHeight(x + d, z) - GroundHeight(x - d, z)) / (2f * d);
            float dz = (GroundHeight(x, z + d) - GroundHeight(x, z - d)) / (2f * d);
            Vector3 normal = new Vector3(-dx, 1f, -dz).normalized;
            rotation = Quaternion.FromToRotation(Vector3.up, normal) * rotation;
            position.y -= depth;
        }

        private void LoadDecor(Vector2Int c, BiomeDefinition biome, BiomeDecorSpawn spawn, int kind, float minX, float minZ, Transform parent)
        {
            if (spawn.Prefab == null || spawn.Density <= 0f || spawn.MinSpacing <= 0f || !NAV.Gameplay.Demo.DemoMode.AllowsDecor(spawn.Prefab))
            {
                return;
            }

            float cell = spawn.MinSpacing;
            int ix0 = Mathf.CeilToInt(minX / cell);
            int ix1 = Mathf.CeilToInt((minX + ChunkSize) / cell);
            int iz0 = Mathf.CeilToInt(minZ / cell);
            int iz1 = Mathf.CeilToInt((minZ + ChunkSize) / cell);
            for (int iz = iz0; iz < iz1; iz++)
            {
                for (int ix = ix0; ix < ix1; ix++)
                {
                    float x = (ix + WorldHash.Value(_seed, kind, ix, iz, 0)) * cell;
                    float z = (iz + WorldHash.Value(_seed, kind, ix, iz, 1)) * cell;
                    if (WorldHash.Value(_seed, kind, ix, iz, 2) > spawn.Density
                        || !ReferenceEquals(_tiles.BiomeAt(x, z), biome)
                        || IsClearedForPoi(c, x, z)
                        || TooSteep(x, z))
                    {
                        continue;
                    }

                    var position = new Vector3(x, GroundHeight(x, z), z);
                    Quaternion rotation = Quaternion.Euler(0f, WorldHash.Value(_seed, kind, ix, iz, 3) * 360f, 0f);
                    if (LiesOnGround(spawn.Prefab))
                    {
                        // Scenery pebbles are small - only a touch into the ground.
                        SettleOnSlope(ref position, ref rotation, x, z, SettleDepth * 0.35f);
                    }

                    GameObject instance = Instantiate(spawn.Prefab, position, rotation, parent);
                    instance.transform.localScale *= Mathf.Lerp(spawn.MinScale, spawn.MaxScale, WorldHash.Value(_seed, kind, ix, iz, 4));
                    if (!spawn.KeepColliders)
                    {
                        foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                        {
                            // Disabled, not destroyed: Destroy is deferred and a NavMesh build in
                            // the same frame would still see it.
                            collider.enabled = false;
                        }
                    }

                    if (spawn.DiesInAutumn)
                    {
                        instance.AddComponent<NAV.World.Plants.SeasonalPlant>();
                    }

                    SetLayer(instance);
                }
            }
        }

        private void SetLayer(GameObject instance)
        {
            if (_resourceLayer >= 0)
            {
                SetLayerRecursively(instance.transform, _resourceLayer);
            }
        }

        private static void DestroyObject(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        /// <summary>The id of a spawned resource node (in a loaded chunk) - multiplayer sends a
        /// node gathered here to the other machines by it.</summary>
        public bool TryGetNodeId(GameObject node, out int id)
        {
            // The starter items round the spawn point (not streamed with the chunks).
            for (int i = 0; i < _starterResources.Count; i++)
            {
                if (_starterResources[i] != null && _starterResources[i] == node)
                {
                    id = StarterIdBase + i;
                    return true;
                }
            }

            foreach (Chunk chunk in _chunks.Values)
            {
                foreach (KeyValuePair<int, GameObject> entry in chunk.Nodes)
                {
                    if (entry.Value == node)
                    {
                        id = entry.Key;
                        return true;
                    }
                }
            }

            id = -1;
            return false;
        }

        /// <summary>The loaded instance of a world node by its id, or null (not loaded, gone).</summary>
        public GameObject GetNode(int id)
        {
            int starter = id - StarterIdBase;
            if (starter >= 0 && starter < _starterResources.Count)
            {
                return _starterResources[starter];
            }

            foreach (Chunk chunk in _chunks.Values)
            {
                foreach (KeyValuePair<int, GameObject> entry in chunk.Nodes)
                {
                    if (entry.Key == id)
                    {
                        return entry.Value;
                    }
                }
            }

            return null;
        }

        /// <summary>A node gathered on another machine: gone here too, without drops (its
        /// leftover - a stump - stays); in a chunk that isn't loaded it just won't spawn.</summary>
        public void RemoveNode(int id)
        {
            int starter = id - StarterIdBase;
            if (starter >= 0 && starter < _starterResources.Count)
            {
                if (_starterResources[starter] != null)
                {
                    Destroy(_starterResources[starter]);
                    _starterResources[starter] = null;
                }

                return;
            }

            foreach (Chunk chunk in _chunks.Values)
            {
                for (int i = 0; i < chunk.Nodes.Count; i++)
                {
                    if (chunk.Nodes[i].Key != id)
                    {
                        continue;
                    }

                    GameObject instance = chunk.Nodes[i].Value;
                    if (instance != null)
                    {
                        var node = instance.GetComponent<NAV.Gameplay.Items.ResourceNode>();
                        GameObject leftoverPrefab = node != null && node.Definition != null ? node.Definition.LeavesBehindPrefab : null;
                        if (leftoverPrefab != null)
                        {
                            GameObject leftover = Instantiate(leftoverPrefab, instance.transform.position, instance.transform.rotation, instance.transform.parent);
                            leftover.transform.localScale = Vector3.Scale(leftover.transform.localScale, instance.transform.localScale);
                            SetLayer(leftover);
                        }

                        Destroy(instance);
                        chunk.Nodes[i] = new KeyValuePair<int, GameObject>(id, null);
                    }

                    return;
                }
            }

            if (_depleted.Add(id))
            {
                RecomputeFarChunk(ChunkOfNode(id));
            }
        }

        /// <summary>A gathered node grows back (PlantRegrowth - the wild herbs): it is no longer gathered; in a loaded
        /// chunk its object is put back on its spot now, in an unloaded one it spawns with the chunk. False if the id is
        /// not a chunk node (a starter item) - nothing to do.</summary>
        public bool RegrowNode(int id, GameObject prefab, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (id >= StarterIdBase)
            {
                return true; // the starter items round the spawn point don't come back
            }

            if (_depleted.Remove(id) && prefab != null && _impostors != null && _impostors.Find(prefab) != null)
            {
                RecomputeFarChunk(ChunkOfNode(id));
            }

            foreach (Chunk chunk in _chunks.Values)
            {
                for (int i = 0; i < chunk.Nodes.Count; i++)
                {
                    if (chunk.Nodes[i].Key != id)
                    {
                        continue;
                    }

                    if (chunk.Nodes[i].Value == null && prefab != null)
                    {
                        GameObject instance = Instantiate(prefab, position, rotation, chunk.Root.transform);
                        instance.transform.localScale = scale;
                        SetLayer(instance);
                        chunk.Nodes[i] = new KeyValuePair<int, GameObject>(id, instance);
                    }

                    return true;
                }
            }

            return true;
        }

        /// <summary>Ids of gathered nodes: remembered from unloaded chunks, the loaded chunks'
        /// gone ones, and picked-up starter items.</summary>
        public List<int> GetDepletedResourceIds()
        {
            var ids = new HashSet<int>(_depleted);
            foreach (Chunk chunk in _chunks.Values)
            {
                foreach (KeyValuePair<int, GameObject> node in chunk.Nodes)
                {
                    if (node.Value == null)
                    {
                        ids.Add(node.Key);
                    }
                }
            }

            for (int i = 0; i < _starterResources.Count; i++)
            {
                if (_starterResources[i] == null)
                {
                    ids.Add(StarterIdBase + i);
                }
            }

            return new List<int>(ids);
        }
    }
}
