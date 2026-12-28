using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.AI;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using NAV.Gameplay.Npc.Jobs;
using NAV.Gameplay.Stats;
using NAV.Gameplay.Survival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Cooking > Set Up Meats (developer, 2026-12-28: "different meat gives different buffs"): every beast has its own
    /// meat, roasted on the cooking rack, and each roast its own bonus on top of health and stamina. RawMeat/CookedMeat
    /// are the deer's now (the ids stay, so saves keep them). Also roast mushrooms, and drying boar and wolf meat.
    /// All numbers are in Meats below. Run Set Up Cooking and Set Up Cooking Rack first, with WorldGenTest open. Safe to run again.
    /// </summary>
    internal static class MeatSetup
    {
        private const string Items = "Assets/NAV/ScriptableObjects/Items/";
        private const string Creatures = "Assets/NAV/ScriptableObjects/Creatures/";
        private const string PickupFolder = "Assets/NAV/Prefabs/Item/";
        private const string IconFolder = "Assets/NAV/Art/Icons/Rendered/";
        private const string WorkbenchPath = "Assets/NAV/ScriptableObjects/Workbenches/BasicWorkbench.asset";
        private const string HunterTradePath = "Assets/NAV/ScriptableObjects/Npc/Trades/Trade_Hunter.asset";

        internal static readonly string[] HunterRecipes = { "DriedBoarMeatRecipe", "NpcRoastBoarMeatRecipe" };

        private sealed class Meat
        {
            public string RawId;
            public string RoastId;
            public string Raw;
            public string Roast;
            public string RawText;
            public string RoastText;
            public Color RawTint = Color.white;
            public Color RoastTint = Color.white;
            public string Creature;
            public int Amount = 1;
            public float Chance = 1f;
            public float Seconds = 10f;
            // Health, stamina, health per second, minutes.
            public (float health, float stamina, float regen, float minutes) Food;
            public StatModifier Bonus;
        }

        private static readonly Meat[] Meats =
        {
            new()
            {
                RawId = "RawMeat", RoastId = "CookedMeat", Raw = "Raw Venison", Roast = "Roast Venison",
                RawText = "Lean deer meat. Roast it over a campfire before eating.", RoastText = "Light and lean. You run longer on it.",
                Creature = "Deer", Chance = 0.75f, Food = (30f, 15f, 2f, 10f), Bonus = StatModifier.Percent(StatId.SprintStamina, -0.12f),
            },
            new()
            {
                RawId = "RawBoarMeat", RoastId = "RoastBoarMeat", Raw = "Raw Boar Meat", Roast = "Roast Boar",
                RawText = "Fat, heavy meat of a wild boar. Roast it over a campfire before eating.", RoastText = "Fat and filling. You stand firmer after it.",
                RawTint = new Color(1f, 0.78f, 0.74f), RoastTint = new Color(1f, 0.82f, 0.62f),
                Creature = "WildBoar", Amount = 2, Seconds = 14f, Food = (45f, 5f, 2f, 12f), Bonus = StatModifier.Flat(StatId.Armor, 3f),
            },
            new()
            {
                RawId = "RawWolfMeat", RoastId = "RoastWolfMeat", Raw = "Raw Wolf Meat", Roast = "Roast Wolf",
                RawText = "Dark, stringy meat of a wolf. Roast it over a campfire before eating.", RoastText = "Tough and bitter. It wakes the hunter in you.",
                RawTint = new Color(0.62f, 0.5f, 0.55f), RoastTint = new Color(0.62f, 0.55f, 0.52f),
                Creature = "ForestWolf", Food = (15f, 30f, 1f, 8f), Bonus = StatModifier.Percent(StatId.Damage, 0.1f),
            },
            new()
            {
                RawId = "RawLeopardMeat", RoastId = "RoastLeopardMeat", Raw = "Raw Leopard Meat", Roast = "Roast Leopard",
                RawText = "Pale meat of a snow leopard. Roast it over a campfire before eating.", RoastText = "Lean mountain meat. It is light on the feet.",
                RawTint = new Color(1f, 0.92f, 0.95f), RoastTint = new Color(1f, 0.95f, 0.85f),
                Creature = "SnowLeopard", Food = (25f, 35f, 1.5f, 12f), Bonus = StatModifier.Percent(StatId.SprintSpeed, 0.06f),
            },
            new()
            {
                RawId = "RawLurkerMeat", RoastId = "RoastLurkerMeat", Raw = "Raw Lurker Meat", Roast = "Roast Lurker",
                RawText = "Slippery meat that smells of the bog. Roast it over a campfire before eating.", RoastText = "Smells of mud, but wounds close quickly after it.",
                RawTint = new Color(0.62f, 0.8f, 0.55f), RoastTint = new Color(0.65f, 0.75f, 0.45f),
                Creature = "BogLurker", Food = (20f, 10f, 4.5f, 8f), Bonus = StatModifier.Percent(StatId.SwimStamina, -0.25f),
            },
        };

        [MenuItem("NAV/Cooking/Set Up Meats")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("MeatSetup: exit Play Mode first.");
                return;
            }

            var crafting = Object.FindAnyObjectByType<PlayerCrafting>(FindObjectsInactive.Include);
            var workbench = AssetDatabase.LoadAssetAtPath<WorkbenchDefinition>(WorkbenchPath);
            var mushroom = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "Mushroom.asset");
            if (crafting == null || workbench == null || mushroom == null)
            {
                Debug.LogError("MeatSetup: open WorldGenTest and run NAV > Cooking > Set Up Cooking first.");
                return;
            }

            var database = new SerializedObject(AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset"));
            var deerRaw = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "RawMeat.asset");
            var rack = new List<(ItemDefinition raw, ItemDefinition roast, float seconds)>();
            var byId = new Dictionary<string, ItemDefinition>();
            foreach (Meat meat in Meats)
            {
                ItemDefinition raw = Item(meat.RawId, "RawMeat", meat.Raw, meat.RawText, meat.RawTint, database);
                ItemDefinition roast = Item(meat.RoastId, "CookedMeat", meat.Roast, meat.RoastText, meat.RoastTint, database);
                FoodDefinition food = HerbsSetup.Food(meat.RoastId + "Food", meat.Food.health, meat.Food.stamina, meat.Food.regen, meat.Food.minutes * 60f);
                Bonus(food, meat.Bonus);
                CookingSetup.Edible(roast, food);
                Loot(meat, raw, deerRaw);
                rack.Add((raw, roast, meat.Seconds));
                byId[meat.RawId] = raw;
                byId[meat.RoastId] = roast;
            }

            ItemDefinition roastMushroom = RoastMushroom(database);
            rack.Add((mushroom, roastMushroom, 8f));
            foreach ((ItemDefinition raw, ItemDefinition roast, float seconds) in rack)
            {
                CookingRackSetup.AddRecipe(raw, roast, seconds);
            }

            // Dried at the workbench like the venison; the village hunter handles the boar he shoots.
            var dried = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "DriedMeat.asset");
            RecipeDefinition driedBoar = Named(HerbsSetup.Recipe(HunterRecipes[0], dried, 2, workbench, (byId["RawBoarMeat"], 2)), "Dried Meat x2 (boar)");
            RecipeDefinition driedWolf = Named(HerbsSetup.Recipe("DriedWolfMeatRecipe", dried, 2, workbench, (byId["RawWolfMeat"], 2)), "Dried Meat x2 (wolf)");
            RecipeDefinition roastBoar = HerbsSetup.Recipe(HunterRecipes[1], byId["RoastBoarMeat"], 1, workbench, (byId["RawBoarMeat"], 1));
            var known = new SerializedObject(crafting);
            CreatureLootSetup.AddToList(known, "_knownRecipes", driedBoar);
            CreatureLootSetup.AddToList(known, "_knownRecipes", driedWolf);
            var hunter = new SerializedObject(AssetDatabase.LoadAssetAtPath<NpcTradeDefinition>(HunterTradePath));
            CreatureLootSetup.AddToList(hunter, "_recipes", driedBoar);
            CreatureLootSetup.AddToList(hunter, "_recipes", roastBoar);

            EditorSceneManager.MarkSceneDirty(crafting.gameObject.scene);
            EditorSceneManager.SaveScene(crafting.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"MeatSetup: {Meats.Length} meats and roast mushrooms on the cooking rack.");
        }

        /// <summary>The item with the look of the first meat in another colour; an existing one (the deer's) keeps its model and icon.</summary>
        private static ItemDefinition Item(string id, string look, string name, string text, Color tint, SerializedObject database)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Items}{id}.asset");
            if (id != look)
            {
                var source = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Items}{look}.asset");
                if (item == null)
                {
                    AssetDatabase.CopyAsset($"{Items}{look}.asset", $"{Items}{id}.asset");
                    item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Items}{id}.asset");
                }

                string pickupPath = $"{PickupFolder}{id}_item.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(pickupPath) == null)
                {
                    AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.WorldPrefab), pickupPath);
                }

                Tint(pickupPath, id, item, tint);
                var pickup = AssetDatabase.LoadAssetAtPath<GameObject>(pickupPath);
                string iconPath = $"{IconFolder}Icon_{id}.png";
                System.IO.File.WriteAllBytes(iconPath, ItemIconRenderer.RenderIcon(pickup, Quaternion.Euler(-35f, 30f, 0f)));
                AssetDatabase.ImportAsset(iconPath);
                ItemIconRenderer.ConfigureSprite(iconPath);
                var made = new SerializedObject(item);
                made.FindProperty("_worldPrefab").objectReferenceValue = pickup;
                made.FindProperty("_icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                made.ApplyModifiedPropertiesWithoutUndo();
            }

            var serialized = new SerializedObject(item);
            serialized.FindProperty("_id").stringValue = id;
            serialized.FindProperty("_displayName").stringValue = name;
            serialized.FindProperty("_description").stringValue = text;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            CreatureLootSetup.AddToList(database, "_items", item);
            return item;
        }

        private static void Tint(string pickupPath, string id, ItemDefinition item, Color tint)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(pickupPath);
            try
            {
                var renderer = root.GetComponentInChildren<MeshRenderer>();
                string materialPath = $"Assets/NAV/Materials/Items/{id}_material.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(renderer.sharedMaterial);
                    AssetDatabase.CreateAsset(material, materialPath);
                }

                material.SetColor("_BaseColor", tint);
                EditorUtility.SetDirty(material);
                Material[] all = renderer.sharedMaterials;
                for (int i = 0; i < all.Length; i++)
                {
                    all[i] = material;
                }

                renderer.sharedMaterials = all;
                var pickup = new SerializedObject(root.GetComponent<ItemPickup>());
                pickup.FindProperty("_definition").objectReferenceValue = item;
                pickup.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, pickupPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Bonus(FoodDefinition food, StatModifier bonus)
        {
            var serialized = new SerializedObject(food);
            SerializedProperty list = serialized.FindProperty("_modifiers");
            list.arraySize = 1;
            SerializedProperty entry = list.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("_stat").intValue = (int)bonus.Stat;
            entry.FindPropertyRelative("_operation").intValue = (int)bonus.Operation;
            entry.FindPropertyRelative("_value").floatValue = bonus.Value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(food);
        }

        /// <summary>The beast drops its own meat instead of the common one.</summary>
        private static void Loot(Meat meat, ItemDefinition raw, ItemDefinition common)
        {
            var definition = AssetDatabase.LoadAssetAtPath<CreatureDefinition>($"{Creatures}{meat.Creature}Creature.asset");
            var serialized = new SerializedObject(definition);
            SerializedProperty list = serialized.FindProperty("_lootDrops");
            int at = 0;
            while (at < list.arraySize && list.GetArrayElementAtIndex(at).FindPropertyRelative("_item").objectReferenceValue is var item && item != raw && item != common)
            {
                at++;
            }

            if (at == list.arraySize)
            {
                list.arraySize++;
            }

            SerializedProperty entry = list.GetArrayElementAtIndex(at);
            entry.FindPropertyRelative("_item").objectReferenceValue = raw;
            entry.FindPropertyRelative("_amount").intValue = meat.Amount;
            entry.FindPropertyRelative("_chance").floatValue = meat.Chance;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static ItemDefinition RoastMushroom(SerializedObject database)
        {
            Material cap = OakSetup.Mat("Mushroom_Roast_material", new Color(0.3f, 0.15f, 0.06f), 0.4f);
            Material flesh = OakSetup.Mat("Mushroom_RoastFlesh_material", new Color(0.72f, 0.52f, 0.28f), 0.2f);
            Material stick = OakSetup.Mat("Herb_Spike_material", new Color(0.45f, 0.36f, 0.22f), 0.1f);
            ItemDefinition item = CreatureLootSetup.BuildItem("RoastMushroom", "Roast Boletus", "Mushrooms browned on a stick over the fire.", 20, 0.1f, root =>
            {
                CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Stick", stick, new Vector3(0f, 0.04f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.012f, 0.2f, 0.012f));
                for (int i = -1; i <= 1; i++)
                {
                    CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Cap", cap, new Vector3(0f, 0.055f, i * 0.1f), Vector3.zero, new Vector3(0.11f, 0.06f, 0.09f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Flesh", flesh, new Vector3(0f, 0.03f, i * 0.1f), Vector3.zero, new Vector3(0.07f, 0.05f, 0.06f));
                }
            }, Quaternion.Euler(-35f, 40f, 0f));
            CookingSetup.Edible(item, HerbsSetup.Food("RoastMushroomFood", 12f, 22f, 1f, 480f));
            CreatureLootSetup.AddToList(database, "_items", item);
            return item;
        }

        private static RecipeDefinition Named(RecipeDefinition recipe, string name)
        {
            var serialized = new SerializedObject(recipe);
            serialized.FindProperty("_displayName").stringValue = name;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(recipe);
            return recipe;
        }
    }
}
