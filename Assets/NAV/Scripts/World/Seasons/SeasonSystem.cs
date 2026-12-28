using System;
using UnityEngine;
using NAV.World.TimeOfDay;
using NAV.World.Weather;

namespace NAV.World.Seasons
{
    /// <summary>
    /// The season of the world (GDD 5 "Seasons", STEAM_DEMO_PLAN stage 1b wave 1). Pure
    /// derivation from WorldClock Day/Hour, like the moon phase: nothing is saved, a loaded world
    /// is in the right season at once. Each frame it works out the day of the year, the current
    /// season and the look blended between neighbouring seasons, and publishes that look as
    /// global shader parameters, so trees, grass, snow and sky read one set of values without
    /// touching materials:
    ///   _NAV_YearProgress (0..1, 0 = first morning of spring), _NAV_FoliageTint,
    ///   _NAV_FoliageAmount, _NAV_GrassTint, _NAV_SeasonSnow (how much snow the season allows; the snow
    ///   actually lying, _NAV_SnowCover, is SnowCover's - it grows only while it snows).
    /// Gameplay (the Leshy's sleep, hints, HUD) listens to SeasonChanged or asks IsInWindow.
    /// </summary>
    public class SeasonSystem : MonoBehaviour
    {
        // A clock jump bigger than this (a load, a debug SetTime) re-dates the season quietly,
        // without SeasonChanged: nothing "happened" in the world, the game just opened there.
        private const float JumpDays = 1f;

        private static readonly int YearProgressId = Shader.PropertyToID("_NAV_YearProgress");
        private static readonly int FoliageTintId = Shader.PropertyToID("_NAV_FoliageTint");
        private static readonly int FoliageAmountId = Shader.PropertyToID("_NAV_FoliageAmount");
        private static readonly int GrassTintId = Shader.PropertyToID("_NAV_GrassTint");
        private static readonly int SnowCoverId = Shader.PropertyToID("_NAV_SeasonSnow");
        private static readonly int SeasonOnId = Shader.PropertyToID("_NAV_SeasonOn");

        [SerializeField] private WorldClock _clock;
        [SerializeField] private SeasonSettings _settings;

        [Header("Debug (read only, filled in Play Mode)")]
        [SerializeField] private Season _debugSeason;
        [SerializeField] private float _debugDayOfYear;
        [SerializeField] private int _debugDayOfSeason;
        [SerializeField] private string _debugBlend;

        private bool _evaluated;
        private SeasonDefinition _blendFrom;
        private SeasonDefinition _blendTo;
        private float _blendWeight;
        private float _lastDayOfYearAbsolute;

        /// <summary>The world's season system while a world is open (null in the menu).</summary>
        public static SeasonSystem Instance { get; private set; }

        public SeasonSettings Settings => _settings;
        public bool IsReady => _evaluated;

        /// <summary>Spring and summer: herbs, berries, mushrooms, flowers and ferns stand. In autumn they die and nothing of it
        /// grows until spring (developer, 2026-12-28). True where there are no seasons (the menu).</summary>
        public static bool PlantsGrow => Instance == null || !Instance._evaluated || Instance.CurrentSeason is Season.Spring or Season.Summer;

        /// <summary>0 .. DaysPerYear; 0 = the first morning of spring.</summary>
        public float DayOfYear { get; private set; }

        /// <summary>0 .. 1 over the year, 0 = the first morning of spring.</summary>
        public float YearProgress => DayOfYear / _settings.DaysPerYear;

        public Season CurrentSeason { get; private set; }

        /// <summary>0 .. 1 through the current season.</summary>
        public float SeasonProgress { get; private set; }

        /// <summary>1 .. DaysPerSeason - which day of the current season it is.</summary>
        public int DayOfSeason => Mathf.FloorToInt(SeasonProgress * _settings.DaysPerSeason) + 1;

        public SeasonDefinition CurrentDefinition => _settings.Get(CurrentSeason);

        // The look, blended across season boundaries.
        public Color FoliageTint { get; private set; } = Color.white;
        public float FoliageAmount { get; private set; } = 1f;
        public Color GrassTint { get; private set; } = Color.white;
        public float SnowCover { get; private set; }
        public Color SunTint { get; private set; } = Color.white;

