using UnityEngine;

namespace NAV.Core
{
    /// <summary>
    /// The wind over the world (2026-11-14): strength (0 still .. 1 strong .. 1.5 gale) and the
    /// direction it blows towards (XZ, unit). OceanSurface keeps it up to date from the weather
    /// (WeatherDefinition.Wind, with gusts, and a direction that wanders slowly); the waves follow
    /// it, and anything else that should sway with the wind (trees, grass, banners, smoke) can read it.
    /// Every change is also published to shaders as the global _NAV_Wind (xy direction, z strength,
    /// w = 1) - the trees' NAV/TreeWind shader sways with it (2026-11-30).
    /// </summary>
    public static class WorldWind
    {
        private static readonly int WindId = Shader.PropertyToID("_NAV_Wind");
        private static float _strength = 0.35f;
        private static Vector2 _direction = Vector2.right;

        public static float Strength
        {
            get => _strength;
            set
            {
                _strength = value;
                Publish();
            }
        }

        public static Vector2 Direction
        {
            get => _direction;
            set
            {
                _direction = value;
                Publish();
            }
        }

        private static void Publish()
        {
            Vector2 direction = _direction.sqrMagnitude > 0.0001f ? _direction.normalized : Vector2.right;
            Shader.SetGlobalVector(WindId, new Vector4(direction.x, direction.y, _strength, 1f));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _strength = 0.35f;
            _direction = Vector2.right;
            Publish();
        }
    }
}
