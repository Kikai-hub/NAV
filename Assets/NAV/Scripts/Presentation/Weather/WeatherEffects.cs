using UnityEngine;
using NAV.World.Weather;
using NAV.Core.Settings;

namespace NAV.Presentation.Weather
{
    /// <summary>
    /// Renders WeatherSystem's state: a rain particle volume that follows the camera, a snowfall
    /// volume (soft flakes drifting down, 2026-12-04 - stage 1b N4), lightning
    /// flashes (a separate shadowless directional light pulsed for a moment,
    /// so it never fights DayNightLighting over the sun) followed by delayed thunder. The rain's sound is
    /// AmbienceController's (recorded loops). Light/sky darkening is
    /// DayNightLighting's job (it reads the same WeatherSystem).
    ///
    /// Everything is built in code at startup - no prefab/asset setup beyond assigning the
    /// WeatherSystem. Thunder is a procedural placeholder (PlaceholderWeatherAudio) - the
    /// nature pack has none. Known limitation: rain falls through
    /// roofs (particles have no collision) - fine for open-world placeholder.
    /// </summary>
    public class WeatherEffects : MonoBehaviour
    {
        private const float RainAreaSize = 36f;
        private const float RainHeightAboveCamera = 14f;
        private const float RainFallSpeed = 22f;
        private const float FlashDuration = 0.18f;
        private const float SnowAreaSize = 44f;
        private const float SnowHeightAboveCamera = 12f;
        private const float SnowFallSpeed = 1.6f;

        [SerializeField] private WeatherSystem _weather;
        [Tooltip("Optional - defaults to Camera.main. Rain and audio follow it.")]
        [SerializeField] private Transform _followTarget;
        [SerializeField, Min(0f)] private float _thunderVolume = 0.9f;
        [SerializeField, Min(0f)] private float _lightningIntensity = 3f;
        [Tooltip("Rain.mat (URP Particles/Unlit, transparent) - a material asset rather than Shader.Find, so the shader and its transparent variant are included in builds.")]
        [SerializeField] private Material _rainMaterialTemplate;

        private ParticleSystem _rain;
        private ParticleSystem.EmissionModule _rainEmission;
        private AudioSource _thunderAudio;
        private AudioClip[] _thunderClips;
        private Light _lightning;
        private Material _rainMaterial;
        private ParticleSystem _snow;
        private ParticleSystem.EmissionModule _snowEmission;
        private Material _snowMaterial;
        private Texture2D _flakeTexture;

        private float _nextLightningTime;
        private float _flashTimer;
        private float _thunderDelay = -1f;

        private void Awake()
        {
            if (_weather == null)
            {
                Debug.LogError($"{nameof(WeatherEffects)} on '{name}' is missing its WeatherSystem.", this);
                enabled = false;
                return;
            }

            // Fully qualified: inside NAV.Presentation, "Camera" resolves to the
            // NAV.Presentation.Camera namespace.
            if (_followTarget == null && UnityEngine.Camera.main != null)
            {
                _followTarget = UnityEngine.Camera.main.transform;
            }

            BuildRain();
            BuildSnow();
            BuildLightning();
            BuildAudio();
            ScheduleNextLightning();
        }

        private void OnDestroy()
        {
            if (_rainMaterial != null)
            {
                Destroy(_rainMaterial);
            }

            if (_snowMaterial != null)
            {
                Destroy(_snowMaterial);
            }

            if (_flakeTexture != null)
            {
                Destroy(_flakeTexture);
            }
        }

        private void LateUpdate()
        {
            if (_followTarget != null)
            {
                transform.position = _followTarget.position;
            }

            float rainRate = _weather.Evaluate(w => w.RainRate);
            _rainEmission.rateOverTime = rainRate;
            _snowEmission.rateOverTime = _weather.Evaluate(w => w.SnowRate);

            // Weather fog density is applied by AtmosphereFog, the one owner of the scene fog.
            TickLightning();
        }

        private void TickLightning()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                // Double flicker: bright, dip, bright, fade.
                float t = 1f - Mathf.Clamp01(_flashTimer / FlashDuration);
                float flicker = t < 0.3f ? 1f : t < 0.45f ? 0.25f : 1f - (t - 0.45f) / 0.55f;
                _lightning.intensity = _lightningIntensity * Mathf.Max(0f, flicker);
                _lightning.enabled = _flashTimer > 0f;
            }

            if (_thunderDelay >= 0f)
            {
                _thunderDelay -= Time.deltaTime;
                if (_thunderDelay < 0f)
                {
                    _thunderAudio.PlayOneShot(NAV.Presentation.Audio.SoundFiles.Pick(_thunderClips), _thunderVolume * GameSettings.GetVolume(AudioCategory.Ambience));
                }
            }

            WeatherDefinition current = _weather.Current;
            bool stormActive = current != null && current.HasLightning && _weather.Blend > 0.7f;
            if (!stormActive || Time.time < _nextLightningTime)
            {
                return;
            }

