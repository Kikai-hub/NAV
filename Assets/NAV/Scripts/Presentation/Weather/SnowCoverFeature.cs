using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.Universal;

namespace NAV.Presentation.Weather
{
    /// <summary>
    /// Snow lying on the world (stage 1b N4, 2026-12-04) as one screen-space pass, so every opaque
    /// thing - terrain, rocks, roofs, tree crowns, logs - gets the same snow without a single
    /// material changed: after the opaques and the sky, Hidden/NAV/SnowCover whitens the surfaces
    /// that face the sky by the global _NAV_SnowCover (World SnowCover). Characters stay as they are:
    /// renderers on the NoSnow rendering layer (SnowSurfaces marks the player and the creatures) are
    /// first drawn into a mask (Hidden/NAV/SnowMask) that the snow pass reads. The roof height map that
    /// keeps houses bare inside is SnowSurfaces' too. Nothing runs while there is no snow.
    /// </summary>
    public class SnowCoverFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader _shader;
        [SerializeField] private Shader _maskShader;
        [SerializeField] private RenderPassEvent _event = RenderPassEvent.AfterRenderingSkybox;
        [SerializeField] private Color _snowColor = new(0.92f, 0.95f, 1f);

        private static readonly int SnowCoverId = Shader.PropertyToID("_NAV_SnowCover");

        private Material _material;
        private Material _maskMaterial;
        private SnowPass _pass;

        public override void Create()
        {
            if (_shader == null)
            {
                _shader = Shader.Find("Hidden/NAV/SnowCover");
            }

            if (_maskShader == null)
            {
                _maskShader = Shader.Find("Hidden/NAV/SnowMask");
            }

            _material = _shader != null ? CoreUtils.CreateEngineMaterial(_shader) : null;
            _maskMaterial = _maskShader != null ? CoreUtils.CreateEngineMaterial(_maskShader) : null;
            _pass = new SnowPass { renderPassEvent = _event };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraType type = renderingData.cameraData.cameraType;
            if (_material == null || _maskMaterial == null || (type != CameraType.Game && type != CameraType.SceneView))
            {
                return;
            }

            if (Shader.GetGlobalFloat(SnowCoverId) <= 0.001f)
            {
                return;
            }

            _pass.Setup(_material, _maskMaterial, _snowColor, renderingData.cameraData.camera);
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            CoreUtils.Destroy(_maskMaterial);
        }

        private class SnowPass : ScriptableRenderPass
        {
            private static readonly int InverseViewProjectionId = Shader.PropertyToID("_SnowInvViewProj");
            private static readonly int CameraId = Shader.PropertyToID("_SnowCamera");
            private static readonly int ColorId = Shader.PropertyToID("_SnowColor");
            private static readonly int SunId = Shader.PropertyToID("_SnowSun");
            private static readonly int SunDirectionId = Shader.PropertyToID("_SnowSunDir");
            private static readonly int AmbientId = Shader.PropertyToID("_SnowAmbient");
            private static readonly Vector3[] Up = { Vector3.up };
            private static readonly Color[] AmbientResult = new Color[1];

            private static readonly ShaderTagId[] VolumePass = { new("NAVSnowMask") };

            private static readonly ShaderTagId[] PassNames =
            {
                new("UniversalForward"),
                new("UniversalForwardOnly"),
                new("SRPDefaultUnlit"),
            };

            private Material _material;
            private Material _maskMaterial;

            private class MaskData
            {
                public RendererListHandle Renderers;
                public RendererListHandle Volume;
            }

            private class SnowData
            {
                public Material Material;
                public TextureHandle Mask;
            }

            public SnowPass()
            {
                profilingSampler = new ProfilingSampler("NAV Snow Cover");
                requiresIntermediateTexture = true;
            }

