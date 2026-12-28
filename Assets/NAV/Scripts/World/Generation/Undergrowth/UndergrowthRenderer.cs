using System;
using System.Collections.Generic;
using NAV.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NAV.World.Generation.Undergrowth
{
    /// <summary>
    /// Draws the UndergrowthProfile's plants around the camera with instancing - no GameObject per plant
    /// (thousands of those cost more than the plants themselves). The ground is cut into 16 m patches,
    /// built a few per frame, nearest first. Every plant comes from WorldHash(seed, layer, cell), so a
    /// patch is the same whenever it is built. Within a patch plants are in random order: a far patch
    /// draws only the first part of its list, so a layer thins out with distance instead of ending in
    /// a line. Nothing grows on cliffs, under water, in cleared places of interest or under buildings.
    /// </summary>
    public sealed class UndergrowthRenderer : MonoBehaviour
    {
        private const float PatchSize = 16f;
        private const int BiomeCells = 4;
        private const int BuildsPerFrame = 2;
        private const int SeveralWanted = 16;
        private const int MaxPerCall = 511;
        private const int HashOffset = 1 << 22;
        // Patches this near are drawn even behind the camera: their shadows can fall into view.
        private const float ShadowMargin = 22f;
        // The same cover at which SnowSurfaces hides the terrain's detail plants.
        private const float SnowHidesAt = 0.45f;
        // Patches beyond this (m, to their nearest edge) draw the layer's far meshes.
        private const float FarFrom = 14f;

        private sealed class Patch
        {
            public Bounds Bounds;
            // By slot (layer and mesh variant): everything that grows, and what the buildings leave of it.
            public Matrix4x4[][] All;
            public Matrix4x4[][] Shown;
        }

        private sealed class Slot
        {
            public UndergrowthLayer Layer;
            public int LayerIndex;
            public Mesh Mesh;
            public RenderParams[] Params;
            public Mesh FarMesh;
            public readonly Batch Near = new();
            public readonly Batch Far = new();
        }

        private sealed class Batch
        {
            public Matrix4x4[] Plants = new Matrix4x4[256];
            public int Count;

            public void Add(Matrix4x4[] plants, int count)
            {
                if (Count + count > Plants.Length)
                {
                    Array.Resize(ref Plants, Mathf.NextPowerOfTwo(Count + count));
                }

                Array.Copy(plants, 0, Plants, Count, count);
                Count += count;
            }
        }

        private WorldGenerator _world;
        private UndergrowthProfile _profile;
        private int _seed;
        private float _reach;
        private int _blockerVersion;

        private readonly List<Slot> _slots = new();
        private readonly Dictionary<Vector2Int, Patch> _patches = new();
        private readonly List<Vector2Int> _wanted = new();
        private readonly List<Vector2Int> _drop = new();
        private readonly List<Bounds> _boxes = new();
        private List<Matrix4x4>[] _build;
        private List<float>[] _order;
        private readonly float[] _biomeDensity = new float[(BiomeCells + 1) * (BiomeCells + 1)];
        private readonly Biomes.BiomeDefinition[] _biomes = new Biomes.BiomeDefinition[(BiomeCells + 1) * (BiomeCells + 1)];
        private readonly Plane[] _frustum = new Plane[6];
        private readonly List<(float Distance, Patch Patch)> _byDistance = new();
        private static readonly Comparison<(float Distance, Patch Patch)> NearestFirst = (a, b) => a.Distance.CompareTo(b.Distance);

        /// <summary>Plants drawn in the last frame - for performance checks.</summary>
        public int DrawnCount { get; private set; }

        /// <summary>The nearest built plant of a layer - for test shots.</summary>
        public bool TryFind(string layer, Vector3 from, out Vector3 found)
        {
            found = default;
            float best = float.MaxValue;
            foreach (Patch patch in _patches.Values)
            {
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (_slots[i].Layer.Name != layer)
                    {
                        continue;
                    }

                    foreach (Matrix4x4 plant in patch.Shown[i])
                    {
                        Vector3 position = plant.GetColumn(3);
                        if ((position - from).sqrMagnitude < best)
                        {
                            best = (position - from).sqrMagnitude;
                            found = position;
                        }
                    }
                }
            }

            return best < float.MaxValue;
        }

        /// <summary>(Re)starts for a world.</summary>
        public void Begin(WorldGenerator world, UndergrowthProfile profile, int seed)
        {
            _world = world;
            _profile = profile;
            _seed = seed;
            _patches.Clear();
            _slots.Clear();
            _reach = 0f;
            for (int l = 0; l < profile.Layers.Count; l++)
            {
                UndergrowthLayer layer = profile.Layers[l];
                for (int m = 0; m < layer.Meshes.Length; m++)
                {
                    Mesh mesh = layer.Meshes[m];
                    if (mesh == null || layer.Materials.Length == 0 || Array.IndexOf(layer.Materials, null) >= 0)
                    {
                        Debug.LogError($"{nameof(UndergrowthRenderer)}: layer '{layer.Name}' misses a mesh or a material - skipped.", profile);
                        continue;
                    }

                    var parameters = new RenderParams[Mathf.Min(mesh.subMeshCount, layer.Materials.Length)];
                    for (int s = 0; s < parameters.Length; s++)
                    {
                        parameters[s] = new RenderParams(layer.Materials[s])
                        {
                            shadowCastingMode = layer.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                            receiveShadows = true,
                            layer = gameObject.layer,
                        };
                    }

                    _slots.Add(new Slot { Layer = layer, LayerIndex = l, Mesh = mesh, FarMesh = m < layer.FarMeshes.Length && layer.FarMeshes[m] != null ? layer.FarMeshes[m] : mesh, Params = parameters });
                    _reach = Mathf.Max(_reach, layer.DrawDistance);
                }
            }

            _build = new List<Matrix4x4>[_slots.Count];
            _order = new List<float>[_slots.Count];
            for (int i = 0; i < _slots.Count; i++)
            {
                _build[i] = new List<Matrix4x4>();
                _order[i] = new List<float>();
            }
        }

        private void LateUpdate()
        {
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (_world == null || _slots.Count == 0 || camera == null)
            {
                return;
            }

            Vector3 eye = camera.transform.position;
            UpdatePatches(eye);
            if (GrassBlockers.Version != _blockerVersion)
            {
                _blockerVersion = GrassBlockers.Version;
                CollectBlockers(eye);
                foreach (Patch patch in _patches.Values)
                {
                    ApplyBlockers(patch);
                }
            }

            Draw(camera, eye);
        }

        // ---- Patches ----

        private void UpdatePatches(Vector3 eye)
        {
            _drop.Clear();
            foreach (Vector2Int key in _patches.Keys)
            {
                if (DistanceTo(key, eye) > _reach + PatchSize)
                {
                    _drop.Add(key);
                }
            }

            foreach (Vector2Int key in _drop)
            {
                _patches.Remove(key);
            }

            _wanted.Clear();
            int radius = Mathf.CeilToInt(_reach / PatchSize);
            int cx = Mathf.FloorToInt(eye.x / PatchSize), cz = Mathf.FloorToInt(eye.z / PatchSize);
            for (int z = cz - radius; z <= cz + radius; z++)
            {
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    var key = new Vector2Int(x, z);
                    if (!_patches.ContainsKey(key) && DistanceTo(key, eye) <= _reach)
                    {
                        _wanted.Add(key);
                    }
                }
            }

            if (_wanted.Count == 0)
            {
                return;
            }

            _wanted.Sort((a, b) => DistanceTo(a, eye).CompareTo(DistanceTo(b, eye)));
            CollectBlockers(eye);
            int built = 0;
            foreach (Vector2Int key in _wanted)
            {
                // Its terrain tile isn't computed yet: later.
                if (_world.GpuGrassAt((key.x + 0.5f) * PatchSize, (key.y + 0.5f) * PatchSize) < 0f)
                {
                    continue;
                }

                Patch patch = Build(key);
                ApplyBlockers(patch);
                _patches[key] = patch;
                // Walking, a few come into reach at a time: one a frame.
                if (++built >= (_wanted.Count > SeveralWanted ? BuildsPerFrame : 1))
                {
                    break;
                }
            }
        }

        private static float DistanceTo(Vector2Int key, Vector3 point)
        {
            float dx = Mathf.Max(0f, Mathf.Abs((key.x + 0.5f) * PatchSize - point.x) - PatchSize * 0.5f);
            float dz = Mathf.Max(0f, Mathf.Abs((key.y + 0.5f) * PatchSize - point.z) - PatchSize * 0.5f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private Patch Build(Vector2Int key)
        {
            float x0 = key.x * PatchSize, z0 = key.y * PatchSize;
            const float step = PatchSize / BiomeCells;
            for (int j = 0; j <= BiomeCells; j++)
            {
                for (int i = 0; i <= BiomeCells; i++)
                {
                    _biomes[j * (BiomeCells + 1) + i] = _world.GetBiomeAt(new Vector3(x0 + i * step, 0f, z0 + j * step));
                }
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                _build[i].Clear();
                _order[i].Clear();
            }

            float low = float.MaxValue, high = float.MinValue;
            for (int slot = 0; slot < _slots.Count;)
            {
                int variants = 1;
                while (slot + variants < _slots.Count && _slots[slot + variants].LayerIndex == _slots[slot].LayerIndex)
                {
                    variants++;
                }

                Scatter(_slots[slot], slot, variants, x0, z0, ref low, ref high);
                slot += variants;
            }

            var patch = new Patch { All = new Matrix4x4[_slots.Count][] };
            for (int i = 0; i < _slots.Count; i++)
            {
                Matrix4x4[] plants = _build[i].ToArray();
                Array.Sort(_order[i].ToArray(), plants);
                patch.All[i] = plants;
            }

            patch.Shown = (Matrix4x4[][])patch.All.Clone();
            if (low > high)
            {
                low = high = 0f;
            }

            patch.Bounds.SetMinMax(new Vector3(x0 - 2f, low - 1f, z0 - 2f), new Vector3(x0 + PatchSize + 2f, high + 5f, z0 + PatchSize + 2f));
            return patch;
        }

        private void Scatter(Slot first, int slot, int variants, float x0, float z0, ref float low, ref float high)
        {
            UndergrowthLayer layer = first.Layer;
            bool grows = false;
            for (int i = 0; i < _biomes.Length; i++)
            {
                _biomeDensity[i] = 0f;
                foreach (UndergrowthBiome entry in layer.Biomes)
                {
                    if (ReferenceEquals(entry.Biome, _biomes[i]))
                    {
                        _biomeDensity[i] = entry.Density;
                        grows |= entry.Density > 0f;
                    }
                }
            }

            if (!grows)
            {
                return;
            }

            // The hash goes by the layer's name, so adding or reordering layers doesn't move the others.
            int kind = HashOffset + StableHash(layer.Name);
            float ox = WorldHash.Value(_seed, kind, 0, 0, 0) * 4096f, oz = WorldHash.Value(_seed, kind, 0, 0, 1) * 4096f;
            float cell = layer.Spacing;
            int ix0 = Mathf.FloorToInt(x0 / cell), ix1 = Mathf.FloorToInt((x0 + PatchSize) / cell);
            int iz0 = Mathf.FloorToInt(z0 / cell), iz1 = Mathf.FloorToInt((z0 + PatchSize) / cell);
            for (int iz = iz0; iz <= iz1; iz++)
            {
                for (int ix = ix0; ix <= ix1; ix++)
                {
                    float x = (ix + WorldHash.Value(_seed, kind, ix, iz, 0)) * cell;
                    float z = (iz + WorldHash.Value(_seed, kind, ix, iz, 1)) * cell;
                    if (x < x0 || x >= x0 + PatchSize || z < z0 || z >= z0 + PatchSize)
                    {
                        continue;
                    }

                    float density = BiomeDensity((x - x0) / PatchSize, (z - z0) / PatchSize);
                    if (density <= 0f)
                    {
                        continue;
                    }

                    float clump = Mathf.PerlinNoise(x / layer.ClumpSize + ox, z / layer.ClumpSize + oz);
                    density *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(layer.ClumpRange.x, layer.ClumpRange.y, clump));
                    if (layer.EdgeDensity > 0f && _world.HasForestStructure)
                    {
                        // In thick and thin stretches, not an even hedge.
                        float stretch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.62f, Mathf.PerlinNoise(x / 9f + oz, z / 9f + ox)));
                        density = Mathf.Max(density, layer.EdgeDensity * stretch * ForestStructureProfile.EdgeBand(_world.WoodsShare(x, z)));
                    }

                    if (layer.KeepsPaths && density > 0f)
                    {
                        density *= OffPath(_seed, _profile, x, z);
                    }

                    if (WorldHash.Value(_seed, kind, ix, iz, 2) >= density || !_world.CanGrowAt(x, z, out float ground, out Vector3 normal))
                    {
                        continue;
                    }

                    float scale = Mathf.Lerp(layer.Scale.x, layer.Scale.y, WorldHash.Value(_seed, kind, ix, iz, 3));
                    Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, normal, layer.FollowSlope))
                                          * Quaternion.Euler(0f, WorldHash.Value(_seed, kind, ix, iz, 4) * 360f, 0f);
                    int variant = Mathf.Min(variants - 1, (int)(WorldHash.Value(_seed, kind, ix, iz, 5) * variants));
                    _build[slot + variant].Add(Matrix4x4.TRS(new Vector3(x, ground, z), rotation, Vector3.one * scale));
                    _order[slot + variant].Add(WorldHash.Value(_seed, kind, ix, iz, 6));
                    low = Mathf.Min(low, ground);
                    high = Mathf.Max(high, ground);
                }
            }
        }

        /// <summary>0 on a passage, 1 off it. The trees leave the same passages free (WorldGenerator.Forest).</summary>
        public static float OffPath(int seed, UndergrowthProfile profile, float x, float z)
        {
            float px = WorldHash.Value(seed, HashOffset, 0, 0, 0) * 4096f, pz = WorldHash.Value(seed, HashOffset, 0, 0, 1) * 4096f;
            float path = Mathf.Abs(Mathf.PerlinNoise(x / profile.PathScale + px, z / profile.PathScale + pz) - 0.5f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(profile.PathWidth, profile.PathWidth * 2f, path));
        }

        private static int StableHash(string text)
        {
            int hash = 17;
            foreach (char c in text)
            {
                hash = unchecked(hash * 31 + c);
            }

            return hash & 0x1FFFFF;
        }

        /// <summary>The layer's density between the patch's biome samples - a border fades over ~4 m.</summary>
        private float BiomeDensity(float u, float v)
        {
            float gx = Mathf.Clamp(u * BiomeCells, 0f, BiomeCells - 0.001f), gz = Mathf.Clamp(v * BiomeCells, 0f, BiomeCells - 0.001f);
            int i = (int)gx, j = (int)gz, row = BiomeCells + 1;
            return Mathf.Lerp(
                Mathf.Lerp(_biomeDensity[j * row + i], _biomeDensity[j * row + i + 1], gx - i),
                Mathf.Lerp(_biomeDensity[(j + 1) * row + i], _biomeDensity[(j + 1) * row + i + 1], gx - i), gz - j);
        }

        // ---- Buildings ----

        private void CollectBlockers(Vector3 eye)
        {
            _boxes.Clear();
            float reach = _reach + PatchSize * 2f;
            foreach (Transform blocker in GrassBlockers.All)
            {
                if (blocker == null || (blocker.position - eye).sqrMagnitude > reach * reach)
                {
                    continue;
                }

                foreach (Collider collider in blocker.GetComponentsInChildren<Collider>())
                {
                    if (collider.enabled && !collider.isTrigger)
                    {
                        Bounds box = collider.bounds;
                        box.Expand(new Vector3(0.6f, 0f, 0.6f));
                        _boxes.Add(box);
                    }
                }
            }
        }

        private void ApplyBlockers(Patch patch)
        {
            for (int slot = 0; slot < patch.All.Length; slot++)
            {
                patch.Shown[slot] = patch.All[slot];
            }

            foreach (Bounds box in _boxes)
            {
                if (box.max.x < patch.Bounds.min.x || box.min.x > patch.Bounds.max.x || box.max.z < patch.Bounds.min.z || box.min.z > patch.Bounds.max.z)
                {
                    continue;
                }

                for (int slot = 0; slot < patch.Shown.Length; slot++)
                {
                    // A floor or wall whose bottom is well above the plant (an upper storey, a bridge) leaves it alone.
                    patch.Shown[slot] = Array.FindAll(patch.Shown[slot], m =>
                        m.m03 < box.min.x || m.m03 > box.max.x || m.m23 < box.min.z || m.m23 > box.max.z
                        || box.min.y > m.m13 + 2f || box.max.y < m.m13 - 0.3f);
                }
            }
        }

        // ---- Drawing ----

        private void Draw(UnityEngine.Camera camera, Vector3 eye)
        {
            foreach (Slot slot in _slots)
            {
                slot.Near.Count = slot.Far.Count = 0;
            }

            Weather.SnowCover snow = Weather.SnowCover.Instance;
            bool snowy = snow != null && snow.Cover >= SnowHidesAt;
            bool dead = !Seasons.SeasonSystem.PlantsGrow;
            GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
            // Nearest first: what they hide further back is not shaded.
            _byDistance.Clear();
            foreach (KeyValuePair<Vector2Int, Patch> pair in _patches)
            {
                _byDistance.Add((DistanceTo(pair.Key, eye), pair.Value));
            }

            _byDistance.Sort(NearestFirst);
            foreach ((float distance, Patch patch) in _byDistance)
            {
                bool visible = GeometryUtility.TestPlanesAABB(_frustum, patch.Bounds);
                if (!visible && distance > ShadowMargin)
                {
                    continue;
                }

                for (int i = 0; i < _slots.Count; i++)
                {
                    Slot slot = _slots[i];
                    if ((!visible && !slot.Layer.CastShadows) || (snowy && slot.Layer.HiddenBySnow) || (dead && slot.Layer.DiesInAutumn))
                    {
                        continue;
                    }

                    // Full to 55 % of the distance, then thinner and thinner.
                    float keep = Mathf.InverseLerp(slot.Layer.DrawDistance, slot.Layer.DrawDistance * 0.55f, distance);
                    int count = Mathf.CeilToInt(patch.Shown[i].Length * keep);
                    if (count == 0)
                    {
                        continue;
                    }

                    (distance > FarFrom ? slot.Far : slot.Near).Add(patch.Shown[i], count);
                }
            }

            DrawnCount = 0;
            var bounds = new Bounds(eye, Vector3.one * (_reach + PatchSize) * 2f);
            foreach (Slot slot in _slots)
            {
                DrawnCount += slot.Near.Count + slot.Far.Count;
                for (int s = 0; s < slot.Params.Length; s++)
                {
                    slot.Params[s].worldBounds = bounds;
                    DrawBatch(slot.Params[s], slot.Mesh, s, slot.Near);
                    DrawBatch(slot.Params[s], slot.FarMesh, s, slot.Far);
                }
            }
        }

        private static void DrawBatch(in RenderParams parameters, Mesh mesh, int submesh, Batch batch)
        {
            for (int start = 0; start < batch.Count; start += MaxPerCall)
            {
                Graphics.RenderMeshInstanced(parameters, mesh, submesh, batch.Plants, Mathf.Min(MaxPerCall, batch.Count - start), start);
            }
        }
    }
}
