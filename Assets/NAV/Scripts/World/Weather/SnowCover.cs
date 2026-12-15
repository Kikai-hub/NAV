using UnityEngine;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;

namespace NAV.World.Weather
{
    /// <summary>
    /// How much snow lies on the world (stage 1b N4, 2026-12-04): 0 = none, 1 = everything that
    /// faces the sky is white. The season sets the most there can be (SeasonSystem.SnowCover: none
    /// in summer, full in deep winter, blended across the boundaries); within that, snow only
    /// gathers while it actually snows (WeatherSystem, SnowRate) and melts slowly when the season
    /// allows less - so the first snow of late autumn comes with a snowfall, not out of nowhere.
    /// Counted in game hours, so sleeping through a snowy night wakes you to a white world.
    /// When the season allows clearly more than lies and nothing falls, it calls a snowfall itself
    /// (winter always arrives with one). Not saved: a loaded world starts at the season's full amount;
    /// a clock jump (debug) lays none - the snowfall does. Published as the global shader parameter _NAV_SnowCover (SnowCoverFeature draws it).
    /// </summary>
    public class SnowCover : MonoBehaviour
    {
        private static readonly int SnowCoverId = Shader.PropertyToID("_NAV_SnowCover");

        [SerializeField] private WeatherSystem _weather;
        [SerializeField] private WorldClock _clock;
        [Tooltip("Snowfall (particles per second) that counts as a full snowfall - lighter snow gathers slower.")]
        [SerializeField, Min(1f)] private float _fullSnowRate = 900f;
        [Tooltip("Game hours of full snowfall from bare ground to full cover.")]
        [SerializeField, Min(0.1f)] private float _hoursToCover = 5f;
        [Tooltip("Game hours to melt full cover once the season allows none.")]
        [SerializeField, Min(0.1f)] private float _hoursToMelt = 24f;

        [Header("Snow surface (2026-12-15, Megascans snows - SnowDetail.hlsl)")]
        [Tooltip("Fresh snow: albedo, normal map, mask (G = AO). Empty = the plain white snow.")]
        [SerializeField] private Texture2D _albedoA;
        [SerializeField] private Texture2D _normalA;
        [SerializeField] private Texture2D _maskA;
        [Tooltip("Wind-swept snow, mixed with the fresh one in soft patches ~25 m across.")]
        [SerializeField] private Texture2D _albedoB;
        [SerializeField] private Texture2D _normalB;
        [SerializeField] private Texture2D _maskB;
        [Tooltip("Mean linear colour of the two albedos - the snow only varies around its own white.")]
        [SerializeField] private Color _albedoMean = new(0.68f, 0.69f, 0.71f, 1f);
        [SerializeField, Min(0.1f)] private float _tileSize = 2.5f;
        [SerializeField, Range(0f, 2f)] private float _normalStrength = 2f;
        [SerializeField, Range(0f, 1f)] private float _albedoStrength = 1f;
        [Tooltip("Distance (m) over which the detail fades out - no shimmer far off.")]
        [SerializeField] private Vector2 _detailFade = new(40f, 90f);

        private static readonly int DetailId = Shader.PropertyToID("_NAV_SnowDetail");

        private void PublishDetail()
        {
            bool on = _albedoA != null && _normalA != null && _maskA != null;
            Shader.SetGlobalVector(DetailId, new Vector4(1f / _tileSize, _normalStrength, _albedoStrength, on ? 1f : 0f));
            if (!on)
            {
                return;
            }

            Shader.SetGlobalTexture("_NAV_SnowAlbedoA", _albedoA);
            Shader.SetGlobalTexture("_NAV_SnowNormalA", _normalA);
            Shader.SetGlobalTexture("_NAV_SnowMaskA", _maskA);
            Shader.SetGlobalTexture("_NAV_SnowAlbedoB", _albedoB != null ? _albedoB : _albedoA);
            Shader.SetGlobalTexture("_NAV_SnowNormalB", _normalB != null ? _normalB : _normalA);
            Shader.SetGlobalTexture("_NAV_SnowMaskB", _maskB != null ? _maskB : _maskA);
            Shader.SetGlobalVector("_NAV_SnowDetailMean", _albedoMean);
            Shader.SetGlobalVector("_NAV_SnowDetailFade", new Vector4(_detailFade.x, Mathf.Max(_detailFade.y, _detailFade.x + 1f), 0f, 0f));
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                PublishDetail();
            }
        }

