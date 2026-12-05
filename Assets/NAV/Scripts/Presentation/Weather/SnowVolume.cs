using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using NAV.Gameplay.AI;
using NAV.Gameplay.Player;
using NAV.Presentation.Animation;
using NAV.World.Generation;
using NAV.World.TimeOfDay;
using NAV.World.Weather;

namespace NAV.Presentation.Weather
{
    /// <summary>
    /// Snow with depth round the player, and the tracks left in it (developer 2026-12-04: "сделать
    /// снег объёмным, чтоб при ходьбе игрок оставлял следы; снегопад закрывает все следы").
    ///  - A grid (Area metres square, Spacing apart) follows the camera, snapped so it never swims; its
    ///    shader (NAV/SnowVolume) lays it on the terrain - a height map composed on the GPU from the
    ///    terrain tiles' own heightmaps - and raises it by the snow's depth (SnowCover x MaxDepth), thin
    ///    to nothing at the grid's edge, where the screen-space snow (SnowCoverFeature) carries on.
    ///  - The trail map over the same square: the hero's feet (humanoid foot bones near the ground)
    ///    press prints, creatures press a track where they walk, the Leshy prints each step
    ///    (LegGrounding.FootPlanted). Pressed snow sinks almost to the ground.
    ///  - Falling snow fills the tracks in (FillHours - 6 game hours - of full snowfall; slowly, the developer 2026-12-04); without snowfall they stay.
    ///    Tracks that leave the square are gone, and none are saved.
    /// Everything stops while no snow lies.
    /// </summary>
    public class SnowVolume : MonoBehaviour
    {
        private static readonly int AreaId = Shader.PropertyToID("_NAV_SnowArea");
        private static readonly int TexelId = Shader.PropertyToID("_NAV_SnowTexel");
        private static readonly int TerrainHeightId = Shader.PropertyToID("_NAV_SnowTerrainHeight");
        private static readonly int TrailsId = Shader.PropertyToID("_NAV_SnowTrails");
        private static readonly int SeaLevelId = Shader.PropertyToID("_NAV_SnowSeaLevel");
        private static readonly int ShiftId = Shader.PropertyToID("_Shift");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int HeightmapId = Shader.PropertyToID("_Heightmap");
        private static readonly int HeightmapTexelId = Shader.PropertyToID("_HeightmapTexel");
        private static readonly int TerrainYId = Shader.PropertyToID("_TerrainY");
        private static readonly int HeightScaleId = Shader.PropertyToID("_HeightScale");

        // Unity stores terrain heights in half the 16-bit range (kMaxHeight = 32766 / 65535).
        private const float HeightmapRange = 65535f / 32766f;

        [SerializeField] private Material _snowMaterial;
        [SerializeField] private Shader _trailShader;
        [Tooltip("Side of the square round the player with deep snow (m).")]
        [SerializeField, Min(16f)] private float _area = 64f;
        [Tooltip("Grid spacing (m) - the prints' detail comes from the trail map, not the grid.")]
        [SerializeField, Range(0.1f, 1f)] private float _spacing = 0.25f;
        [SerializeField, Range(128, 1024)] private int _trailResolution = 512;
        [Tooltip("Game hours of full snowfall that fill a track in completely.")]
        [SerializeField, Min(0.05f)] private float _fillHours = 6f;
        [Tooltip("Re-centre once the camera is this far from the square's centre (m).")]
        [SerializeField, Min(1f)] private float _recentreDistance = 8f;

        [Header("Prints")]
        [SerializeField] private Vector2 _footSize = new(0.2f, 0.34f);
        [Tooltip("A foot presses while it is this close above the ground (m).")]
        [SerializeField, Min(0.01f)] private float _footContact = 0.16f;
        [SerializeField] private float _leshyFootSize = 1.1f;

        private Material _trailMaterial;
        private Mesh _grid;
        private Mesh _quad;
        private Mesh _screenQuad;
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private RenderTexture _terrainHeight;
        private RenderTexture[] _trails = new RenderTexture[2];
        private int _current;
        private CommandBuffer _commands;
        private MaterialPropertyBlock _block;
        private Vector2 _origin = new(float.MaxValue, 0f);
        private bool _terrainDirty = true;
        private int _terrainCount;
        private float _lastHours = -1f;
        private Vector2 _pendingShift;
        private Transform _leftFoot;
        private Transform _rightFoot;
        private Transform _playerRoot;
        private readonly Dictionary<LegGrounding, System.Action<Vector3>> _watchedLegs = new();
        private readonly List<Vector4> _plantedPrints = new(); // xyz = point, w = the walker's size
        private float _nextScan;

