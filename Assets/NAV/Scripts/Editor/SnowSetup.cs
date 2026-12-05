using System.Collections.Generic;
using NAV.Presentation.Weather;
using NAV.World.Seasons;
using NAV.World.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NAV.Editor
{
    /// <summary>
    /// Snow, stage 1b N4 (2026-12-04). "Set Up Snow" (re-runnable; values of existing assets are
    /// overwritten only where this setup owns them):
    ///  - the Snow weather (ScriptableObjects/Weather/SnowWeather.asset) and its transitions:
    ///    Clear -> Snow, Rain -> Snow, Snow -> Clear / Snow;
    ///  - each season's weather weights: no snow outside winter, no rain or storms in winter;
    ///  - the scene: Snow in WeatherSystem's list, SnowCover next to it, SnowSurfaces and SnowVolume
    ///    (Materials/SnowVolume.mat) next to WeatherEffects;
    ///  - SnowCoverFeature on the PC and Mobile renderers.
    /// Run Set Up Seasons first (the season assets).
    /// </summary>
    internal static class SnowSetup
    {
        private const string WeatherFolder = "Assets/NAV/ScriptableObjects/Weather";
        private const string SeasonFolder = "Assets/NAV/ScriptableObjects/Seasons";
        private static readonly string[] Renderers = { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" };

        [MenuItem("NAV/World/Set Up Snow")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Set Up Snow: stop Play Mode first.");
                return;
            }

            var clear = Load<WeatherDefinition>($"{WeatherFolder}/ClearWeather.asset");
            var rain = Load<WeatherDefinition>($"{WeatherFolder}/RainWeather.asset");
            var heavy = Load<WeatherDefinition>($"{WeatherFolder}/HeavyRainWeather.asset");
            var storm = Load<WeatherDefinition>($"{WeatherFolder}/ThunderstormWeather.asset");
            if (clear == null || rain == null || heavy == null || storm == null)
            {
                Debug.LogError("Set Up Snow: the four weather assets were not found.");
                return;
            }

            WeatherDefinition snow = SnowWeather(clear);
            SetTransition(clear, snow, 0.35f);
            SetTransition(rain, snow, 0.3f);
            SetTransition(snow, clear, 0.55f);
            SetTransition(snow, snow, 0.45f);

            Weights("SpringSeason", (rain, 1.3f), (heavy, 1.1f), (storm, 0.6f), (snow, 0f));
            Weights("SummerSeason", (rain, 0.8f), (heavy, 0.8f), (storm, 1.4f), (snow, 0f));
            Weights("AutumnSeason", (rain, 1.5f), (heavy, 1.3f), (storm, 0.3f), (snow, 0f));
            Weights("WinterSeason", (rain, 0f), (heavy, 0f), (storm, 0f), (snow, 1f));
            AssetDatabase.SaveAssets();

            SetUpScene(snow);
            foreach (string path in Renderers)
            {
                AddFeature(path);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Set Up Snow: done (Snow weather, transitions, season weights, scene, renderers).");
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static WeatherDefinition SnowWeather(WeatherDefinition clear)
        {
            string path = $"{WeatherFolder}/SnowWeather.asset";
            var snow = Load<WeatherDefinition>(path);
            if (snow == null)
            {
                snow = ScriptableObject.CreateInstance<WeatherDefinition>();
                AssetDatabase.CreateAsset(snow, path);
            }

            var so = new SerializedObject(snow);
            so.FindProperty("_id").stringValue = "Snow";
            so.FindProperty("_displayName").stringValue = "Snow";
            // No snow icon in the UI kit yet: the cloud (overcast) stands in.
            var cloud = Load<Sprite>("Assets/NAV/Art/UI/Kit/WeatherCloud.png");
            if (so.FindProperty("_icon").objectReferenceValue == null && cloud != null)
            {
                so.FindProperty("_icon").objectReferenceValue = cloud;
            }

            so.FindProperty("_minDurationSeconds").floatValue = 150f;
            so.FindProperty("_maxDurationSeconds").floatValue = 330f;
            so.FindProperty("_rainRate").floatValue = 0f;
            so.FindProperty("_snowRate").floatValue = 900f;
            so.FindProperty("_sunMultiplier").floatValue = 0.55f;
            so.FindProperty("_ambientMultiplier").floatValue = 0.9f;
            so.FindProperty("_skyExposureMultiplier").floatValue = 0.75f;
            so.FindProperty("_overcast").floatValue = 0.55f;
            so.FindProperty("_fogDensity").floatValue = 0.007f;
            so.FindProperty("_seaState").floatValue = 1.1f;
            so.FindProperty("_wind").floatValue = 0.3f;
            so.FindProperty("_hasLightning").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return snow;
        }

        // Adds the transition or sets its weight.
        private static void SetTransition(WeatherDefinition from, WeatherDefinition to, float weight)
        {
            var so = new SerializedObject(from);
            SerializedProperty list = so.FindProperty("_transitions");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("_target").objectReferenceValue == to)
                {
                    entry.FindPropertyRelative("_weight").floatValue = weight;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }

            list.arraySize++;
            SerializedProperty added = list.GetArrayElementAtIndex(list.arraySize - 1);
            added.FindPropertyRelative("_target").objectReferenceValue = to;
            added.FindPropertyRelative("_weight").floatValue = weight;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Weights(string season, params (WeatherDefinition Weather, float Weight)[] weights)
        {
            var definition = Load<SeasonDefinition>($"{SeasonFolder}/{season}.asset");
            if (definition == null)
            {
                Debug.LogWarning($"Set Up Snow: {season} not found - run NAV > World > Set Up Seasons first.");
                return;
            }

            var list = new List<SeasonWeatherWeight>();
            foreach ((WeatherDefinition weather, float weight) in weights)
            {
                list.Add(new SeasonWeatherWeight { Weather = weather, Weight = weight });
            }

            definition.EditorSetWeatherWeights(list);
            EditorUtility.SetDirty(definition);
        }

        private static void SetUpScene(WeatherDefinition snow)
        {
            WeatherSystem weather = Object.FindAnyObjectByType<WeatherSystem>(FindObjectsInactive.Include);
            if (weather == null)
            {
                Debug.LogWarning("Set Up Snow: no WeatherSystem in the open scene - open WorldGenTest and run it again for the scene part.");
                return;
            }

            var so = new SerializedObject(weather);
            SerializedProperty list = so.FindProperty("_weathers");
            bool listed = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                listed |= list.GetArrayElementAtIndex(i).objectReferenceValue == snow;
            }

            if (!listed)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = snow;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (weather.GetComponent<SnowCover>() == null)
            {
                Undo.AddComponent<SnowCover>(weather.gameObject);
            }

            var cover = new SerializedObject(weather.GetComponent<SnowCover>());
            cover.FindProperty("_weather").objectReferenceValue = weather;
            cover.FindProperty("_clock").objectReferenceValue = Object.FindAnyObjectByType<NAV.World.TimeOfDay.WorldClock>(FindObjectsInactive.Include);
            cover.ApplyModifiedPropertiesWithoutUndo();

            WeatherEffects effects = Object.FindAnyObjectByType<WeatherEffects>(FindObjectsInactive.Include);
            if (effects != null)
            {
                var surfaces = effects.GetComponent<SnowSurfaces>();
                if (surfaces == null)
                {
                    surfaces = Undo.AddComponent<SnowSurfaces>(effects.gameObject);
                }

                var surfacesSo = new SerializedObject(surfaces);
                surfacesSo.FindProperty("_roofShader").objectReferenceValue = Shader.Find("Hidden/NAV/SnowRoofHeight");
                surfacesSo.ApplyModifiedPropertiesWithoutUndo();

                // The deep snow round the player and its tracks (2026-12-04).
                var volume = effects.GetComponent<SnowVolume>();
                if (volume == null)
                {
                    volume = Undo.AddComponent<SnowVolume>(effects.gameObject);
                }

                var volumeSo = new SerializedObject(volume);
                volumeSo.FindProperty("_snowMaterial").objectReferenceValue = SnowVolumeMaterial();
                volumeSo.FindProperty("_trailShader").objectReferenceValue = Shader.Find("Hidden/NAV/SnowTrail");
                volumeSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("Set Up Snow: no WeatherEffects in the scene - SnowSurfaces not added.");
            }

            EditorSceneManager.MarkSceneDirty(weather.gameObject.scene);
            EditorSceneManager.SaveScene(weather.gameObject.scene);
        }

        private static Material SnowVolumeMaterial()
        {
            const string path = "Assets/NAV/Materials/SnowVolume.mat";
            var material = Load<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("NAV/SnowVolume")) { name = "SnowVolume" };
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        private static void AddFeature(string path)
        {
            var data = Load<ScriptableRendererData>(path);
            if (data == null)
            {
                return;
            }

            SnowCoverFeature feature = null;
            foreach (ScriptableRendererFeature existing in data.rendererFeatures)
            {
                if (existing is SnowCoverFeature found)
                {
                    feature = found;
                }
            }

            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<SnowCoverFeature>();
                feature.name = "SnowCover";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
            }

            var so = new SerializedObject(feature);
            so.FindProperty("_shader").objectReferenceValue = Shader.Find("Hidden/NAV/SnowCover");
            so.FindProperty("_maskShader").objectReferenceValue = Shader.Find("Hidden/NAV/SnowMask");
            so.ApplyModifiedPropertiesWithoutUndo();

            // The renderer keeps a map of its features' local ids; let it rebuild.
            var map = new SerializedObject(data).FindProperty("m_RendererFeatureMap");
            if (map != null)
            {
                var dataSo = new SerializedObject(data);
                SerializedProperty ids = dataSo.FindProperty("m_RendererFeatureMap");
                ids.ClearArray();
                for (int i = 0; i < data.rendererFeatures.Count; i++)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out string _, out long localId);
                    ids.InsertArrayElementAtIndex(i);
                    ids.GetArrayElementAtIndex(i).longValue = localId;
                }

                dataSo.ApplyModifiedPropertiesWithoutUndo();
            }

            data.SetDirty();
            EditorUtility.SetDirty(data);
        }
    }
}
