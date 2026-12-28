using NAV.Gameplay.Items;
using NAV.World.Biomes;
using NAV.World.Generation.Undergrowth;
using NAV.World.Plants;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > World > Set Up Dying Plants (developer, 2026-12-28: "in autumn all the plants die, gone until spring"): marks what
    /// disappears from autumn to spring - every herb, berry and mushroom one can pick, the scenery flowers and toadstools of the
    /// biomes, the ferns, herbs and heather of the undergrowth. The field flowers (terrain details) go by themselves
    /// (SnowSurfaces). Trees and bushes only lose their leaves. The scenery boletus is taken out: it looked like the one that can
    /// be picked. Safe to run again.
    /// </summary>
    internal static class DyingPlantsSetup
    {
        private const string Items = "Assets/NAV/ScriptableObjects/Items/";
        private static readonly string[] Pickups = { "Plantain", "StJohnsWort", "Chamomile", "Yarrow", "WildRosemary", "WildStrawberry", "Mushroom" };
        private static readonly string[] Scenery = { "Dandelion_02", "Plantain", "UNS_Mushroom_Patch", "Fern" };
        private const string SceneryBoletus = "Boletus_Edulis";

        internal static bool Dies(UndergrowthLayer layer) => layer.Name is "Ferns" or "Herbs" or "Heather";

        internal static void Mark(GameObject plant)
        {
            if (!plant.TryGetComponent(out SeasonalPlant _))
            {
                plant.AddComponent<SeasonalPlant>();
            }
        }

        [MenuItem("NAV/World/Set Up Dying Plants")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("DyingPlantsSetup: exit Play Mode first.");
                return;
            }

            int pickups = 0;
            foreach (string id in Pickups)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + id + ".asset");
                if (item == null || item.WorldPrefab == null)
                {
                    Debug.LogError($"DyingPlantsSetup: {id} or its world prefab not found.");
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(item.WorldPrefab);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Mark(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    pickups++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            int scenery = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BiomeDefinition", new[] { "Assets/NAV/ScriptableObjects/Biomes" }))
            {
                var biome = new SerializedObject(AssetDatabase.LoadAssetAtPath<BiomeDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
                SerializedProperty list = biome.FindProperty("_decorSpawns");
                for (int i = 0; i < list.arraySize; i++)
                {
                    SerializedProperty entry = list.GetArrayElementAtIndex(i);
                    Object prefab = entry.FindPropertyRelative("_prefab").objectReferenceValue;
                    if (prefab == null)
                    {
                        continue;
                    }

                    if (prefab.name == SceneryBoletus)
                    {
                        entry.FindPropertyRelative("_density").floatValue = 0f; // its place in the list stays: the others are laid out by it
                    }
                    else if (System.Array.IndexOf(Scenery, prefab.name) >= 0)
                    {
                        entry.FindPropertyRelative("_diesInAutumn").boolValue = true;
                        scenery++;
                    }
                }

                biome.ApplyModifiedPropertiesWithoutUndo();
            }

            int layers = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:UndergrowthProfile", new[] { "Assets/NAV" }))
            {
                var profile = AssetDatabase.LoadAssetAtPath<UndergrowthProfile>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (UndergrowthLayer layer in profile.Layers)
                {
                    layer.DiesInAutumn = Dies(layer);
                    layers += layer.DiesInAutumn ? 1 : 0;
                }

                EditorUtility.SetDirty(profile);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"DyingPlantsSetup: {pickups} pickups, {scenery} scenery entries, {layers} undergrowth layers die in autumn.");
        }
    }
}
