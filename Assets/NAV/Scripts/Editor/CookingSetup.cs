using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Environment;
using NAV.Gameplay.Items;
using NAV.Gameplay.Survival;
using NAV.Presentation.Audio;
using NAV.Presentation.Building;
using NAV.World.Biomes;
using NAV.World.Plants;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Cooking > Set Up Cooking (COOKING_PLAN_v0.1.md, stages 1-3): patches of wild strawberries and
    /// boletus mushrooms (the forests, rarely the plains) that grow back like the herbs; the Cauldron - a crafting station on a
    /// tripod that works only over a campfire; three stews and a strawberry drink. Models are made of primitives for
    /// now. The demo has the plants but not the cauldron (DemoSetup). The meats are MeatSetup. The new plants are late entries of round 2: no saved id moves. Run it with WorldGenTest open, then
    /// NAV > Demo > Build Demo Config and NAV > Localization > Collect Strings. Safe to run again.
    /// </summary>
    internal static class CookingSetup
    {
        private const string Items = "Assets/NAV/ScriptableObjects/Items/";
        private const string StationPath = "Assets/NAV/ScriptableObjects/Workbenches/Cauldron.asset";
        private const string ForgePath = "Assets/NAV/ScriptableObjects/Workbenches/Forge.asset";
        private const string CampfirePath = "Assets/NAV/Prefabs/Build/Campfire.prefab";
        private const string SmokePath = "Assets/NAV/Prefabs/VFX/StationSmoke.prefab";
        private const string BubblingPath = "Assets/Nature - Essentials/Ambiance_Stream_Calm_Loop_Stereo.wav";
        private const string ItemDatabasePath = "Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset";
        private const string PieceDatabasePath = "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset";
        private const int LateRound = 2;
        // Metres between the places where a patch may grow; the densities are the share of them that have one.
        private const float ForestSpacing = 26f;
        private const float PlainsSpacing = 40f;

        [MenuItem("NAV/Cooking/Set Up Cooking")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("CookingSetup: exit Play Mode first.");
                return;
            }

            var crafting = Object.FindAnyObjectByType<PlayerCrafting>(FindObjectsInactive.Include);
            var building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            var regrowth = Object.FindAnyObjectByType<PlantRegrowth>(FindObjectsInactive.Include);
            var forge = AssetDatabase.LoadAssetAtPath<WorkbenchDefinition>(ForgePath);
            if (crafting == null || building == null || regrowth == null || forge == null)
            {
                Debug.LogError("CookingSetup: open WorldGenTest (it needs PlayerCrafting, PlayerBuilding and PlantRegrowth) and check the Forge definition.");
                return;
            }

            var database = new SerializedObject(AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath));

            // ---- K1: what is gathered ----
            ItemDefinition strawberry = Strawberry(database);
            ItemDefinition mushroom = Mushroom(database);
            // Patches of 3-4 (developer, 2026-12-28): both mostly in the forests, on the plains only now and then.
            Grow("ForestBiome", mushroom, 0.22f, ForestSpacing);
            Grow("ForestBiome", strawberry, 0.2f, ForestSpacing);
            Grow("DenseForestBiome", mushroom, 0.26f, ForestSpacing);
            Grow("DenseForestBiome", strawberry, 0.12f, ForestSpacing);
            Grow("BirchGroveBiome", strawberry, 0.12f, ForestSpacing);
            Grow("BirchGroveBiome", mushroom, 0.12f, ForestSpacing);
            Grow("PlainsBiome", strawberry, 0.06f, PlainsSpacing);
            Grow("PlainsBiome", mushroom, 0.03f, PlainsSpacing);
            regrowth.EditorAddItems(new[] { strawberry, mushroom }, HerbsSetup.RegrowDays);
            EditorUtility.SetDirty(regrowth);

            // ---- K2: the cauldron ----
            WorkbenchDefinition cauldron = Station();
            OpenCampfire();
            BuildingPieceDefinition piece = OakSetup.Piece("Cauldron", "Cauldron", new[] { (Item("CopperBar"), 4), (Item("Wood"), 4) }, forge, 1,
                BuildCauldron, root => Equip(root, cauldron));
            var pieceSerialized = new SerializedObject(piece);
            pieceSerialized.FindProperty("_standsOverFire").boolValue = true;
            pieceSerialized.ApplyModifiedPropertiesWithoutUndo();
            CreatureLootSetup.AddToList(new SerializedObject(AssetDatabase.LoadAssetAtPath<BuildingPieceDatabase>(PieceDatabasePath)), "_pieces", piece);
            CreatureLootSetup.AddToList(new SerializedObject(building), "_knownPieces", piece);

            // ---- K3: the dishes ----
            ItemDefinition hunter = Dish("HunterStew", "Hunter's Stew", "Meat and mushrooms simmered with yarrow. Food for a hard fight.",
                new Color(0.42f, 0.2f, 0.09f), true, database, 42f, 18f, 3f, 20f);
            ItemDefinition mushroomStew = Dish("MushroomStew", "Mushroom Stew", "A thick mushroom broth. Good for a long day's work.",
                new Color(0.62f, 0.47f, 0.27f), true, database, 20f, 35f, 2f, 20f);
            ItemDefinition drink = Dish("StrawberryVzvar", "Strawberry Vzvar", "Wild strawberries and chamomile, brewed hot and sweet. The road feels shorter.",
                new Color(0.75f, 0.1f, 0.12f), false, database, 8f, 42f, 1f, 15f);
            ItemDefinition shellfish = Dish("ShellfishStew", "Shellfish Stew", "Shellfish and a mushroom in their own broth. Strength for rowing and diving.",
                new Color(0.72f, 0.62f, 0.42f), true, database, 25f, 50f, 2f, 20f);
            var known = new SerializedObject(crafting);
            foreach (RecipeDefinition recipe in new[]
            {
                HerbsSetup.Recipe("HunterStewRecipe", hunter, 1, cauldron, (Item("RawMeat"), 2), (mushroom, 2), (Item("Yarrow"), 1)),
                HerbsSetup.Recipe("MushroomStewRecipe", mushroomStew, 1, cauldron, (mushroom, 4), (Item("Plantain"), 1)),
                HerbsSetup.Recipe("StrawberryVzvarRecipe", drink, 1, cauldron, (strawberry, 4), (Item("Chamomile"), 1)),
                HerbsSetup.Recipe("ShellfishStewRecipe", shellfish, 1, cauldron, (Item("Shellfish"), 3), (mushroom, 1)),
            })
            {
                CreatureLootSetup.AddToList(known, "_knownRecipes", recipe);
            }

            EditorSceneManager.MarkSceneDirty(crafting.gameObject.scene);
            EditorSceneManager.SaveScene(crafting.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CookingSetup: wild strawberries, mushrooms, the Cauldron and four dishes. Now run Build Demo Config and Collect Strings.");
        }

        private static ItemDefinition Item(string id)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Items}{id}.asset");
            if (item == null)
            {
                Debug.LogError($"CookingSetup: {Items}{id}.asset not found.");
            }

            return item;
        }

        // ---- What is gathered ----

        private static ItemDefinition Strawberry(SerializedObject database)
        {
            Material leaf = OakSetup.Mat("Herb_Leaf_material", new Color(0.27f, 0.45f, 0.2f), 0.15f);
            Material white = OakSetup.Mat("Herb_White_material", new Color(0.95f, 0.94f, 0.9f), 0.1f);
            Material red = OakSetup.Mat("Berry_Red_material", new Color(0.8f, 0.08f, 0.08f), 0.45f);
            ItemDefinition berry = HerbsSetup.Herb("WildStrawberry", "Wild Strawberries",
                "Small sweet berries from a sunny glade (земляника). Eaten as they are, or brewed.", database, root =>
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float yaw = i * 137.5f;
                        Vector3 at = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (0.05f + 0.018f * i);
                        for (int k = -1; k <= 1; k++)
                        {
                            Quaternion turn = Quaternion.Euler(0f, yaw + k * 65f, 0f);
                            CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Leaf", leaf, at + turn * new Vector3(0f, 0.09f + (i % 3) * 0.015f, 0.04f),
                                new Vector3(12f, yaw + k * 65f, 0f), new Vector3(0.055f, 0.01f, 0.085f));
                        }

                        Vector3 side = Quaternion.Euler(0f, yaw + 180f, 0f) * Vector3.forward * 0.035f;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, i % 4 == 3 ? "Flower" : "Berry", i % 4 == 3 ? white : red,
                            at + side + Vector3.up * (0.105f + (i % 2) * 0.02f), Vector3.zero, i % 4 == 3 ? new Vector3(0.045f, 0.012f, 0.045f) : new Vector3(0.038f, 0.048f, 0.038f));
                    }
                });
            Edible(berry, HerbsSetup.Food("WildStrawberryFood", 5f, 10f, 0.3f, 300f));
            return berry;
        }

        /// <summary>A boletus, brown-capped: the red toadstools of the forest are scenery and can't be picked.</summary>
        private static ItemDefinition Mushroom(SerializedObject database)
        {
            Material cap = OakSetup.Mat("Mushroom_Cap_material", new Color(0.42f, 0.23f, 0.1f), 0.3f);
            Material under = OakSetup.Mat("Mushroom_Under_material", new Color(0.82f, 0.74f, 0.5f), 0.05f);
            Material stem = OakSetup.Mat("Mushroom_Stem_material", new Color(0.88f, 0.82f, 0.7f), 0.05f);
            ItemDefinition mushroom = HerbsSetup.Herb("Mushroom", "Boletus",
                "A firm brown-capped mushroom (боровик). Not to be mistaken for the red toadstools.", database, root =>
                {
                    foreach ((Vector3 at, float size, float lean) in new[] { (Vector3.zero, 1f, 4f), (new Vector3(0.13f, 0f, 0.05f), 0.68f, -9f), (new Vector3(-0.05f, 0f, 0.13f), 0.5f, 8f) })
                    {
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Stem", stem, at + Vector3.up * 0.07f * size, new Vector3(lean, 0f, 0f), new Vector3(0.095f, 0.2f, 0.095f) * size);
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Under", under, at + Vector3.up * 0.15f * size, new Vector3(lean, 0f, 0f), new Vector3(0.17f, 0.008f, 0.17f) * size);
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Cap", cap, at + Vector3.up * 0.17f * size, new Vector3(lean, 0f, 0f), new Vector3(0.2f, 0.1f, 0.2f) * size);
                    }
                });
            Edible(mushroom, HerbsSetup.Food("MushroomFood", 8f, 8f, 0.5f, 300f));
            return mushroom;
        }

        internal static void Edible(ItemDefinition item, FoodDefinition food)
        {
            var serialized = new SerializedObject(item);
            serialized.FindProperty("_category").enumValueIndex = (int)ItemCategory.Food;
            serialized.FindProperty("_food").objectReferenceValue = food;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }

        /// <summary>A late entry of its own round at the end of the biome's list: neither its place nor its nodes move
        /// anything that was there before (saved ids, WorldGenerator.PlaceNodes).</summary>
        private static void Grow(string biomeName, ItemDefinition item, float density, float spacing)
        {
            var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>($"Assets/NAV/ScriptableObjects/Biomes/{biomeName}.asset");
            var serialized = new SerializedObject(biome);
            SerializedProperty list = serialized.FindProperty("_resourceSpawns");
            int at = 0;
            while (at < list.arraySize && list.GetArrayElementAtIndex(at).FindPropertyRelative("_prefab").objectReferenceValue != item.WorldPrefab)
            {
                at++;
            }

            if (at == list.arraySize)
            {
                list.arraySize++;
            }

            SerializedProperty entry = list.GetArrayElementAtIndex(at);
            entry.FindPropertyRelative("_prefab").objectReferenceValue = item.WorldPrefab;
            entry.FindPropertyRelative("_pattern").enumValueIndex = (int)SpawnPattern.Anywhere;
            entry.FindPropertyRelative("_density").floatValue = density;
            entry.FindPropertyRelative("_minSpacing").floatValue = spacing;
            entry.FindPropertyRelative("_scale").vector2Value = new Vector2(1.35f, 1.75f); // larger than life: they hide in the grass
            entry.FindPropertyRelative("_heightAboveWater").vector2Value = new Vector2(0.5f, 400f);
            entry.FindPropertyRelative("_groupSize").vector2IntValue = new Vector2Int(3, 4);
            entry.FindPropertyRelative("_groupRadius").floatValue = 1.6f;
            entry.FindPropertyRelative("_clearance").floatValue = 0f;
            entry.FindPropertyRelative("_late").boolValue = true;
            entry.FindPropertyRelative("_lateRound").intValue = LateRound;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(biome);
        }

        // ---- The cauldron ----

        private static WorkbenchDefinition Station()
        {
            var station = AssetDatabase.LoadAssetAtPath<WorkbenchDefinition>(StationPath);
            if (station == null)
            {
                station = ScriptableObject.CreateInstance<WorkbenchDefinition>();
                AssetDatabase.CreateAsset(station, StationPath);
            }

            var serialized = new SerializedObject(station);
            serialized.FindProperty("_displayName").stringValue = "Cauldron";
            serialized.FindProperty("_tier").intValue = 1;
            serialized.FindProperty("_range").floatValue = 3.5f;
            serialized.FindProperty("_requiresRoof").boolValue = false;
            serialized.FindProperty("_requiresFire").boolValue = true;
            serialized.FindProperty("_givesBuildArea").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(station);
            return station;
        }

        private static void OpenCampfire()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CampfirePath);
            try
            {
                if (!root.TryGetComponent(out HeatSource heat))
                {
                    Debug.LogError($"CookingSetup: {CampfirePath} has no HeatSource - run the mountains setup first.");
                    return;
                }

                var serialized = new SerializedObject(heat);
                serialized.FindProperty("_open").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CampfirePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Pivot between the tripod's feet.
        private const float PotHeight = 0.92f;
        private const float Apex = 1.65f;
        private const float FootRadius = 0.78f;

        private static void BuildCauldron(Transform root)
        {
            Material copper = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Items/Copper_material.mat") ?? OakSetup.Mat("Cauldron_Copper_material", new Color(0.6f, 0.32f, 0.18f), 0.45f);
            Material soot = OakSetup.Mat("Cauldron_Soot_material", new Color(0.16f, 0.12f, 0.1f), 0.2f);
            Material log = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Building/PineLog_material.mat") ?? soot;
            Material broth = OakSetup.Mat("Cauldron_Broth_material", new Color(0.5f, 0.32f, 0.14f), 0.7f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 foot = Quaternion.Euler(0f, 90f + i * 120f, 0f) * Vector3.forward * FootRadius;
                Vector3 top = new Vector3(0f, Apex, 0f) - foot * 0.08f;
                Vector3 along = top - foot;
                CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Leg", log, (foot + top) * 0.5f, Quaternion.FromToRotation(Vector3.up, along).eulerAngles,
                    new Vector3(0.06f, along.magnitude * 0.5f, 0.06f));
                // Something solid to stand on and to aim at; the fire between stays within reach.
                var solid = new GameObject("Foot");
                solid.transform.SetParent(root, false);
                solid.transform.localPosition = foot + Vector3.up * 0.1f;
                solid.AddComponent<BoxCollider>().size = new Vector3(0.1f, 0.2f, 0.1f);
            }

            CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Binding", soot, new Vector3(0f, Apex - 0.07f, 0f), Vector3.zero, new Vector3(0.15f, 0.04f, 0.15f));
            float rim = PotHeight + 0.13f;
            CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Chain", soot, new Vector3(0f, (rim + 0.27f + Apex) * 0.5f, 0f), Vector3.zero, new Vector3(0.02f, (Apex - rim - 0.27f) * 0.5f, 0.02f));
            foreach (float side in new[] { -1f, 1f })
            {
                var from = new Vector3(side * 0.24f, rim, 0f);
                Vector3 to = new Vector3(0f, rim + 0.27f, 0f) - from;
                CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Handle", soot, from + to * 0.5f, Quaternion.FromToRotation(Vector3.up, to).eulerAngles, new Vector3(0.018f, to.magnitude * 0.5f, 0.018f));
            }

            // The belly is a flattened ball whose top is cut off by the broth.
            CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Bottom", soot, new Vector3(0f, PotHeight - 0.03f, 0f), Vector3.zero, new Vector3(0.5f, 0.36f, 0.5f));
            CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Side", copper, new Vector3(0f, PotHeight + 0.05f, 0f), Vector3.zero, new Vector3(0.5f, 0.08f, 0.5f));
            CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Rim", copper, new Vector3(0f, rim, 0f), Vector3.zero, new Vector3(0.56f, 0.018f, 0.56f));
            CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Broth", broth, new Vector3(0f, rim + 0.016f, 0f), Vector3.zero, new Vector3(0.47f, 0.006f, 0.47f));
            var pot = new GameObject("Pot");
            pot.transform.SetParent(root, false);
            pot.transform.localPosition = new Vector3(0f, PotHeight + 0.02f, 0f);
            pot.AddComponent<BoxCollider>().size = new Vector3(0.52f, 0.4f, 0.52f);
        }

        private static void Equip(GameObject root, WorkbenchDefinition definition)
        {
            var range = new GameObject("CauldronRange");
            range.transform.SetParent(root.transform, false);
            range.AddComponent<SphereCollider>().isTrigger = true;
            var station = range.AddComponent<Workbench>();
            var serialized = new SerializedObject(station);
            serialized.FindProperty("_definition").objectReferenceValue = definition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<CraftingStationAccess>();

            var boiling = new GameObject("Boiling");
            boiling.transform.SetParent(root.transform, false);
            boiling.transform.localPosition = new Vector3(0f, PotHeight + 0.18f, 0f);
            var smoke = AssetDatabase.LoadAssetAtPath<GameObject>(SmokePath);
            if (smoke != null)
            {
                var steam = (GameObject)PrefabUtility.InstantiatePrefab(smoke, boiling.transform);
                steam.name = "Steam";
                steam.transform.localScale = Vector3.one * 0.35f;
            }

            // A calm stream, quiet and near: a stand-in until there is a recording of a boiling pot.
            var bubbling = new SerializedObject(boiling.AddComponent<AmbientEmitter>());
            bubbling.FindProperty("_clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(BubblingPath);
            bubbling.FindProperty("_volume").floatValue = 0.2f;
            bubbling.FindProperty("_minDistance").floatValue = 0.8f;
            bubbling.FindProperty("_maxDistance").floatValue = 7f;
            bubbling.ApplyModifiedPropertiesWithoutUndo();
            boiling.SetActive(false);
            root.AddComponent<CauldronBoil>().EditorConfigure(station, boiling);
        }

        // ---- The dishes ----

        private static ItemDefinition Dish(string id, string name, string description, Color colour, bool bowl, SerializedObject database,
            float health, float stamina, float regen, float minutes)
        {
            Material clay = OakSetup.Mat("Remedy_Clay_material", new Color(0.5f, 0.33f, 0.2f), 0.35f);
            Material liquid = OakSetup.Mat($"Dish_{id}_material", colour, 0.6f);
            Material bits = OakSetup.Mat($"Dish_{id}_Bits_material", Color.Lerp(colour, id == "StrawberryVzvar" ? Color.red : new Color(0.9f, 0.75f, 0.5f), 0.45f), 0.3f);
            float width = bowl ? 0.2f : 0.11f;
            ItemDefinition dish = CreatureLootSetup.BuildItem(id, name, description, 10, 0.5f, root =>
            {
                CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Bowl", clay, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(width, 0.1f, width));
                CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Wall", clay, new Vector3(0f, bowl ? 0.07f : 0.09f, 0f), Vector3.zero, new Vector3(width, bowl ? 0.02f : 0.04f, width));
                float top = bowl ? 0.092f : 0.132f;
                CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Broth", liquid, new Vector3(0f, top, 0f), Vector3.zero, new Vector3(width * 0.88f, 0.003f, width * 0.88f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 at = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * width * 0.24f;
                    CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Bit", bits, at + Vector3.up * top, new Vector3(0f, i * 40f, 0f), new Vector3(0.16f, 0.08f, 0.12f) * width);
                }
            }, Quaternion.Euler(-38f, 20f, 0f));
            Edible(dish, HerbsSetup.Food(id + "Food", health, stamina, regen, minutes * 60f));
            CreatureLootSetup.AddToList(database, "_items", dish);
            return dish;
        }
    }
}
