using System;
using System.Collections.Generic;
using NAV.Core;
using NAV.Gameplay.Environment;
using NAV.World.Weather;
using UnityEngine;
using UnityEngine.Rendering;

namespace NAV.Presentation.Environment
{
    /// <summary>
    /// The sea with real waves. Put on the sea's water plane (WaterBody + NAV/Water material); in
    /// Play Mode it:
    ///  - configures NAV.Core.WaveField (Gerstner waves, so gameplay and the shader agree) and
    ///    passes the same numbers to the shader as globals every frame;
    ///  - replaces the flat plane by LOD rings around the camera (clipmap): ring 0 is a 128 x 128
    ///    grid of Base Cell Size cells, every next ring the same grid with cells twice as big and
    ///    the middle cut out. The rings jump in steps of the largest cell, so vertices stay on a
    ///    fixed world grid (no swimming); their outer edges are morphed in the shader (no cracks);
    ///  - makes the water body endless and wavy, so swimming, the camera and ripples follow the
    ///    waves, and the boat floats on them;
    ///  - scales the waves with the weather (WeatherDefinition Sea State).
    /// In the editor (not playing) the flat plane stays as it was.
    /// </summary>
    [RequireComponent(typeof(WaterBody))]
    public class OceanSurface : MonoBehaviour
    {
        private const int GridCells = 128;
        private const int HoleStart = GridCells / 4;
        private const int HoleEnd = GridCells * 3 / 4;

        [Serializable]
        private class Wave
        {
            [Tooltip("Direction the wave travels (XZ).")]
            public Vector2 Direction = Vector2.right;
            [Min(0.5f)] public float Wavelength = 20f;
            [Min(0f)] public float Amplitude = 0.2f;
            [Range(0f, 1f)] public float Steepness = 0.5f;
        }

        [Header("Waves (full size, running with the wind, in deep water; the weather's Sea State and the wind scale them)")]
        [Tooltip("Spread all round (v2, 2026-11-14): the wind picks which of them grow - see WaveField.")]
        [SerializeField] private List<Wave> _waves = DefaultWaves();

        [Header("Weather and wind")]
        [Tooltip("Optional - found in the scene when empty. Its Sea State and Wind scale the waves.")]
        [SerializeField] private WeatherSystem _weather;
        [Tooltip("How fast (per second) the sea follows a change of weather.")]
        [SerializeField, Min(0.01f)] private float _seaStateResponse = 0.05f;
        [Tooltip("How fast (per second) the wind strength follows a change of weather.")]
        [SerializeField, Min(0.01f)] private float _windResponse = 0.08f;
        [Tooltip("The way the wind mostly blows (degrees, 0 = +Z north, 90 = +X east).")]
        [SerializeField] private float _prevailingWindDegrees = 70f;
        [Tooltip("How far (degrees) the wind wanders either side of the prevailing direction, over Wander Minutes.")]
        [SerializeField, Range(0f, 180f)] private float _windWanderDegrees = 70f;
        [SerializeField, Min(0.5f)] private float _windWanderMinutes = 6f;
        [Tooltip("Gusts: share of the wind strength that comes and goes over a few seconds.")]
        [SerializeField, Range(0f, 0.5f)] private float _gusts = 0.15f;

        [Header("Depth (waves need deep water)")]
        [Tooltip("Size (m) of the square depth map kept around the camera; outside it the water counts as deep.")]
        [SerializeField, Min(256f)] private float _depthMapSize = 2048f;
        [SerializeField, Range(32, 256)] private int _depthMapResolution = 128;

        private static List<Wave> DefaultWaves()
        {
            // Eight directions 45 degrees apart, wavelengths mixed so the sea never looks regular.
            float[] lengths = { 46f, 17f, 34f, 9f, 40f, 13f, 28f, 7f };
            var waves = new List<Wave>();
            for (int i = 0; i < lengths.Length; i++)
            {
                float angle = (i * 45f + 10f) * Mathf.Deg2Rad;
                waves.Add(new Wave
                {
                    Direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)),
                    Wavelength = lengths[i],
                    Amplitude = lengths[i] * 0.0085f,
                    Steepness = lengths[i] > 20f ? 0.55f : 0.45f,
                });
            }

