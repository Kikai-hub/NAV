using System.Collections.Generic;
using NAV.Presentation.Lighting;
using NAV.World.TimeOfDay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up Warm Light (visual rework stage 2, variant B, 2026-12-27): a low warm morning and
    /// evening sun with bluish shadows, a paler sky, mist that is warm towards the sun and cool away from it, a
    /// light haze in the lowlands by day. Works on copies ("..._Warm") of the time, sky and grading assets and
    /// points the open world scene at them; Restore Old Light points it back. Night looks as before. Note: the
    /// day's length and hours are in the time settings too - while the warm look is on, change them in the copy.
    /// </summary>
    internal static class WarmLightSetup
    {
        private const string World = "Assets/NAV/ScriptableObjects/World/";
        private const string Post = "Assets/NAV/Settings/PostProcess/";

        private static readonly string[] Originals =
        {
            World + "DefaultTimeOfDaySettings.asset", World + "CleanSkyboxSet.asset",
            Post + "NAV_Day.asset", Post + "NAV_GoldenHour.asset", Post + "NAV_Night.asset", Post + "NAV_Overcast.asset",
        };

        [MenuItem("NAV/Visual/Set Up Warm Light")]
        private static void Build()
        {
            foreach (string path in Originals)
            {
                // An existing copy keeps its file id (.meta), so the scene goes on pointing at it.
                if (AssetDatabase.LoadMainAssetAtPath(Warm(path)) == null)
                {
                    AssetDatabase.CopyAsset(path, Warm(path));
                    continue;
                }

                System.IO.File.Copy(path, Warm(path), true);
                AssetDatabase.ImportAsset(Warm(path), ImportAssetOptions.ForceUpdate);
                AssetDatabase.LoadMainAssetAtPath(Warm(path)).name = System.IO.Path.GetFileNameWithoutExtension(Warm(path));
            }

            Time(AssetDatabase.LoadAssetAtPath<TimeOfDaySettings>(Warm(Originals[0])));
            Sky(AssetDatabase.LoadAssetAtPath<SkyboxSet>(Warm(Originals[1])));
            Day(Profile(2));
            Golden(Profile(3));
            // The day's mist lies under every other look: none at night and under clouds, as before.
            Mist(Profile(4)).intensity.Override(0f);
            Mist(Profile(5)).intensity.Override(0f);
            for (int i = 2; i < Originals.Length; i++)
            {
                VolumeProfile profile = Profile(i);
                foreach (VolumeComponent component in profile.components)
                {
                    EditorUtility.SetDirty(component);
                }

                EditorUtility.SetDirty(profile);
            }

            AssetDatabase.SaveAssets();
            Swap(false);
        }

        [MenuItem("NAV/Visual/Restore Old Light")]
        private static void Restore() => Swap(true);

        private static string Warm(string path) => path.Replace(".asset", "_Warm.asset");

        private static VolumeProfile Profile(int index) => AssetDatabase.LoadAssetAtPath<VolumeProfile>(Warm(Originals[index]));

        private static void Time(TimeOfDaySettings settings)
        {
            var so = new SerializedObject(settings);
            so.FindProperty("_lowSun").floatValue = 1.12f; // 1.5 put the whole test clearing into the shadow of the woods at 08:00
            // The evening stays golden: a redder sun turned the grass and the hero brick red (developer: soften the sunset).
            so.FindProperty("_sunColor").gradientValue = Colours(
                (0f, new Color(1f, 0.5f, 0.25f)), (0.07f, new Color(1f, 0.66f, 0.4f)), (0.15f, new Color(1f, 0.78f, 0.54f)), (0.3f, new Color(1f, 0.91f, 0.76f)),
                (0.5f, new Color(1f, 0.97f, 0.91f)), (0.75f, new Color(1f, 0.9f, 0.74f)), (0.9f, new Color(1f, 0.79f, 0.58f)), (1f, new Color(1f, 0.63f, 0.43f)));
            so.FindProperty("_sunIntensity").animationCurveValue = new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.07f, 1.45f), new Keyframe(0.15f, 1.95f), new Keyframe(0.3f, 2.1f),
                new Keyframe(0.7f, 2.1f), new Keyframe(0.86f, 1.9f), new Keyframe(0.94f, 1.3f), new Keyframe(1f, 0f));
            // Bluer light from the sky while the sun is low: the shadows take its colour.
            Gradient sky = settings.AmbientSky;
            so.FindProperty("_ambientSky").gradientValue = Colours(
                (0f, sky.Evaluate(0f)), (0.21f, sky.Evaluate(0.21f)), (0.27f, new Color(0.58f, 0.53f, 0.62f)), (0.33f, new Color(0.62f, 0.66f, 0.84f)),
                (0.42f, sky.Evaluate(0.42f)), (0.75f, sky.Evaluate(0.75f)), (0.83f, new Color(0.57f, 0.49f, 0.55f)), (0.88f, sky.Evaluate(0.88f)));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Sky(SkyboxSet set)
        {
            var so = new SerializedObject(set);
            so.FindProperty("_sunrise._pale").vector4Value = new Vector4(1.12f, 1.04f, 0.92f, 0.2f);
            so.FindProperty("_day._pale").vector4Value = new Vector4(1.16f, 1.2f, 1.2f, 0.32f);
            so.FindProperty("_sunset._pale").vector4Value = new Vector4(1.12f, 1.02f, 0.9f, 0.15f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Day(VolumeProfile profile)
        {
            Get<WhiteBalance>(profile).temperature.Override(10f);
            ValleyMistVolume mist = Mist(profile);
            mist.intensity.Override(1f);
            mist.density.Override(0.004f);
            mist.baseHeight.Override(0f);
            mist.falloff.Override(12f);
            mist.startDistance.Override(60f);
            mist.maxOpacity.Override(0.5f);
            mist.tint.Override(Color.white);
            Direction(mist, 0.6f, new Color(1.12f, 1.03f, 0.88f), new Color(0.93f, 0.99f, 1.06f), 0.001f, 0.22f);
        }

        private static void Golden(VolumeProfile profile)
        {
            Get<Bloom>(profile).intensity.Override(0.55f);
            Get<SunShaftsVolume>(profile).intensity.Override(1.6f);
            SplitToning split = Get<SplitToning>(profile);
            split.shadows.Override(new Color(0.46f, 0.49f, 0.57f));
            split.highlights.Override(new Color(0.55f, 0.51f, 0.46f));
            ValleyMistVolume mist = Mist(profile);
            mist.density.Override(0.027f);
            Direction(mist, 1f, new Color(1.18f, 1.02f, 0.8f), new Color(0.82f, 0.92f, 1.1f), 0.002f, 0.42f);
        }

        private static void Direction(ValleyMistVolume mist, float amount, Color sun, Color away, float haze, float opacity)
        {
            mist.directional.Override(amount);
            mist.sunTint.Override(sun);
            mist.awayTint.Override(away);
            mist.haze.Override(haze);
            mist.hazeOpacity.Override(opacity);
        }

        private static ValleyMistVolume Mist(VolumeProfile profile) => Get<ValleyMistVolume>(profile);

        private static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T component))
            {
                return component;
            }

            component = profile.Add<T>();
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Gradient Colours(params (float time, Color colour)[] keys)
        {
            var colours = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                colours[i] = new GradientColorKey(keys[i].colour, keys[i].time);
            }

            var gradient = new Gradient();
            gradient.SetKeys(colours, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        /// <summary>Points every component of the open world scene from the old assets to the warm ones, or back.</summary>
        private static void Swap(bool back)
        {
            if (Object.FindAnyObjectByType<DayNightLighting>(FindObjectsInactive.Include) == null)
            {
                Debug.LogError("WarmLightSetup: open the WorldGenTest scene first.");
                return;
            }

            var other = new Dictionary<Object, Object>();
            foreach (string path in Originals)
            {
                Object old = AssetDatabase.LoadMainAssetAtPath(path), warm = AssetDatabase.LoadMainAssetAtPath(Warm(path));
                if (old != null && warm != null)
                {
                    other[back ? warm : old] = back ? old : warm;
                }
            }

            int changed = 0;
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(component);
                SerializedProperty property = so.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null
                        && other.TryGetValue(property.objectReferenceValue, out Object target))
                    {
                        property.objectReferenceValue = target;
                        changed++;
                    }
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"WarmLightSetup: {changed} references now use the {(back ? "old" : "warm")} look.");
        }
    }
}
