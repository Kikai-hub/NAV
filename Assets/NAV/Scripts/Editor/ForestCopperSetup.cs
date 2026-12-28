using NAV.World.Biomes;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > World > Put Copper On Forest Hills (2026-12-28, the developer's decision): copper grew only in the dense forest, 5-6 km
    /// from the start, over 20 minutes of running for a demo. Now a vein about every 2 ha of forest higher than 15 m above the
    /// water; the dense forest keeps some ten times more. A late entry of its own round: no saved id moves. Run again to
    /// change the numbers.
    /// </summary>
    internal static class ForestCopperSetup
    {
        private const float Spacing = 40f;
        private const float Density = 0.11f;
        private const float LowestAboveWater = 15f;

        [MenuItem("NAV/World/Put Copper On Forest Hills")]
        private static void Build()
        {
            var copper = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/NAV/Prefabs/World/CopperOre_Rock.prefab");
            var forest = AssetDatabase.LoadAssetAtPath<BiomeDefinition>("Assets/NAV/ScriptableObjects/Biomes/ForestBiome.asset");
            if (copper == null || forest == null)
            {
                Debug.LogError($"{nameof(ForestCopperSetup)}: the copper rock or the forest biome is missing.");
                return;
            }

            var biome = new SerializedObject(forest);
            SerializedProperty spawns = biome.FindProperty("_resourceSpawns");
            int at = 0;
            while (at < spawns.arraySize && spawns.GetArrayElementAtIndex(at).FindPropertyRelative("_prefab").objectReferenceValue != copper)
            {
                at++;
            }

            if (at == spawns.arraySize)
            {
                spawns.InsertArrayElementAtIndex(at); // always last: an entry's place in the list is part of its hash
            }

            SerializedProperty entry = spawns.GetArrayElementAtIndex(at);
            entry.FindPropertyRelative("_prefab").objectReferenceValue = copper;
            entry.FindPropertyRelative("_pattern").enumValueIndex = (int)SpawnPattern.Anywhere;
            entry.FindPropertyRelative("_density").floatValue = Density;
            entry.FindPropertyRelative("_minSpacing").floatValue = Spacing;
            entry.FindPropertyRelative("_scale").vector2Value = new Vector2(0.9f, 1.4f);
            entry.FindPropertyRelative("_heightAboveWater").vector2Value = new Vector2(LowestAboveWater, 1000f);
            entry.FindPropertyRelative("_clearance").floatValue = 2.5f;
            entry.FindPropertyRelative("_late").boolValue = true;
            entry.FindPropertyRelative("_lateRound").intValue = 1;
            biome.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"{nameof(ForestCopperSetup)}: entry {at} of the forest.", forest);
        }
    }
}
