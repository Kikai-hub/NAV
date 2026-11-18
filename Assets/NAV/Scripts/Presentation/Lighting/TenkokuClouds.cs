using NAV.Core;
using NAV.World.Weather;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NAV.Presentation.Lighting
{
    /// <summary>
    /// The dynamic, ray-marched clouds of the developer's TENKOKU Dynamic Sky pack (2026-11-18),
    /// replacing the Perlin cloud layer of the painted skybox. Tenkoku itself (TenkokuModule) runs the
    /// whole sky - time of day, sun, moon, fog - for the built-in pipeline; NAV keeps its own
    /// (DayNightLighting, AtmosphereFog, WeatherSystem) and URP, so only Tenkoku's cloud dome is used,
    /// fed by this component the way TenkokuModule would feed it:
    ///   - the dome (TenkokuDome mesh, TENKOKU/cloud_sphere material) follows the camera, sized to its
    ///     far plane like TenkokuModule does (radius ~0.875 x far);
    ///   - sun/moon direction and colours come from the scene's directional light (DayNightLighting's
    ///     sun by day, moon by night) and ambient; cloud amount and darkness from the weather's
    ///     Overcast; drift from WorldWind;
    ///   - the shader blends its clouds into "the sky behind them" (_Tenkoku_SkyTex, which Tenkoku's
    ///     own image effects render - not available in URP): a small sky-only camera renders our
    ///     skybox into a quarter-resolution texture for it;
    ///   - the clouds are ray-marched at a lower resolution (they cost ~half the frame at full
    ///     resolution): a second small camera renders the skybox with the dome over it into a
    ///     texture, and the main camera shows that as its sky (Skybox override, NAV/ScreenSky) -
    ///     geometry still draws over it at full resolution, and the bilinear stretch softens the
    ///     cloud shader's dither noise.
    /// TenkokuCloudsSetup puts it in the scene with its assets.
    /// </summary>
    public class TenkokuClouds : MonoBehaviour
    {
        [Header("Tenkoku assets")]
        [SerializeField] private Mesh _domeMesh;
        [SerializeField] private Material _cloudMaterial;
        [Tooltip("NAV/ScreenSky material - the main camera's sky.")]
        [SerializeField] private Material _screenSkyMaterial;
        [Tooltip("Resolution of the cloud sky, as a fraction of the screen.")]
        [SerializeField, Range(0.25f, 1f)] private float _resolution = 0.5f;

        [Header("Look")]
        [Tooltip("Ray-march quality (Tenkoku's Cloud Quality): sample counts and far distance. 0.6 = Tenkoku's default.")]
        [SerializeField, Range(0.2f, 1.5f)] private float _quality = 0.6f;
        [Tooltip("Cumulus amount in clear weather / at full overcast.")]
        [SerializeField] private Vector2 _cumulus = new(0.35f, 0.9f);
        [Tooltip("Cirrus (high wisps) and alto-stratus amounts in clear weather.")]
        [SerializeField, Range(0f, 1f)] private float _cirrus = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _altoStratus = 0.15f;
        [Tooltip("Tenkoku's Cloud Scale (8 = its default; smaller = bigger clouds). 2 = clouds 4x bigger (2026-11-18, the developer's request).")]
        [SerializeField, Min(0.5f)] private float _cloudScale = 2f;
        [Tooltip("Cloud drift per second at wind strength 1 (Tenkoku's noise units). The scroll is added after the scale, so with clouds 4x bigger the same value would move them 4x faster across the sky: 0.0001 = 1/16 of the old 0.0016, i.e. 4x slower than before; then halved again (0.00005) at the developer's request.")]
        [SerializeField, Min(0f)] private float _driftSpeed = 0.00005f;
        [SerializeField, Range(0f, 2f)] private float _brightness = 1f;

        [Header("Scene (found if empty)")]
        [SerializeField] private WeatherSystem _weather;

        private static readonly int SunFwdId = Shader.PropertyToID("Tenkoku_Vec_SunFwd");
        private static readonly int MoonFwdId = Shader.PropertyToID("Tenkoku_Vec_MoonFwd");
        private static readonly int SunColorId = Shader.PropertyToID("_TenkokuSunColor");
        private static readonly int MoonColorId = Shader.PropertyToID("Tenkoku_MoonLightColor");
        private static readonly int CloudColorId = Shader.PropertyToID("_TenkokuCloudColor");
        private static readonly int CloudAmbientId = Shader.PropertyToID("_TenkokuCloudAmbientColor");
        private static readonly int AmbientId = Shader.PropertyToID("_Tenkoku_Ambient");
        private static readonly int AmbientGiId = Shader.PropertyToID("_Tenkoku_AmbientGI");
        private static readonly int OvercastColorId = Shader.PropertyToID("_Tenkoku_overcastColor");
        private static readonly int OvercastAmtId = Shader.PropertyToID("_Tenkoku_overcastAmt");
        private static readonly int ScaleId = Shader.PropertyToID("_cS");
        private static readonly int UseElekId = Shader.PropertyToID("_Tenkoku_UseElek");
        private static readonly int SkyTexId = Shader.PropertyToID("_Tenkoku_SkyTex");
        private static readonly int LightningId = Shader.PropertyToID("Tenkoku_LightningLightIntensity");

        private static readonly int NavCloudSkyId = Shader.PropertyToID("_NavCloudSky");
        // An unused layer only the cloud camera sees (a camera with an empty culling mask skips
        // Graphics.RenderMesh too).
        private const int DomeLayer = 30;

        private Material _material;
        private Material _screenSky;
        private UnityEngine.Camera _skyCamera;     // skybox only -> _Tenkoku_SkyTex (the sky behind the clouds)
        private UnityEngine.Camera _cloudCamera;   // skybox + clouds -> the main camera's sky
        private RenderTexture _skyTexture;
        private RenderTexture _cloudTexture;
        private Skybox _mainSkybox;
        private UnityEngine.Camera _mainCamera;
        private Vector4 _coords;

        private void Start()
        {
            if (_domeMesh == null || _cloudMaterial == null || _screenSkyMaterial == null)
            {
                Debug.LogError($"{nameof(TenkokuClouds)}: dome mesh, cloud material or screen-sky material missing - no dynamic clouds (NAV > Visual > Set Up Tenkoku Clouds).", this);
                enabled = false;
                return;
            }

            if (_weather == null) _weather = FindAnyObjectByType<WeatherSystem>();
            _material = new Material(_cloudMaterial) { name = _cloudMaterial.name + " (NAV)" };
            _screenSky = new Material(_screenSkyMaterial) { name = "NAV Screen Sky (clouds)" };
        }

        private void OnDisable()
        {
            if (_mainSkybox != null)
            {
                Destroy(_mainSkybox); // the main camera falls back to the scene skybox
                _mainSkybox = null;
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_screenSky != null) Destroy(_screenSky);
            if (_skyCamera != null) Destroy(_skyCamera.gameObject);
            if (_cloudCamera != null) Destroy(_cloudCamera.gameObject);
            ReleaseTexture(ref _skyTexture);
            ReleaseTexture(ref _cloudTexture);
        }

        private void LateUpdate()
        {
            UnityEngine.Camera main = UnityEngine.Camera.main;
            if (_material == null || main == null)
            {
                return;
            }

            UpdateCameras(main);
            UpdateLighting();
            UpdateCloudShape();

            // The dome around the camera, inside its far plane, drawn by the cloud camera only.
            var matrix = Matrix4x4.TRS(main.transform.position, Quaternion.Euler(270f, 0f, 0f), Vector3.one * (main.farClipPlane * 1.75f));
            var renderParams = new RenderParams(_material)
            {
                camera = _cloudCamera,
                layer = DomeLayer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
            };
            Graphics.RenderMesh(renderParams, _domeMesh, 0, matrix);
        }

        // ---- Cameras and textures ----

        private void UpdateCameras(UnityEngine.Camera main)
        {
            EnsureTexture(ref _skyTexture, main, 0.25f, "Tenkoku Sky (NAV)");
            EnsureTexture(ref _cloudTexture, main, _resolution, "Tenkoku Cloud Sky (NAV)");
            if (_skyCamera == null)
            {
                _skyCamera = NewSkyCamera("Tenkoku Sky Camera (skybox only)", main.depth - 2);
            }
            if (_cloudCamera == null)
            {
                _cloudCamera = NewSkyCamera("Tenkoku Cloud Camera (sky + clouds)", main.depth - 1);
                _cloudCamera.cullingMask = 1 << DomeLayer;
            }
            Follow(_skyCamera, main, _skyTexture);
            Follow(_cloudCamera, main, _cloudTexture);
            Shader.SetGlobalTexture(SkyTexId, _skyTexture);
            Shader.SetGlobalFloat(UseElekId, 0f);

            if (_mainCamera != main || _mainSkybox == null)
            {
                _mainCamera = main;
                _mainSkybox = main.GetComponent<Skybox>();
                if (_mainSkybox == null)
                {
                    _mainSkybox = main.gameObject.AddComponent<Skybox>();
                }
            }

            _screenSky.SetTexture(NavCloudSkyId, _cloudTexture);
            _mainSkybox.material = _screenSky;
        }

        private static UnityEngine.Camera NewSkyCamera(string name, float depth)
        {
            var go = new GameObject(name);
            var camera = go.AddComponent<UnityEngine.Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.cullingMask = 0;
            camera.useOcclusionCulling = false;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            camera.depth = depth;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            return camera;
        }

        private static void Follow(UnityEngine.Camera camera, UnityEngine.Camera main, RenderTexture target)
        {
            camera.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            camera.fieldOfView = main.fieldOfView;
            camera.nearClipPlane = main.nearClipPlane;
            camera.farClipPlane = main.farClipPlane;
            camera.targetTexture = target;
        }

        private static void EnsureTexture(ref RenderTexture texture, UnityEngine.Camera main, float scale, string name)
        {
            int width = Mathf.Max(64, Mathf.RoundToInt(main.pixelWidth * scale));
            int height = Mathf.Max(32, Mathf.RoundToInt(main.pixelHeight * scale));
            if (texture != null && texture.width == width && texture.height == height)
            {
                return;
            }

            ReleaseTexture(ref texture);
            texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGBHalf) { name = name, filterMode = FilterMode.Bilinear };
        }

        private static void ReleaseTexture(ref RenderTexture texture)
        {
            if (texture == null)
            {
                return;
            }

            texture.Release();
            Destroy(texture);
            texture = null;
        }

        // ---- Light ----

        private void UpdateLighting()
        {
            Light light = RenderSettings.sun;
            Vector3 toLight = light != null ? -light.transform.forward : Vector3.up;
            // The scene light is the sun by day and the moon by night (DayNightLighting).
            float day = Mathf.Clamp01(toLight.y * 4f + 0.2f);
            bool isMoon = light != null && light.color.b > light.color.r * 1.2f;
            if (isMoon)
            {
                day = 0f;
            }

            Color lightColor = light != null ? light.color * Mathf.Clamp(light.intensity, 0f, 1.5f) : Color.white;
            Color ambient = RenderSettings.ambientSkyColor;
            float overcast = _weather != null && _weather.Current != null ? Mathf.Clamp01(_weather.Evaluate(w => w.Overcast)) : 0f;

            Shader.SetGlobalVector(SunFwdId, toLight);
            Shader.SetGlobalVector(MoonFwdId, toLight);
            Shader.SetGlobalColor(SunColorId, isMoon ? Color.black : lightColor);
            Shader.SetGlobalColor(MoonColorId, isMoon ? lightColor : Color.black);

            // Lit cloud colour: the light on top of the sky's ambient, greyer under overcast.
            Color lit = Color.Lerp(ambient * 1.4f + lightColor * 0.9f, ambient * 1.2f, overcast * 0.7f);
            lit.a = 1f;
            Color shade = ambient * Mathf.Lerp(0.9f, 0.6f, overcast);
            shade.a = 1f;
            Shader.SetGlobalColor(CloudColorId, lit * _brightness);
            Shader.SetGlobalColor(CloudAmbientId, shade * _brightness);
            Shader.SetGlobalFloat(AmbientId, Mathf.Lerp(0.2f, 1f, day));
            Shader.SetGlobalFloat(AmbientGiId, Mathf.Lerp(0.35f, 1f, day));
            Shader.SetGlobalColor(OvercastColorId, new Color(0.62f, 0.64f, 0.68f, overcast * 0.5f));
            Shader.SetGlobalFloat(OvercastAmtId, overcast * 0.3f);
            Shader.SetGlobalFloat(ScaleId, _cloudScale / 8f);
            Shader.SetGlobalFloat(LightningId, 0f);
        }

        // ---- Shape and drift (TenkokuModule's "advanced clouds" settings) ----

        private void UpdateCloudShape()
        {
            float overcast = _weather != null && _weather.Current != null ? Mathf.Clamp01(_weather.Evaluate(w => w.Overcast)) : 0f;
            float cumulus = Mathf.Lerp(_cumulus.x, _cumulus.y, overcast);
            float tenkokuOvercast = overcast * 0.3f;
            float amount = Mathf.Max(Mathf.Lerp(0f, 0.75f, cumulus), tenkokuOvercast * 4f);
            float q = _quality;

            _material.SetFloat("_SampleCount0", Mathf.Lerp(32f, 8f, amount) * q);
            _material.SetFloat("_SampleCount1", Mathf.Lerp(32f, 8f, amount) * q);
            _material.SetFloat("_SampleCountL", Mathf.Lerp(8f, 4f, amount) * q);
            _material.SetFloat("_FarDist", Mathf.Lerp(5000f, 20000f, Mathf.Clamp01(q)));
            _material.SetFloat("_Edge", Mathf.Lerp(0.95f, 0.5f, Mathf.Clamp01(q)));
            _material.SetFloat("quality", q);
            _material.SetFloat("_brightness", _brightness);
            _material.SetFloat("_humid", overcast * 0.25f);
            _material.SetFloat("_Altitude0", Mathf.Lerp(1400f, 900f, amount));
            _material.SetFloat("_Altitude1", Mathf.Lerp(1400f, 3000f, amount));
            _material.SetFloat("_Altitude2", 3500f);
            _material.SetFloat("_Altitude3", 4000f);
            _material.SetFloat("_Altitude4", 6500f);
            _material.SetFloat("_Altitude5", 7000f);
            _material.SetFloat("_NoiseFreq1", Mathf.Lerp(1f, 5.5f, amount));
            _material.SetFloat("_NoiseFreq2", Mathf.Lerp(30f, 15f, amount));
            _material.SetFloat("_Scatter", Mathf.Lerp(0.1f, 0.5f, amount));
            _material.SetFloat("_HGCoeff", 0f);
            _material.SetFloat("_Extinct", 0.005f);
            _material.SetFloat("_NoiseBias", Mathf.Max(amount, tenkokuOvercast * 4f));
            _material.SetFloat("_NoiseBias2", _cirrus);
            _material.SetFloat("_NoiseBias3", Mathf.Lerp(_altoStratus, 0.6f, overcast));
            _material.SetFloat("_Darkness", 0.5f);

            // Drift with the world's wind (Tenkoku's "not linked to time" mode).
            Vector2 wind = WorldWind.Direction.sqrMagnitude > 0.0001f ? WorldWind.Direction.normalized : Vector2.right;
            float speed = _driftSpeed * (0.3f + WorldWind.Strength) * Time.deltaTime * 60f;
            _coords.x += wind.x * speed;
            _coords.z += wind.y * speed;
            _material.SetFloat("_tenkokuTimer", 1f);
            _material.SetVector("_Scroll1", _coords * 0.5f);
            _material.SetVector("_Scroll2", _coords * 4f);
            _material.SetFloat("_tenkokuNoiseTimer", Time.realtimeSinceStartup);
        }
    }
}
