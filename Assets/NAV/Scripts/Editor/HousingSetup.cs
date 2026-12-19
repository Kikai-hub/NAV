using System.Collections.Generic;
using System.IO;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using NAV.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace NAV.Editor
{
    /// <summary>
    /// Houses, VILLAGE_PLAN V7 - NAV > Settlement > Set Up Housing (re-run to rebuild in place):
    /// <list type="bullet">
    /// <item>the <b>Community Chest</b> piece (a copy of the chest with CommunityChest - the village's
    /// store; 12 wood + 2 resin, needs a workbench) and the <b>House Plot</b> post (a stake with a sign,
    /// HousePlot; 2 wood), both in the BuildingPieceDatabase and the open scene's PlayerBuilding;</item>
    /// <item>the blueprint <b>Blueprint_SmallHut</b> "Малая изба" - 2x2 wood foundations, 7 walls + a door
    /// facing the plot's post, 4 gable halves, 4 roof slopes, a bed (laid out on the pieces' 2 m snap grid,
    /// in build order). The WoodRoof / WoodGable prefabs' colliders and ridge/top snaps faced the other way
    /// from their look (2026-12-18) - they were turned to match the look once, by hand.</item>
    /// <item>in the open scene: HousingSystem + ConstructionSystem + BlueprintPlacer on the Settlement object
    /// (piece database, blueprints, the player's input) and the carpenter's panel (CarpenterPanel) on "Story UI".</item>
    /// </list>
    /// NAV > Settlement > Capture Blueprint From Selection makes a blueprint from built pieces (select the
    /// house plot post first - it is the origin - then the pieces; in Play Mode).
    /// </summary>
    internal static class HousingSetup
    {
        private const string BuildingFolder = "Assets/NAV/ScriptableObjects/Building";
        private const string PrefabFolder = "Assets/NAV/Prefabs/Build";
        private const string BlueprintFolder = "Assets/NAV/ScriptableObjects/Settlement/Blueprints";
        private const string ChestPrefabPath = PrefabFolder + "/WoodChest.prefab";
        private const string ChestPiecePath = BuildingFolder + "/WoodChestPiece.asset";
        private const string CommunityPrefabPath = PrefabFolder + "/CommunityChest.prefab";
        private const int CommunityChestSlots = 30;
        private const string CommunityPiecePath = BuildingFolder + "/CommunityChestPiece.asset";
        private const string PlotPrefabPath = PrefabFolder + "/HousePlotPost.prefab";
        private const string PlotPiecePath = BuildingFolder + "/HousePlotPostPiece.asset";
        private const string SmallHutPath = BlueprintFolder + "/Blueprint_SmallHut.asset";
        private const string DatabasePath = "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset";
        private const string ItemDatabasePath = "Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset";
        private const string WoodMaterialPath = "Assets/NAV/Materials/Building/PineLog_material.mat";
        private const string PlankMaterialPath = "Assets/NAV/Materials/Building/Plank_material.mat";
        private const string JournalStylePath = "Assets/NAV/Scripts/UI/QuestJournal.uss";
        private const string IconFolder = "Assets/NAV/Art/Icons";

        [MenuItem("NAV/Settlement/Set Up Housing")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("HousingSetup: exit Play Mode first.");
                return;
            }

            var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            ItemDefinition wood = items != null ? items.Get("wood") : null;
            ItemDefinition resin = items != null ? items.Get("Resin") : null;
            if (wood == null)
            {
                Debug.LogError("HousingSetup: no 'wood' item in the item database.");
                return;
            }

            BuildingPieceDefinition chest = BuildCommunityChest(wood, resin);
            BuildingPieceDefinition plot = BuildPlotPost(wood);
            HouseBlueprint hut = BuildSmallHut();

            var database = AssetDatabase.LoadAssetAtPath<BuildingPieceDatabase>(DatabasePath);
            SettlementSetup.AddToList(new SerializedObject(database), "_pieces", chest);
            SettlementSetup.AddToList(new SerializedObject(database), "_pieces", plot);
            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building != null)
            {
                SettlementSetup.AddToList(new SerializedObject(building), "_knownPieces", chest);
                SettlementSetup.AddToList(new SerializedObject(building), "_knownPieces", plot);
            }

            AssetDatabase.SaveAssets();
            string scene = SetUpScene(database, hut);
            Debug.Log($"HousingSetup: Community Chest, House Plot post, {SmallHutPath} ({hut.Pieces.Count} pieces); {scene}. Save the scene.");
        }

        // ---- pieces ----

        private static BuildingPieceDefinition BuildCommunityChest(ItemDefinition wood, ItemDefinition resin)
        {
            BuildingPieceDefinition definition = GetOrCreate<BuildingPieceDefinition>(CommunityPiecePath);
            var chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefabPath);
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "CommunityChest";
            GameObject prefab;
            try
            {
                if (root.GetComponent<CommunityChest>() == null)
                {
                    root.AddComponent<CommunityChest>();
                }

                var container = new SerializedObject(root.GetComponent<StorageContainer>());
                container.FindProperty("_title").stringValue = "Community Chest";
                // The village's stock (developer 2026-12-19: "общий сундук мал ... 30 слотов, на первое время").
                container.FindProperty("_capacity").intValue = CommunityChestSlots;
                container.ApplyModifiedPropertiesWithoutUndo();
                var piece = new SerializedObject(root.GetComponent<BuildingPiece>());
                piece.FindProperty("_definition").objectReferenceValue = definition;
                piece.ApplyModifiedPropertiesWithoutUndo();

                // A carved band round the lid so it reads as the village's, not the player's chest.
                Material plank = AssetDatabase.LoadAssetAtPath<Material>(PlankMaterialPath);
                Renderer body = root.GetComponentInChildren<Renderer>();
                Bounds bounds = body != null ? body.bounds : new Bounds(root.transform.position + Vector3.up * 0.4f, new Vector3(1f, 0.8f, 0.6f));
                GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
                band.name = "VillageBand";
                Object.DestroyImmediate(band.GetComponent<Collider>());
                band.transform.SetParent(root.transform, false);
                band.transform.position = new Vector3(bounds.center.x, bounds.max.y + 0.03f, bounds.center.z);
                band.transform.localScale = new Vector3(bounds.size.x * 0.9f, 0.06f, 0.12f);
                band.GetComponent<Renderer>().sharedMaterial = plank;

                prefab = PrefabUtility.SaveAsPrefabAsset(root, CommunityPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            var chestPiece = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(ChestPiecePath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "CommunityChestPiece";
            serialized.FindProperty("_displayName").stringValue = "Community Chest";
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_requiresWorkbench").boolValue = true;
            serialized.FindProperty("_icon").objectReferenceValue = chestPiece != null ? new SerializedObject(chestPiece).FindProperty("_icon").objectReferenceValue : null;
            SetCost(serialized, (wood, 12), (resin, 2));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static BuildingPieceDefinition BuildPlotPost(ItemDefinition wood)
        {
            BuildingPieceDefinition definition = GetOrCreate<BuildingPieceDefinition>(PlotPiecePath);
            Material woodMaterial = AssetDatabase.LoadAssetAtPath<Material>(WoodMaterialPath);
            Material plank = AssetDatabase.LoadAssetAtPath<Material>(PlankMaterialPath) ?? woodMaterial;
            var root = new GameObject("HousePlotPost");
            GameObject prefab;
            try
            {
                GameObject stake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stake.name = "Stake";
                Object.DestroyImmediate(stake.GetComponent<Collider>());
                stake.transform.SetParent(root.transform, false);
                stake.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                stake.transform.localScale = new Vector3(0.1f, 0.6f, 0.1f);
                stake.GetComponent<Renderer>().sharedMaterial = woodMaterial;

                GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sign.name = "Sign";
                Object.DestroyImmediate(sign.GetComponent<Collider>());
                sign.transform.SetParent(root.transform, false);
                sign.transform.localPosition = new Vector3(0f, 1.05f, 0.06f);
                sign.transform.localScale = new Vector3(0.5f, 0.3f, 0.04f);
                sign.GetComponent<Renderer>().sharedMaterial = plank;

                // One collider for aiming (E) and demolishing; small, so the house can stand right by it.
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.65f, 0f);
                box.size = new Vector3(0.5f, 1.3f, 0.2f);

                var piece = root.AddComponent<BuildingPiece>();
                var pieceSerialized = new SerializedObject(piece);
                pieceSerialized.FindProperty("_definition").objectReferenceValue = definition;
                pieceSerialized.ApplyModifiedPropertiesWithoutUndo();
                root.AddComponent<HousePlot>();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, PlotPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "HousePlotPostPiece";
            serialized.FindProperty("_displayName").stringValue = "House Plot";
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_requiresWorkbench").boolValue = false;
            serialized.FindProperty("_directional").boolValue = true;
            SetCost(serialized, (wood, 2));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Directory.CreateDirectory(IconFolder);
            serialized.FindProperty("_icon").objectReferenceValue = SettlementSetup.RenderIcon(prefab, IconFolder + "/Icon_HousePlot.png");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static void SetCost(SerializedObject definition, params (ItemDefinition item, int amount)[] cost)
        {
            SerializedProperty list = definition.FindProperty("_cost");
            var parts = new List<(ItemDefinition, int)>();
            foreach (var part in cost)
            {
                if (part.item != null)
                {
                    parts.Add(part);
                }
            }

            list.arraySize = parts.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("_item").objectReferenceValue = parts[i].Item1;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("_amount").intValue = parts[i].Item2;
            }
        }

        // ---- the small hut ----

        /// <summary>
        /// A 4 x 4 m hut on the 2 m snap grid, in front of the plot's post (the post at the origin, the
        /// house from z = 1 to z = 5): wood foundations (top at 0.1), walls (centred, 2 x 2 m) with the door
        /// in the back wall facing the post, gable halves (high end at their local -x) on the left and right
        /// walls, roof slopes (eave at the wall top, ridge 2 m in and 2 m up) meeting over the middle, and a
        /// bed along the front wall.
        /// </summary>
        private static HouseBlueprint BuildSmallHut()
        {
            HouseBlueprint blueprint = GetOrCreate<HouseBlueprint>(SmallHutPath);
            const float back = 1f, front = 5f, centre = 3f;
            const float floor = 0.1f, wallY = floor + 1f, top = floor + 2f;
            var pieces = new List<HouseBlueprint.Piece>();

            void Add(string id, float x, float y, float z, float yaw) =>
                pieces.Add(new HouseBlueprint.Piece { PieceId = id, Position = new Vector3(x, y, z), Rotation = Quaternion.Euler(0f, yaw, 0f) });

            foreach (float x in new[] { -1f, 1f })
            {
                foreach (float z in new[] { centre - 1f, centre + 1f })
                {
                    Add("WoodFoundationPiece", x, 0f, z, 0f);
                }
            }

            // Walls: front (x = -1, 1), the right side, the left side, the back left - the door last.
            Add("WoodWallPiece", -1f, wallY, front, 0f);
            Add("WoodWallPiece", 1f, wallY, front, 0f);
            Add("WoodWallPiece", 2f, wallY, centre - 1f, 90f);
            Add("WoodWallPiece", 2f, wallY, centre + 1f, 90f);
            Add("WoodWallPiece", -2f, wallY, centre - 1f, 90f);
            Add("WoodWallPiece", -2f, wallY, centre + 1f, 90f);
            Add("WoodWallPiece", -1f, wallY, back, 180f);

            // Gables: on each side wall two halves rising to the ridge over the middle (a gable's high end
            // is at its local +x - the prefab's look; its collider and Top snap were turned to match, 2026-12-18).
            foreach (float x in new[] { -2f, 2f })
            {
                Add("WoodGablePiece", x, top, centre + 1f, 90f);  // spans z = centre..front, high end at centre
                Add("WoodGablePiece", x, top, centre - 1f, -90f); // spans z = back..centre, high end at centre
            }

            // Roof slopes: eaves on the front and back wall tops, rising toward the local +z (the look - the
            // collider and ridge snaps were turned to match) to the ridge over the middle.
            foreach (float x in new[] { -1f, 1f })
            {
                Add("WoodRoofPiece", x, top, front, 180f);
                Add("WoodRoofPiece", x, top, back, 0f);
            }

            Add("WoodDoorPiece", 1f, wallY, back, 180f);
            // The bed's pivot is 0.25 m above its feet (2026-12-19: it stood sunk in the floor).
            Add("WoodBedPiece", -0.7f, floor + 0.25f, centre + 0.9f, 90f);

            blueprint.Set("SmallHut", "Small hut", pieces);
            EditorUtility.SetDirty(blueprint);
            return blueprint;
        }

        // ---- scene ----

        private static string SetUpScene(BuildingPieceDatabase database, HouseBlueprint hut)
        {
            Settlement settlement = Object.FindAnyObjectByType<Settlement>(FindObjectsInactive.Include);
            if (settlement == null)
            {
                return "no Settlement in the open scene (NAV > Settlement > Set Up Village) - scene not set up";
            }

            if (!settlement.TryGetComponent(out HousingSystem _))
            {
                settlement.gameObject.AddComponent<HousingSystem>();
            }

            if (!settlement.TryGetComponent(out ConstructionSystem construction))
            {
                construction = settlement.gameObject.AddComponent<ConstructionSystem>();
            }

            // Where the player puts a house for the carpenter (a ghost of the whole house, V7).
            if (!settlement.TryGetComponent(out BlueprintPlacer placer))
            {
                placer = settlement.gameObject.AddComponent<BlueprintPlacer>();
            }

            var placerSerialized = new SerializedObject(placer);
            placerSerialized.FindProperty("_input").objectReferenceValue = Object.FindAnyObjectByType<PlayerInputHandler>(FindObjectsInactive.Include);
            placerSerialized.FindProperty("_construction").objectReferenceValue = construction;
            placerSerialized.ApplyModifiedPropertiesWithoutUndo();

            var serialized = new SerializedObject(construction);
            serialized.FindProperty("_pieces").objectReferenceValue = database;
            SerializedProperty blueprints = serialized.FindProperty("_blueprints");
            bool listed = false;
            for (int i = 0; i < blueprints.arraySize; i++)
            {
                listed |= blueprints.GetArrayElementAtIndex(i).objectReferenceValue == hut;
            }

            if (!listed)
            {
                blueprints.arraySize++;
                blueprints.GetArrayElementAtIndex(blueprints.arraySize - 1).objectReferenceValue = hut;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            string panelNote = "no Story UI object (NAV > Story > Set Up Story) - no carpenter's panel";
            DialogueUIController storyUi = Object.FindAnyObjectByType<DialogueUIController>(FindObjectsInactive.Include);
            if (storyUi != null)
            {
                CarpenterPanel panel = storyUi.GetComponent<CarpenterPanel>();
                if (panel == null)
                {
                    panel = storyUi.gameObject.AddComponent<CarpenterPanel>();
                }

                var dialogue = new SerializedObject(storyUi);
                var panelSerialized = new SerializedObject(panel);
                panelSerialized.FindProperty("_panelSettings").objectReferenceValue = dialogue.FindProperty("_panelSettings").objectReferenceValue;
                panelSerialized.FindProperty("_input").objectReferenceValue = dialogue.FindProperty("_input").objectReferenceValue;
                panelSerialized.FindProperty("_style").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(JournalStylePath);
                panelSerialized.ApplyModifiedPropertiesWithoutUndo();
                panelNote = "carpenter's panel on 'Story UI'";
            }

            var save = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            if (save != null)
            {
                var saveSerialized = new SerializedObject(save);
                saveSerialized.FindProperty("_construction").objectReferenceValue = construction;
                saveSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(settlement.gameObject.scene);
            return $"HousingSystem + ConstructionSystem on '{settlement.name}', {panelNote}";
        }

        // ---- capture ----

        [MenuItem("NAV/Settlement/Capture Blueprint From Selection")]
        private static void Capture()
        {
            HousePlot origin = null;
            var pieces = new List<BuildingPiece>();
            foreach (GameObject selected in Selection.gameObjects)
            {
                if (origin == null && selected.TryGetComponent(out HousePlot plot))
                {
                    origin = plot;
                    continue;
                }

                foreach (BuildingPiece piece in selected.GetComponentsInChildren<BuildingPiece>())
                {
                    if (piece.Definition != null && piece.GetComponent<HousePlot>() == null && !pieces.Contains(piece))
                    {
                        pieces.Add(piece);
                    }
                }
            }

            if (origin == null || pieces.Count == 0)
            {
                EditorUtility.DisplayDialog("Capture Blueprint", "Select the house plot post and the house's pieces (in Play Mode, after building the house).", "OK");
                return;
            }

            // Build order: foundations and floors (lowest) first, then up the house; doors and beds last.
            Transform post = origin.transform;
            Quaternion unturn = Quaternion.Inverse(Quaternion.Euler(0f, post.eulerAngles.y, 0f));
            pieces.Sort((a, b) =>
            {
                int ra = Rank(a), rb = Rank(b);
                return ra != rb ? ra.CompareTo(rb) : a.transform.position.y.CompareTo(b.transform.position.y);
            });

            var list = new List<HouseBlueprint.Piece>();
            foreach (BuildingPiece piece in pieces)
            {
                list.Add(new HouseBlueprint.Piece
                {
                    PieceId = piece.Definition.Id,
                    Position = unturn * (piece.transform.position - post.position),
                    Rotation = unturn * piece.transform.rotation,
                });
            }

            Directory.CreateDirectory(BlueprintFolder);
            string path = AssetDatabase.GenerateUniqueAssetPath(BlueprintFolder + "/Blueprint_Captured.asset");
            var blueprint = ScriptableObject.CreateInstance<HouseBlueprint>();
            blueprint.Set(Path.GetFileNameWithoutExtension(path), "House", list);
            AssetDatabase.CreateAsset(blueprint, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = blueprint;
            Debug.Log($"Capture Blueprint: {list.Count} pieces -> {path}. Add it to the ConstructionSystem's Blueprints (Settlement object) and give it a name.");
        }

        private static int Rank(BuildingPiece piece)
        {
            if (piece.GetComponentInChildren<Bed>() != null)
            {
                return 3;
            }

            if (piece.GetComponentInChildren<BuildingDoor>() != null)
            {
                return 2;
            }

            return piece.GetComponentInChildren<StorageContainer>() != null ? 2 : 1;
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }
    }
}
