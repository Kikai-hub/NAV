using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using NAV.World.Weather;

namespace NAV.World.Seasons
{
    /// <summary>The four seasons, in the order the year runs through them (GDD 5 "Seasons").</summary>
    public enum Season
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3,
    }

    /// <summary>How likely one weather is in a season: a multiplier on every transition weight
    /// that leads to it (0 = never in this season).</summary>
    [System.Serializable]
    public class SeasonWeatherWeight
    {
        public WeatherDefinition Weather;
        [Min(0f)] public float Weight = 1f;
    }

    /// <summary>
    /// How the world looks in the middle of one season (GDD 5, STEAM_DEMO_PLAN stage 1b). The
    /// values are the season's "pure" look; SeasonSystem blends two neighbouring seasons across
    /// their boundary, so nothing ever switches at midnight. Readers (tree/grass shaders, snow,
    /// sky, weather) take the blended values from SeasonSystem or the global shader parameters it
    /// sets - none of them owns the season.
    /// </summary>
    [CreateAssetMenu(fileName = "SeasonDefinition", menuName = "NAV/World/Season Definition")]
    public class SeasonDefinition : ScriptableObject
    {
        [SerializeField] private Season _season;

        [Tooltip("The season's name in English (HUD, messages) - translated through Loc like every display name.")]
        [FormerlySerializedAs("_nameKey")]
        [SerializeField] private string _displayName = "Spring";

        [Header("Foliage (deciduous crowns; conifers keep their needles)")]
        [Tooltip("Multiplier on leaf colour: fresh green in spring, white in summer, gold/red in autumn.")]
        [SerializeField] private Color _foliageTint = Color.white;
        [Tooltip("How much of the crown is in leaf: 1 = full, 0 = bare branches.")]
        [SerializeField, Range(0f, 1f)] private float _foliageAmount = 1f;

        [Header("Ground")]
        [Tooltip("Multiplier on GPU grass and ground vegetation colour.")]
        [SerializeField] private Color _grassTint = Color.white;
        [Tooltip("Snow lying on ground, roofs and crowns: 0 = none, 1 = full cover.")]
        [SerializeField, Range(0f, 1f)] private float _snowCover;

        [Header("Light")]
        [Tooltip("Multiplier on the sun colour of the day/night cycle.")]
        [SerializeField] private Color _sunTint = Color.white;

        [Header("Weather")]
        [Tooltip("Weather weights in this season (a multiplier on transitions into that weather). Not listed = 1.")]
        [SerializeField] private List<SeasonWeatherWeight> _weatherWeights = new();

        public Season Season => _season;
        public string DisplayName => _displayName;
        public Color FoliageTint => _foliageTint;
        public float FoliageAmount => _foliageAmount;
        public Color GrassTint => _grassTint;
        public float SnowCover => _snowCover;
        public Color SunTint => _sunTint;

        /// <summary>This season's weight for a weather (1 when not listed).</summary>
        public float WeatherWeight(WeatherDefinition weather)
        {
            foreach (SeasonWeatherWeight entry in _weatherWeights)
            {
                if (entry != null && entry.Weather == weather)
                {
                    return entry.Weight;
                }
            }

            return 1f;
        }

#if UNITY_EDITOR
        /// <summary>Editor setup only (NAV > World > Set Up Seasons).</summary>
        public void EditorSetDefaults(Season season, string displayName, Color foliageTint, float foliageAmount, Color grassTint, float snowCover, Color sunTint)
        {
            _season = season;
            _displayName = displayName;
            _foliageTint = foliageTint;
            _foliageAmount = foliageAmount;
            _grassTint = grassTint;
            _snowCover = snowCover;
            _sunTint = sunTint;
        }

        /// <summary>Editor setup only (NAV > World > Set Up Seasons).</summary>
        public void EditorSetWeatherWeights(List<SeasonWeatherWeight> weights) => _weatherWeights = weights;
#endif
    }
}
