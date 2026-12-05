using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.World.Weather
{
    /// <summary>One possible next weather and how likely it is (relative weight).</summary>
    [Serializable]
    public class WeatherTransition
    {
        [SerializeField] private WeatherDefinition _target;
        [SerializeField, Min(0f)] private float _weight = 1f;

        public WeatherDefinition Target => _target;
        public float Weight => _weight;
    }

    /// <summary>
    /// One weather state (GDD 5: Clear, Rain, Heavy rain, Thunderstorm): how long it lasts, what
    /// can follow it, and how it looks/sounds. WeatherSystem owns the state machine;
    /// DayNightLighting and WeatherEffects (Presentation) read the look values, blended between
    /// the previous and current weather during a transition. Multipliers are applied on top of
    /// the day/night values, so a storm at noon and a storm at night both read correctly.
    /// Purely visual for now - weather has no gameplay effect yet.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherDefinition", menuName = "NAV/World/Weather Definition")]
    public class WeatherDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [Tooltip("HUD icon in the day sign.")]
        [SerializeField] private Sprite _icon;
        [Tooltip("Optional HUD icon at night (the moon for clear weather). Empty = Icon.")]
        [SerializeField] private Sprite _nightIcon;

        [Header("State Machine")]
        [SerializeField, Min(1f)] private float _minDurationSeconds = 120f;
        [SerializeField, Min(1f)] private float _maxDurationSeconds = 240f;
        [Tooltip("Weighted choices for the next weather once this one ends. Empty = this weather repeats.")]
        [SerializeField] private List<WeatherTransition> _transitions = new();

        [Header("Rain")]
        [Tooltip("Rain particles emitted per second around the camera. 0 = dry.")]
        [SerializeField, Min(0f)] private float _rainRate;

        [Header("Snow")]
        [Tooltip("Snowflakes emitted per second around the camera. 0 = no snowfall (stage 1b, 2026-12-04).")]
        [SerializeField, Min(0f)] private float _snowRate;

        [Header("Light (multipliers on the day/night values)")]
        [SerializeField, Range(0f, 1f)] private float _sunMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float _ambientMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float _skyExposureMultiplier = 1f;
        [Tooltip("0 = sky keeps its day/night tint, 1 = fully grey overcast.")]
        [SerializeField, Range(0f, 1f)] private float _overcast;

        [Header("Fog")]
        [Tooltip("Exponential-squared fog density. 0 = no fog (clear weather keeps fog off).")]
        [SerializeField, Min(0f)] private float _fogDensity;

        [Header("Sea")]
        [Tooltip("Wave height multiplier on the sea (OceanSurface): 1 = calm swell, 2-3 = storm.")]
        [SerializeField, Range(0f, 4f)] private float _seaState = 1f;
        [Tooltip("Wind strength (0 = still, 0.3 = breeze, 0.6 = fresh, 1 = strong, 1.5 = gale). Drives the waves (height, sharpness, which way they run - WorldWind/OceanSurface, 2026-11-14).")]
        [SerializeField, Range(0f, 1.5f)] private float _wind = 0.35f;

        [Header("Lightning")]
        [SerializeField] private bool _hasLightning;
        [SerializeField, Min(0.5f)] private float _minLightningInterval = 6f;
        [SerializeField, Min(0.5f)] private float _maxLightningInterval = 16f;

        public string Id => _id;
        public string DisplayName => NAV.Core.Localization.Loc.T(_displayName);

        /// <summary>HUD icon for this weather at this time of day, or null.</summary>
        public Sprite GetIcon(bool night) => night && _nightIcon != null ? _nightIcon : _icon;
        public float MinDurationSeconds => _minDurationSeconds;
        public float MaxDurationSeconds => _maxDurationSeconds;
        public IReadOnlyList<WeatherTransition> Transitions => _transitions;
        public float RainRate => _rainRate;
        public float SnowRate => _snowRate;

        /// <summary>Anything falling from the sky (rain + snow) - how "wet" the weather is.</summary>
        public float Precipitation => _rainRate + _snowRate;
        public float SunMultiplier => _sunMultiplier;
        public float AmbientMultiplier => _ambientMultiplier;
        public float SkyExposureMultiplier => _skyExposureMultiplier;
        public float Overcast => _overcast;
        public float FogDensity => _fogDensity;
        public float SeaState => _seaState;
        public float Wind => _wind;
        public bool HasLightning => _hasLightning;
        public float MinLightningInterval => _minLightningInterval;
        public float MaxLightningInterval => _maxLightningInterval;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                _id = name;
            }

            if (string.IsNullOrWhiteSpace(_displayName))
            {
                _displayName = name;
            }

            _maxDurationSeconds = Mathf.Max(_minDurationSeconds, _maxDurationSeconds);
            _maxLightningInterval = Mathf.Max(_minLightningInterval, _maxLightningInterval);
        }
    }
}
