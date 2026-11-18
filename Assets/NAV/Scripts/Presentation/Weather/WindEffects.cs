using System;
using System.Collections.Generic;
using NAV.Core;
using NAV.World.Biomes;
using NAV.World.Generation;
using NAV.World.TimeOfDay;
using NAV.World.Weather;
using UnityEngine;

namespace NAV.Presentation.Weather
{
    /// <summary>
    /// The visible wind around the camera (2026-11-18, Vefects "Wind VFX URP" pack): leaves and
    /// needles drifting in forests and groves, petals and grass blades over meadows, dust motes in
    /// the daylight, and - only in a strong wind - stylised wind streaks and trails. Every effect is
    /// one particle system that follows the camera, turned so the wind blows along its +Z
    /// (<see cref="WorldWind.Direction"/>), its emission scaled by the wind's strength, the biomes
    /// around the camera, daylight and rain, and its particles sped up as the wind grows.
    /// Presentation only: nothing reads it. Set up by NAV > Visual > Set Up Wind Effects.
    /// </summary>
    public class WindEffects : MonoBehaviour
    {
        private const float SampleInterval = 0.5f;
        private const float FadeSeconds = 2f;
        private const float SampleRadius = 25f;

        public enum Kind
        {
            ForestDebris,  // leaves, needles - forest biomes
            MeadowDebris,  // petals, grass blades - meadow biomes, dry weather
            DustMotes,     // daylight, dry, clear-ish sky; anywhere
            WindStreaks,   // strong wind only; anywhere
        }

        [Serializable]
        public class Effect
        {
            public Kind Kind;
            public GameObject Prefab;
            [Tooltip("Emission at full strength = the prefab's own rate x this.")]
            [Min(0f)] public float RateScale = 1f;
            [Tooltip("Height of the emitter's centre above the camera's ground point (m).")]
            public float Height = 2f;
            [NonSerialized] public ParticleSystem[] Systems;
            [NonSerialized] public float[] BaseRates;
            [NonSerialized] public ParticleSystem.Burst[][] BaseBursts;
            [NonSerialized] public float Level;
            [NonSerialized] public float AppliedLevel = -1f;
        }

        [SerializeField] private List<Effect> _effects = new();

        [Header("Where")]
        [Tooltip("Biomes where leaves and needles drift (forests, groves).")]
        [SerializeField] private BiomeDefinition[] _forestBiomes = Array.Empty<BiomeDefinition>();
        [Tooltip("Biomes where petals and grass blades fly (plains, groves).")]
        [SerializeField] private BiomeDefinition[] _meadowBiomes = Array.Empty<BiomeDefinition>();

        [Header("Wind")]
        [Tooltip("Wind strength at which debris is at full rate (WorldWind: 0.3 breeze, 1 strong, 1.5 gale).")]
        [SerializeField, Min(0.01f)] private float _debrisFullAt = 0.8f;
        [Tooltip("Wind strength range over which streaks and trails fade in.")]
        [SerializeField] private Vector2 _streaksRange = new(0.6f, 1.2f);
        [Tooltip("Particle speed (simulation speed) at no wind / at a gale.")]
        [SerializeField] private Vector2 _speedRange = new(0.5f, 1.6f);
        [Tooltip("Weather rain rate that counts as wet (petals and dust stop).")]
        [SerializeField, Min(1f)] private float _wetRainRate = 500f;

        [Header("Night: fireflies (2026-11-18)")]
        [Tooltip("Additive soft-dot particle material; empty = no fireflies. Fireflies glow over meadows and in forests on dry nights.")]
        [SerializeField] private Material _fireflyMaterial;
        [SerializeField, Min(0f)] private float _fireflyRate = 18f;
        [Tooltip("HDR - above 1 so they bloom.")]
        [SerializeField, ColorUsage(false, true)] private Color _fireflyColor = new(1.8f, 2.2f, 0.5f, 1f);

