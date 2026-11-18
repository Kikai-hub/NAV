using System.Linq;
using NAV.Presentation.Lighting;
using NAV.World.Biomes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Apply Concept Look (2026-11-16): moves the demo's look towards the developer's
    /// concept art (a warm, hazy 08:00 forest edge over a misty river valley, lush undergrowth).
    /// Re-runnable; every value is set, not added to. What it does:
    ///  - the Valley Mist renderer feature on PC_Renderer, and its settings on the golden-hour profile
    ///    (so the mist comes with the morning and the dusk, see DayNightGrading's morning span);
    ///  - a softer day grade (less contrast) on NAV_Day;
    ///  - warmer, brighter morning ambient light in DefaultTimeOfDaySettings (softer shadows at 08:00);
    ///  - thicker morning haze on the open scene's AtmosphereFog and a 4.5 h morning golden look on its
    ///    DayNightGrading (WorldGenTest);
    ///  - denser grass, flowers and ferns in the forest, birch grove and plains, with dandelions and
    ///    plantain under the forest trees. (A grassy forest floor was tried and turned down: the floor stays
    ///    as it was.) Decor and grass are not saved and don't touch resource ids.
    /// </summary>
    public static class ConceptLookSetup
    {
        private const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string MistShaderPath = "Assets/NAV/Shaders/ValleyMist.shader";
        private const string ProfileFolder = "Assets/NAV/Settings/PostProcess/";
        private const string TimeSettingsPath = "Assets/NAV/ScriptableObjects/World/DefaultTimeOfDaySettings.asset";
        private const string BiomeFolder = "Assets/NAV/ScriptableObjects/Biomes/";
        private const string PlantFolder = "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/";

        [MenuItem("NAV/Visual/Apply Concept Look")]
        public static void Apply()
        {
            AddMistFeature();
            SetGoldenHourMist();
            SoftenDayGrade();
            WarmMorningAmbient();
            ThickenMorningHaze();
            LongerMorningGold();
            WarmMorningSky();
            MoonlitNight();
            DenserVegetation();
            AssetDatabase.SaveAssets();
            Debug.Log("ConceptLookSetup: done. Save the scene if the haze changed (WorldGenTest).");
        }

        private static void AddMistFeature()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data == null)
            {
                Debug.LogError($"ConceptLookSetup: no renderer at {RendererPath}.");
                return;
            }

            ValleyMistFeature feature = data.rendererFeatures.OfType<ValleyMistFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<ValleyMistFeature>();
                feature.name = "ValleyMist";
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

                var serialized = new SerializedObject(data);
                SerializedProperty list = serialized.FindProperty("m_RendererFeatures");
                SerializedProperty map = serialized.FindProperty("m_RendererFeatureMap");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            // Referenced so the hidden shader is in builds (Shader.Find alone would strip it).
            var featureObject = new SerializedObject(feature);
            featureObject.FindProperty("_shader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>(MistShaderPath);
            featureObject.ApplyModifiedPropertiesWithoutUndo();
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(data);
        }

        private static void SetGoldenHourMist()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfileFolder + "NAV_GoldenHour.asset");
            if (!profile.TryGet(out ValleyMistVolume mist))
            {
                mist = profile.Add<ValleyMistVolume>();
                mist.name = nameof(ValleyMistVolume);
                AssetDatabase.AddObjectToAsset(mist, profile);
            }

            mist.intensity.Override(1f);
            mist.density.Override(0.025f);
            mist.baseHeight.Override(0f);
            mist.falloff.Override(14f);
            mist.startDistance.Override(30f);
            mist.maxOpacity.Override(0.8f);
            mist.tint.Override(new Color(1f, 0.97f, 0.92f));
            EditorUtility.SetDirty(mist);
            EditorUtility.SetDirty(profile);
        }

        private static void SoftenDayGrade()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfileFolder + "NAV_Day.asset");
            if (profile.TryGet(out ColorAdjustments adjustments))
            {
                adjustments.contrast.Override(7f);
                adjustments.saturation.Override(-6f);
                EditorUtility.SetDirty(adjustments);
            }

            EditorUtility.SetDirty(profile);
        }

        /// <summary>The cool full-day ambient now starts at ~10:00 (was ~08:40), and the sunrise key
        /// is a little brighter - 08:00 shadows read warm and open instead of near black.</summary>
        private static void WarmMorningAmbient()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(TimeSettingsPath);
            var serialized = new SerializedObject(settings);
            SetKeys(serialized.FindProperty("_ambientSky"), new Color(0.64f, 0.54f, 0.5f), new Color(0.6f, 0.68f, 0.8f));
            SetKeys(serialized.FindProperty("_ambientEquator"), new Color(0.58f, 0.46f, 0.36f), new Color(0.45f, 0.47f, 0.48f));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        /// <summary>Morning keys: 0.27 (06:30) = sunrise colour, 0.42 (10:05) = full day; evening untouched.</summary>
        private static void SetKeys(SerializedProperty gradientProperty, Color sunrise, Color day)
        {
            Gradient gradient = gradientProperty.gradientValue;
            GradientColorKey[] keys = gradient.colorKeys;
            for (int i = 0; i < keys.Length; i++)
            {
                if (Mathf.Abs(keys[i].time - 0.27f) < 0.02f)
                {
                    keys[i].color = sunrise;
                }
                else if (keys[i].time > 0.3f && keys[i].time < 0.45f)
                {
                    keys[i].time = 0.42f;
                    keys[i].color = day;
                }
            }

            gradient.SetKeys(keys, gradient.alphaKeys);
            gradientProperty.gradientValue = gradient;
        }

        private static void ThickenMorningHaze()
        {
            AtmosphereFog fog = Object.FindAnyObjectByType<AtmosphereFog>(FindObjectsInactive.Include);
            if (fog == null)
            {
                Debug.LogWarning("ConceptLookSetup: no AtmosphereFog in the open scene - open WorldGenTest for the morning haze.");
                return;
            }

            var serialized = new SerializedObject(fog);
            serialized.FindProperty("_morningHazeDensity").floatValue = 0.01f;
            serialized.FindProperty("_morningHazeHours").floatValue = 4.5f;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(fog.gameObject.scene);
        }

        /// <summary>DayNightGrading: the golden-hour look fades over 4.5 h after sunrise (weight ~0.58 at 08:00).</summary>
        private static void LongerMorningGold()
        {
            DayNightGrading grading = Object.FindAnyObjectByType<DayNightGrading>(FindObjectsInactive.Include);
            if (grading == null)
            {
                Debug.LogWarning("ConceptLookSetup: no DayNightGrading in the open scene.");
                return;
            }

            var serialized = new SerializedObject(grading);
            serialized.FindProperty("_morningGoldenSpan").floatValue = 4.5f;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(grading.gameObject.scene);
        }

        /// <summary>2026-11-18 (report V6): at 08:00 the sky was already the saturated blue noon sky,
        /// the concept's is pale and warm. The painted Sunrise sky now gives way to the Day sky over
        /// 6:00-10:00 (SkyboxSet._morningExtraHours), and the sky tint keeps a warm, pale key at 08:00
        /// and turns neutral only at 10:30 (it was neutral from ~08:40).</summary>
        private static void WarmMorningSky()
        {
            var sky = AssetDatabase.LoadAssetAtPath<SkyboxSet>("Assets/NAV/ScriptableObjects/World/FS003SkyboxSet.asset");
            if (sky != null)
            {
                var skySo = new SerializedObject(sky);
                skySo.FindProperty("_morningExtraHours").floatValue = 2.5f;
                skySo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError("ConceptLookSetup: FS003SkyboxSet not found - the morning sky was not changed.");
            }

            var time = AssetDatabase.LoadAssetAtPath<ScriptableObject>(TimeSettingsPath);
            if (time == null)
            {
                return;
            }

            var timeSo = new SerializedObject(time);
            SerializedProperty tint = timeSo.FindProperty("_skyTint");
            if (tint == null)
            {
                Debug.LogError("ConceptLookSetup: TimeOfDaySettings has no _skyTint.");
                return;
            }

            Color night = new(0.3f, 0.36f, 0.6f);
            var gradient = new Gradient();
            gradient.SetKeys(new[]
            {
                new GradientColorKey(night, 0f),
                new GradientColorKey(night, 5.04f / 24f),
                new GradientColorKey(new Color(0.75f, 0.55f, 0.5f), 6.48f / 24f),
                new GradientColorKey(new Color(0.66f, 0.57f, 0.48f), 8f / 24f),   // pale warm morning
                new GradientColorKey(new Color(0.5f, 0.5f, 0.5f), 10.5f / 24f),    // neutral day
                new GradientColorKey(new Color(0.5f, 0.5f, 0.5f), 18f / 24f),
                new GradientColorKey(new Color(0.8f, 0.5f, 0.4f), 19.92f / 24f),
                new GradientColorKey(night, 21.12f / 24f),
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            tint.gradientValue = gradient;
            timeSo.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>2026-11-18 (report V11): the night was a flat blue - the moon (the same directional
        /// light) a little brighter and more silver, so it casts readable shadows and edges.</summary>
        private static void MoonlitNight()
        {
            var time = AssetDatabase.LoadAssetAtPath<ScriptableObject>(TimeSettingsPath);
            if (time == null)
            {
                return;
            }

            var so = new SerializedObject(time);
            so.FindProperty("_moonIntensity").floatValue = 0.42f;
            so.FindProperty("_moonColor").colorValue = new Color(0.62f, 0.7f, 0.95f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DenserVegetation()
        {
            SetDensities("ForestBiome", 1f, 0.07f);
            SetDensities("BirchGroveBiome", 0.9f, 0.18f);
            SetDensities("PlainsBiome", 0.8f, 0.1f);

            var forest = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(BiomeFolder + "ForestBiome.asset");
            var serialized = new SerializedObject(forest);
            SerializedProperty decor = serialized.FindProperty("_decorSpawns");
            SetDecor(decor, "Fern", 0.6f, 4f, null);
            SetDecor(decor, "Dandelion_02", 0.08f, 9f, new Vector2(0.8f, 1.2f));
            SetDecor(decor, "Plantain", 0.06f, 10f, new Vector2(0.8f, 1.2f));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(forest);
        }

        private static void SetDensities(string biomeName, float grass, float flowers)
        {
            var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(BiomeFolder + biomeName + ".asset");
            var serialized = new SerializedObject(biome);
            serialized.FindProperty("_grassDensity").floatValue = grass;
            serialized.FindProperty("_flowerDensity").floatValue = flowers;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(biome);
        }

        /// <summary>Sets an existing decor entry (by prefab name) or appends one at the end - appended
        /// entries take new decor seeds and leave the existing ones' scatter as it was.</summary>
        private static void SetDecor(SerializedProperty list, string prefabName, float density, float spacing, Vector2? scale)
        {
            SerializedProperty entry = null;
            for (int i = 0; i < list.arraySize; i++)
            {
                Object prefab = list.GetArrayElementAtIndex(i).FindPropertyRelative("_prefab").objectReferenceValue;
                if (prefab != null && prefab.name == prefabName)
                {
                    entry = list.GetArrayElementAtIndex(i);
                    break;
                }
            }

            if (entry == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlantFolder + prefabName + ".prefab");
                if (prefab == null)
                {
                    Debug.LogError($"ConceptLookSetup: no prefab {PlantFolder}{prefabName}.prefab.");
                    return;
                }

                list.arraySize++;
                entry = list.GetArrayElementAtIndex(list.arraySize - 1);
                entry.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
                entry.FindPropertyRelative("_keepColliders").boolValue = false;
            }

            entry.FindPropertyRelative("_density").floatValue = density;
            entry.FindPropertyRelative("_minSpacing").floatValue = spacing;
            if (scale.HasValue)
            {
                entry.FindPropertyRelative("_scale").vector2Value = scale.Value;
            }
        }
    }
}
