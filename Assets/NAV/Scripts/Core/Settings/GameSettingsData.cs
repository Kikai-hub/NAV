using System;
using UnityEngine;

namespace NAV.Core.Settings
{
    /// <summary>Quality preset; picking one sets the graphics fields below, Custom = edited by hand.</summary>
    public enum GraphicsPreset
    {
        Low,
        Medium,
        High,
        Ultra,
        Custom
    }

    /// <summary>Main-light shadow quality (distance, shadow map, cascades - see GameSettings).</summary>
    public enum ShadowLevel
    {
        Off,
        Low,
        Medium,
        High
    }

    public enum AudioCategory
    {
        /// <summary>Combat, gathering, swings - everything the player's actions make.</summary>
        Effects,

        /// <summary>Weather and the world around.</summary>
        Ambience,

        /// <summary>Not used yet - there is no music; stored so the slider is ready.</summary>
        Music
    }

    /// <summary>
    /// Everything the Settings window edits, stored as settings.json next to the saves (see
    /// GameSettings). Plain fields with safe defaults: a file from an older build simply leaves
    /// new fields at these defaults.
    /// </summary>
    [Serializable]
    public class GameSettingsData
    {
        [Header("Audio (0..1)")]
        public float MasterVolume = 1f;
        public float EffectsVolume = 1f;
        public float AmbienceVolume = 1f;
        public float MusicVolume = 0.7f;

        [Header("Language")]
        [Tooltip("\"en\" / \"ru\". Empty = picked from the system language on first start (Loc).")]
        public string Language = string.Empty;

        [Header("Controls")]
        [Tooltip("Multiplier on the camera's base mouse sensitivity.")]
        public float MouseSensitivity = 1f;

        /// <summary>How far behind the player the camera was last put with the wheel (m); 0 = never.</summary>
        public float CameraDistance;
        public bool InvertY;
        [Tooltip("The developer console (` key): commands for quick testing - give items, teleport, time, weather, spawn.")]
        public bool DevConsole;
        [Tooltip("First-steps hints on the left of the screen (HintsUI).")]
        public bool ShowHints = true;
        [Tooltip("Input System binding overrides (InputActionAsset.SaveBindingOverridesAsJson). Empty = defaults.")]
        public string BindingOverrides = string.Empty;

        [Header("Display")]
        [Tooltip("0 x 0 = keep the current/native resolution.")]
        public int ResolutionWidth;
        public int ResolutionHeight;
        public FullScreenMode DisplayMode = FullScreenMode.FullScreenWindow;
        public bool VSync = true;
        [Tooltip("0 = unlimited (only used with VSync off).")]
        public int FrameRateLimit;
        public float FieldOfView = 60f;
        [Tooltip("Size of the windows and the HUD, 1 = as designed (UiScale).")]
        public float InterfaceScale = 1f;

        [Header("Graphics")]
        public GraphicsPreset Preset = GraphicsPreset.High;
        public float RenderScale = 1f;
        public ShadowLevel Shadows = ShadowLevel.Medium;
        [Tooltip("MSAA samples: 1 (off), 2, 4, 8.")]
        public int Msaa = 1;
        [Tooltip("0 = full-size textures, 1 = half, 2 = quarter.")]
        public int TextureQuality;
        [Tooltip("How far (m) trees, rocks and ore are drawn (the WorldResource layer); 0 = no limit. Terrain and sky are always drawn in full.")]
        public float ObjectDrawDistance;
        [Tooltip("How far (m) the world is seen at all - the camera's far clip, with the fog closing in fully there (AtmosphereFog). 0 = the default (DefaultViewDistance).")]
        public float ViewDistance;

        public const float DefaultViewDistance = 700f;

        /// <summary>ViewDistance, or the default for settings files saved before it existed.</summary>
        public float EffectiveViewDistance => ViewDistance > 0f ? ViewDistance : DefaultViewDistance;

        /// <summary>The thinnest fog any weather has (exponential squared density); WeatherSystem sets it.</summary>
        public static float ClearestFog = 0.0028f;

        /// <summary>exp(-(d k)^2) = 0.02: the fog's depth where 98 % of a thing is gone.</summary>
        public const float FogEdgeDepth = 1.978f;

        /// <summary>How far (m) there is anything to see: AtmosphereFog adds the weather's fog to the one that closes the view distance,
        /// so even on the clearest day the land is gone well before a long view distance ends (1200 m set: about 610 m).
        /// Terrain, far trees and the camera go this far and a little further (2026-12-28).</summary>
        public float DrawnDistance
        {
            get
            {
                float edge = FogEdgeDepth / Mathf.Max(50f, EffectiveViewDistance);
                return Mathf.Min(EffectiveViewDistance, 1.1f * FogEdgeDepth / Mathf.Sqrt(edge * edge + ClearestFog * ClearestFog));
            }
        }

        public float GetVolume(AudioCategory category)
        {
            switch (category)
            {
                case AudioCategory.Effects: return EffectsVolume;
                case AudioCategory.Ambience: return AmbienceVolume;
                default: return MusicVolume;
            }
        }
    }
}
