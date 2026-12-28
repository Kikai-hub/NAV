using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using NAV.World.Biomes;
using NAV.World.Generation.Hybrid;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > World > Put Ruins And Shrines Near The Start (2026-12-28, developer: "very far from the player and rarely met").
    /// Adds four kinds of places after all others: ruins and shrines within about 1.3 km of the world's centre and in the ring
    /// beyond it to 3.3 km. They are Late, so in worlds with saves nothing that stood there moves and the trees keep their ids.
    /// Re-runnable. "Check Places Near The Start" logs how far the first ones are in 30 worlds.
    /// </summary>
    internal static class PlacesNearStartSetup
    {
        private const string SettingsPath = "Assets/NAV/ScriptableObjects/World/HybridWorldSettings.asset";
        private const string PrefabFolder = "Assets/NAV/Prefabs/World/Poi/";
        private const string BiomeFolder = "Assets/NAV/ScriptableObjects/Biomes/";
        private const int WorldsToCheck = 30;

        [MenuItem("NAV/World/Put Ruins And Shrines Near The Start")]
        private static void Setup()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HybridWorldSettings>(SettingsPath);
            PoiDefinition ruins = settings != null ? settings.PointsOfInterest.FirstOrDefault(p => p != null && p.Id == "Ruins") : null;
            if (ruins == null)
            {
                Debug.LogError($"PlacesNearStartSetup: no world settings with ruins at {SettingsPath}.");
                return;
            }

            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(ruins)).Replace('\\', '/') + "/";
            string[] tame = { "Plains", "BirchGrove", "Forest" };
            string[] woods = { "Plains", "BirchGrove", "Forest", "DenseForest" };
            var kinds = new[]
            {
                Kind(folder, "RuinsNear", "Ruins", "Poi_Ruins", 7, -20, woods, new Vector2(0.012f, 0.085f), 200f, 350f, 12f, 7f, 1.1f),
                Kind(folder, "ShrineNear", "Shrine", "Poi_Shrine", 3, -21, tame, new Vector2(0.01f, 0.075f), 200f, 600f, 10f, 5f, 0.8f),
                Kind(folder, "RuinsMid", "Ruins", "Poi_Ruins", 16, -22, woods, new Vector2(0.085f, 0.22f), 300f, 650f, 12f, 7f, 1.1f),
                Kind(folder, "ShrineMid", "Shrine", "Poi_Shrine", 6, -23, tame, new Vector2(0.075f, 0.22f), 300f, 900f, 10f, 5f, 0.8f),
            };

            var serialized = new SerializedObject(settings);
            SerializedProperty list = serialized.FindProperty("_pointsOfInterest");
            foreach (PoiDefinition kind in kinds)
            {
                if (settings.PointsOfInterest.Contains(kind))
                {
                    continue;
                }

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = kind;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"PlacesNearStartSetup: {string.Join(", ", kinds.Select(k => $"{k.Id} x{k.Count}"))} in {SettingsPath}.");
        }

        private static PoiDefinition Kind(string folder, string id, string displayName, string prefab, int count, int priority, string[] biomes,
            Vector2 radial, float exclusion, float sameKind, float clear, float flatRadius, float maxDifference)
        {
            string path = $"{folder}Poi_{id}.asset";
            var poi = AssetDatabase.LoadAssetAtPath<PoiDefinition>(path);
            if (poi == null)
            {
                poi = ScriptableObject.CreateInstance<PoiDefinition>();
                AssetDatabase.CreateAsset(poi, path);
            }

            List<BiomeDefinition> allowed = biomes.Select(b => AssetDatabase.LoadAssetAtPath<BiomeDefinition>($"{BiomeFolder}{b}Biome.asset")).ToList();
            if (allowed.Contains(null))
            {
                Debug.LogError($"PlacesNearStartSetup: a biome of {id} was not found in {BiomeFolder}.");
            }

            poi.EditorConfigure(id, displayName, new Color(0.85f, 0.45f, 0.95f), count, priority, allowed, true, new Vector2(1f, 10000f), radial, exclusion, sameKind);
            var serialized = new SerializedObject(poi);
            serialized.FindProperty("_prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + prefab + ".prefab");
            serialized.FindProperty("_clearRadius").floatValue = clear;
            serialized.FindProperty("_flatRadius").floatValue = flatRadius;
            serialized.FindProperty("_maxHeightDifference").floatValue = maxDifference;
            serialized.FindProperty("_late").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(poi);
            return poi;
        }

        [MenuItem("NAV/World/Check Places Near The Start")]
        private static void Check()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HybridWorldSettings>(SettingsPath);
            var report = new StringBuilder();
            foreach ((string title, bool withNew) in new[] { ("without the new ones", false), ("with them", true) })
            {
                foreach (string kind in new[] { "Ruins", "Shrine" })
                {
                    var nearest = new List<float>();
                    var inKilometre = new List<int>();
                    int short0 = 0;
                    for (int seed = 1; seed <= WorldsToCheck; seed++)
                    {
                        var placer = new PoiPlacer(new HybridWorldShape(settings, seed), seed);
                        List<PoiPlacement> all = placer.PlaceAll(settings.PointsOfInterest.Where(p => p != null && (withNew || !p.Late)).ToList(), settings.PoiAttemptsPerPoint);
                        short0 += placer.Shortfalls.Where(s => s.Key.Id.StartsWith(kind)).Sum(s => s.Value);
                        List<float> away = all.Where(p => p.Definition.Id.StartsWith(kind)).Select(p => new Vector2(p.Position.x, p.Position.z).magnitude).OrderBy(d => d).ToList();
                        nearest.Add(away.Count > 0 ? away[0] : float.PositiveInfinity);
                        inKilometre.Add(away.Count(d => d <= 1300f));
                    }

                    nearest.Sort();
                    report.AppendLine($"{kind} {title}: nearest to the centre median {nearest[nearest.Count / 2]:0} m, best {nearest[0]:0}, worst {nearest[nearest.Count - 1]:0}; within 1.3 km {inKilometre.Average():0.0} on average, at least {inKilometre.Min()}; not placed {short0}");
                }
            }

            // Nothing placed before may have moved.
            int moved = 0, compared = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var shape = new HybridWorldShape(settings, seed);
                List<PoiPlacement> before = new PoiPlacer(shape, seed).PlaceAll(settings.PointsOfInterest.Where(p => p != null && !p.Late).ToList(), settings.PoiAttemptsPerPoint);
                List<PoiPlacement> after = new PoiPlacer(shape, seed).PlaceAll(settings.PointsOfInterest, settings.PoiAttemptsPerPoint).Where(p => !p.Definition.Late).ToList();
                compared += before.Count;
                moved += before.Count != after.Count ? before.Count : before.Where((p, i) => p.Position != after[i].Position || p.Definition != after[i].Definition).Count();
            }

            report.AppendLine($"places that stood before: {compared} compared, {moved} moved");
            System.IO.File.WriteAllText("Temp/PlacesNearStart.txt", report.ToString());
            Debug.Log(report.ToString());
        }
    }
}
