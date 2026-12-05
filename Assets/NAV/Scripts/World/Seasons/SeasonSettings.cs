using UnityEngine;

namespace NAV.World.Seasons
{
    /// <summary>
    /// The year's timing (GDD 5 "Seasons", decisions of 2026-11-30): every season lasts the same
    /// number of in-game days (8-10, default 9), a new world starts in mid-spring, and two
    /// seasons blend over a few days around their boundary. The season is derived from
    /// WorldClock Day/Hour, so saves need nothing new - changing these values re-dates existing
    /// worlds, which is fine before the demo is out and should be avoided after.
    /// </summary>
    [CreateAssetMenu(fileName = "SeasonSettings", menuName = "NAV/World/Season Settings")]
    public class SeasonSettings : ScriptableObject
    {
        [Tooltip("In-game days per season (the same for all four). At 24 real minutes per day, 9 days = 3.6 real hours.")]
        [SerializeField, Range(1f, 30f)] private float _daysPerSeason = 9f;

        [Tooltip("Day of the year (0 = first morning of spring) at the moment a new world starts. 4.5 = mid-spring with 9-day seasons.")]
        [SerializeField, Min(0f)] private float _newWorldDayOfYear = 4.5f;

        [Tooltip("Days over which two neighbouring seasons blend, centred on their boundary. 0 = hard switch; at most a whole season.")]
        [SerializeField, Min(0f)] private float _blendDays = 5f;

        [Tooltip("Spring, Summer, Autumn, Winter - in this order.")]
        [SerializeField] private SeasonDefinition[] _seasons = new SeasonDefinition[4];

        public float DaysPerSeason => _daysPerSeason;
        public float DaysPerYear => _daysPerSeason * 4f;
        public float NewWorldDayOfYear => _newWorldDayOfYear;
        public float BlendDays => Mathf.Min(_blendDays, _daysPerSeason);

        public SeasonDefinition Get(Season season)
        {
            int index = (int)season;
            return _seasons != null && index < _seasons.Length ? _seasons[index] : null;
        }

        /// <summary>True when all four seasons are assigned, in order.</summary>
        public bool IsComplete
        {
            get
            {
                if (_seasons == null || _seasons.Length != 4)
                {
                    return false;
                }

                for (int i = 0; i < 4; i++)
                {
                    if (_seasons[i] == null || (int)_seasons[i].Season != i)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

#if UNITY_EDITOR
        /// <summary>Editor setup only (NAV > World > Set Up Seasons).</summary>
        public void EditorSetSeasons(SeasonDefinition[] seasons) => _seasons = seasons;
#endif
    }
}