        private void OnEnable()
        {
            if (_trailShader == null)
            {
                _trailShader = Shader.Find("Hidden/NAV/SnowTrail");
            }

            _trailMaterial = _trailShader != null ? new Material(_trailShader) { hideFlags = HideFlags.DontSave } : null;
            _commands = new CommandBuffer { name = "NAV Snow Volume" };
            _block = new MaterialPropertyBlock();
            _quad = BuildQuad();
            _screenQuad = BuildScreenQuad();
        }

        private void OnDisable()
        {
            _commands?.Release();
            _commands = null;
            Release(ref _terrainHeight);
            Release(ref _trails[0]);
            Release(ref _trails[1]);
            if (_trailMaterial != null)
            {
                Destroy(_trailMaterial);
            }

            if (_grid != null)
            {
                Destroy(_grid);
            }

            if (_quad != null)
            {
                Destroy(_quad);
            }

            if (_screenQuad != null)
            {
                Destroy(_screenQuad);
            }

            foreach (KeyValuePair<LegGrounding, System.Action<Vector3>> watched in _watchedLegs)
            {
                if (watched.Key != null)
                {
                    watched.Key.FootPlanted -= watched.Value;
                }
            }

            _watchedLegs.Clear();
            _origin = new Vector2(float.MaxValue, 0f);
        }

        private void LateUpdate()
        {
            SnowCover snow = SnowCover.Instance;
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (snow == null || snow.Cover <= 0.001f || camera == null || _snowMaterial == null || _trailMaterial == null)
            {
                _plantedPrints.Clear();
                return;
            }

            EnsureResources();
            Recentre(camera.transform.position);
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 1f;
                FindFeet();
                WatchLegs();
            }

            _commands.Clear();
            if (_terrainDirty || Terrain.activeTerrains.Length != _terrainCount)
            {
                DrawTerrainHeights();
            }

            CarryTrails(snow);
            DrawPrints();
            Graphics.ExecuteCommandBuffer(_commands);

            Shader.SetGlobalTexture(TerrainHeightId, _terrainHeight);
            Shader.SetGlobalTexture(TrailsId, _trails[_current]);
            Shader.SetGlobalVector(AreaId, new Vector4(_origin.x, _origin.y, _area, 1f / _area));
            Shader.SetGlobalVector(TexelId, new Vector4(1f / _terrainHeight.width, 1f / _trailResolution, 0f, 0f));
            Shader.SetGlobalFloat(SeaLevelId, WorldGenerator.SeaLevel);

            // The grid sits at the square's corner; its own bounds are made huge so it's never culled
            // (the shader moves it onto the terrain).
            Graphics.RenderMesh(new RenderParams(_snowMaterial)
            {
                worldBounds = new Bounds(new Vector3(_origin.x + _area * 0.5f, camera.transform.position.y, _origin.y + _area * 0.5f), new Vector3(_area, 2000f, _area)),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
                renderingLayerMask = 1u,
            }, _grid, 0, Matrix4x4.Translate(new Vector3(_origin.x, 0f, _origin.y)));
        }

        // ---- resources ----

        private void EnsureResources()
        {
            if (_grid == null)
            {
                _grid = BuildGrid(_area, _spacing);
            }

            int terrainResolution = Mathf.CeilToInt(_area / _spacing);
            if (_terrainHeight == null)
            {
                _terrainHeight = NewMap(terrainResolution, GraphicsFormat.R32_SFloat, FilterMode.Bilinear, "NAV Snow Terrain Height");
                _terrainDirty = true;
            }

            for (int i = 0; i < 2; i++)
            {
                if (_trails[i] == null)
                {
                    _trails[i] = NewMap(_trailResolution, GraphicsFormat.R16_SFloat, FilterMode.Bilinear, "NAV Snow Trails " + i);
                    Graphics.SetRenderTarget(_trails[i]);
                    GL.Clear(false, true, Color.clear);
                    Graphics.SetRenderTarget(null);
                }
            }
        }

        private static RenderTexture NewMap(int size, GraphicsFormat format, FilterMode filter, string name)
        {
            if (!SystemInfo.IsFormatSupported(format, GraphicsFormatUsage.Render))
            {
                format = GraphicsFormat.R16_SFloat;
            }

            var map = new RenderTexture(size, size, format, GraphicsFormat.None)
            {
                name = name,
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
            };
            map.Create();
            return map;
        }

        private static void Release(ref RenderTexture map)
        {
            if (map != null)
            {
                map.Release();
                Destroy(map);
                map = null;
            }
        }

        // ---- the square ----