        private bool _started;
        private float _lastHours;
        private float _nextFirstSnowCheck;

        // How much more snow the season must allow than lies before it calls a snowfall.
        private const float FirstSnowGap = 0.2f;

        /// <summary>The world's snow while one is open.</summary>
        public static SnowCover Instance { get; private set; }

        /// <summary>Snow lying now, 0..1.</summary>
        public float Cover { get; private set; }

        private void Awake()
        {
            if (_weather == null)
            {
                _weather = GetComponent<WeatherSystem>();
            }

            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }
        }

        private void OnEnable()
        {
            Instance = this;
            PublishDetail();
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Shader.SetGlobalFloat(SnowCoverId, 0f);
            Shader.SetGlobalVector(DetailId, Vector4.zero);
        }

        private void LateUpdate()
        {
            SeasonSystem seasons = SeasonSystem.Instance;
            if (seasons == null || !seasons.IsReady || _clock == null)
            {
                Cover = 0f;
                Shader.SetGlobalFloat(SnowCoverId, 0f);
                return;
            }

            float most = seasons.SnowCover;
            float hours = _clock.Day * 24f + _clock.Hour;
            float passed = hours - _lastHours;
            _lastHours = hours;

            if (!_started)
            {
                // A world opening: it has been lying there all along.
                _started = true;
                Cover = most;
            }
            else if (passed < 0f || passed >= 24f)
            {
                // A clock jump (debug): no snow out of nowhere - the first snowfall below lays it.
                Cover = Mathf.Min(Cover, most);
            }
            else if (Cover > most)
            {
                Cover = Mathf.Max(most, Cover - passed / _hoursToMelt);
            }
            else
            {
                float snowing = _weather != null ? Mathf.Clamp01(_weather.Evaluate(w => w.SnowRate) / _fullSnowRate) : 0f;
                Cover = Mathf.Min(most, Cover + snowing * passed / _hoursToCover);
            }

            CallFirstSnow(most);
            Shader.SetGlobalFloat(SnowCoverId, Cover);
        }

        // Winter comes with a snowfall (developer 2026-12-04): while the season allows clearly more snow
        // than lies and nothing is falling, the weather turns to snow - and that snowfall lays it.
        private void CallFirstSnow(float most)
        {
            if (_weather == null || Time.unscaledTime < _nextFirstSnowCheck || most - Cover < FirstSnowGap)
            {
                return;
            }

            _nextFirstSnowCheck = Time.unscaledTime + 10f;
            if (_weather.Current == null || _weather.Current.SnowRate > 0f)
            {
                return;
            }

            WeatherDefinition snow = null;
            foreach (WeatherDefinition weather in _weather.Weathers)
            {
                if (weather != null && weather.SnowRate > 0f && weather.RainRate <= 0f && (snow == null || weather.SnowRate > snow.SnowRate))
                {
                    snow = weather;
                }
            }

            if (snow != null)
            {
                Debug.Log($"{nameof(SnowCover)}: the season wants snow ({most:F2}, lying {Cover:F2}) - it starts to snow.", this);
                _weather.SetWeather(snow, blend: true);
            }
        }

        /// <summary>Debug: lies the season's full snow at once (dev console "snow").</summary>
        public void SetCover(float cover)
        {
            Cover = Mathf.Clamp01(cover);
        }
    }
}
