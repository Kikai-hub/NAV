using System;
using UnityEngine;

namespace NAV.Core
{
    /// <summary>
    /// The sea's waves as a function of position and time - Gerstner waves (crests sharpen, troughs
    /// widen, the water moves in circles). One definition for both sides:
    ///  - OceanSurface feeds the same numbers to the water shader (vertex displacement), and
    ///  - gameplay asks HeightAt for the surface under a point (boats, swimming, the camera, ripples
    ///    - via WaterBody), so what floats rides exactly the waves that are drawn.
    /// Each wave fades out with distance from Fade Centre (the camera), over a range scaled by its
    /// wavelength - far away the mesh is too coarse to draw short waves, so they are not physical
    /// there either. Time is the level clock: waves stop while the game is paused.
    ///
    /// Wind and depth (2026-11-14, the developer: "like Valheim - the water follows the wind, and
    /// out in the deep the waves are always bigger"):
    ///  - the waves run in fixed directions all round; SetWind weights each by how well it lines
    ///    up with the wind (a wave running with the wind grows, one against it nearly dies), so
    ///    the sea turns with the wind without the waves ever jumping; stronger wind also sharpens
    ///    the crests;
    ///  - DepthAt (water depth under a point, from the world's ground) scales each wave: a wave
    ///    needs water about half its length deep to be full size - shallows and lakes only carry
    ///    short chop, the long swell lives in deep water - and deep water gets a little more.
    ///    The shader does the same from a depth texture (OceanSurface), so they agree.
    /// </summary>
    public static class WaveField
    {
        public const int MaxWaves = 8;
        private const float Gravity = 9.81f;
        // Fade of a wave from FadeStart x wavelength to FadeEnd x wavelength from the centre.
        public const float FadeStart = 7f;
        public const float FadeEnd = 14f;
        // Share of a wave left in water much shallower than half its length.
        public const float ShallowShare = 0.12f;
        // Extra height in deep water, reached between DeepFrom and DeepTo metres of depth.
        public const float DeepBoost = 1.35f;
        public const float DeepFrom = 15f;
        public const float DeepTo = 50f;
        // A wave right against the wind keeps this much (cross sea).
        private const float AgainstWindShare = 0.12f;
        // Fixed-point steps to undo the waves' sideways motion when asked for the height at a point.
        private const int InverseSteps = 3;

        private static readonly Vector2[] Directions = new Vector2[MaxWaves];
        private static readonly float[] WaveNumbers = new float[MaxWaves];
        private static readonly float[] Speeds = new float[MaxWaves];
        private static readonly float[] Amplitudes = new float[MaxWaves];
        private static readonly float[] Steepness = new float[MaxWaves];
        private static readonly float[] Wavelengths = new float[MaxWaves];
        private static readonly float[] WindWeights = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        private static float _steepnessScale = 1f;
        private static int _count;

        /// <summary>Wave height multiplier (calm 0 .. storm 2-3) - the sea state of the weather and the wind.</summary>
        public static float Intensity { get; set; } = 1f;

        /// <summary>Where the waves are at full size (the camera, XZ).</summary>
        public static Vector2 FadeCentre { get; set; }

        /// <summary>Water depth (m) under a world point (x, z); null = deep everywhere.</summary>
        public static Func<float, float, float> DepthAt { get; set; }

        public static int Count => _count;
        public static float Time => UnityEngine.Time.timeSinceLevelLoad;

        /// <summary>Sets the waves (up to MaxWaves): direction (XZ, normalised here), wavelength
        /// (m), amplitude (m) and steepness (0 = round swell, 1 = sharp crests).</summary>
        public static void Configure(Vector2[] directions, float[] wavelengths, float[] amplitudes, float[] steepness, int count)
        {
            _count = Mathf.Clamp(count, 0, MaxWaves);
            for (int i = 0; i < _count; i++)
            {
                Directions[i] = directions[i].sqrMagnitude > 0f ? directions[i].normalized : Vector2.right;
                Wavelengths[i] = Mathf.Max(0.5f, wavelengths[i]);
                WaveNumbers[i] = 2f * Mathf.PI / Wavelengths[i];
                Speeds[i] = Mathf.Sqrt(Gravity / WaveNumbers[i]);
                Amplitudes[i] = Mathf.Max(0f, amplitudes[i]);
                Steepness[i] = Mathf.Clamp01(steepness[i]);
                WindWeights[i] = 1f;
            }
        }

