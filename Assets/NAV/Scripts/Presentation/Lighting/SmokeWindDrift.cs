using NAV.Core;
using UnityEngine;

namespace NAV.Presentation.Lighting
{
    /// <summary>
    /// Leans a smoke (or ember) particle system with the world's wind (<see cref="WorldWind"/>):
    /// a world-space force along the wind direction, scaled by its strength, so a campfire's smoke
    /// streams away in a gale and rises almost straight in calm air. Cheap - the force is updated
    /// a few times a second, the particles do the rest.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class SmokeWindDrift : MonoBehaviour
    {
        private const float UpdateInterval = 0.25f;

        [Tooltip("Sideways force (m/s²) at wind strength 1.")]
        [SerializeField] private float _forceAtFullWind = 0.9f;

        private ParticleSystem _particles;
        private float _nextUpdate;

        private void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            ParticleSystem.ForceOverLifetimeModule force = _particles.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
            Apply();
        }

        private void Update()
        {
            if (Time.time < _nextUpdate)
            {
                return;
            }

            _nextUpdate = Time.time + UpdateInterval;
            Apply();
        }

        private void Apply()
        {
            Vector2 direction = WorldWind.Direction;
            float push = _forceAtFullWind * WorldWind.Strength;
            ParticleSystem.ForceOverLifetimeModule force = _particles.forceOverLifetime;
            force.x = new ParticleSystem.MinMaxCurve(direction.x * push);
            force.y = new ParticleSystem.MinMaxCurve(0f);
            force.z = new ParticleSystem.MinMaxCurve(direction.y * push);
        }
    }
}