        private void Recentre(Vector3 camera)
        {
            Vector2 centre = new(_origin.x + _area * 0.5f, _origin.y + _area * 0.5f);
            if (_origin.x != float.MaxValue && Vector2.Distance(centre, new Vector2(camera.x, camera.z)) < _recentreDistance)
            {
                return;
            }

            // Snapped to whole trail texels and grid steps, so nothing shifts by a fraction.
            float step = Mathf.Max(_spacing, _area / _trailResolution);
            step = Mathf.Ceil(1f / step) * step;
            Vector2 origin = new(Mathf.Round((camera.x - _area * 0.5f) / step) * step, Mathf.Round((camera.z - _area * 0.5f) / step) * step);
            _pendingShift = _origin.x == float.MaxValue ? new Vector2(10f, 10f) : (origin - _origin) / _area;
            _origin = origin;
            _terrainDirty = true;
        }

        private Matrix4x4 TopDownView() =>
            Matrix4x4.TRS(new Vector3(_origin.x + _area * 0.5f, 4000f, _origin.y + _area * 0.5f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1f, 1f, -1f)).inverse;

        private Matrix4x4 TopDownProjection() =>
            Matrix4x4.Ortho(-_area * 0.5f, _area * 0.5f, -_area * 0.5f, _area * 0.5f, 0.1f, 8000f);