            public void Setup(Material material, Material maskMaterial, Color snowColor, UnityEngine.Camera camera)
            {
                _material = material;
                _maskMaterial = maskMaterial;
                Matrix4x4 projection = GL.GetGPUProjectionMatrix(camera.projectionMatrix, true);
                material.SetMatrix(InverseViewProjectionId, (projection * camera.worldToCameraMatrix).inverse);
                Vector3 position = camera.transform.position;
                material.SetVector(CameraId, new Vector4(position.x, position.y, position.z, 0f));
                material.SetColor(ColorId, snowColor);

                // The light a fullscreen pass doesn't get by itself: the main light (DayNightLighting's sun
                // or moon) and the ambient probe evaluated for a face looking up.
                Light sun = RenderSettings.sun;
                if (sun != null && sun.isActiveAndEnabled)
                {
                    Color light = sun.color.linear * sun.intensity;
                    Shader.SetGlobalVector(SunId, new Vector4(light.r, light.g, light.b, 0f)); // linear already: SetColor would convert again
                    Shader.SetGlobalVector(SunDirectionId, -sun.transform.forward);
                }
                else
                {
                    Shader.SetGlobalVector(SunId, Vector4.zero);
                    Shader.SetGlobalVector(SunDirectionId, Vector3.up);
                }

                RenderSettings.ambientProbe.Evaluate(Up, AmbientResult);
                Color ambient = AmbientResult[0];
                if (ambient.maxColorComponent < 0.001f)
                {
                    ambient = RenderSettings.ambientSkyColor.linear * RenderSettings.ambientIntensity;
                }

                // Globals: the deep snow round the player (NAV/SnowVolume) is lit the same, so the two meet unseen.
                Shader.SetGlobalVector(AmbientId, new Vector4(ambient.r, ambient.g, ambient.b, 0f));
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer)
                {
                    return;
                }

                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();

                // Same size and samples as the frame, so the camera's depth can test it (MSAA is resolved
                // when the snow pass reads it).
                TextureDesc maskDesc = renderGraph.GetTextureDesc(resources.activeColorTexture);
                maskDesc.format = GraphicsFormat.R8_UNorm;
                maskDesc.depthBufferBits = DepthBits.None;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;
                maskDesc.name = "NAV Snow Mask";
                TextureHandle mask = renderGraph.CreateTexture(maskDesc);

                // 1. The characters, where they are visible, into the mask.
                var listDesc = new RendererListDesc(PassNames, renderingData.cullResults, cameraData.camera)
                {
                    renderQueueRange = RenderQueueRange.opaque,
                    sortingCriteria = SortingCriteria.None,
                    overrideMaterial = _maskMaterial,
                    overrideMaterialPassIndex = 0,
                    renderingLayerMask = SnowSurfaces.NoSnowRenderingLayer,
                };
                RendererListHandle renderers = renderGraph.CreateRendererList(listDesc);

                // ...and the deep snow round the player (SnowVolume), which is snow already - its own
                // NAVSnowMask pass, with the same displacement as its picture.
                var volumeDesc = new RendererListDesc(VolumePass, renderingData.cullResults, cameraData.camera)
                {
                    renderQueueRange = RenderQueueRange.opaque,
                    sortingCriteria = SortingCriteria.None,
                };
                RendererListHandle volume = renderGraph.CreateRendererList(volumeDesc);
                using (var builder = renderGraph.AddRasterRenderPass<MaskData>("Snow Mask", out MaskData data, profilingSampler))
                {
                    data.Renderers = renderers;
                    builder.UseRendererList(renderers);
                    data.Volume = volume;
                    builder.UseRendererList(volume);
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                    builder.SetRenderFunc(static (MaskData d, RasterGraphContext context) =>
                    {
                        context.cmd.DrawRendererList(d.Renderers);
                        context.cmd.DrawRendererList(d.Volume);
                    });
                }

                // 2. The snow over the frame.
                using (var builder = renderGraph.AddRasterRenderPass<SnowData>("Snow Cover", out SnowData data, profilingSampler))
                {
                    data.Material = _material;
                    data.Mask = mask;
                    builder.UseTexture(mask, AccessFlags.Read);
                    builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                    if (resources.mainShadowsTexture.IsValid())
                    {
                        builder.UseTexture(resources.mainShadowsTexture, AccessFlags.Read);
                    }

                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (SnowData d, RasterGraphContext context) =>
                    {
                        Blitter.BlitTexture(context.cmd, d.Mask, new Vector4(1f, 1f, 0f, 0f), d.Material, 0);
                    });
                }
            }
        }
    }
}
