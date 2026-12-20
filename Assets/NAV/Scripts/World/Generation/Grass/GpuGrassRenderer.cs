using System.Collections.Generic;
using NAV.Core;
using ProceduralGrass;
using UnityEngine;

namespace NAV.World.Generation.Grass
{
    /// <summary>
    /// Draws the GPU grass (2026-11-18 pilot) with the developer's "Procedural Grass GPU" pack: its
    /// compute shaders grow the blades and cull them, its Grass shader draws them. The pack is
    /// built for its own baked mesh tiles; this feeds it from the generated world instead:
    ///   - the ground around the camera is cut into 32 m patches, built one per frame, nearest
    ///     first, and dropped when far behind;
    ///   - a patch's points come from the terrain tiles' GPU-grass density (TerrainTiles.GpuGrassAt -
    ///     the biomes listed in the profile, with the same patchiness the detail grass had), on a
    ///     jittered grid with a stable hash, so a patch rebuilt later is identical;
    ///   - its blades sit on a small float height texture of the ground (1 m samples), the pack's
    ///     "bird view" height map, so no change to the pack's shaders is needed;
    ///   - tall grass grows in islands (a second clump blended in by noise);
    ///   - the pack's wind (a scrolling noise texture) follows WorldWind's direction and strength;
    ///   - the player pushes the grass aside (the shader's interactor buffer).
    /// Created and started by WorldGenerator when WorldGenerationSettings has a GPU grass profile.
    /// </summary>
    public sealed class GpuGrassRenderer : MonoBehaviour
    {
        private const float PatchSize = 32f;
        private const float HeightStep = 1f;
        private const int HeightSamples = (int)(PatchSize / HeightStep) + 1;
        private const int ThreadGroupSize = 128;
        private const int MaxBuildsPerFrame = 1;
        private const int Interactors = 4;
        private const float MaxBladeHeight = 3f;

        private sealed class Patch
        {
            public Vector2Int Key;
            public int Count;
            public Bounds Bounds;
            public Texture2D Heights;
            public Texture2D GroundColours;
            public Texture2D LayerWeights;
            public GraphicsBuffer Origins;
            public GraphicsBuffer Clumps;
            public GraphicsBuffer Blades;
            public GraphicsBuffer Visible;
            public GraphicsBuffer Args;
            public MaterialPropertyBlock Properties;

            public void Release()
            {
                Origins?.Release();
                Clumps?.Release();
                Blades?.Release();
                Visible?.Release();
                Args?.Release();
                if (Heights != null) Destroy(Heights);
                if (GroundColours != null) Destroy(GroundColours);
                if (LayerWeights != null) Destroy(LayerWeights);
            }
        }

        private IGrassGround _world;
        private GpuGrassProfile _profile;
        private ProceduralGrassSettingsSO _settings;
        private int _seed;
        private bool _ready;

        private ComputeShader _argsShader;
        private ComputeShader _initShader;
        private ComputeShader _updateShader;
        private GraphicsBuffer _triangles;
        private readonly GraphicsBuffer.IndirectDrawIndexedArgs[] _argsTemplate = new GraphicsBuffer.IndirectDrawIndexedArgs[1];
        private GraphicsBuffer _defaultColors;
        private GraphicsBuffer _secondaryColors;
        private GraphicsBuffer _wind;
        private readonly float[] _windData = new float[7];
        private GraphicsBuffer _interactors;
        private readonly GrassInteractorPoint[] _interactorData = new GrassInteractorPoint[Interactors];

        // Building pieces flatten the grass inside their solid colliders (demo plan V22, 2026-12-06): up to
        // MaxBlockers boxes near the camera (min, max), refreshed when pieces change or the camera moves on.
        private const int MaxBlockers = 128;
        private const float BlockerRadius = 90f;
        private GraphicsBuffer _blockers;
        private readonly Vector4[] _blockerData = new Vector4[MaxBlockers * 2];
        private int _blockerCount;
        private int _blockerVersion = -1;
        private Vector3 _blockerEye = new(float.MaxValue, 0f, 0f);
        private static readonly int BlockersId = Shader.PropertyToID("_NAV_GrassBlockers");
        private static readonly int BlockerCountId = Shader.PropertyToID("_NAV_GrassBlockerCount");

        private void UpdateBlockers(Vector3 eye)
        {
            if (_blockers == null)
            {
                _blockers = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxBlockers * 2, 4 * sizeof(float));
            }

