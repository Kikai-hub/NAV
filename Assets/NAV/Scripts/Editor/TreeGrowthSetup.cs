using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.World.Trees;

namespace NAV.Editor
{
    /// <summary>
    /// Sets up planting and tree growth (VILLAGE_PLAN V2, TREE_PRODUCTION_PLAN 5) for the demo's
    /// three species - birch, spruce, oak:
    ///  - a placeholder sapling model per species (Prefabs/World/Trees/Sapling_&lt;Species&gt;: the
    ///    species' own tree, its LOD0 only, 0.9 m tall, pivot at the base, no colliders) - until the
    ///    developer's sapling models exist;
    ///  - the sapling items (ScriptableObjects/Items/Sapling&lt;Species&gt;, Plantable, stack 20) with a
    ///    world pickup and a held model (the same little tree), icons, in DefaultItemDatabase;
    ///  - the species (ScriptableObjects/World/Trees/&lt;Species&gt;): the mature *_WoodNode prefabs it
    ///    grows into (and whose felling may drop its sapling), 5 + 10 growing days, 50% drop chance;
    ///  - in the open scene a "TreeGrowth" object (TreeGrowthSystem) wired to the SaveManager, and
    ///    PlayerTreePlanting on the player.
    /// Re-run to rebuild in place. Save the scene afterwards.
    /// </summary>
    internal static class TreeGrowthSetup
    {
        private const string SaplingPrefabFolder = "Assets/NAV/Prefabs/World/Trees";
        private const string ItemPrefabFolder = "Assets/NAV/Prefabs/Item";
        private const string HeldPrefabFolder = "Assets/NAV/Prefabs/Item/Held";
        private const string ItemFolder = "Assets/NAV/ScriptableObjects/Items";
        private const string SpeciesFolder = "Assets/NAV/ScriptableObjects/World/Trees";
        private const string IconFolder = "Assets/NAV/Art/Icons";
        private const string ItemDatabasePath = "Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset";
        private const float SaplingHeight = 0.9f;
        private const float PickupHeight = 0.55f;
        private const float HeldHeight = 0.5f;

        private struct Spec
        {
            public string Species;      // asset/id stem: Birch, Spruce, Oak
            public string ItemName;     // English item name (localization key)
            public string Description;
            public string[] Mature;     // mature prefab paths
        }

        private static readonly Spec[] Specs =
        {
            new Spec
            {
                Species = "Birch", ItemName = "Birch Sapling",
                Description = "A young birch dug up with its roots. Plant it in the ground: in a few days a birch grows there. Winter halts it.",
                Mature = new[]
                {
                    "Assets/NAV/Prefabs/World/Vegetation/Birch_A_WoodNode.prefab",
                    "Assets/NAV/Prefabs/World/Vegetation/Birch_B_WoodNode.prefab",
                    "Assets/NAV/Prefabs/World/Vegetation/Birch_C_WoodNode.prefab",
                },
            },
            new Spec
            {
                Species = "Spruce", ItemName = "Spruce Sapling",
                Description = "A young spruce dug up with its roots. Plant it in the ground: in a few days a spruce grows there. Winter halts it.",
                Mature = new[] { "Assets/NAV/Prefabs/World/UNS_Spruce_WoodNode.prefab" },
            },
            new Spec
            {
                Species = "Oak", ItemName = "Oak Sapling",
                Description = "A young oak dug up with its roots. Plant it in the ground: in a few days an oak grows there. Winter halts it.",
                Mature = new[] { "Assets/NAV/Prefabs/World/Vegetation/OldOak_WoodNode.prefab" },
            },
        };

        [MenuItem("NAV/World/Set Up Tree Growth")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("TreeGrowthSetup: exit Play Mode first.");
                return;
            }

            EnsureFolder(SaplingPrefabFolder);
            EnsureFolder(HeldPrefabFolder);
            EnsureFolder(SpeciesFolder);

            var allSpecies = new List<TreeSpeciesDefinition>();
            var log = new List<string>();
            foreach (Spec spec in Specs)
            {
                var mature = new List<GameObject>();
                foreach (string path in spec.Mature)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        Debug.LogError($"TreeGrowthSetup: {path} not found - {spec.Species} grows into the others only.");
                        continue;
                    }

