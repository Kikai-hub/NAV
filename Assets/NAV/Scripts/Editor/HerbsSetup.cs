using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Settlements.Housing;
using NAV.World.Plants;
using NAV.World.Trees;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Survival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Settlement > Set Up Herbs (VILLAGE_PLAN V8, the herbalist; section 5): four wild herbs the world lays out
    /// in the forests and on the plains, picked by hand (pickups, like the swamp's wild rosemary) - plantain, St John's
    /// wort, chamomile, yarrow - and three remedies the player makes at the workbench (and the herbalist brews from the
    /// community chests): a plantain bandage (heals at once, no food slot), a St John's wort decoction (food: health
    /// back over a minute), herbal tea (food: stamina). Raises the world generation version (new spawns). Then run
    /// Set Up Trades (the herbalist's herbs and recipes). Safe to run again.
    /// </summary>
    internal static class HerbsSetup
    {
        private const string FoodFolder = "Assets/NAV/ScriptableObjects/Food/";
        private const string DatabasePath = "Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset";
        private const string WorkbenchPath = "Assets/NAV/ScriptableObjects/Workbenches/BasicWorkbench.asset";
        private const string PieceDatabasePath = "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset";
        private const string PlankMaterialPath = "Assets/NAV/Materials/Building/Plank_material.mat";
        private const string LogMaterialPath = "Assets/NAV/Materials/Building/PineLog_material.mat";
        internal const int RegrowDays = 3;

        // Where each herb grows (biome assets) and how thickly.
        // 2026-12-19: 0.15 laid out ~3500 herbs in the loaded chunks (37 000 renderers, 3500 physics bodies -
        // under 10 fps); a third of that, each herb one mesh culled when small on screen.
        private const float HerbDensity = 0.05f;
        private const string HerbMeshFolder = "Assets/NAV/Art/Models/Items/Herbs";
        private const float HerbCullScreenSize = 0.012f;
        private const float HerbSpacing = 8f;

        public static readonly string[] HerbIds = { "Plantain", "StJohnsWort", "Chamomile", "Yarrow" };
        public static readonly string[] RemedyRecipes = { "PlantainBandageRecipe", "StJohnsWortDecoctionRecipe", "HerbalTeaRecipe" };

        [MenuItem("NAV/Settlement/Set Up Herbs")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("HerbsSetup: exit Play Mode first.");
                return;
            }

            var workbench = AssetDatabase.LoadAssetAtPath<WorkbenchDefinition>(WorkbenchPath);
            if (workbench == null)
            {
                Debug.LogError($"HerbsSetup: {WorkbenchPath} not found.");
                return;
            }

            Material leaf = OakSetup.Mat("Herb_Leaf_material", new Color(0.27f, 0.45f, 0.2f), 0.15f);
            Material stem = OakSetup.Mat("Herb_Stem_material", new Color(0.33f, 0.42f, 0.2f), 0.1f);
            Material yellow = OakSetup.Mat("Herb_Yellow_material", new Color(0.95f, 0.78f, 0.15f), 0.1f);
            Material white = OakSetup.Mat("Herb_White_material", new Color(0.95f, 0.94f, 0.9f), 0.1f);
            Material spike = OakSetup.Mat("Herb_Spike_material", new Color(0.45f, 0.36f, 0.22f), 0.1f);
            Material cloth = OakSetup.Mat("Bandage_Cloth_material", new Color(0.86f, 0.8f, 0.68f), 0.05f);
            Material clay = OakSetup.Mat("Remedy_Clay_material", new Color(0.5f, 0.33f, 0.2f), 0.35f);
            Material amber = OakSetup.Mat("Remedy_Amber_material", new Color(0.7f, 0.45f, 0.1f), 0.6f);
            Material cork = OakSetup.Mat("AntidoteCork_material", new Color(0.62f, 0.5f, 0.32f), 0.1f);

            var database = new SerializedObject(AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath));

            // ---- the herbs ----
            ItemDefinition plantain = Herb("Plantain", "Plantain",
                "A broad-leaved wayside herb (подорожник). Laid on a wound it stops the blood.", database, root =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float yaw = i * 60f;
                        Vector3 out1 = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.06f;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Leaf", leaf, out1 + Vector3.up * 0.012f, new Vector3(-12f, yaw, 0f), new Vector3(0.05f, 0.01f, 0.11f));
                    }

                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Spike", spike, new Vector3(0f, 0.09f, 0f), Vector3.zero, new Vector3(0.012f, 0.08f, 0.012f));
                });
            ItemDefinition wort = Herb("StJohnsWort", "St John's Wort",
                "A tall herb with small yellow flowers (зверобой). Brewed, it heals from within.", database, root =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 at = Quaternion.Euler(0f, i * 90f + 20f, 0f) * Vector3.forward * 0.035f;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Stem", stem, at + Vector3.up * 0.11f, new Vector3(6f, i * 90f, 0f), new Vector3(0.01f, 0.11f, 0.01f));
                        for (int f = 0; f < 3; f++)
                        {
                            Vector3 flower = at + new Vector3((f - 1) * 0.02f, 0.22f + f * 0.012f, (f % 2) * 0.015f);
                            CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Flower", yellow, flower, Vector3.zero, Vector3.one * 0.022f);
                        }
                    }
                });
            ItemDefinition chamomile = Herb("Chamomile", "Chamomile",
                "A meadow daisy with a sweet smell (ромашка). Makes a calming tea.", database, root =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 at = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.04f;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Stem", stem, at + Vector3.up * 0.07f, Vector3.zero, new Vector3(0.008f, 0.07f, 0.008f));
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Petals", white, at + Vector3.up * 0.14f, Vector3.zero, new Vector3(0.04f, 0.004f, 0.04f));
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Heart", yellow, at + Vector3.up * 0.145f, Vector3.zero, new Vector3(0.016f, 0.01f, 0.016f));
                    }
                });
            ItemDefinition yarrow = Herb("Yarrow", "Yarrow",
                "A feathery herb with flat white flower heads (тысячелистник). Bitter, but it lifts the strength.", database, root =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 at = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.03f;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Stem", stem, at + Vector3.up * 0.1f, Vector3.zero, new Vector3(0.009f, 0.1f, 0.009f));
                        CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Head", white, at + Vector3.up * 0.205f, Vector3.zero, new Vector3(0.06f, 0.008f, 0.06f));
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Fronds", leaf, at + Vector3.up * 0.06f, new Vector3(0f, i * 40f, 0f), new Vector3(0.07f, 0.02f, 0.02f));
                    }
                });

            // Where they grow: the forests and the plains (the swamp keeps its rosemary).
            MetallurgySetup.UpsertResource("PlainsBiome", plantain.WorldPrefab, HerbDensity, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("ForestBiome", plantain.WorldPrefab, HerbDensity * 0.6f, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("ForestBiome", wort.WorldPrefab, HerbDensity, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("BirchGroveBiome", wort.WorldPrefab, HerbDensity, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("PlainsBiome", chamomile.WorldPrefab, HerbDensity, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("BirchGroveBiome", chamomile.WorldPrefab, HerbDensity * 0.6f, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("PlainsBiome", yarrow.WorldPrefab, HerbDensity * 0.7f, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));
            MetallurgySetup.UpsertResource("ForestBiome", yarrow.WorldPrefab, HerbDensity * 0.4f, HerbSpacing, Vector2.one, new Vector2(0.5f, 400f));

            // ---- the remedies ----
            ItemDefinition bandage = CreatureLootSetup.BuildItem("PlantainBandage", "Plantain Bandage",
                "Linen wrapped round crushed plantain leaves. Use it from the inventory: heals 35 at once.", 10, 0.1f,
                root =>
                {
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Roll", cloth, new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 0.06f, 0.08f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Leaf", leaf, new Vector3(0f, 0.085f, 0f), new Vector3(0f, 30f, 0f), new Vector3(0.05f, 0.008f, 0.1f));
                }, Quaternion.Euler(-25f, 30f, 0f));
            var bandageSerialized = new SerializedObject(bandage);
            bandageSerialized.FindProperty("_category").enumValueIndex = (int)ItemCategory.Misc;
            bandageSerialized.FindProperty("_healAmount").floatValue = 35f;
            bandageSerialized.ApplyModifiedPropertiesWithoutUndo();
            CreatureLootSetup.AddToList(database, "_items", bandage);

            ItemDefinition decoction = Remedy("StJohnsWortDecoction", "St John's Wort Decoction",
                "A bitter amber brew. Health comes back steadily for a minute.", clay, amber, cork, database,
                Food("StJohnsWortDecoctionFood", 5f, 0f, 3f, 60f));
            ItemDefinition tea = Remedy("HerbalTea", "Herbal Tea",
                "Chamomile and yarrow, steeped. Breath and strength last longer.", clay, white, cork, database,
                Food("HerbalTeaFood", 0f, 25f, 0.3f, 420f));

            var recipes = new List<RecipeDefinition>
            {
                Recipe(RemedyRecipes[0], bandage, 1, workbench, (plantain, 3)),
                Recipe(RemedyRecipes[1], decoction, 1, workbench, (wort, 2), (chamomile, 1)),
                Recipe(RemedyRecipes[2], tea, 2, workbench, (chamomile, 2), (yarrow, 1)),
            };

            // ---- the herbalist's table (developer 2026-12-19: "нет своего стола травницы") ----
            ItemDefinition wood = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/NAV/ScriptableObjects/Items/Wood.asset");
            Material plank = AssetDatabase.LoadAssetAtPath<Material>(PlankMaterialPath) ?? leaf;
            Material log = AssetDatabase.LoadAssetAtPath<Material>(LogMaterialPath) ?? plank;
            BuildingPieceDefinition table = OakSetup.Piece("HerbTable", "Herbalist's Table", new[] { (wood, 10), (plantain, 2) }, workbench, 1,
                root =>
                {
                    OakSetup.Box(root, "Top", plank, new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 0.07f, 0.75f));
                    foreach (float x in new[] { -0.65f, 0.65f })
                    {
                        foreach (float z in new[] { -0.28f, 0.28f })
                        {
                            OakSetup.Box(root, "Leg", log, new Vector3(x, 0.4f, z), new Vector3(0.08f, 0.8f, 0.08f));
                        }
                    }

                    OakSetup.Box(root, "Shelf", plank, new Vector3(0f, 0.22f, 0f), new Vector3(1.35f, 0.04f, 0.6f));
                    // A clay pot, a mortar, bundles of drying herbs on the table.
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Pot", clay, new Vector3(-0.45f, 0.95f, 0.05f), Vector3.zero, new Vector3(0.22f, 0.12f, 0.22f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Mortar", clay, new Vector3(0.1f, 0.89f, -0.12f), Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Pestle", log, new Vector3(0.14f, 0.97f, -0.12f), new Vector3(0f, 0f, 25f), new Vector3(0.03f, 0.09f, 0.03f));
                    for (int i = 0; i < 3; i++)
                    {
                        Material bunch = i == 1 ? yellow : leaf;
                        CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Bundle", bunch, new Vector3(0.35f + i * 0.13f, 0.87f, 0.12f), new Vector3(0f, i * 20f, 80f), new Vector3(0.07f, 0.16f, 0.07f));
                    }
                },
                root => root.AddComponent<TradeStation>().EditorConfigure(NAV.Gameplay.Npc.Jobs.NpcTradeKind.Herbalist));
            var pieceDatabase = AssetDatabase.LoadAssetAtPath<BuildingPieceDatabase>(PieceDatabasePath);
            CreatureLootSetup.AddToList(new SerializedObject(pieceDatabase), "_pieces", table);
            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(building), "_knownPieces", table);
            }

            // ---- herbs grow back (developer 2026-12-19: "травы не отрастают заново") ----
            TreeGrowthSystem trees = Object.FindAnyObjectByType<TreeGrowthSystem>(FindObjectsInactive.Include);
            if (trees != null)
            {
                PlantRegrowth regrowth = trees.GetComponent<PlantRegrowth>();
                if (regrowth == null)
                {
                    regrowth = trees.gameObject.AddComponent<PlantRegrowth>();
                }

                regrowth.EditorAddItems(new List<ItemDefinition> { plantain, wort, chamomile, yarrow }, RegrowDays);
                EditorUtility.SetDirty(regrowth);
            }
            else
            {
                Debug.LogWarning("HerbsSetup: no TreeGrowthSystem in the open scene - PlantRegrowth not added (open WorldGenTest and run again).");
            }

            // The player knows them from the start (the scene's PlayerCrafting).
            PlayerCrafting crafting = Object.FindAnyObjectByType<PlayerCrafting>(FindObjectsInactive.Include);
            if (crafting != null)
            {
                var craftingSerialized = new SerializedObject(crafting);
                foreach (RecipeDefinition recipe in recipes)
                {
                    CreatureLootSetup.AddToList(craftingSerialized, "_knownRecipes", recipe);
                }

                EditorSceneManager.MarkSceneDirty(crafting.gameObject.scene);
                EditorSceneManager.SaveScene(crafting.gameObject.scene);
            }
            else
            {
                Debug.LogWarning("HerbsSetup: no PlayerCrafting in the open scene - the remedy recipes aren't known to the player yet (open WorldGenTest and run again).");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("HerbsSetup: plantain, St John's wort, chamomile, yarrow (forests, plains, birch groves; grow back in 3 days); bandage, decoction, herbal tea at the workbench; the Herbalist's Table piece.");
        }

        internal static ItemDefinition Herb(string id, string name, string description, SerializedObject database, System.Action<Transform> model)
        {
            ItemDefinition herb = CreatureLootSetup.BuildItem(id, name, description, 50, 0.05f, model, Quaternion.Euler(-25f, 20f, 0f));
            LightenHerb(id, herb.WorldPrefab);
            CreatureLootSetup.AddToList(database, "_items", herb);
            return herb;
        }

        /// <summary>A herb lies in the world by the thousand: its primitive parts are merged into one mesh (a sub-mesh per
        /// material, one renderer), a LODGroup hides it when it is small on screen, and its body is kinematic and discrete
        /// - it grows in place (ItemPickup.SpawnInWorld makes a dropped one fall as usual).</summary>
        private static void LightenHerb(string id, GameObject prefabAsset)
        {
            if (!AssetDatabase.IsValidFolder(HerbMeshFolder))
            {
                System.IO.Directory.CreateDirectory(HerbMeshFolder);
                AssetDatabase.Refresh();
            }

            string path = AssetDatabase.GetAssetPath(prefabAsset);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var byMaterial = new Dictionary<Material, List<CombineInstance>>();
                var parts = new List<GameObject>();
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (filter.gameObject == root || renderer == null || filter.sharedMesh == null)
                    {
                        continue;
                    }

                    if (!byMaterial.TryGetValue(renderer.sharedMaterial, out List<CombineInstance> list))
                    {
                        list = new List<CombineInstance>();
                        byMaterial[renderer.sharedMaterial] = list;
                    }

                    list.Add(new CombineInstance { mesh = filter.sharedMesh, transform = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                    parts.Add(filter.gameObject);
                }

                if (parts.Count == 0)
                {
                    return;
                }

                // One sub-mesh per material, then one mesh of them all.
                var materials = new List<Material>();
                var subMeshes = new List<CombineInstance>();
                foreach (KeyValuePair<Material, List<CombineInstance>> pair in byMaterial)
                {
                    var subMesh = new Mesh();
                    subMesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    materials.Add(pair.Key);
                    subMeshes.Add(new CombineInstance { mesh = subMesh, transform = Matrix4x4.identity });
                }

                string meshPath = $"{HerbMeshFolder}/{id}_Combined.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    mesh = new Mesh();
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }

                mesh.Clear();
                mesh.name = $"{id}_Combined";
                mesh.CombineMeshes(subMeshes.ToArray(), false, false);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                foreach (CombineInstance sub in subMeshes)
                {
                    Object.DestroyImmediate(sub.mesh);
                }

                foreach (GameObject part in parts)
                {
                    Object.DestroyImmediate(part);
                }

                var model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                var meshRenderer = model.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterials = materials.ToArray();
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                LODGroup lod = root.GetComponent<LODGroup>();
                if (lod == null)
                {
                    lod = root.AddComponent<LODGroup>();
                }

                lod.SetLODs(new[] { new LOD(HerbCullScreenSize, new Renderer[] { meshRenderer }) });
                lod.RecalculateBounds();

                if (root.TryGetComponent(out Rigidbody body))
                {
                    body.isKinematic = true;
                    body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                }

                DyingPlantsSetup.Mark(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static ItemDefinition Remedy(string id, string name, string description, Material clay, Material liquid, Material cork,
            SerializedObject database, FoodDefinition food)
        {
            ItemDefinition remedy = CreatureLootSetup.BuildItem(id, name, description, 10, 0.3f,
                root =>
                {
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Cup", clay, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.1f, 0.05f, 0.1f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Brew", liquid, new Vector3(0f, 0.097f, 0f), Vector3.zero, new Vector3(0.085f, 0.004f, 0.085f));
                    CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Lid", cork, new Vector3(0.06f, 0.06f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.012f, 0.02f, 0.012f));
                }, Quaternion.Euler(-25f, 20f, 0f));
            var serialized = new SerializedObject(remedy);
            serialized.FindProperty("_category").enumValueIndex = (int)ItemCategory.Food;
            serialized.FindProperty("_food").objectReferenceValue = food;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            CreatureLootSetup.AddToList(database, "_items", remedy);
            return remedy;
        }

        internal static FoodDefinition Food(string name, float health, float stamina, float regen, float seconds)
        {
            string path = FoodFolder + name + ".asset";
            var food = AssetDatabase.LoadAssetAtPath<FoodDefinition>(path);
            if (food == null)
            {
                food = ScriptableObject.CreateInstance<FoodDefinition>();
                AssetDatabase.CreateAsset(food, path);
            }

            var serialized = new SerializedObject(food);
            serialized.FindProperty("_healthBonus").floatValue = health;
            serialized.FindProperty("_staminaBonus").floatValue = stamina;
            serialized.FindProperty("_healthRegenPerSecond").floatValue = regen;
            serialized.FindProperty("_durationSeconds").floatValue = seconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(food);
            return food;
        }

        internal static RecipeDefinition Recipe(string name, ItemDefinition output, int amount, WorkbenchDefinition station, params (ItemDefinition item, int amount)[] ingredients)
        {
            RecipeDefinition recipe = SmithingSetup.BuildRecipe(name, output, station, 1, ingredients);
            var serialized = new SerializedObject(recipe);
            // The English name as stored: DisplayName is already in the editor's language. Empty = the item's own name.
            serialized.FindProperty("_displayName").stringValue = amount > 1 ? $"{new SerializedObject(output).FindProperty("_displayName").stringValue} x{amount}" : string.Empty;
            serialized.FindProperty("_outputAmount").intValue = amount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(recipe);
            return recipe;
        }
    }
}