        /// <summary>The season's weight for a weather, blended across season boundaries like the
        /// look (WeatherSystem multiplies its transition weights by it).</summary>
        public float WeatherWeight(WeatherDefinition weather)
        {
            if (!_evaluated || _blendFrom == null || _blendTo == null)
            {
                return 1f;
            }

            return Mathf.Lerp(_blendFrom.WeatherWeight(weather), _blendTo.WeatherWeight(weather), _blendWeight);
        }

        /// <summary>Fires with the new season when the year moves into it by playing or
        /// sleeping (not when a save opens in another season).</summary>
        public event Action<Season> SeasonChanged;

        private void Awake()
        {
            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }

            if (_clock == null || _clock.Settings == null || _settings == null || !_settings.IsComplete)
            {
                Debug.LogError($"{nameof(SeasonSystem)} on '{name}' needs a WorldClock and complete SeasonSettings (NAV > World > Set Up Seasons).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            // Neutral look, so the editor and the menu never keep a world's winter.
            Shader.SetGlobalFloat(SeasonOnId, 0f);
            Shader.SetGlobalFloat(YearProgressId, 0.375f);
            Shader.SetGlobalColor(FoliageTintId, Color.white);
            Shader.SetGlobalFloat(FoliageAmountId, 1f);
            Shader.SetGlobalColor(GrassTintId, Color.white);
            Shader.SetGlobalFloat(SnowCoverId, 0f);
        }

        private void Start()
        {
            Evaluate();
        }

        // After WorldClock.Update, before rendering.
        private void LateUpdate()
        {
            Evaluate();
        }

        /// <summary>Day of the year (0 .. DaysPerYear) at a clock time. Day 1 at the new-game
        /// start hour is Settings.NewWorldDayOfYear.</summary>
        public float DayOfYearAt(int day, float hour) => Mathf.Repeat(AbsoluteDays(day, hour), _settings.DaysPerYear);

        /// <summary>Season at a day of the year.</summary>
        public Season SeasonAt(float dayOfYear)
        {
            int index = Mathf.FloorToInt(Mathf.Repeat(dayOfYear, _settings.DaysPerYear) / _settings.DaysPerSeason);
            return (Season)Mathf.Clamp(index, 0, 3);
        }

        /// <summary>Day of the year at which a season starts plus a fraction of it (0.5 = its
        /// middle) - for windows like "the Leshy sleeps from mid-autumn to spring".</summary>
        public float DayOfYearOf(Season season, float fraction) => ((int)season + fraction) * _settings.DaysPerSeason;

        /// <summary>True while the day of the year is inside [from, to), wrapping over the new
        /// year (from 22.5 to 0 = mid-autumn to the end of winter).</summary>
        public bool IsInWindow(float fromDayOfYear, float toDayOfYear)
        {
            float year = _settings.DaysPerYear;
            float length = Mathf.Repeat(toDayOfYear - fromDayOfYear, year);
            return Mathf.Repeat(DayOfYear - fromDayOfYear, year) < length;
        }

        /// <summary>In-game days from now until a day of the year comes round again.</summary>
        public float DaysUntil(float dayOfYear) => Mathf.Repeat(dayOfYear - DayOfYear, _settings.DaysPerYear);

        private float AbsoluteDays(int day, float hour) =>
            _settings.NewWorldDayOfYear + (day - 1) + (hour - _clock.Settings.NewGameStartHour) / 24f;

        /// <summary>Growing days (every day except winter's) from the world's first year start to a
        /// clock time - what plants count (TreeGrowthSystem): the difference between two such
        /// values is how long something has grown between them, winters left out.</summary>
        public float GrowingDaysAt(int day, float hour)
        {
            float absolute = AbsoluteDays(day, hour);
            float year = _settings.DaysPerYear;
            float growingPerYear = 3f * _settings.DaysPerSeason; // spring, summer, autumn
            float years = Mathf.Floor(absolute / year);
            float inYear = absolute - years * year;
            return years * growingPerYear + Mathf.Min(inYear, growingPerYear);
        }

        /// <summary>Growing days now (see GrowingDaysAt).</summary>
        public float GrowingDaysNow => GrowingDaysAt(_clock.Day, _clock.Hour);

        private void Evaluate()
        {
            float absolute = AbsoluteDays(_clock.Day, _clock.Hour);
            float days = _settings.DaysPerSeason;
            DayOfYear = Mathf.Repeat(absolute, _settings.DaysPerYear);
            Season season = SeasonAt(DayOfYear);
            SeasonProgress = Mathf.Clamp01((DayOfYear - (int)season * days) / days);

            // Blend: within BlendDays/2 of a boundary, lerp from the season before it to the one
            // after it (smoothstep, half-way exactly at the boundary); elsewhere the pure season.
            SeasonDefinition from = _settings.Get(season);
            SeasonDefinition to = from;
            float weight = 0f;
            float blendDays = _settings.BlendDays;
            int boundary = Mathf.RoundToInt(DayOfYear / days);
            float offset = DayOfYear - boundary * days;
            if (blendDays > 0f && Mathf.Abs(offset) < blendDays * 0.5f)
            {
                int next = boundary % 4;
                from = _settings.Get((Season)((next + 3) % 4));
                to = _settings.Get((Season)next);
                weight = Mathf.SmoothStep(0f, 1f, (offset + blendDays * 0.5f) / blendDays);
            }

            _blendFrom = from;
            _blendTo = to;
            _blendWeight = weight;
            FoliageTint = Color.Lerp(from.FoliageTint, to.FoliageTint, weight);
            FoliageAmount = Mathf.Lerp(from.FoliageAmount, to.FoliageAmount, weight);
            GrassTint = Color.Lerp(from.GrassTint, to.GrassTint, weight);
            SnowCover = Mathf.Lerp(from.SnowCover, to.SnowCover, weight);
            SunTint = Color.Lerp(from.SunTint, to.SunTint, weight);

            Shader.SetGlobalFloat(SeasonOnId, 1f);
            Shader.SetGlobalFloat(YearProgressId, YearProgress);
            Shader.SetGlobalColor(FoliageTintId, FoliageTint);
            Shader.SetGlobalFloat(FoliageAmountId, FoliageAmount);
            Shader.SetGlobalColor(GrassTintId, GrassTint);
            Shader.SetGlobalFloat(SnowCoverId, SnowCover);

            bool jumped = _evaluated && Mathf.Abs(absolute - _lastDayOfYearAbsolute) > JumpDays;
            bool changed = _evaluated && season != CurrentSeason;
            _lastDayOfYearAbsolute = absolute;
            CurrentSeason = season;

            if (changed)
            {
                Debug.Log($"[Season] {season} (day {_clock.Day}, day of year {DayOfYear:0.0}){(jumped ? " - clock jump, no event" : "")}", this);
                if (!jumped)
                {
                    SeasonChanged?.Invoke(season);
                }
            }

            _evaluated = true;

#if UNITY_EDITOR
            _debugSeason = season;
            _debugDayOfYear = DayOfYear;
            _debugDayOfSeason = DayOfSeason;
            _debugBlend = weight > 0f ? $"{from.Season} -> {to.Season} {weight:0.00}" : "-";
#endif
        }

        /// <summary>Debug: plays the clock forward to the first morning of the next season (the
        /// way sleeping does, so DayChanged/NightChanged/SeasonChanged all fire).</summary>
        [ContextMenu("Skip To Next Season")]
        public void SkipToNextSeason()
        {
            if (!_evaluated)
            {
                return;
            }

            float target = ((int)CurrentSeason + 1) * _settings.DaysPerSeason;
            float days = DaysUntil(target);
            // AdvanceHours walks in steps so the per-frame jump guard never sees it as a load.
            float hours = days * 24f + 0.01f;
            while (hours > 0f)
            {
                float step = Mathf.Min(hours, 12f);
                _clock.AdvanceHours(step);
                hours -= step;
                Evaluate();
            }
        }

        [ContextMenu("Skip 1 Day")]
        public void SkipDay()
        {
            _clock.AdvanceHours(24f);
            Evaluate();
        }
    }
}