        public static void Clear()
        {
            _count = 0;
            DepthAt = null;
        }

        /// <summary>Weights the waves by the wind: direction (XZ, the way it blows) and strength
        /// (0 still .. 1 strong .. 1.5 gale - sharper crests as it grows).</summary>
        public static void SetWind(Vector2 direction, float strength)
        {
            Vector2 wind = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
            for (int i = 0; i < _count; i++)
            {
                float along = Mathf.Clamp01(Vector2.Dot(Directions[i], wind) * 0.5f + 0.5f);
                WindWeights[i] = Mathf.Lerp(AgainstWindShare, 1f, along * along * along);
            }

            _steepnessScale = Mathf.Lerp(0.75f, 1.25f, Mathf.Clamp01(strength / 1.2f));
        }

        /// <summary>How much of a wave of this length is left in water this deep.</summary>
        public static float DepthFactor(float depth, float wavelength)
        {
            float full = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(depth / (wavelength * 0.5f)));
            float deep = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((depth - DeepFrom) / (DeepTo - DeepFrom)));
            return Mathf.Lerp(ShallowShare, 1f, full) * Mathf.Lerp(1f, DeepBoost, deep);
        }

        /// <summary>For the shader: per wave (dir.x, dir.z, wave number, speed).</summary>
        public static Vector4 ShaderDirection(int i) => new(Directions[i].x, Directions[i].y, WaveNumbers[i], Speeds[i]);

        /// <summary>For the shader: per wave (amplitude x intensity x wind, steepness, fade start, fade end).
        /// The shader applies the depth itself (the wavelength is 2 pi / wave number).</summary>
        public static Vector4 ShaderAmplitude(int i) => new(Amplitudes[i] * Intensity * WindWeights[i], EffectiveSteepness(i), Wavelengths[i] * FadeStart, Wavelengths[i] * FadeEnd);

        private static float EffectiveSteepness(int i) => Mathf.Clamp01(Steepness[i] * _steepnessScale);

        /// <summary>How a still-water point (x, z) is moved by the waves at this time.</summary>
        public static Vector3 Displacement(float x, float z)
        {
            Vector3 offset = Vector3.zero;
            float t = Time;
            float fromCentreX = x - FadeCentre.x;
            float fromCentreZ = z - FadeCentre.y;
            float distance = Mathf.Sqrt(fromCentreX * fromCentreX + fromCentreZ * fromCentreZ);
            float depth = DepthAt != null ? DepthAt(x, z) : 1000f;
            for (int i = 0; i < _count; i++)
            {
                float amplitude = Amplitudes[i] * Intensity * WindWeights[i] * DepthFactor(depth, Wavelengths[i])
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Wavelengths[i] * FadeStart, Wavelengths[i] * FadeEnd, distance)));
                if (amplitude <= 0f)
                {
                    continue;
                }

                Vector2 d = Directions[i];
                float phase = WaveNumbers[i] * (d.x * x + d.y * z - Speeds[i] * t);
                float sideways = EffectiveSteepness(i) / (WaveNumbers[i] * _count) * Mathf.Min(1f, amplitude * WaveNumbers[i] * _count) * Mathf.Cos(phase);
                offset.x += d.x * sideways;
                offset.z += d.y * sideways;
                offset.y += amplitude * Mathf.Sin(phase);
            }

            return offset;
        }

        /// <summary>Height of the waves (m, relative to still water) at the world point (x, z):
        /// finds the still-water point the waves carried there, then its height.</summary>
        public static float HeightAt(float x, float z)
        {
            if (_count == 0)
            {
                return 0f;
            }

            float sourceX = x;
            float sourceZ = z;
            for (int step = 0; step < InverseSteps; step++)
            {
                Vector3 moved = Displacement(sourceX, sourceZ);
                sourceX = x - moved.x;
                sourceZ = z - moved.z;
            }

            return Displacement(sourceX, sourceZ).y;
        }

        /// <summary>Largest height the waves can reach right now (for whitecaps, safety margins).</summary>
        public static float MaxHeight
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _count; i++)
                {
                    sum += Amplitudes[i] * WindWeights[i];
                }

                return sum * Intensity * DeepBoost;
            }
        }
    }
}
