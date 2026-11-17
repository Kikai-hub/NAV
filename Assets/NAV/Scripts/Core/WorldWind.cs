using UnityEngine;

namespace NAV.Core
{
    /// <summary>
    /// The wind over the world (2026-11-14): strength (0 still .. 1 strong .. 1.5 gale) and the
    /// direction it blows towards (XZ, unit). OceanSurface keeps it up to date from the weather
    /// (WeatherDefinition.Wind, with gusts, and a direction that wanders slowly); the waves follow
    /// it, and anything else that should sway with the wind (trees, grass, banners, smoke) can read it.
    /// </summary>
    public static class WorldWind
    {
        public static float Strength { get; set; } = 0.35f;

        public static Vector2 Direction { get; set; } = Vector2.right;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Strength = 0.35f;
            Direction = Vector2.right;
        }
    }
}