        [Header("Morning: ground mist (2026-11-18)")]
        [Tooltip("Soft lit alpha material with one round puff; empty = no mist. Big soft banks lie on the low ground 20-80 m around the camera in the early morning.")]
        [SerializeField] private Material _mistMaterial;
        [Tooltip("Columns x rows of cloud variants in the mist material's texture; each puff gets a random one (1x1 = a single cloud).")]
        [SerializeField] private Vector2Int _mistSheetTiles = Vector2Int.one;
        [Tooltip("Puffs per second at full mist.")]
        [SerializeField, Min(0f)] private float _mistRate = 6f;
        [Tooltip("Ring around the camera where puffs are laid (m).")]
        [SerializeField] private Vector2 _mistRing = new(20f, 80f);
        [Tooltip("Puffs only where the ground is at most this much above the camera's ground (m) - the mist lies in the hollows, not on the hills.")]
        [SerializeField] private float _mistMaxRise = 1.5f;
        [Tooltip("Hours of the mist: fades in over the first, out over the last.")]
        [SerializeField] private Vector2 _mistHours = new(4.5f, 9.5f);
        [SerializeField] private Color _mistColor = new(0.93f, 0.92f, 0.9f, 0.22f);

        [Header("Scene (found if empty)")]
        [SerializeField] private WorldGenerator _worldGenerator;
        [SerializeField] private WorldClock _clock;
        [SerializeField] private WeatherSystem _weather;
        [SerializeField] private Transform _listener;

        private Transform _follower;
        private float _nextSample;
        private float _forest;
        private float _meadow;
        private float _day = 1f;
        private float _wet;
        private float _clear = 1f;
        private float _hour = 12f;
        private ParticleSystem _fireflies;
        private ParticleSystem _mist;
        private float _fireflyLevel;
        private float _mistLevel;
        private float _mistToEmit;

        private void Awake()
        {
            if (_worldGenerator == null) _worldGenerator = FindAnyObjectByType<WorldGenerator>();
            if (_clock == null) _clock = FindAnyObjectByType<WorldClock>();
            if (_weather == null) _weather = FindAnyObjectByType<WeatherSystem>();

            _follower = new GameObject("WindEffects (follows the camera)").transform;
            _follower.SetParent(transform, false);
            foreach (Effect effect in _effects)
            {
                if (effect.Prefab == null)
                {
                    Debug.LogWarning($"{nameof(WindEffects)}: an effect of kind {effect.Kind} has no prefab.", this);
                    continue;
                }

                GameObject instance = Instantiate(effect.Prefab, _follower);
                // +Z of every effect = the wind (some pack prefabs are pitched for their demo).
                instance.transform.SetLocalPositionAndRotation(new Vector3(0f, effect.Height, 0f), Quaternion.identity);
                effect.Systems = instance.GetComponentsInChildren<ParticleSystem>(true);
                effect.BaseRates = new float[effect.Systems.Length];
                effect.BaseBursts = new ParticleSystem.Burst[effect.Systems.Length][];
                for (int i = 0; i < effect.Systems.Length; i++)
                {
                    ParticleSystem system = effect.Systems[i];
                    effect.BaseRates[i] = system.emission.rateOverTimeMultiplier;
                    // Dust motes and streaks are emitted in bursts each loop, not at a rate.
                    var bursts = new ParticleSystem.Burst[system.emission.burstCount];
                    system.emission.GetBursts(bursts);
                    effect.BaseBursts[i] = bursts;
                    // The pack's debris flies along world +Z; make it follow the emitter's turn.
                    ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
                    if (velocity.enabled && velocity.space == ParticleSystemSimulationSpace.World)
                    {
                        velocity.space = ParticleSystemSimulationSpace.Local;
                    }

                    ParticleSystem.EmissionModule emission = system.emission;
                    emission.rateOverTimeMultiplier = 0f;
                }

                effect.Level = 0f;
            }

            if (_fireflyMaterial != null)
            {
                _fireflies = BuildFireflies();
            }

            if (_mistMaterial != null)
            {
                _mist = BuildMist();
            }
        }