                    mature.Add(prefab);
                }

                if (mature.Count == 0)
                {
                    continue;
                }

                GameObject sapling = SaveMiniTree(mature[0], SaplingHeight, $"{SaplingPrefabFolder}/Sapling_{spec.Species}.prefab", false, null);
                ItemDefinition item = GetOrCreate<ItemDefinition>($"{ItemFolder}/Sapling{spec.Species}.asset");
                GameObject pickup = SaveMiniTree(mature[0], PickupHeight, $"{ItemPrefabFolder}/Sapling{spec.Species}_item.prefab", true, item);
                GameObject held = SaveMiniTree(mature[0], HeldHeight, $"{HeldPrefabFolder}/Sapling{spec.Species}_held.prefab", false, null);

                var itemSerialized = new SerializedObject(item);
                itemSerialized.FindProperty("_id").stringValue = $"Sapling{spec.Species}";
                itemSerialized.FindProperty("_displayName").stringValue = spec.ItemName;
                itemSerialized.FindProperty("_description").stringValue = spec.Description;
                itemSerialized.FindProperty("_category").enumValueIndex = (int)ItemCategory.Resource;
                itemSerialized.FindProperty("_maxStackSize").intValue = 20;
                itemSerialized.FindProperty("_weight").floatValue = 0.3f;
                itemSerialized.FindProperty("_worldPrefab").objectReferenceValue = pickup;
                itemSerialized.FindProperty("_heldPrefab").objectReferenceValue = held;
                itemSerialized.FindProperty("_plantable").boolValue = true;
                itemSerialized.FindProperty("_icon").objectReferenceValue = RenderIcon(held, $"{IconFolder}/Icon_Sapling{spec.Species}.png");
                itemSerialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
                AddToList(new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(ItemDatabasePath)), "_items", item);

                TreeSpeciesDefinition species = GetOrCreate<TreeSpeciesDefinition>($"{SpeciesFolder}/{spec.Species}.asset");
                var speciesSerialized = new SerializedObject(species);
                speciesSerialized.FindProperty("_id").stringValue = spec.Species;
                speciesSerialized.FindProperty("_displayName").stringValue = spec.Species;
                speciesSerialized.FindProperty("_saplingItem").objectReferenceValue = item;
                speciesSerialized.FindProperty("_saplingPrefab").objectReferenceValue = sapling;
                SerializedProperty list = speciesSerialized.FindProperty("_maturePrefabs");
                list.arraySize = mature.Count;
                for (int i = 0; i < mature.Count; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = mature[i];
                }

                speciesSerialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(species);
                allSpecies.Add(species);
                log.Add($"{spec.Species} ({mature.Count} tree models)");
            }

            string sceneNote = SetUpScene(allSpecies);
            AssetDatabase.SaveAssets();
            Debug.Log($"TreeGrowthSetup: {string.Join(", ", log)}; {sceneNote}. Save the scene.");
        }

        private static string SetUpScene(List<TreeSpeciesDefinition> species)
        {
            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building == null)
            {
                return "no player in the open scene - scene not set up";
            }

            TreeGrowthSystem growth = Object.FindAnyObjectByType<TreeGrowthSystem>(FindObjectsInactive.Include);
            if (growth == null)
            {
                var go = new GameObject("TreeGrowth");
                Undo.RegisterCreatedObjectUndo(go, "TreeGrowth");
                growth = go.AddComponent<TreeGrowthSystem>();
            }

            var serialized = new SerializedObject(growth);
            SerializedProperty list = serialized.FindProperty("_species");
            list.arraySize = species.Count;
            for (int i = 0; i < species.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = species[i];
            }

            serialized.FindProperty("_clock").objectReferenceValue = Object.FindAnyObjectByType<NAV.World.TimeOfDay.WorldClock>(FindObjectsInactive.Include);
            serialized.FindProperty("_world").objectReferenceValue = Object.FindAnyObjectByType<NAV.World.Generation.WorldGenerator>(FindObjectsInactive.Include);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SaveManager saveManager = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            if (saveManager != null)
            {
                var saveSerialized = new SerializedObject(saveManager);
                saveSerialized.FindProperty("_treeGrowth").objectReferenceValue = growth;
                saveSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject player = building.gameObject;
            PlayerTreePlanting planting = player.GetComponent<PlayerTreePlanting>();
            if (planting == null)
            {
                planting = Undo.AddComponent<PlayerTreePlanting>(player);
            }

            var plantingSerialized = new SerializedObject(planting);
            plantingSerialized.FindProperty("_cameraTransform").objectReferenceValue = new SerializedObject(building).FindProperty("_cameraTransform").objectReferenceValue;
            plantingSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(growth.gameObject.scene);
            return $"'{growth.name}' with {species.Count} species, PlayerTreePlanting on '{player.name}'" + (saveManager != null ? ", wired to the SaveManager" : " (no SaveManager!)");
        }

        /// <summary>A little copy of a tree prefab - only its LOD0 meshes (no LODs, impostor,
        /// colliders or behaviours), height metres tall, pivot at the base centre. pickup: a
        /// physical world item (box collider, rigidbody, ItemPickup of item).</summary>
        private static GameObject SaveMiniTree(GameObject tree, float height, string path, bool pickup, ItemDefinition item)
        {
            GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(tree);
            PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.transform.localScale = Vector3.one;

            var keep = new HashSet<Renderer>();
            LODGroup lodGroup = copy.GetComponent<LODGroup>();
            if (lodGroup != null && lodGroup.lodCount > 0)
            {
                foreach (Renderer renderer in lodGroup.GetLODs()[0].renderers)
                {
                    if (renderer != null)
                    {
                        keep.Add(renderer);
                    }
                }
            }

            foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true))
            {
                if (keep.Count > 0 && !keep.Contains(renderer))
                {
                    Object.DestroyImmediate(renderer.GetComponent<MeshFilter>());
                    Object.DestroyImmediate(renderer);
                }
            }

            // Everything but transforms and the kept meshes goes (LODGroup, ResourceNode, colliders...):
            // behaviours first, since some of them require the colliders/rigidbodies.
            foreach (Behaviour behaviour in copy.GetComponentsInChildren<Behaviour>(true))
            {
                Object.DestroyImmediate(behaviour);
            }

            foreach (Component component in copy.GetComponentsInChildren<Component>(true))
            {
                if (component is Transform || component is MeshFilter || component is MeshRenderer)
                {
                    continue;
                }

                Object.DestroyImmediate(component);
            }

            Bounds bounds = default;
            bool any = false;
            foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true))
            {
                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            copy.transform.SetParent(visual, false);
            copy.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            float scale = any && bounds.size.y > 0.01f ? height / bounds.size.y : 1f;
            visual.localScale = Vector3.one * scale;

            if (pickup)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, height * 0.5f, 0f);
                box.size = new Vector3(Mathf.Max(0.12f, bounds.size.x * scale * 0.6f), height, Mathf.Max(0.12f, bounds.size.z * scale * 0.6f));
                var body = root.AddComponent<Rigidbody>();
                body.mass = 0.5f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var itemPickup = root.AddComponent<ItemPickup>();
                var pickupSerialized = new SerializedObject(itemPickup);
                pickupSerialized.FindProperty("_definition").objectReferenceValue = item;
                pickupSerialized.FindProperty("_quantity").intValue = 1;
                pickupSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Sprite RenderIcon(GameObject prefab, string path)
        {
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            byte[] png;
            try
            {
                Quaternion view = Quaternion.Euler(-15f, 0f, 0f) * Quaternion.Euler(0f, 30f, 0f);
                png = ItemIconRenderer.RenderIcon(prefab, view);
                if (IsEmpty(png))
                {
                    png = ItemIconRenderer.RenderIcon(prefab, view); // a just-saved prefab's first render can be empty
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }

            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path);
            ItemIconRenderer.ConfigureSprite(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool IsEmpty(byte[] png)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(png);
            bool empty = true;
            foreach (Color32 pixel in texture.GetPixels32())
            {
                if (pixel.a > 20)
                {
                    empty = false;
                    break;
                }
            }

            Object.DestroyImmediate(texture);
            return empty;
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void AddToList(SerializedObject owner, string listName, Object item)
        {
            SerializedProperty list = owner.FindProperty(listName);
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == item)
                {
                    return;
                }
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
            owner.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(owner.targetObject);
        }
    }
}