            Flash();
            ScheduleNextLightning();
        }

        /// <summary>Triggers one lightning strike now (also used for testing).</summary>
        public void Flash()
        {
            _lightning.transform.rotation = Quaternion.Euler(Random.Range(35f, 70f), Random.Range(0f, 360f), 0f);
            _flashTimer = FlashDuration;
            _lightning.enabled = true;
            // Sound travels slower than light - a distant strike rumbles a few seconds later.
            _thunderDelay = Random.Range(0.4f, 3f);
        }

        private void ScheduleNextLightning()
        {
            WeatherDefinition current = _weather.Current;
            float min = current != null ? current.MinLightningInterval : 6f;
            float max = current != null ? current.MaxLightningInterval : 16f;
            _nextLightningTime = Time.time + Random.Range(min, max);
        }

        private void BuildRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, RainHeightAboveCamera, 0f);

            _rain = go.AddComponent<ParticleSystem>();
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _rain.main;
            main.loop = true;
            main.startLifetime = (RainHeightAboveCamera + 6f) / RainFallSpeed;
            main.startSpeed = 0f;
            main.startSize = 0.03f;
            main.startColor = new Color(0.75f, 0.8f, 0.9f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 12000;

            ParticleSystem.ShapeModule shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(RainAreaSize, 0.5f, RainAreaSize);

            ParticleSystem.VelocityOverLifetimeModule velocity = _rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-1.5f, -0.5f);
            velocity.y = new ParticleSystem.MinMaxCurve(-RainFallSpeed, -RainFallSpeed * 0.85f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            _rainEmission = _rain.emission;
            _rainEmission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            // Streak length comes from fall speed only (lengthScale 0), so the screen-size cap
            // below thins drops passing right next to the camera without shortening them -
            // otherwise those read as thick white poles (tuned in Play Mode).
            renderer.velocityScale = 0.045f;
            renderer.lengthScale = 0f;
            renderer.maxParticleSize = 0.006f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (_rainMaterialTemplate != null)
            {
                _rainMaterial = new Material(_rainMaterialTemplate) { name = "Rain (runtime)" };
                renderer.sharedMaterial = _rainMaterial;
            }
            else if (shader != null)
            {
                _rainMaterial = new Material(shader) { name = "Rain (runtime)" };
                // Transparent, alpha-blended (URP particle shader surface settings).
                _rainMaterial.SetFloat("_Surface", 1f);
                _rainMaterial.SetFloat("_Blend", 0f);
                _rainMaterial.SetOverrideTag("RenderType", "Transparent");
                _rainMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _rainMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _rainMaterial.SetInt("_ZWrite", 0);
                _rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _rainMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                renderer.sharedMaterial = _rainMaterial;
            }
            else
            {
                Debug.LogError($"{nameof(WeatherEffects)}: no Rain Material Template assigned and the URP particle shader was not found - rain will render pink.", this);
            }

            _rain.Play();
        }

        // Soft round flakes falling slowly and fluttering (noise), drifting a little with the wind;
        // like the rain they follow the camera and fall through roofs (no collision).
        private void BuildSnow()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, SnowHeightAboveCamera, 0f);

            _snow = go.AddComponent<ParticleSystem>();
            _snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _snow.main;
            main.loop = true;
            main.startLifetime = (SnowHeightAboveCamera + 6f) / SnowFallSpeed;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 16000;

            ParticleSystem.ShapeModule shape = _snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(SnowAreaSize, 0.5f, SnowAreaSize);

            ParticleSystem.VelocityOverLifetimeModule velocity = _snow.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(-SnowFallSpeed * 1.2f, -SnowFallSpeed * 0.8f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

            ParticleSystem.NoiseModule noise = _snow.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            _snowEmission = _snow.emission;
            _snowEmission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            // Flakes right at the lens would read as white blobs.
            renderer.maxParticleSize = 0.012f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (_rainMaterialTemplate != null)
            {
                _flakeTexture = BuildFlakeTexture();
                _snowMaterial = new Material(_rainMaterialTemplate) { name = "Snow (runtime)" };
                _snowMaterial.SetTexture("_BaseMap", _flakeTexture);
                _snowMaterial.mainTexture = _flakeTexture;
                renderer.sharedMaterial = _snowMaterial;
            }
            else if (_rainMaterial != null)
            {
                renderer.sharedMaterial = _rainMaterial;
            }

            _snow.Play();
        }

        // A soft white dot: alpha falls off from the centre.
        private static Texture2D BuildFlakeTexture()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Snowflake (runtime)", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private void BuildLightning()
        {
            var go = new GameObject("Lightning");
            go.transform.SetParent(transform, false);
            _lightning = go.AddComponent<Light>();
            _lightning.type = LightType.Directional;
            _lightning.color = new Color(0.85f, 0.9f, 1f);
            _lightning.shadows = LightShadows.None;
            _lightning.intensity = 0f;
            _lightning.enabled = false;
        }

        private void BuildAudio()
        {
            _thunderAudio = gameObject.AddComponent<AudioSource>();
            _thunderAudio.spatialBlend = 0f;
            _thunderClips = NAV.Presentation.Audio.SoundFiles.Or("thunder",
                PlaceholderWeatherAudio.CreateThunder(1),
                PlaceholderWeatherAudio.CreateThunder(2),
                PlaceholderWeatherAudio.CreateThunder(3));
        }
    }
}