        private ParticleSystem BuildFireflies()
        {
            ParticleSystem system = NewSystem("Fireflies", new Vector3(0f, 1.2f, 0f), _fireflyMaterial);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            main.startColor = _fireflyColor;
            main.maxParticles = 160;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 2.5f, 36f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.5f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.25f;
            // They blink a couple of times in their life.
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var blink = new Gradient();
            blink.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.15f, 0.35f),
                    new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0.1f, 0.75f), new GradientAlphaKey(1f, 0.85f),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = blink;
            system.Play();
            return system;
        }

        private ParticleSystem BuildMist()
        {
            ParticleSystem system = NewSystem("GroundMist", new Vector3(0f, 0.6f, 0f), _mistMaterial);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
            main.startSize = new ParticleSystem.MinMaxCurve(10f, 18f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = _mistColor;
            main.maxParticles = 140;
            // Puffs are emitted by hand on the ground (EmitMist), not by the shape.
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            int tiles = Mathf.Max(1, _mistSheetTiles.x) * Mathf.Max(1, _mistSheetTiles.y);
            if (tiles > 1)
            {
                // A random cloud shape per puff, held for its whole life.
                ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Grid;
                sheet.numTilesX = Mathf.Max(1, _mistSheetTiles.x);
                sheet.numTilesY = Mathf.Max(1, _mistSheetTiles.y);
                sheet.animation = ParticleSystemAnimationType.WholeSheet;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, tiles - 0.001f);
                sheet.cycleCount = 1;
            }

            system.Play();
            return system;
        }

        /// <summary>Lays mist puffs on the low ground around the camera: a random point in the ring,
        /// on the ground there (+0.8 m), only where the ground isn't above the camera's own, drifting
        /// downwind. Puffs that would sit on a hill are skipped, so the mist gathers in the hollows.</summary>
        private void EmitMist(Vector3 groundPoint, Vector2 windDirection, float strength)
        {
            if (_mist == null || _worldGenerator == null)
            {
                return;
            }

            _mistToEmit += _mistRate * _mistLevel * Time.deltaTime;
            var emit = new ParticleSystem.EmitParams();
            Vector3 drift = new Vector3(windDirection.x, 0f, windDirection.y) * (0.2f + 0.6f * strength);
            int tries = 0;
            while (_mistToEmit >= 1f && tries++ < 8)
            {
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                float radius = Mathf.Lerp(_mistRing.x, _mistRing.y, Mathf.Sqrt(UnityEngine.Random.value));
                float x = groundPoint.x + Mathf.Cos(angle) * radius;
                float z = groundPoint.z + Mathf.Sin(angle) * radius;
                float ground = _worldGenerator.GroundHeight(x, z);
                if (ground > groundPoint.y + _mistMaxRise)
                {
                    continue; // a hill - no mist on it
                }

                _mistToEmit -= 1f;
                emit.position = new Vector3(x, ground + 0.8f, z);
                emit.velocity = drift;
                emit.applyShapeToPosition = false;
                _mist.Emit(emit, 1);
            }

            _mistToEmit = Mathf.Min(_mistToEmit, 4f);
        }

        private ParticleSystem NewSystem(string name, Vector3 localPosition, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_follower, false);
            go.transform.localPosition = localPosition;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static void SetRate(ParticleSystem system, float rate)
        {
            if (system == null)
            {
                return;
            }

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
        }

        private void LateUpdate()
        {
            Transform listener = Listener();
            if (listener == null)
            {
                return;
            }

            if (Time.unscaledTime >= _nextSample)
            {
                _nextSample = Time.unscaledTime + SampleInterval;
                Sample(listener.position);
            }

            Vector2 direction = WorldWind.Direction.sqrMagnitude > 0.0001f ? WorldWind.Direction.normalized : Vector2.right;
            Vector3 groundPoint = listener.position;
            if (_worldGenerator != null)
            {
                // Stay near the ground when the camera is high up (map view, cliffs).
                groundPoint.y = Mathf.Min(groundPoint.y, _worldGenerator.GroundHeight(groundPoint.x, groundPoint.z) + 3f);
            }

            _follower.SetPositionAndRotation(groundPoint, Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up));

            float strength = WorldWind.Strength;
            float debris = Mathf.Clamp01(strength / _debrisFullAt);
            float streaks = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_streaksRange.x, _streaksRange.y, strength));
            float speed = Mathf.Lerp(_speedRange.x, _speedRange.y, Mathf.Clamp01(strength / 1.5f));
            float step = Time.deltaTime / FadeSeconds;

            foreach (Effect effect in _effects)
            {
                if (effect.Systems == null)
                {
                    continue;
                }

                float target = effect.Kind switch
                {
                    Kind.ForestDebris => _forest * Mathf.Lerp(0.25f, 1f, debris),
                    Kind.MeadowDebris => _meadow * debris * (1f - _wet),
                    Kind.DustMotes => _day * _clear * (1f - _wet),
                    Kind.WindStreaks => streaks,
                    _ => 0f,
                };

                effect.Level = Mathf.MoveTowards(effect.Level, target, step);
                bool levelChanged = Mathf.Abs(effect.Level - effect.AppliedLevel) > 0.02f || (effect.Level == 0f && effect.AppliedLevel != 0f);
                for (int i = 0; i < effect.Systems.Length; i++)
                {
                    ParticleSystem system = effect.Systems[i];
                    ParticleSystem.MainModule main = system.main;
                    main.simulationSpeed = speed;
                    if (!levelChanged)
                    {
                        continue;
                    }

                    ParticleSystem.EmissionModule emission = system.emission;
                    float scale = effect.RateScale * effect.Level;
                    emission.rateOverTimeMultiplier = effect.BaseRates[i] * scale;
                    ParticleSystem.Burst[] bursts = effect.BaseBursts[i];
                    for (int b = 0; b < bursts.Length; b++)
                    {
                        ParticleSystem.Burst burst = bursts[b];
                        burst.count = new ParticleSystem.MinMaxCurve(Mathf.Round(burst.count.constantMax * scale));
                        emission.SetBurst(b, burst);
                    }
                }

                if (levelChanged)
                {
                    effect.AppliedLevel = effect.Level;
                }
            }

            // Fireflies: dry nights over meadows and in forests.
            float fireflies = (1f - _day) * (1f - _wet) * Mathf.Max(_forest, _meadow);
            _fireflyLevel = Mathf.MoveTowards(_fireflyLevel, fireflies, step);
            SetRate(_fireflies, _fireflyRate * _fireflyLevel);

            // Ground mist: the early morning, fading in and out over an hour, not in rain.
            float morning = Mathf.Min(Mathf.InverseLerp(_mistHours.x, _mistHours.x + 1f, _hour), Mathf.InverseLerp(_mistHours.y, _mistHours.y - 1f, _hour));
            float mist = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(morning)) * (1f - _wet);
            _mistLevel = Mathf.MoveTowards(_mistLevel, mist, step);
            Vector3 ground = groundPoint;
            if (_worldGenerator != null)
            {
                ground.y = _worldGenerator.GroundHeight(groundPoint.x, groundPoint.z);
            }

            EmitMist(ground, direction, strength);
        }

        private void Sample(Vector3 at)
        {
            if (_worldGenerator != null)
            {
                int forest = 0;
                int meadow = 0;
                const int samples = 5;
                for (int i = 0; i < samples; i++)
                {
                    Vector3 point = i == 0 ? at : at + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * SampleRadius;
                    BiomeDefinition biome = _worldGenerator.GetBiomeAt(point);
                    if (Contains(_forestBiomes, biome)) forest++;
                    if (Contains(_meadowBiomes, biome)) meadow++;
                }

                _forest = forest / (float)samples;
                _meadow = meadow / (float)samples;
            }

            _day = _clock != null && _clock.Settings != null ? (_clock.Settings.IsDaytime(_clock.Hour) ? 1f : 0f) : 1f;
            _hour = _clock != null ? _clock.Hour : 12f;
            if (_weather != null && _weather.Current != null)
            {
                _wet = Mathf.Clamp01(_weather.Evaluate(w => w.RainRate) / _wetRainRate);
                _clear = 1f - Mathf.Clamp01(_weather.Evaluate(w => w.Overcast));
            }
        }

        private Transform Listener()
        {
            if (_listener == null && UnityEngine.Camera.main != null)
            {
                _listener = UnityEngine.Camera.main.transform;
            }

            return _listener;
        }

        private static bool Contains(BiomeDefinition[] list, BiomeDefinition biome)
        {
            if (biome == null)
            {
                return false;
            }

            foreach (BiomeDefinition entry in list)
            {
                if (entry == biome)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
