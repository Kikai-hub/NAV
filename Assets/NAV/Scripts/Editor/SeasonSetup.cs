using System.Collections.Generic;
using System.IO;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// Seasons, stage 1b wave 1 (2026-12-04). "Set Up Seasons" creates the season data (four
    /// SeasonDefinitions + SeasonSettings in ScriptableObjects/Seasons; existing assets are kept,
    /// so tuned values survive a re-run) and puts a SeasonSystem next to the WorldClock of the open
    /// scene. The Play Mode items move the year forward for testing.
    /// </summary>
    internal static class SeasonSetup
    {
        private const string Folder = "Assets/NAV/ScriptableObjects/Seasons";

        [MenuItem("NAV/World/Set Up Seasons")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Set Up Seasons: stop Play Mode first.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }

            var seasons = new SeasonDefinition[4];
            // Pure mid-season looks; SeasonSystem blends them across the boundaries. Tints are
            // multipliers: white = the model's own colour (summer).
            seasons[0] = Definition("SpringSeason", Season.Spring, "Spring",
                new Color(0.82f, 1.05f, 0.72f), 0.85f, new Color(0.92f, 1.05f, 0.85f), 0f, new Color(1f, 1f, 0.98f));
            seasons[1] = Definition("SummerSeason", Season.Summer, "Summer",
                Color.white, 1f, Color.white, 0f, new Color(1f, 0.98f, 0.94f));
            seasons[2] = Definition("AutumnSeason", Season.Autumn, "Autumn",
                new Color(1.3f, 0.82f, 0.32f), 0.55f, new Color(1.12f, 0.95f, 0.62f), 0f, new Color(1.05f, 0.9f, 0.78f));
            seasons[3] = Definition("WinterSeason", Season.Winter, "Winter",
                new Color(0.72f, 0.68f, 0.6f), 0f, new Color(0.86f, 0.86f, 0.82f), 1f, new Color(0.88f, 0.94f, 1.05f));

            string settingsPath = $"{Folder}/SeasonSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<SeasonSettings>(settingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<SeasonSettings>();
                AssetDatabase.CreateAsset(settings, settingsPath);
            }

            settings.EditorSetSeasons(seasons);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();

            WorldClock clock = Object.FindAnyObjectByType<WorldClock>(FindObjectsInactive.Include);
            if (clock == null)
            {
                Debug.LogWarning("Set Up Seasons: data created; open WorldGenTest and run it again to add the SeasonSystem.");
                return;
            }

            var system = clock.GetComponent<SeasonSystem>();
            if (system == null)
            {
                system = Undo.AddComponent<SeasonSystem>(clock.gameObject);
            }

            var serialized = new SerializedObject(system);
            serialized.FindProperty("_clock").objectReferenceValue = clock;
            serialized.FindProperty("_settings").objectReferenceValue = settings;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(clock.gameObject.scene);
            EditorSceneManager.SaveScene(clock.gameObject.scene);
            Debug.Log($"Set Up Seasons: SeasonSystem on '{clock.name}' in {clock.gameObject.scene.name}, data in {Folder}.");
        }

        private static SeasonDefinition Definition(string file, Season season, string nameKey, Color foliage, float amount, Color grass, float snow, Color sun)
        {
            string path = $"{Folder}/{file}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<SeasonDefinition>(path);
            if (definition != null)
            {
                return definition;
            }

            definition = ScriptableObject.CreateInstance<SeasonDefinition>();
            definition.EditorSetDefaults(season, nameKey, foliage, amount, grass, snow, sun);
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        // Deciduous species: their crowns and impostors follow the seasons (_NAV_DECIDUOUS). Larch shares the
        // needle atlas with the cedar, so both stay evergreen; spruce, cedar and dead trees too.
        private static readonly string[] DeciduousPrefabs =
        {
            "Birch_A_WoodNode", "Birch_B_WoodNode", "Birch_C_WoodNode", "OldOak_WoodNode", "BogOak_WoodNode",
            "NSK_tree01_WoodNode", "NSK_tree02_WoodNode", "NSK_tree03_WoodNode", "NSK_tree04_WoodNode",
            "NSK_bush02_WoodNode", "NSK_bush03_WoodNode", "NSK_bush04_WoodNode", "NSK_bush05_WoodNode", "NSK_bush06_WoodNode",
            "NSK_bush02", "NSK_bush03", "NSK_bush04", "NSK_bush05", "NSK_bush06",
        };

        /// <summary>Marks the crown materials (NAV/TreeWind with leaves) and the impostor materials of the
        /// deciduous species - re-run after Set Up Tree Wind or a new impostor bake.</summary>
        [MenuItem("NAV/World/Set Up Season Foliage")]
        private static void SetUpFoliage()
        {
            var marked = new HashSet<Material>();
            foreach (string prefabName in DeciduousPrefabs)
            {
                foreach (string guid in AssetDatabase.FindAssets(prefabName + " t:Prefab", new[] { "Assets/NAV/Prefabs" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) != prefabName)
                    {
                        continue;
                    }

                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material == null || marked.Contains(material))
                            {
                                continue;
                            }

                            bool crown = material.shader.name == "NAV/TreeWind" && material.GetFloat("_NAVLeaves") > 0.5f;
                            bool impostor = material.shader.name == "NAV/Impostor";
                            if (crown || impostor)
                            {
                                material.SetFloat("_NAVDeciduous", 1f);
                                material.EnableKeyword("_NAV_DECIDUOUS");
                                EditorUtility.SetDirty(material);
                                marked.Add(material);
                            }
                        }
                    }
                }
            }

            int plants = SetUpSeasonalPlants();
            AssetDatabase.SaveAssets();
            Debug.Log($"Set Up Season Foliage: {marked.Count} materials of deciduous trees and bushes follow the seasons; {plants} ground plant prefabs too.");
        }

        // Ground plants that die back in winter (decor only, nothing to gather): the Silver_Cats kit's fern, dandelion,
        // plantain and boletus. They share the kit's Atlas (Lit) with stumps and the larch, so they get their own
        // NAV/TreeWind copy with _NAV_DECIDUOUS - yellowing and thinning in autumn, gone in winter, back in spring.
        // Re-importing the kit reverts the prefabs: run this again.
        private static readonly string[] SeasonalPlantPrefabs =
        {
            "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Fern.prefab",
            "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Dandelion_02.prefab",
            "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Plantain.prefab",
            "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Boletus_Edulis.prefab",
        };

        private const string SourceAtlas = "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Materials/Atlas.mat";
        private const string SeasonalAtlas = "Assets/NAV/Materials/Vegetation/Atlas_Seasonal.mat";

        private static int SetUpSeasonalPlants()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(SourceAtlas);
            Shader wind = Shader.Find("NAV/TreeWind");
            if (source == null || wind == null)
            {
                Debug.LogWarning("Set Up Season Foliage: the kit's Atlas material or NAV/TreeWind not found - plants skipped.");
                return 0;
            }

            var seasonal = AssetDatabase.LoadAssetAtPath<Material>(SeasonalAtlas);
            if (seasonal == null)
            {
                seasonal = new Material(source);
                AssetDatabase.CreateAsset(seasonal, SeasonalAtlas);
            }
            else
            {
                seasonal.CopyPropertiesFromMaterial(source);
            }

            seasonal.shader = wind;
            seasonal.name = "Atlas_Seasonal";
            seasonal.shaderKeywords = source.shaderKeywords;
            seasonal.renderQueue = source.renderQueue;
            seasonal.enableInstancing = true;
            seasonal.SetFloat("_NAVLeaves", 0f);
            seasonal.DisableKeyword("_NAV_LEAVES");
            seasonal.SetFloat("_NAVDeciduous", 1f);
            seasonal.EnableKeyword("_NAV_DECIDUOUS");
            // Alpha clip on: the shadow and depth passes only carry the uv (for the season's clip) with it.
            if (seasonal.GetFloat("_AlphaClip") < 0.5f)
            {
                seasonal.SetFloat("_AlphaClip", 1f);
                seasonal.SetFloat("_Cutoff", 0.05f);
            }

            seasonal.EnableKeyword("_ALPHATEST_ON");
            seasonal.SetOverrideTag("RenderType", "TransparentCutout");
            seasonal.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(seasonal);

            int changed = 0;
            foreach (string path in SeasonalPlantPrefabs)
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                bool dirty = false;
                foreach (Renderer renderer in contents.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (materials[i] == source)
                        {
                            materials[i] = seasonal;
                            dirty = true;
                        }
                    }

                    renderer.sharedMaterials = materials;
                }

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    changed++;
                }

                PrefabUtility.UnloadPrefabContents(contents);
            }

            return changed;
        }

        [MenuItem("NAV/World/Seasons/Skip To Next Season")]
        private static void SkipToNextSeason() => Running()?.SkipToNextSeason();

        [MenuItem("NAV/World/Seasons/Skip 1 Day")]
        private static void SkipDay() => Running()?.SkipDay();

        [MenuItem("NAV/World/Seasons/Skip To Next Season", true)]
        [MenuItem("NAV/World/Seasons/Skip 1 Day", true)]
        private static bool CanSkip() => EditorApplication.isPlaying && SeasonSystem.Instance != null;

        private static SeasonSystem Running() => SeasonSystem.Instance;
    }
}
