using UnityEngine;
using UnityEngine.Rendering;

namespace NAV.Presentation.Lighting
{
    /// <summary>
    /// Volume settings for the valley mist (ValleyMistFeature on the PC renderer, 2026-11-16): fog that
    /// lies low - thick over water and lowlands, thinning with height - after the developer's concept art
    /// (a misty river valley at 08:00). Put on the post-process profiles so it follows the grading's
    /// weights: the golden-hour profile carries it, so it is there in the morning and at dusk and gone by
    /// day and under overcast. Intensity 0 = the effect is skipped.
    /// </summary>
    [VolumeComponentMenu("NAV/Valley Mist")]
    [SupportedOnRenderPipeline(typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public sealed class ValleyMistVolume : VolumeComponent
    {
        [Tooltip("Overall strength (0 = off).")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);

        [Tooltip("Mist density at its base height, per metre of view ray.")]
        public ClampedFloatParameter density = new ClampedFloatParameter(0.02f, 0f, 0.2f);

        [Tooltip("Height above sea level where the mist is densest.")]
        public FloatParameter baseHeight = new FloatParameter(0f);

        [Tooltip("Metres over which the density falls to a third - how deep the mist layer is.")]
        public ClampedFloatParameter falloff = new ClampedFloatParameter(12f, 1f, 100f);

        [Tooltip("Metres from the camera before the mist starts - keeps the player's own surroundings clear.")]
        public ClampedFloatParameter startDistance = new ClampedFloatParameter(25f, 0f, 300f);

        [Tooltip("The most the mist may cover (0..1).")]
        public ClampedFloatParameter maxOpacity = new ClampedFloatParameter(0.85f, 0f, 1f);

        [Tooltip("Colour multiplied over the scene's fog colour; the sun adds its own warmth on top.")]
        public ColorParameter tint = new ColorParameter(Color.white, false, false, true);

        [Header("By direction (stage 2 of the visual rework, 2026-12-27)")]
        [Tooltip("How far the mist takes the two tints below by where one looks (0 = one colour all round).")]
        public ClampedFloatParameter directional = new ClampedFloatParameter(0f, 0f, 1f);

        [Tooltip("Multiplied over the mist towards the sun.")]
        public ColorParameter sunTint = new ColorParameter(Color.white, true, false, true);

        [Tooltip("Multiplied over the mist away from the sun.")]
        public ColorParameter awayTint = new ColorParameter(Color.white, true, false, true);

        [Tooltip("Aerial haze at any height, 1 / the distance (m) at which it is about two thirds there. Lays far hills in layers. 0 = none.")]
        public ClampedFloatParameter haze = new ClampedFloatParameter(0f, 0f, 0.02f);

        [Tooltip("The most the haze may cover (0..1).")]
        public ClampedFloatParameter hazeOpacity = new ClampedFloatParameter(0.4f, 0f, 1f);

        public bool IsActive() => intensity.value > 0f && density.value > 0f;
    }
}