        // Each terrain tile's GPU heightmap drawn as a quad over its footprint, as world heights.
        private void DrawTerrainHeights()
        {
            _terrainDirty = false;
            Terrain[] terrains = Terrain.activeTerrains;
            _terrainCount = terrains.Length;
            _commands.SetRenderTarget(_terrainHeight);
            _commands.ClearRenderTarget(false, true, new Color(-100000f, 0f, 0f, 0f));
            _commands.SetViewProjectionMatrices(TopDownView(), TopDownProjection());
            var area = new Rect(_origin.x, _origin.y, _area, _area);
            foreach (Terrain terrain in terrains)
            {
                if (terrain == null || terrain.terrainData == null)
                {
                    continue;
                }

                TerrainData data = terrain.terrainData;
                Vector3 position = terrain.GetPosition();
                var footprint = new Rect(position.x, position.z, data.size.x, data.size.z);
                if (!footprint.Overlaps(area) || data.heightmapTexture == null)
                {
                    continue;
                }

                int resolution = data.heightmapResolution;
                _block.Clear();
                _block.SetTexture(HeightmapId, data.heightmapTexture);
                _block.SetVector(HeightmapTexelId, new Vector4(1f / resolution, (resolution - 1f) / resolution, 0f, 0f));
                _block.SetFloat(TerrainYId, position.y);
                _block.SetFloat(HeightScaleId, data.size.y * HeightmapRange);
                Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(position.x, 0f, position.z), Quaternion.identity, new Vector3(data.size.x, 1f, data.size.z));
                _commands.DrawMesh(_quad, matrix, _trailMaterial, 0, 2, _block);
            }
        }

        // ---- trails ----

        private void CarryTrails(SnowCover snow)
        {
            float hours = 0f;
            WorldClock clock = WorldClockCache;
            if (clock != null)
            {
                float now = clock.Day * 24f + clock.Hour;
                hours = _lastHours < 0f ? 0f : Mathf.Clamp(now - _lastHours, 0f, 24f);
                _lastHours = now;
            }

            WeatherSystem weather = WeatherCache;
            float snowing = weather != null ? Mathf.Clamp01(weather.Evaluate(w => w.SnowRate) / 900f) : 0f;
            float fill = snowing * hours / _fillHours;
            if (fill <= 0f && _pendingShift == Vector2.zero)
            {
                return;
            }

            int next = 1 - _current;
            _trailMaterial.SetVector(ShiftId, new Vector4(_pendingShift.x, _pendingShift.y, 0f, 0f));
            _trailMaterial.SetFloat(FillId, fill);
            // Drawn as a 0..1 quad (CommandBuffer.Blit gives a custom shader no uv).
            _block.Clear();
            _block.SetTexture(MainTexId, _trails[_current]);
            _commands.SetRenderTarget(_trails[next]);
            _commands.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0f, 1f, 0f, 1f, -1f, 1f));
            _commands.DrawMesh(_screenQuad, Matrix4x4.identity, _trailMaterial, 0, 0, _block);
            _current = next;
            _pendingShift = Vector2.zero;
        }

        private void DrawPrints()
        {
            _commands.SetRenderTarget(_trails[_current]);
            _commands.SetViewProjectionMatrices(TopDownView(), TopDownProjection());

            // The hero: each foot that is down presses its print, turned along the body.
            if (_playerRoot != null)
            {
                float ground = _playerRoot.position.y;
                Quaternion facing = Quaternion.Euler(0f, _playerRoot.eulerAngles.y, 0f);
                StampFoot(_leftFoot, ground, facing);
                StampFoot(_rightFoot, ground, facing);
            }

            // Creatures (not the Leshy - his feet print themselves): a track where they walk.
            foreach (Creature creature in Creature.All)
            {
                if (creature == null || !creature.IsAlive || creature.GetComponent<LegGrounding>() != null)
                {
                    continue;
                }

                if (creature.TryGetComponent(out NavMeshAgent agent) && agent.enabled && agent.velocity.sqrMagnitude > 0.04f)
                {
                    float width = Mathf.Max(0.25f, agent.radius * creature.transform.lossyScale.x * 0.9f);
                    Stamp(creature.transform.position, Quaternion.LookRotation(Flat(agent.velocity)), new Vector2(width, width * 1.4f), 0.9f);
                }
            }

            // The Leshy's steps, as big as he is (the small peaceful form leaves small ones).
            foreach (Vector4 print in _plantedPrints)
            {
                Stamp(print, Quaternion.identity, new Vector2(_leshyFootSize, _leshyFootSize * 1.3f) * print.w, 1f);
            }

            _plantedPrints.Clear();
        }

        private void StampFoot(Transform foot, float ground, Quaternion facing)
        {
            if (foot != null && foot.position.y - ground < _footContact)
            {
                Stamp(foot.position, facing, _footSize, 1f);
            }
        }

        private void Stamp(Vector3 at, Quaternion rotation, Vector2 size, float strength)
        {
            _block.Clear();
            _block.SetFloat(StrengthId, strength);
            Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(at.x, 0f, at.z), rotation, new Vector3(size.x, 1f, size.y)) * Matrix4x4.Translate(new Vector3(-0.5f, 0f, -0.5f));
            _commands.DrawMesh(_quad, matrix, _trailMaterial, 0, 1, _block);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
        }

        // ---- who walks ----

        private WorldClock _clock;
        private WeatherSystem _weather;
        private WorldClock WorldClockCache => _clock != null ? _clock : _clock = FindAnyObjectByType<WorldClock>();
        private WeatherSystem WeatherCache => _weather != null ? _weather : _weather = FindAnyObjectByType<WeatherSystem>();

        private void FindFeet()
        {
            if (_playerRoot != null && _leftFoot != null)
            {
                return;
            }

            PlayerMotor player = FindAnyObjectByType<PlayerMotor>();
            if (player == null)
            {
                return;
            }

            _playerRoot = player.transform;
            foreach (Animator animator in player.GetComponentsInChildren<Animator>())
            {
                if (animator.isHuman)
                {
                    _leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    _rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                    break;
                }
            }
        }

        private void WatchLegs()
        {
            foreach (Creature creature in Creature.All)
            {
                if (creature != null && creature.TryGetComponent(out LegGrounding legs) && !_watchedLegs.ContainsKey(legs))
                {
                    Transform body = legs.transform;
                    System.Action<Vector3> handler = point => _plantedPrints.Add(new Vector4(point.x, point.y, point.z, Mathf.Max(0.1f, body != null ? body.lossyScale.y : 1f)));
                    legs.FootPlanted += handler;
                    _watchedLegs.Add(legs, handler);
                }
            }

            var gone = new List<LegGrounding>();
            foreach (LegGrounding legs in _watchedLegs.Keys)
            {
                if (legs == null)
                {
                    gone.Add(legs);
                }
            }

            foreach (LegGrounding legs in gone)
            {
                _watchedLegs.Remove(legs);
            }
        }

        // ---- meshes ----

        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "Snow Stamp Quad", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            return mesh;
        }

        private static Mesh BuildScreenQuad()
        {
            var mesh = new Mesh { name = "Snow Map Quad", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            return mesh;
        }

        private static Mesh BuildGrid(float size, float spacing)
        {
            int cells = Mathf.CeilToInt(size / spacing);
            int side = cells + 1;
            var vertices = new Vector3[side * side];
            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    vertices[z * side + x] = new Vector3(x * size / cells, 0f, z * size / cells);
                }
            }

            var triangles = new int[cells * cells * 6];
            int t = 0;
            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    int i = z * side + x;
                    triangles[t++] = i;
                    triangles[t++] = i + side;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + side;
                    triangles[t++] = i + side + 1;
                }
            }

            var mesh = new Mesh { name = "Snow Volume Grid", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(new Vector3(size * 0.5f, 0f, size * 0.5f), new Vector3(size, 4000f, size));
            return mesh;
        }
    }
}
