using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using NAV.World.Generation;

namespace NAV.Presentation.Lighting
{
    /// <summary>
    /// Screen-space exponential height fog for URP (2026-11-16): one fullscreen pass that reads the depth,
    /// rebuilds each pixel's world position and blends a mist colour over it by the mist the view ray
    /// passes through, after the transparents so lakes (the water writes no depth: the ray reaches the bed) sit
    /// in it too - dense near ValleyMistVolume's base height (sea level by default), thinning upwards
    /// by its falloff. So lakes, rivers and low valleys sit in mist while hilltops and the player's
    /// surroundings (Start Distance) stay clear. The sky gets the mist of a ray as long as the far plane,
    /// which softens the horizon. Settings blend with the grading volumes (the golden-hour profile carries
    /// it). Colour: RenderSettings.fogColor x the volume's tint, warmed by the sun. Shader:
    /// NAV/Shaders/ValleyMist.shader.
    /// </summary>
    public class ValleyMistFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader _shader;
        [SerializeField] private RenderPassEvent _event = RenderPassEvent.AfterRenderingTransparents;

        private Material _material;
        private ValleyMistPass _pass;

        public override void Create()
        {
            if (_shader == null)
            {
                _shader = Shader.Find("Hidden/NAV/ValleyMist");
            }

            _material = _shader != null ? CoreUtils.CreateEngineMaterial(_shader) : null;
            _pass = new ValleyMistPass { renderPassEvent = _event };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraType type = renderingData.cameraData.cameraType;
            if (_material == null || (type != CameraType.Game && type != CameraType.SceneView))
            {
                return;
            }

            var settings = VolumeManager.instance.stack.GetComponent<ValleyMistVolume>();
            if (settings == null || !settings.IsActive())
            {
                return;
            }

            _pass.Setup(_material, settings, renderingData.cameraData.camera);
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
        }

        private class ValleyMistPass : ScriptableRenderPass
        {
            private static readonly int InverseViewProjectionId = Shader.PropertyToID("_ValleyMistInvViewProj");
            private static readonly int CameraId = Shader.PropertyToID("_ValleyMistCamera");
            private static readonly int ParamsId = Shader.PropertyToID("_ValleyMistParams");
            private static readonly int ColorId = Shader.PropertyToID("_ValleyMistColor");
            private static readonly int SunId = Shader.PropertyToID("_ValleyMistSun");
            private static readonly int WarmId = Shader.PropertyToID("_ValleyMistWarm");
            private static readonly int CoolId = Shader.PropertyToID("_ValleyMistCool");
            private static readonly int HazeId = Shader.PropertyToID("_ValleyMistHaze");

            private Material _material;

            private class PassData
            {
                public Material Material;
            }

            public ValleyMistPass()
            {
                profilingSampler = new ProfilingSampler("NAV Valley Mist");
                requiresIntermediateTexture = true;
            }

            // The mist on the sky is that of a ray as long as the view distance - not of the camera's far plane, which ends where
            // the fog has hidden everything.
            private static float SkyRay(UnityEngine.Camera camera) => camera.cameraType == CameraType.Game && Application.isPlaying
                ? Mathf.Max(camera.farClipPlane, NAV.Core.Settings.GameSettings.Current.EffectiveViewDistance * 1.05f)
                : camera.farClipPlane;

            public void Setup(Material material, ValleyMistVolume settings, UnityEngine.Camera camera)
            {
                _material = material;
                Matrix4x4 projection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, true);
                material.SetMatrix(InverseViewProjectionId, (projection * camera.worldToCameraMatrix).inverse);
                material.SetVector(CameraId, new Vector4(camera.transform.position.x, camera.transform.position.y, camera.transform.position.z, SkyRay(camera)));
                material.SetVector(ParamsId, new Vector4(
                    settings.density.value * settings.intensity.value,
                    WorldGenerator.SeaLevel + settings.baseHeight.value,
                    settings.falloff.value,
                    settings.startDistance.value));

                // The scene's fog colour (already sky-matched by AtmosphereFog), warmed where the sun shines.
                Color colour = RenderSettings.fogColor * settings.tint.value;
                Light sun = RenderSettings.sun;
                if (sun != null && sun.isActiveAndEnabled)
                {
                    colour = Color.Lerp(colour, colour * sun.color * 1.25f, Mathf.Clamp01(sun.intensity * 0.5f));
                }

                colour.a = settings.maxOpacity.value;
                material.SetColor(ColorId, colour);

                // Where the light comes from on the compass, and the tints towards and away from it.
                Vector3 toSun = sun != null ? -sun.transform.forward : Vector3.forward;
                toSun.y = 0f;
                toSun = toSun.sqrMagnitude > 0.0001f ? toSun.normalized : Vector3.forward;
                float directional = sun != null && sun.isActiveAndEnabled ? settings.directional.value : 0f;
                material.SetVector(SunId, new Vector4(toSun.x, 0f, toSun.z, directional));
                material.SetVector(WarmId, settings.sunTint.value);
                material.SetVector(CoolId, settings.awayTint.value);
                material.SetVector(HazeId, new Vector4(settings.haze.value * settings.intensity.value, settings.hazeOpacity.value, 0f, 0f));
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer)
                {
                    return;
                }

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Valley Mist", out PassData data, profilingSampler))
                {
                    data.Material = _material;
                    builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                    {
                        Blitter.BlitTexture(context.cmd, new Vector4(1f, 1f, 0f, 0f), d.Material, 0);
                    });
                }
            }
        }
    }
}