            if (GrassBlockers.Version == _blockerVersion && (eye - _blockerEye).sqrMagnitude < 15f * 15f)
            {
                return;
            }

            _blockerVersion = GrassBlockers.Version;
            _blockerEye = eye;
            _blockerCount = 0;
            foreach (Transform blocker in GrassBlockers.All)
            {
                if (_blockerCount >= MaxBlockers)
                {
                    break;
                }

                if (blocker == null || (blocker.position - eye).sqrMagnitude > BlockerRadius * BlockerRadius)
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
                    _blockerData[_blockerCount * 2] = bounds.min;
                    _blockerData[_blockerCount * 2 + 1] = bounds.max;
                    _blockerCount++;
                }
            }

            _blockers.SetData(_blockerData);
        }
        private int _bladesPerPoint;
        private int _bladeStride;

        // 2026-12-15: the blades take the colour of the ground texture under them - every terrain
        // layer's average albedo colour (linear, times its tint), measured once on the GPU.
        private readonly Dictionary<TerrainLayer, Color> _layerColours = new();
        private System.Func<TerrainLayer, Color> _colourOf;
        private static readonly Color FallbackGround = new(0.09f, 0.12f, 0.03f, 1f);
        private static readonly int GroundColourId = Shader.PropertyToID("_NAV_GroundColor");
        private static readonly int GroundRectId = Shader.PropertyToID("_NAV_GroundRect");
        private static readonly int WidenId = Shader.PropertyToID("_NAV_Widen");
        private static readonly int SnowCoverId = Shader.PropertyToID("_NAV_SnowCover");

        // 2026-12-15 (developer: "трава подстраивалась цвету текстуры под ней"): beyond the layer's mean
        // colour, every blade samples the ground textures themselves at its root - the patch's 4 main
        // layers, their weights on the 1 m grid, their tiling from the terrain tile's corner (as the
        // terrain does) and their tint.
        private const int PatchLayers = 4;
        private const float TerrainTileSize = 512f; // TerrainTiles.TileSize - a 32 m patch never straddles two
        private static readonly int LayerWeightsId = Shader.PropertyToID("_NAV_LayerWeights");
        private static readonly int LayerCountId = Shader.PropertyToID("_NAV_LayerCount");
        private static readonly int LayerScaleId = Shader.PropertyToID("_NAV_LayerScale");
        private static readonly int TerrainOriginId = Shader.PropertyToID("_NAV_TerrainOrigin");
        private static readonly int[] LayerTextureIds =
        {
            Shader.PropertyToID("_NAV_Layer0"), Shader.PropertyToID("_NAV_Layer1"),
            Shader.PropertyToID("_NAV_Layer2"), Shader.PropertyToID("_NAV_Layer3"),
        };
        private static readonly int[] LayerTintIds =
        {
            Shader.PropertyToID("_NAV_LayerTint0"), Shader.PropertyToID("_NAV_LayerTint1"),
            Shader.PropertyToID("_NAV_LayerTint2"), Shader.PropertyToID("_NAV_LayerTint3"),
        };
        private readonly List<TerrainLayer> _layerScratch = new();
        private readonly List<float> _weightScratch = new();
        private readonly Dictionary<TerrainLayer, float> _layerTotals = new();
        private readonly List<TerrainLayer> _patchLayers = new();

        /// <summary>The patch's (up to) 4 most used ground layers with a weight map on the height grid;
        /// false when the ground there has no textured layers (the mean colours are used then).</summary>
        private bool BuildLayerWeights(Patch patch, float x0, float z0)
        {
            var samples = new TerrainLayer[HeightSamples * HeightSamples][];
            var sampleWeights = new float[HeightSamples * HeightSamples][];
            _layerTotals.Clear();
            for (int j = 0; j < HeightSamples; j++)
            {
                for (int i = 0; i < HeightSamples; i++)
                {
                    _layerScratch.Clear();
                    _weightScratch.Clear();
                    if (!_world.GroundLayersAt(x0 + i * HeightStep, z0 + j * HeightStep, _layerScratch, _weightScratch))
                    {
                        continue;
                    }

                    int s = j * HeightSamples + i;
                    samples[s] = _layerScratch.ToArray();
                    sampleWeights[s] = _weightScratch.ToArray();
                    for (int k = 0; k < _layerScratch.Count; k++)
                    {
                        if (_layerScratch[k].diffuseTexture == null) continue;
                        _layerTotals.TryGetValue(_layerScratch[k], out float total);
                        _layerTotals[_layerScratch[k]] = total + _weightScratch[k];
                    }
                }
            }

            _patchLayers.Clear();
            _patchLayers.AddRange(_layerTotals.Keys);
            if (_patchLayers.Count == 0)
            {
                return false;
            }

            _patchLayers.Sort((a, b) => _layerTotals[b].CompareTo(_layerTotals[a]));
            if (_patchLayers.Count > PatchLayers)
            {
                _patchLayers.RemoveRange(PatchLayers, _patchLayers.Count - PatchLayers);
            }

            var weights = new Color[HeightSamples * HeightSamples];
            for (int s = 0; s < weights.Length; s++)
            {
                var w = new Vector4();
                float sum = 0f;
                if (samples[s] != null)
                {
                    for (int k = 0; k < samples[s].Length; k++)
                    {
                        int slot = _patchLayers.IndexOf(samples[s][k]);
                        if (slot >= 0)
                        {
                            w[slot] += sampleWeights[s][k];
                            sum += sampleWeights[s][k];
                        }
                    }
                }

                weights[s] = sum > 0f ? (Color)(w / sum) : new Color(1f, 0f, 0f, 0f);
            }

            patch.LayerWeights = new Texture2D(HeightSamples, HeightSamples, TextureFormat.RGBAHalf, false, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = $"GpuGrass Layers {patch.Key}",
            };
            patch.LayerWeights.SetPixels(weights);
            patch.LayerWeights.Apply(false, true);

            var scale = new Vector4();
            for (int k = 0; k < PatchLayers; k++)
            {
                TerrainLayer layer = _patchLayers[Mathf.Min(k, _patchLayers.Count - 1)];
                patch.Properties.SetTexture(LayerTextureIds[k], layer.diffuseTexture);
                patch.Properties.SetVector(LayerTintIds[k], layer.diffuseRemapMax);
                scale[k] = 1f / Mathf.Max(0.01f, layer.tileSize.x);
            }

            patch.Properties.SetTexture(LayerWeightsId, patch.LayerWeights);
            patch.Properties.SetFloat(LayerCountId, _patchLayers.Count);
            patch.Properties.SetVector(LayerScaleId, scale);
            patch.Properties.SetVector(TerrainOriginId, new Vector4(
                Mathf.Floor(x0 / TerrainTileSize) * TerrainTileSize, Mathf.Floor(z0 / TerrainTileSize) * TerrainTileSize, 0f, 0f));
            return true;
        }

        private Color LayerColour(TerrainLayer layer)
        {
            if (layer == null)
            {
                return FallbackGround;
            }

            if (_layerColours.TryGetValue(layer, out Color colour))
            {
                return colour;
            }

            colour = FallbackGround;
            Texture2D albedo = layer.diffuseTexture;
            if (albedo != null)
            {
                // A 32x32 blit makes the GPU pick the matching mip (each pixel = the texture's
                // average over its 1/32 square); the mean of those is the texture's mean.
                const int size = 32;
                var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                Graphics.Blit(albedo, target);
                var read = new Texture2D(size, size, TextureFormat.RGBAHalf, false, true);
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                read.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Color sum = Color.black;
                foreach (Color c in read.GetPixels())
                {
                    sum += c;
                }

                Destroy(read);
                colour = sum / (size * size);
                Vector4 tint = layer.diffuseRemapMax;
                colour = new Color(colour.r * tint.x, colour.g * tint.y, colour.b * tint.z, 1f);
            }

            _layerColours[layer] = colour;
            return colour;
        }

        private readonly Dictionary<Vector2Int, Patch> _patches = new();
        private readonly List<Vector2Int> _wanted = new();
        private readonly List<Vector2Int> _drop = new();
        private readonly List<GrassOriginPoint> _pointScratch = new();
        private readonly Plane[] _frustum = new Plane[6];
        private Transform _player;

        /// <summary>(Re)starts for a world: drops every patch, (re)creates the shared GPU data.</summary>
        public void Begin(IGrassGround world, GpuGrassProfile profile, int seed)
        {
            ReleaseAll();
            _world = world;
            _profile = profile;
            _seed = seed;
            _layerColours.Clear();
            _colourOf ??= LayerColour;
            _settings =(ProceduralGrassSettingsSO)profile.Decoration.proceduralSettings;
            _bladesPerPoint = Mathf.Max(1, _settings.grassBladesPerPoint);

            TerrainDecorationSO decoration = profile.Decoration;
            _argsShader = Instantiate(decoration.computeShaderInitArgs);
            _initShader = Instantiate(decoration.computeShaderInit);
            _updateShader = Instantiate(decoration.computeShaderUpdate);

            // The index list of one point's blades - the same for every patch.
            int segments = Mathf.Max(1, _settings.grassSegments);
            int indices = _bladesPerPoint * ((segments - 1) * 3 * 2 + 3);
            _triangles = new GraphicsBuffer(GraphicsBuffer.Target.Structured, indices, sizeof(int));
            var args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);
            _argsShader.SetInt("grassOriginPointCount", 0);
            _argsShader.SetInt("grassBladesPerPoint", _bladesPerPoint);
            _argsShader.SetInt("grassSegments", segments);
            _argsShader.SetBuffer(0, "_IndirectDrawIndexedArgs", args);
            _argsShader.SetBuffer(0, "_InstanceTriangles", _triangles);
            _argsShader.Dispatch(0, indices, 1, 1);
            args.GetData(_argsTemplate);
            args.Release();
            _argsTemplate[0].instanceCount = 0;

            // Colours along the blade (the pack's gradients, sampled once).
            var defaults = new Color[segments + 1];
            var secondary = new Color[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float t = Mathf.Pow(i / (float)segments, _settings.exponent);
                defaults[i] = _settings.defaultColorsGradient.Evaluate(t);
                secondary[i] = _settings.secondaryColorsGradient.Evaluate(t);
            }

            _defaultColors = new GraphicsBuffer(GraphicsBuffer.Target.Structured, segments + 1, 4 * sizeof(float));
            _secondaryColors = new GraphicsBuffer(GraphicsBuffer.Target.Structured, segments + 1, 4 * sizeof(float));
            _defaultColors.SetData(defaults);
            _secondaryColors.SetData(secondary);

            _wind = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, 7 * sizeof(float));
            _interactors = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Interactors, 5 * sizeof(float));
            _interactors.SetData(_interactorData);
            _bladeStride = 15 * sizeof(float);
            _ready = true;
        }

        private void OnDisable()
        {
            ReleaseAll();
        }

        private void LateUpdate()
        {
            if (!_ready || _world as Object == null)
            {
                return;
            }

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (camera == null)
            {
                return;
            }

            Vector3 eye = camera.transform.position;
            UpdatePatchSet(eye);
            UpdateWind();
            UpdateInteractors();
            Draw(camera, eye);
        }

        // ---- Which patches exist ----

        private void UpdatePatchSet(Vector3 eye)
        {
            float reach = _profile.DrawDistance;
            int radius = Mathf.CeilToInt(reach / PatchSize);
            var centre = new Vector2Int(Mathf.FloorToInt(eye.x / PatchSize), Mathf.FloorToInt(eye.z / PatchSize));

            _drop.Clear();
            foreach (KeyValuePair<Vector2Int, Patch> pair in _patches)
            {
                if (DistanceTo(pair.Key, eye) > reach + PatchSize)
                {
                    _drop.Add(pair.Key);
                }
            }

            foreach (Vector2Int key in _drop)
            {
                _patches[key].Release();
                _patches.Remove(key);
            }

            _wanted.Clear();
            for (int z = -radius; z <= radius; z++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    var key = new Vector2Int(centre.x + x, centre.y + z);
                    if (!_patches.ContainsKey(key) && DistanceTo(key, eye) <= reach)
                    {
                        _wanted.Add(key);
                    }
                }
            }

            _wanted.Sort((a, b) => DistanceTo(a, eye).CompareTo(DistanceTo(b, eye)));
            int built = 0;
            foreach (Vector2Int key in _wanted)
            {
                if (built >= MaxBuildsPerFrame)
                {
                    break;
                }

                if (TryBuild(key, out Patch patch))
                {
                    // An empty patch (no grass there) is kept too, so it isn't rebuilt every frame.
                    _patches[key] = patch;
                    built++;
                }
            }
        }

        private static float DistanceTo(Vector2Int key, Vector3 point)
        {
            float x = Mathf.Clamp(point.x, key.x * PatchSize, (key.x + 1) * PatchSize);
            float z = Mathf.Clamp(point.z, key.y * PatchSize, (key.y + 1) * PatchSize);
            return Vector2.Distance(new Vector2(x, z), new Vector2(point.x, point.z));
        }

        // ---- Building a patch ----

        private bool TryBuild(Vector2Int key, out Patch patch)
        {
            patch = null;
            float x0 = key.x * PatchSize;
            float z0 = key.y * PatchSize;
            // Not computed yet (the tile under it) - try again on a later frame.
            if (_world.GpuGrassAt(x0 + PatchSize * 0.5f, z0 + PatchSize * 0.5f) < 0f)
            {
                return false;
            }

            float spacing = _profile.Spacing;
            int cells = Mathf.CeilToInt(PatchSize / spacing);
            float jitter = _profile.Jitter * spacing * 0.5f;
            float density = _profile.DensityScale;
            Vector2 tall = _profile.TallRange;
            float tallScale = 1f / _profile.TallNoiseScale;
            float noiseOffset = (_seed % 9973) * 0.137f;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            _pointScratch.Clear();
            for (int j = 0; j < cells; j++)
            {
                for (int i = 0; i < cells; i++)
                {
                    float wx = x0 + (i + 0.5f) * spacing;
                    float wz = z0 + (j + 0.5f) * spacing;
                    uint h = Hash(key, i, j);
                    wx += (Unit(h) * 2f - 1f) * jitter;
                    wz += (Unit(h * 747796405u + 2891336453u) * 2f - 1f) * jitter;
                    float chance = _world.GpuGrassAt(wx, wz) * density;
                    if (chance <= 0f || Unit(h * 2654435761u + 40503u) >= chance)
                    {
                        continue;
                    }

                    float y = _world.GroundHeight(wx, wz);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                    float n = Mathf.PerlinNoise(wx * tallScale + noiseOffset, wz * tallScale - noiseOffset);
                    _pointScratch.Add(new GrassOriginPoint
                    {
                        position = new Vector3(wx, y, wz),
                        clumpSecondaryID = 1,
                        clumpBaseToSecondaryRatio = _profile.TallClump != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(tall.x, tall.y, n)) : 0f,
                    });
                }
            }

            patch = new Patch { Key = key, Count = _pointScratch.Count };
            if (patch.Count == 0)
            {
                return true;
            }

            patch.Bounds = new Bounds(
                new Vector3(x0 + PatchSize * 0.5f, (minY + maxY) * 0.5f + MaxBladeHeight * 0.5f, z0 + PatchSize * 0.5f),
                new Vector3(PatchSize + 2f, maxY - minY + MaxBladeHeight + 2f, PatchSize + 2f));

            // The ground under the patch as a float height map, one texel per metre; texel centres
            // sit on the sample points (bounds half a texel wider, see the pack's GetHeightAtWorldPosition).
            patch.Heights = new Texture2D(HeightSamples, HeightSamples, TextureFormat.RFloat, false, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = $"GpuGrass Heights {key}",
            };
            var heights = new float[HeightSamples * HeightSamples];
            for (int j = 0; j < HeightSamples; j++)
            {
                for (int i = 0; i < HeightSamples; i++)
                {
                    heights[j * HeightSamples + i] = _world.GroundHeight(x0 + i * HeightStep, z0 + j * HeightStep);
                }
            }

            patch.Heights.SetPixelData(heights, 0);
            patch.Heights.Apply(false, true);

            // The ground's colour on the same 1 m grid (sampled by the grass shader per blade).
            patch.GroundColours = new Texture2D(HeightSamples, HeightSamples, TextureFormat.RGBAHalf, false, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = $"GpuGrass Ground {key}",
            };
            var colours = new Color[HeightSamples * HeightSamples];
            for (int j = 0; j < HeightSamples; j++)
            {
                for (int i = 0; i < HeightSamples; i++)
                {
                    colours[j * HeightSamples + i] = _world.GroundColorAt(x0 + i * HeightStep, z0 + j * HeightStep, _colourOf, out Color c)
                        ? c : FallbackGround;
                }
            }

            patch.GroundColours.SetPixels(colours);
            patch.GroundColours.Apply(false, true);

            patch.Origins = new GraphicsBuffer(GraphicsBuffer.Target.Structured, patch.Count, 5 * sizeof(float));
            patch.Origins.SetData(_pointScratch);
            patch.Clumps = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 2, 16 * sizeof(float));
            Vector3 middle = patch.Bounds.center;
            ClumpPorpertiesSO tallClump = _profile.TallClump != null ? _profile.TallClump : _profile.BaseClump;
            patch.Clumps.SetData(new[] { new ClumpBuffer(middle, _profile.BaseClump), new ClumpBuffer(middle, tallClump) });
            int blades = patch.Count * _bladesPerPoint;
            patch.Blades = new GraphicsBuffer(GraphicsBuffer.Target.Structured, blades, _bladeStride);
            patch.Visible = new GraphicsBuffer(GraphicsBuffer.Target.Structured, blades, _bladeStride);
            patch.Args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);

            float half = HeightStep * 0.5f;
            _initShader.SetInt("grassOriginPointCount", patch.Count);
            _initShader.SetInt("grassBladesPerPoint", _bladesPerPoint);
            _initShader.SetFloat("bladeInstanceRadius", _settings.bladeInstanceRadius);
            _initShader.SetTexture(0, "_HeightMap", patch.Heights);
            _initShader.SetFloat("_MinX", x0 - half);
            _initShader.SetFloat("_MinZ", z0 - half);
            _initShader.SetFloat("_MaxX", x0 - half + HeightSamples * HeightStep);
            _initShader.SetFloat("_MaxZ", z0 - half + HeightSamples * HeightStep);
            _initShader.SetFloat("_TerrainRotation", 0f);
            _initShader.SetFloat("_TerrainForce", 1f); // the texture holds world heights
            _initShader.SetBuffer(0, "_GrassOriginPoints", patch.Origins);
            _initShader.SetBuffer(0, "_ClumpPoints", patch.Clumps);
            _initShader.SetBuffer(0, "_GrassBlades", patch.Blades);
            _initShader.Dispatch(0, Mathf.CeilToInt(patch.Count / (float)ThreadGroupSize), 1, 1);

            patch.Properties = new MaterialPropertyBlock();
            patch.Properties.SetBuffer("_DefaultColors", _defaultColors);
            patch.Properties.SetBuffer("_SecondaryColors", _secondaryColors);
            patch.Properties.SetBuffer("_GrassBlades", patch.Visible);
            patch.Properties.SetFloat("_GrassSegments", _settings.grassSegments);
            patch.Properties.SetFloat("_GrassBladesPerPoint", _bladesPerPoint);
            patch.Properties.SetFloat("_VerticesPerBlade", _settings.grassSegments * 2 + 1);
            patch.Properties.SetFloat("_Exponent", _settings.exponent);
            patch.Properties.SetFloat("_MaxInteractors", Interactors);
            patch.Properties.SetBuffer("_GrassInteractorPoints", _interactors);
            // NAV/GpuGrass: blades sink into the ground over the last 30 % of the draw distance.
            patch.Properties.SetFloat("_FadeStart", _profile.DrawDistance * 0.7f);
            patch.Properties.SetFloat("_FadeEnd", _profile.DrawDistance - 2f);
            patch.Properties.SetTexture(GroundColourId, patch.GroundColours);
            patch.Properties.SetVector(GroundRectId, new Vector4(x0 - half, z0 - half, 1f / (HeightSamples * HeightStep), 0f));
            // Past the thinning distance only every N-th point is drawn - its blades get wider to
            // cover the same ground (no sparse look further out).
            patch.Properties.SetVector(WidenId, new Vector4(_profile.ThinningDistance - 8f, _profile.ThinningDistance + 8f, Mathf.Max(1f, _profile.ThinningEvery * 0.85f), 0f));
            if (!BuildLayerWeights(patch, x0, z0))
            {
                patch.Properties.SetFloat(LayerCountId, 0f);
            }

            return true;
        }

        private uint Hash(Vector2Int key, int i, int j)
        {
            unchecked
            {
                uint h = (uint)_seed * 0x9E3779B1u;
                h ^= (uint)key.x * 0x85EBCA77u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)key.y * 0xC2B2AE3Du;
                h ^= (uint)(i * 92821 + j * 68917);
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return h;
            }
        }

        private static float Unit(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // ---- Every frame ----

        private void UpdateWind()
        {
            float strength = WorldWind.Strength;
            Vector2 direction = WorldWind.Direction.sqrMagnitude > 0.0001f ? WorldWind.Direction.normalized : Vector2.right;
            Vector2 scroll = direction * (_profile.WindScroll * (0.3f + strength));
            _windData[0] = scroll.x;
            _windData[1] = scroll.y;
            _windData[2] = _profile.WindTextureScale;
            _windData[3] = Mathf.Lerp(-0.35f, 0.35f, Mathf.Clamp01(strength / 1.2f)); // intensity
            _windData[4] = 0f;                                                       // contrast
            _windData[5] = Mathf.Lerp(0.05f, 0.35f, Mathf.Clamp01(strength));        // min
            _windData[6] = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(strength / 1.2f));    // max
            _wind.SetData(_windData);
        }

        private void UpdateInteractors()
        {
            if (_player == null)
            {
                var motor = FindAnyObjectByType<NAV.Gameplay.Player.PlayerMotor>();
                _player = motor != null ? motor.transform : null;
            }

            _interactorData[0] = _player != null && _player.gameObject.activeInHierarchy
                ? new GrassInteractorPoint(_player.position, _profile.PlayerPushRadius, _profile.PlayerPushForce)
                : default;
            _interactors.SetData(_interactorData);
        }

        private void Draw(UnityEngine.Camera camera, Vector3 eye)
        {
            // Under full snow the shader shrinks every blade to nothing - don't cull and draw them at all.
            if (Shader.GetGlobalFloat(SnowCoverId) * 1.4f >= 1f)
            {
                return;
            }

            GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
            float t = Time.timeSinceLevelLoad;
            _updateShader.SetVector("_Time", new Vector4(t / 20f, t, t * 2f, t * 3f));
            _updateShader.SetVector("cameraPosition", eye);
            _updateShader.SetMatrix("_CameraProjectionMatrix", camera.projectionMatrix);
            _updateShader.SetMatrix("_CameraToWorldMatrix", camera.worldToCameraMatrix);
            _updateShader.SetFloat("frustumTolerance", 0.1f);
            _updateShader.SetFloat("distanceCulling", _profile.ThinningDistance);
            _updateShader.SetInt("distanceCullingNumber", _profile.ThinningEvery);
            _updateShader.SetFloat("distanceCullingNone", _profile.DrawDistance);
            _updateShader.SetInt("grassBladesPerPoint", _bladesPerPoint);
            _updateShader.SetBuffer(0, "_WindValues", _wind);
            _updateShader.SetTexture(0, "_WindTexture", _profile.WindTexture != null ? _profile.WindTexture : Texture2D.blackTexture);

            var renderParams = new RenderParams(_profile.Decoration.proceduralMaterial)
            {
                camera = camera,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
            };

            UpdateBlockers(eye);
            foreach (Patch patch in _patches.Values)
            {
                if (patch.Count == 0 || !GeometryUtility.TestPlanesAABB(_frustum, patch.Bounds))
                {
                    continue;
                }

                patch.Args.SetData(_argsTemplate);
                _updateShader.SetInt("grassOriginPointCount", patch.Count);
                _updateShader.SetBuffer(0, "_GrassOriginPoints", patch.Origins);
                _updateShader.SetBuffer(0, "_GrassBlades", patch.Blades);
                _updateShader.SetBuffer(0, "_GrassBladesValid", patch.Visible);
                _updateShader.SetBuffer(0, "_IndirectDrawIndexedArgs", patch.Args);
                _updateShader.Dispatch(0, Mathf.CeilToInt(patch.Count / (float)ThreadGroupSize), 1, 1);

                patch.Properties.SetVector("_WSpaceCameraPos", eye);
                patch.Properties.SetBuffer(BlockersId, _blockers);
                patch.Properties.SetInt(BlockerCountId, _blockerCount);
                renderParams.worldBounds = patch.Bounds;
                renderParams.matProps = patch.Properties;
                Graphics.RenderPrimitivesIndexedIndirect(renderParams, MeshTopology.Triangles, _triangles, patch.Args);
            }
        }

        private void ReleaseAll()
        {
            foreach (Patch patch in _patches.Values)
            {
                patch.Release();
            }

            _patches.Clear();
            _triangles?.Release();
            _defaultColors?.Release();
            _secondaryColors?.Release();
            _wind?.Release();
            _interactors?.Release();
            _blockers?.Release();
            _blockers = null;
            _blockerVersion = -1;
            _triangles = null;
            _defaultColors = null;
            _secondaryColors = null;
            _wind = null;
            _interactors = null;
            if (_argsShader != null) Destroy(_argsShader);
            if (_initShader != null) Destroy(_initShader);
            if (_updateShader != null) Destroy(_updateShader);
            _argsShader = _initShader = _updateShader = null;
            _ready = false;
        }
    }
}
