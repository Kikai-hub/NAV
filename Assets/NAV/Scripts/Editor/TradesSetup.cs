using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Settlements.Housing;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Npc.Jobs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Settlement > Set Up Trades (VILLAGE_PLAN V8): the trades' data (ScriptableObjects/Npc/Trades) and each
    /// resident kind's link to its trade. Woodcutter: 1-2 wood a tree (the player gets ~4), replants with the tree's
    /// sapling. Hunter: arrows at deer and peaceful boars, part of their loot. Safe to run again (existing assets are updated in place).
    /// </summary>
    internal static class TradesSetup
    {
        private const string NpcFolder = "Assets/NAV/ScriptableObjects/Npc/";
        private const string TradeFolder = NpcFolder + "Trades";
        private const string ItemFolder = "Assets/NAV/ScriptableObjects/Items/";

        [MenuItem("NAV/Settlement/Set Up Trades")]
        public static void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(TradeFolder))
            {
                AssetDatabase.CreateFolder(NpcFolder.TrimEnd('/'), "Trades");
            }

            var wood = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemFolder + "Wood.asset");
            if (wood == null)
            {
                Debug.LogError($"TradesSetup: {ItemFolder}Wood.asset not found.");
                return;
            }

            // Tools in hand and the work clip (developer 2026-12-19): woodcutter - an axe (the player's tier-1 one), hunter -
            // the hunting bow in the left hand, builder - the wooden hammer, herbalist - bare hands, picking.
            var axe = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/NAV/Prefabs/Item/Held/StoneAxe_held.prefab");
            var bow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/NAV/Prefabs/Archery/HuntingBow_Held.prefab");
            var hammer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/NAV/Prefabs/Item/Held/WoodHammer_held.prefab");
            NpcTradeDefinition woodcutter = Trade("Trade_Woodcutter");
            // A blow every 3 s - slower than the player (plan: ~90-120 s a tree with the walk).
            woodcutter.EditorConfigure(NpcTradeKind.Woodcutter, wood, 1, 2, 3f);
            woodcutter.EditorSetTool(NpcTradeKind.Woodcutter, axe, false, NpcWorkStyle.Chop);
            EditorUtility.SetDirty(woodcutter);
            Link("Woodcutter", woodcutter);

            // Hunter: wooden arrows, 40 a shot (a deer falls to one, a boar to two), from 18 m; each of the prey's drops
            // with 0.6 of its chance; 1-2 animals a trip, up to 60 m past the fence.
            var arrow = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemFolder + "WoodArrow.asset");
            if (arrow == null)
            {
                Debug.LogError($"TradesSetup: {ItemFolder}WoodArrow.asset not found.");
            }
            else
            {
                NpcTradeDefinition hunter = Trade("Trade_Hunter");
                hunter.EditorConfigureHunter(arrow, 40f, 18f, 0.6f, 60f, 1, 2);
                hunter.EditorSetTool(NpcTradeKind.Hunter, bow, true, NpcWorkStyle.Bow, 0.75f); // "слишком большой" - 1.35 m
                SetUpCooking(hunter, wood);
                EditorUtility.SetDirty(hunter);
                Link("Hunter", hunter);
            }

            // No job of their own yet (the carpenter builds through ConstructionSystem; the herbalist's job is the next
            // part of V8) - the trade gives them their tool and work clip.
            NpcTradeDefinition carpenter = Trade("Trade_Carpenter");
            carpenter.EditorSetTool(NpcTradeKind.Carpenter, hammer, false, NpcWorkStyle.Hammer);
            // Between houses he keeps the village stocked at his workbench (set up in his house): the tier-1 wooden
            // things the player's workbench makes - there are no planks or beams in the game (pieces are built from wood).
            carpenter.EditorConfigureStock(new List<NpcStockTarget>
            {
                Stock("WoodArrowRecipe", 30),
                Stock("FlintArrowRecipe", 20),
                Stock("StoneAxeRecipe", 2),
                Stock("WoodHammerRecipe", 1),
            }, 10f);
            carpenter.EditorSetHomeStation(BuildCarpenterBench(wood));
            EditorUtility.SetDirty(carpenter);
            Link("Carpenter", carpenter);
            NpcTradeDefinition herbalist = Trade("Trade_Herbalist");
            // Herbalist: the four herbs (NAV > Settlement > Set Up Herbs) within 40 m past the fence, 4-6 a trip, and the
            // remedy recipes she brews from the chests.
            var herbs = new System.Collections.Generic.List<ItemDefinition>();
            foreach (string id in HerbsSetup.HerbIds)
            {
                var herb = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemFolder}{id}.asset");
                if (herb != null)
                {
                    herbs.Add(herb);
                }
            }

            var remedies = new System.Collections.Generic.List<NAV.Gameplay.Crafting.RecipeDefinition>();
            foreach (string id in HerbsSetup.RemedyRecipes)
            {
                var recipe = AssetDatabase.LoadAssetAtPath<NAV.Gameplay.Crafting.RecipeDefinition>($"Assets/NAV/ScriptableObjects/Recipes/{id}.asset");
                if (recipe != null)
                {
                    remedies.Add(recipe);
                }
            }

            if (herbs.Count == 0)
            {
                Debug.LogWarning("TradesSetup: no herbs yet - run NAV > Settlement > Set Up Herbs first (the herbalist has nothing to gather).");
            }

            herbalist.EditorConfigureHerbalist(herbs, remedies, 40f, 4, 6);
            herbalist.EditorSetTool(NpcTradeKind.Herbalist, null, false, NpcWorkStyle.Gather);
            // Her table goes into the house she moves into (HousingSystem - the carpenter sets it up).
            herbalist.EditorSetHomeStation(AssetDatabase.LoadAssetAtPath<NAV.Gameplay.Building.BuildingPieceDefinition>("Assets/NAV/ScriptableObjects/Building/HerbTablePiece.asset"));
            EditorUtility.SetDirty(herbalist);
            Link("Herbalist", herbalist);

            AssetDatabase.SaveAssets();
            Debug.Log("TradesSetup: trades set up (woodcutter, hunter, carpenter, herbalist).");
        }

        /// <summary>The hunter's cooking (VILLAGE_PLAN V8): a drying rack (set up in his house), dried meat (the player can
        /// make it too) and roast meat (what the player cooks on a campfire) from the meat in the community chests.</summary>
        private static void SetUpCooking(NpcTradeDefinition hunter, ItemDefinition wood)
        {
            var workbench = AssetDatabase.LoadAssetAtPath<WorkbenchDefinition>("Assets/NAV/ScriptableObjects/Workbenches/BasicWorkbench.asset");
            var raw = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemFolder + "RawMeat.asset");
            var cooked = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemFolder + "CookedMeat.asset");
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset");
            if (workbench == null || raw == null || cooked == null || database == null)
            {
                Debug.LogError("TradesSetup: meat items, workbench or item database missing - no cooking.");
                return;
            }

            Material meat = OakSetup.Mat("DriedMeat_material", new Color(0.38f, 0.14f, 0.09f), 0.25f);
            Material fat = OakSetup.Mat("DriedMeatFat_material", new Color(0.8f, 0.68f, 0.5f), 0.2f);
            ItemDefinition dried = CreatureLootSetup.BuildItem("DriedMeat", "Dried Meat",
                "Strips of meat dried over smoke. Lighter fare than a roast, but it lasts much longer.", 20, 0.2f,
                root =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var at = new Vector3(-0.06f + i * 0.06f, 0.025f, i % 2 * 0.02f);
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cube, "Strip", meat, at, new Vector3(0f, i * 12f - 10f, 0f), new Vector3(0.045f, 0.025f, 0.18f));
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cube, "Fat", fat, at + Vector3.up * 0.014f, new Vector3(0f, i * 12f - 10f, 0f), new Vector3(0.012f, 0.004f, 0.16f));
                    }
                }, Quaternion.Euler(-40f, 30f, 0f));

            string foodPath = "Assets/NAV/ScriptableObjects/Food/DriedMeatFood.asset";
            var food = AssetDatabase.LoadAssetAtPath<NAV.Gameplay.Survival.FoodDefinition>(foodPath);
            if (food == null)
            {
                food = ScriptableObject.CreateInstance<NAV.Gameplay.Survival.FoodDefinition>();
                AssetDatabase.CreateAsset(food, foodPath);
            }

            var foodSerialized = new SerializedObject(food);
            foodSerialized.FindProperty("_healthBonus").floatValue = 18f;
            foodSerialized.FindProperty("_staminaBonus").floatValue = 20f;
            foodSerialized.FindProperty("_healthRegenPerSecond").floatValue = 1f;
            foodSerialized.FindProperty("_durationSeconds").floatValue = 1500f;
            foodSerialized.ApplyModifiedPropertiesWithoutUndo();

            var driedSerialized = new SerializedObject(dried);
            driedSerialized.FindProperty("_category").enumValueIndex = (int)ItemCategory.Food;
            driedSerialized.FindProperty("_food").objectReferenceValue = food;
            driedSerialized.ApplyModifiedPropertiesWithoutUndo();
            CreatureLootSetup.AddToList(new SerializedObject(database), "_items", dried);

            RecipeDefinition dry = Cooking("DriedMeatRecipe", dried, 2, workbench, raw, 2);
            RecipeDefinition roast = Cooking("NpcRoastMeatRecipe", cooked, 1, workbench, raw, 1);
            var cooking = new List<RecipeDefinition> { dry, roast };
            foreach (string id in MeatSetup.HunterRecipes)
            {
                var recipe = AssetDatabase.LoadAssetAtPath<RecipeDefinition>($"Assets/NAV/ScriptableObjects/Recipes/{id}.asset");
                if (recipe != null)
                {
                    cooking.Add(recipe); // the boar he shoots too
                }
            }

            hunter.EditorConfigureCooking(cooking, 4);

            Material plank = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Building/Plank_material.mat");
            Material log = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Building/PineLog_material.mat") ?? plank;
            Material stone = OakSetup.Mat("Hearth_Stone_material", new Color(0.35f, 0.34f, 0.32f), 0.05f);
            BuildingPieceDefinition rack = OakSetup.Piece("DryingRack", "Drying Rack", new[] { (wood, 8) }, workbench, 1,
                root =>
                {
                    foreach (float x in new[] { -0.6f, 0.6f })
                    {
                        OakSetup.Box(root, "Post", log, new Vector3(x, 0.7f, 0f), new Vector3(0.09f, 1.4f, 0.09f));
                        OakSetup.Box(root, "Foot", log, new Vector3(x, 0.04f, 0f), new Vector3(0.1f, 0.08f, 0.5f));
                    }

                    OakSetup.Box(root, "Beam", log, new Vector3(0f, 1.36f, 0f), new Vector3(1.35f, 0.07f, 0.07f));
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -0.39f + i * 0.26f;
                        OakSetup.Box(root, "Strip", meat, new Vector3(x, 1.11f, 0f), new Vector3(0.09f, 0.4f, 0.03f));
                    }

                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Stone", stone, new Vector3(Mathf.Cos(a) * 0.18f, 0.05f, Mathf.Sin(a) * 0.18f), Vector3.zero, new Vector3(0.13f, 0.09f, 0.13f));
                    }
                },
                root => root.AddComponent<TradeStation>().EditorConfigure(NpcTradeKind.Hunter));

            var pieces = AssetDatabase.LoadAssetAtPath<NAV.Core.Save.BuildingPieceDatabase>("Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset");
            CreatureLootSetup.AddToList(new SerializedObject(pieces), "_pieces", rack);
            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(building), "_knownPieces", rack);
            }

            PlayerCrafting crafting = Object.FindAnyObjectByType<PlayerCrafting>(FindObjectsInactive.Include);
            if (crafting != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(crafting), "_knownRecipes", dry);
                EditorSceneManager.MarkSceneDirty(crafting.gameObject.scene);
                EditorSceneManager.SaveScene(crafting.gameObject.scene);
            }

            hunter.EditorSetHomeStation(rack);
            EditorUtility.SetDirty(hunter);
        }

        private static RecipeDefinition Cooking(string name, ItemDefinition output, int amount, WorkbenchDefinition station, ItemDefinition input, int count)
        {
            RecipeDefinition recipe = SmithingSetup.BuildRecipe(name, output, station, 1, (input, count));
            var serialized = new SerializedObject(recipe);
            serialized.FindProperty("_displayName").stringValue = amount > 1 ? $"{new SerializedObject(output).FindProperty("_displayName").stringValue} x{amount}" : string.Empty; // stored in English
            serialized.FindProperty("_outputAmount").intValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        private static NpcStockTarget Stock(string recipe, int keep)
        {
            var definition = AssetDatabase.LoadAssetAtPath<RecipeDefinition>($"Assets/NAV/ScriptableObjects/Recipes/{recipe}.asset");
            if (definition == null)
            {
                Debug.LogError($"TradesSetup: recipe {recipe} not found - left out of the carpenter's stock.");
            }

            return new NpcStockTarget { Recipe = definition, Keep = keep };
        }

        /// <summary>The carpenter's workbench: a heavy bench with a vise block, a saw and a log on it (10 wood at the
        /// workbench); set up in his house when he moves in, buildable by the player too.</summary>
        private static BuildingPieceDefinition BuildCarpenterBench(ItemDefinition wood)
        {
            var workbench = AssetDatabase.LoadAssetAtPath<WorkbenchDefinition>("Assets/NAV/ScriptableObjects/Workbenches/BasicWorkbench.asset");
            Material plank = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Building/Plank_material.mat");
            Material log = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Building/PineLog_material.mat") ?? plank;
            Material iron = OakSetup.Mat("Saw_Iron_material", new Color(0.55f, 0.56f, 0.58f), 0.6f);
            BuildingPieceDefinition bench = OakSetup.Piece("CarpenterBench", "Carpenter's Workbench", new[] { (wood, 10) }, workbench, 1,
                root =>
                {
                    OakSetup.Box(root, "Top", plank, new Vector3(0f, 0.78f, 0f), new Vector3(1.6f, 0.12f, 0.7f));
                    foreach (float x in new[] { -0.68f, 0.68f })
                    {
                        foreach (float z in new[] { -0.26f, 0.26f })
                        {
                            OakSetup.Box(root, "Leg", log, new Vector3(x, 0.36f, z), new Vector3(0.11f, 0.72f, 0.11f), new Vector3(0f, 0f, x < 0 ? 4f : -4f));
                        }
                    }

                    OakSetup.Box(root, "Stretcher", log, new Vector3(0f, 0.2f, 0f), new Vector3(1.3f, 0.07f, 0.07f));
                    OakSetup.Box(root, "Vise", log, new Vector3(-0.62f, 0.93f, 0.2f), new Vector3(0.22f, 0.18f, 0.2f));
                    OakSetup.Box(root, "SawBlade", iron, new Vector3(0.2f, 0.85f, -0.15f), new Vector3(0.6f, 0.015f, 0.13f), new Vector3(0f, 15f, 0f));
                    OakSetup.Box(root, "SawHandle", log, new Vector3(-0.12f, 0.87f, -0.23f), new Vector3(0.1f, 0.05f, 0.05f), new Vector3(0f, 15f, 0f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Log", log, new Vector3(0.35f, 0.92f, 0.17f), new Vector3(0f, 0f, 90f), new Vector3(0.14f, 0.35f, 0.14f));
                },
                root => root.AddComponent<TradeStation>().EditorConfigure(NpcTradeKind.Carpenter));

            var database = AssetDatabase.LoadAssetAtPath<NAV.Core.Save.BuildingPieceDatabase>("Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset");
            CreatureLootSetup.AddToList(new SerializedObject(database), "_pieces", bench);
            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(building), "_knownPieces", bench);
                EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
                EditorSceneManager.SaveScene(building.gameObject.scene);
            }

            return bench;
        }

        private static NpcTradeDefinition Trade(string name)
        {
            string path = $"{TradeFolder}/{name}.asset";
            var trade = AssetDatabase.LoadAssetAtPath<NpcTradeDefinition>(path);
            if (trade == null)
            {
                trade = ScriptableObject.CreateInstance<NpcTradeDefinition>();
                AssetDatabase.CreateAsset(trade, path);
            }

            return trade;
        }

        private static void Link(string npc, NpcTradeDefinition trade)
        {
            var definition = AssetDatabase.LoadAssetAtPath<NpcDefinition>($"{NpcFolder}{npc}.asset");
            if (definition == null)
            {
                Debug.LogError($"TradesSetup: {NpcFolder}{npc}.asset not found.");
                return;
            }

            definition.EditorSetTrade(trade);
            EditorUtility.SetDirty(definition);
        }
    }
}