            return waves;
        }

        [Header("Mesh")]
        [Tooltip("Cell size (m) of the innermost ring; each further ring doubles it.")]
        [SerializeField, Min(0.25f)] private float _baseCellSize = 1f;
        [Tooltip("Rings around the camera. 6 rings of 1 m cells reach about 2 km.")]
        [SerializeField, Range(1, 8)] private int _rings = 6;

        private static readonly int WaveDirsId = Shader.PropertyToID("_NAVWaveDirs8");
        private static readonly int WaveAmpsId = Shader.PropertyToID("_NAVWaveAmps8");
        private static readonly int WaveCountId = Shader.PropertyToID("_NAVWaveCount");
        private static readonly int WaveTimeId = Shader.PropertyToID("_NAVWaveTime");
        private static readonly int WaveCentreId = Shader.PropertyToID("_NAVWaveCentre");
        private static readonly int WaveMaxHeightId = Shader.PropertyToID("_NAVWaveMaxHeight");
        private static readonly int SeaDepthId = Shader.PropertyToID("_NAVSeaDepth");
        private static readonly int SeaDepthRectId = Shader.PropertyToID("_NAVSeaDepthRect");

        private readonly Vector4[] _shaderDirs = new Vector4[WaveField.MaxWaves];
        private readonly Vector4[] _shaderAmps = new Vector4[WaveField.MaxWaves];
        private readonly List<Mesh> _meshes = new();
        private Transform _root;
        private Renderer _plane;
        private float _seaState = 1f;
        private float _wind = 0.35f;
        private float _windSeed;

        // Depth map: water depth (m) on a grid around the camera, from the world's own shape
        // (computed off the main thread), shared by the shader (texture) and WaveField (array).
        private NAV.World.Generation.WorldGenerator _world;
        private Texture2D _depthTexture;
        private float[] _depth;
        private Vector2 _depthOrigin;
        private float _depthCell;
        private System.Threading.Tasks.Task<float[]> _depthJob;
        private Vector2 _depthJobOrigin;

        private void Awake()
        {
            var water = GetComponent<WaterBody>();
            water.Endless = true;
            water.HasWaves = true;
            ConfigureWaves();
            if (_weather == null)
            {
                _weather = FindAnyObjectByType<WeatherSystem>();
            }

            _world = FindAnyObjectByType<NAV.World.Generation.WorldGenerator>();
            _windSeed = UnityEngine.Random.Range(0f, 1000f);
            // Until the first depth map is ready the water counts as deep.
            Shader.SetGlobalVector(SeaDepthRectId, Vector4.zero);
        }

        private void Start()
        {
            _plane = GetComponent<Renderer>();
            if (_plane == null || _plane.sharedMaterial == null)
            {
                Debug.LogError($"{nameof(OceanSurface)} on '{name}' needs the water plane's Renderer with the NAV/Water material.", this);
                enabled = false;
                return;
            }

            BuildRings(_plane.sharedMaterial);
            // The rings draw the sea now; the plane stays for its WaterBody.
            _plane.enabled = false;
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                ConfigureWaves();
            }
        }

        private void OnDestroy()
        {
            WaveField.Clear();
            Shader.SetGlobalFloat(WaveCountId, 0f);
            Shader.SetGlobalVector(SeaDepthRectId, Vector4.zero);
            if (_depthTexture != null)
            {
                Destroy(_depthTexture);
            }

            foreach (Mesh mesh in _meshes)
            {
                Destroy(mesh);
            }

            if (_root != null)
            {
                Destroy(_root.gameObject);
            }
        }

        private void ConfigureWaves()
        {
            int count = Mathf.Min(_waves.Count, WaveField.MaxWaves);
            var directions = new Vector2[count];
            var wavelengths = new float[count];
            var amplitudes = new float[count];
            var steepness = new float[count];
            for (int i = 0; i < count; i++)
            {
                directions[i] = _waves[i].Direction;
                wavelengths[i] = _waves[i].Wavelength;
                amplitudes[i] = _waves[i].Amplitude;
                steepness[i] = _waves[i].Steepness;
            }

            WaveField.Configure(directions, wavelengths, amplitudes, steepness, count);
        }

        private void Update()
        {
            if (_weather != null && _weather.Current != null)
            {
                float target = _weather.Evaluate(weather => weather.SeaState);
                _seaState = Mathf.MoveTowards(_seaState, target, _seaStateResponse * Time.deltaTime);
                float windTarget = _weather.Evaluate(weather => weather.Wind);
                _wind = Mathf.MoveTowards(_wind, windTarget, _windResponse * Time.deltaTime);
            }

            // The wind: the weather's strength with gusts, its direction wandering round the
            // prevailing one (slowly - the waves turn by changing which of them are big).
            float t = Time.time;
            float gust = (Mathf.PerlinNoise(t * 0.12f, _windSeed) - 0.5f) * 2f * _gusts;
            float strength = Mathf.Max(0f, _wind * (1f + gust));
            float wander = (Mathf.PerlinNoise(_windSeed, t / (_windWanderMinutes * 60f)) - 0.5f) * 2f * _windWanderDegrees;
            float angle = (_prevailingWindDegrees + wander) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            WorldWind.Strength = strength;
            WorldWind.Direction = direction;

            WaveField.SetWind(direction, strength);
            // Calm air flattens the sea, a gale piles it up (on top of the weather's own sea state).
            WaveField.Intensity = _seaState * Mathf.Lerp(0.55f, 1.35f, Mathf.Clamp01(strength / 1.2f));

            UpdateDepthMap();
        }

        // ---- Depth map ----

        private void UpdateDepthMap()
        {
            if (_world == null || _world.Shape == null)
            {
                return;
            }

            if (_depthJob != null)
            {
                if (!_depthJob.IsCompleted)
                {
                    return;
                }

                if (_depthJob.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                {
                    ApplyDepthMap(_depthJob.Result, _depthJobOrigin);
                }
                else if (_depthJob.Exception != null)
                {
                    Debug.LogError($"{nameof(OceanSurface)}: depth map failed: {_depthJob.Exception.GetBaseException().Message}", this);
                }

                _depthJob = null;
            }

            UnityEngine.Camera view = UnityEngine.Camera.main;
            if (view == null)
            {
                return;
            }

            // A new map once the camera is a quarter of the map away from the current one's centre.
            Vector2 eye = new Vector2(view.transform.position.x, view.transform.position.z);
            Vector2 centre = _depth != null ? _depthOrigin + Vector2.one * (_depthMapSize * 0.5f) : new Vector2(float.MaxValue, float.MaxValue);
            if (_depth != null && (eye - centre).sqrMagnitude < _depthMapSize * _depthMapSize / 16f)
            {
                return;
            }

            int resolution = _depthMapResolution;
            float cell = _depthMapSize / (resolution - 1);
            Vector2 origin = eye - Vector2.one * (_depthMapSize * 0.5f);
            origin = new Vector2(Mathf.Round(origin.x / cell) * cell, Mathf.Round(origin.y / cell) * cell);
            var shape = _world.Shape;
            float waterY = transform.position.y;
            _depthJobOrigin = origin;
            _depthJob = System.Threading.Tasks.Task.Run(() =>
            {
                var depth = new float[resolution * resolution];
                for (int z = 0; z < resolution; z++)
                {
                    for (int x = 0; x < resolution; x++)
                    {
                        float ground = shape.Sample(origin.x + x * cell, origin.y + z * cell).Height;
                        depth[z * resolution + x] = Mathf.Max(0f, waterY - ground);
                    }
                }

                return depth;
            });
        }

        private void ApplyDepthMap(float[] depth, Vector2 origin)
        {
            int resolution = _depthMapResolution;
            if (_depthTexture == null || _depthTexture.width != resolution)
            {
                if (_depthTexture != null)
                {
                    Destroy(_depthTexture);
                }

                _depthTexture = new Texture2D(resolution, resolution, TextureFormat.RFloat, false, true)
                {
                    name = "NAV Sea Depth",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
            }

            _depthTexture.SetPixelData(depth, 0);
            _depthTexture.Apply(false, false);
            _depth = depth;
            _depthOrigin = origin;
            _depthCell = _depthMapSize / (resolution - 1);
            Shader.SetGlobalTexture(SeaDepthId, _depthTexture);
            // xy: world XZ of texel 0's centre, z: map size between first and last texel centres, w: texels.
            Shader.SetGlobalVector(SeaDepthRectId, new Vector4(origin.x, origin.y, _depthMapSize, resolution));
            WaveField.DepthAt = DepthAt;
        }

        /// <summary>Water depth (m) at a world point - bilinear on the depth map, deep outside it.</summary>
        private float DepthAt(float x, float z)
        {
            float[] depth = _depth;
            if (depth == null)
            {
                return 1000f;
            }

            int resolution = _depthMapResolution;
            float fx = (x - _depthOrigin.x) / _depthCell;
            float fz = (z - _depthOrigin.y) / _depthCell;
            if (fx < 0f || fz < 0f || fx > resolution - 1 || fz > resolution - 1)
            {
                return 1000f;
            }

            int ix = Mathf.Min((int)fx, resolution - 2);
            int iz = Mathf.Min((int)fz, resolution - 2);
            float tx = fx - ix;
            float tz = fz - iz;
            int i = iz * resolution + ix;
            float bottom = Mathf.Lerp(depth[i], depth[i + 1], tx);
            float top = Mathf.Lerp(depth[i + resolution], depth[i + resolution + 1], tx);
            return Mathf.Lerp(bottom, top, tz);
        }

        private void LateUpdate()
        {
            UnityEngine.Camera view = UnityEngine.Camera.main;
            if (view == null || _root == null)
            {
                return;
            }

            Vector3 eye = view.transform.position;
            WaveField.FadeCentre = new Vector2(eye.x, eye.z);

            // Steps of the largest cell keep every ring on its own world grid.
            float step = _baseCellSize * (1 << (_rings - 1));
            _root.position = new Vector3(Mathf.Round(eye.x / step) * step, transform.position.y, Mathf.Round(eye.z / step) * step);

            for (int i = 0; i < WaveField.Count; i++)
            {
                _shaderDirs[i] = WaveField.ShaderDirection(i);
                _shaderAmps[i] = WaveField.ShaderAmplitude(i);
            }

            Shader.SetGlobalVectorArray(WaveDirsId, _shaderDirs);
            Shader.SetGlobalVectorArray(WaveAmpsId, _shaderAmps);
            Shader.SetGlobalFloat(WaveCountId, WaveField.Count);
            Shader.SetGlobalFloat(WaveTimeId, WaveField.Time);
            Shader.SetGlobalVector(WaveCentreId, new Vector4(eye.x, eye.z, 0f, 0f));
            Shader.SetGlobalFloat(WaveMaxHeightId, WaveField.MaxHeight);
        }

        private void BuildRings(Material material)
        {
            _root = new GameObject("Ocean Surface").transform;
            _root.position = transform.position;
            for (int ring = 0; ring < _rings; ring++)
            {
                float cell = _baseCellSize * (1 << ring);
                Mesh mesh = BuildRingMesh(cell, ring > 0);
                _meshes.Add(mesh);

                var level = new GameObject($"Ocean Ring {ring}");
                level.layer = gameObject.layer;
                level.transform.SetParent(_root, false);
                level.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = level.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
        }

        // A GridCells x GridCells grid centred on the origin, the middle half cut out when hollow.
        // uv0: (1 on odd outer-edge vertices = morph, axis of that edge 0 = X / 1 = Z); uv1.x: cell.
        private static Mesh BuildRingMesh(float cell, bool hollow)
        {
            const int n = GridCells + 1;
            float half = GridCells * cell * 0.5f;
            var vertices = new Vector3[n * n];
            var morph = new Vector2[n * n];
            var cells = new Vector2[n * n];
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    vertices[i] = new Vector3(x * cell - half, 0f, z * cell - half);
                    bool alongX = (z == 0 || z == GridCells) && (x & 1) == 1;
                    bool alongZ = (x == 0 || x == GridCells) && (z & 1) == 1;
                    morph[i] = new Vector2(alongX || alongZ ? 1f : 0f, alongZ ? 1f : 0f);
                    cells[i] = new Vector2(cell, 0f);
                }
            }

            var triangles = new List<int>(GridCells * GridCells * 6);
            for (int z = 0; z < GridCells; z++)
            {
                for (int x = 0; x < GridCells; x++)
                {
                    if (hollow && x >= HoleStart && x < HoleEnd && z >= HoleStart && z < HoleEnd)
                    {
                        continue;
                    }

                    int a = z * n + x;
                    int b = a + 1;
                    int c = a + n;
                    int d = c + 1;
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            var mesh = new Mesh { name = $"Ocean Ring {cell} m", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, morph);
            mesh.SetUVs(1, cells);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // Waves move the vertices in the shader - keep the bounds generous.
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(half * 2f, 40f, half * 2f));
            return mesh;
        }
    }
}
