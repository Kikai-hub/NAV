using NAV.Core.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// One size rule for all windows and the HUD (tester's report, 2026-12-06: tiny icons on a 32:9 monitor). Until
    /// 2026-12-29 the PanelSettings were in Constant Physical Size: the same pixels on every screen, so the higher
    /// the resolution, the smaller everything was. Now they are Scale With Screen Size: 1080 lines = as designed
    /// (1:1), 1440 = 1.33 times that, 2160 = twice. The height decides (Screen Match Mode = Expand), so on 21:9 and
    /// 32:9 the extra width is only empty room; on screens narrower than 1600 : 1080 the width does.
    /// The player's own Interface Size (Settings > Graphics) goes on top: a smaller reference = larger windows.
    /// </summary>
    public static class UiScale
    {
        public static readonly Vector2Int Reference = new(1600, 1080);
        public static readonly float[] Choices = { 0.8f, 0.9f, 1f, 1.1f, 1.25f, 1.5f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            GameSettings.Changed -= Apply;
            GameSettings.Changed += Apply;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Apply();
#if UNITY_EDITOR
            // The assets themselves are changed: put them back, or the setting would end up in the project.
            UnityEditor.EditorApplication.playModeStateChanged += change =>
            {
                if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode)
                {
                    Set(1f);
                }
            };
#endif
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => Apply();

        private static void Apply() => Set(GameSettings.Current.InterfaceScale);

        private static void Set(float scale)
        {
            scale = Mathf.Clamp(scale > 0f ? scale : 1f, Choices[0], Choices[^1]);
            var reference = new Vector2Int(Mathf.RoundToInt(Reference.x / scale), Mathf.RoundToInt(Reference.y / scale));
            foreach (PanelSettings panel in Resources.FindObjectsOfTypeAll<PanelSettings>())
            {
                if (panel.scaleMode == PanelScaleMode.ScaleWithScreenSize && panel.referenceResolution != reference)
                {
                    panel.referenceResolution = reference;
                }
            }
        }
    }
}
