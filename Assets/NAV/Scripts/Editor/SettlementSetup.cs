using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;

namespace NAV.Editor
{
    /// <summary>
    /// Sets up the village foundation (VILLAGE_PLAN_v0.2 V1 + V3): the SettlementDefinition
    /// (ScriptableObjects/Settlement/SettlementTier1 - level 0 radius 25 m / 4 residents, level 1
    /// 35 m / 6), the chief's seat building piece (Prefabs/Build/ChiefSeat - a placeholder carved
    /// chair from Unity cubes with a fur on the seat, pivot at floor level; definition
    /// ScriptableObjects/Building/ChiefSeatPiece, 20 wood + 2 hides, needs a workbench nearby; its
    /// icon; registration in BuildingPieceDatabase and the open scene's PlayerBuilding), and in
    /// the open scene a "Settlement" object with the Settlement service (the palisade stake as the
    /// fence's placeholder post, the oak gate as its gates), wired to the SaveManager. Re-run to
    /// rebuild in place. Save the scene afterwards.
    /// </summary>
    internal static class SettlementSetup
    {
        private const string DefinitionFolder = "Assets/NAV/ScriptableObjects/Settlement";
        private const string SettlementDefinitionPath = DefinitionFolder + "/SettlementTier1.asset";
        private const string SeatPrefabPath = "Assets/NAV/Prefabs/Build/ChiefSeat.prefab";
        private const string SeatDefinitionPath = "Assets/NAV/ScriptableObjects/Building/ChiefSeatPiece.asset";
        private const string WorkbenchPrefabPath = "Assets/NAV/Prefabs/Build/WoodWorkbench.prefab";
        private const string WorkbenchDefinitionPath = "Assets/NAV/ScriptableObjects/Building/WoodWorkbenchPiece.asset";
        private const string FurMaterialPath = "Assets/NAV/Materials/Building/BedFur.mat";
        private const string HidePath = "Assets/NAV/ScriptableObjects/Items/Hide.asset";
        private const string DatabasePath = "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset";
        private const string PalisadePrefabPath = "Assets/NAV/Prefabs/Build/WoodPalisade.prefab";
        private const string GatePrefabPath = "Assets/NAV/Prefabs/Build/OakGate.prefab";
        private const string IconPath = "Assets/NAV/Art/Icons/Icon_ChiefSeat.png";
        private const int WoodCost = 20;
        private const int HideCost = 2;

        [MenuItem("NAV/Settlement/Set Up Village")]
        private static void SetUp()
        {
            SettlementDefinition rules = GetOrCreateRules();

            Material wood = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbenchPrefabPath).GetComponentInChildren<Renderer>().sharedMaterial;
            Material fur = AssetDatabase.LoadAssetAtPath<Material>(FurMaterialPath) ?? wood;
            if (fur == wood)
            {
                Debug.LogWarning($"SettlementSetup: {FurMaterialPath} not found (NAV > Build > Build Bed makes it) - the seat's fur is wood.");
            }

            var definition = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(SeatDefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<BuildingPieceDefinition>();
                AssetDatabase.CreateAsset(definition, SeatDefinitionPath);
            }

            GameObject prefab = BuildSeatPrefab(wood, fur, definition);

            var workbenchDefinition = new SerializedObject(AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(WorkbenchDefinitionPath));
            Object woodItem = workbenchDefinition.FindProperty("_cost").GetArrayElementAtIndex(0).FindPropertyRelative("_item").objectReferenceValue;
            var hide = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HidePath);
            if (woodItem == null || hide == null)
            {
                Debug.LogError($"SettlementSetup: wood (from {WorkbenchDefinitionPath}) or hide ({HidePath}) not found - the seat's cost is incomplete.");
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "ChiefSeatPiece";
            serialized.FindProperty("_displayName").stringValue = "Chief's Seat";
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_requiresWorkbench").boolValue = true;
            serialized.FindProperty("_directional").boolValue = true;
            SerializedProperty cost = serialized.FindProperty("_cost");
            cost.arraySize = 2;
            cost.GetArrayElementAtIndex(0).FindPropertyRelative("_item").objectReferenceValue = woodItem;
            cost.GetArrayElementAtIndex(0).FindPropertyRelative("_amount").intValue = WoodCost;
            cost.GetArrayElementAtIndex(1).FindPropertyRelative("_item").objectReferenceValue = hide;
            cost.GetArrayElementAtIndex(1).FindPropertyRelative("_amount").intValue = HideCost;
            serialized.FindProperty("_icon").objectReferenceValue = RenderIcon(prefab);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            AddToList(new SerializedObject(AssetDatabase.LoadAssetAtPath<BuildingPieceDatabase>(DatabasePath)), "_pieces", definition);

            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building != null)
            {
                AddToList(new SerializedObject(building), "_knownPieces", definition);
                EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
            }

            string sceneNote = SetUpScene(rules, building);
            AssetDatabase.SaveAssets();
            Debug.Log($"SettlementSetup: {SettlementDefinitionPath}, {SeatPrefabPath}, {SeatDefinitionPath}"
                + (building != null ? $", seat added to '{building.name}'" : " (no PlayerBuilding in the open scene)") + $"; {sceneNote}. Save the scene.");
        }

        private static SettlementDefinition GetOrCreateRules()
        {
            if (!AssetDatabase.IsValidFolder(DefinitionFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/ScriptableObjects", "Settlement");
            }

            var rules = AssetDatabase.LoadAssetAtPath<SettlementDefinition>(SettlementDefinitionPath);
            if (rules == null)
            {
                // The class's defaults are the plan's numbers (VILLAGE_PLAN 4).
                rules = ScriptableObject.CreateInstance<SettlementDefinition>();
                AssetDatabase.CreateAsset(rules, SettlementDefinitionPath);
            }

            return rules;
        }

        private static string SetUpScene(SettlementDefinition rules, PlayerBuilding building)
        {
            Settlement settlement = Object.FindAnyObjectByType<Settlement>(FindObjectsInactive.Include);
            if (settlement == null)
            {
                if (building == null)
                {
                    return "no world in the open scene - no Settlement object made";
                }

                var go = new GameObject("Settlement");
                Undo.RegisterCreatedObjectUndo(go, "Settlement");
                settlement = go.AddComponent<Settlement>();
            }

            var serialized = new SerializedObject(settlement);
            serialized.FindProperty("_definition").objectReferenceValue = rules;
            serialized.FindProperty("_fencePostPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PalisadePrefabPath);
            serialized.FindProperty("_gatePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(GatePrefabPath);
            serialized.FindProperty("_world").objectReferenceValue = Object.FindAnyObjectByType<NAV.World.Generation.WorldGenerator>(FindObjectsInactive.Include);
            serialized.FindProperty("_playerBuilding").objectReferenceValue = building;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SaveManager saveManager = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            if (saveManager != null)
            {
                var saveSerialized = new SerializedObject(saveManager);
                saveSerialized.FindProperty("_settlement").objectReferenceValue = settlement;
                saveSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(settlement.gameObject.scene);
            return $"'{settlement.name}' set up" + (saveManager != null ? " and wired to the SaveManager" : " (no SaveManager in the scene!)");
        }

        // The developer's Tripo throne (2026-12-11: carved bear heads and paws, bear fur on the seat),
        // facing +Z like the cube placeholder. Tripo's 1 m box is scaled to the plan's 1.6 m height.
        private const string ModelKey = "ChiefSeat";
        private const float ModelHeight = 1.6f;

        /// <summary>Rebuilds only the seat prefab (same path and GUID) and its icon - used by
        /// NAV > World > Apply Tripo Props; definitions, database and scene stay as they are.</summary>
        internal static void RebuildSeatPrefabAndIcon()
        {
            var definition = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(SeatDefinitionPath);
            if (definition == null)
            {
                Debug.LogError("SettlementSetup: no ChiefSeatPiece yet - run NAV > Settlement > Set Up Village first.");
                return;
            }

            Material wood = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbenchPrefabPath).GetComponentInChildren<Renderer>().sharedMaterial;
            Material fur = AssetDatabase.LoadAssetAtPath<Material>(FurMaterialPath) ?? wood;
            GameObject prefab = BuildSeatPrefab(wood, fur, definition);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_icon").objectReferenceValue = RenderIcon(prefab);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static GameObject BuildSeatPrefab(Material wood, Material fur, BuildingPieceDefinition definition)
        {
            if (!TripoProps.Has(ModelKey))
            {
                return BuildCubeSeatPrefab(wood, fur, definition);
            }

            var root = new GameObject("ChiefSeat");
            GameObject model = TripoProps.AddByHeight(root.transform, ModelKey, Vector3.zero, 0f, ModelHeight, false);
            Bounds bounds = model.GetComponent<MeshRenderer>().bounds;

            // One box round the whole throne (it is solid, nobody sits in it yet).
            var body = root.AddComponent<BoxCollider>();
            body.center = bounds.center;
            body.size = bounds.size;
            return SavePiece(root, definition);
        }

        private static GameObject SavePiece(GameObject root, BuildingPieceDefinition definition)
        {
            var piece = root.AddComponent<BuildingPiece>();
            var pieceSerialized = new SerializedObject(piece);
            pieceSerialized.FindProperty("_definition").objectReferenceValue = definition;
            pieceSerialized.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<ChiefSeat>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SeatPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // The placeholder from cubes while the Tripo model is not in the project: a carved chair
        // (~1.1 x 1.0 x 1.6 m) facing +Z; pivot at floor level.
        private static GameObject BuildCubeSeatPrefab(Material wood, Material fur, BuildingPieceDefinition definition)
        {
            var root = new GameObject("ChiefSeat");
            const float width = 1.0f;
            const float depth = 0.85f;
            const float seatHeight = 0.48f;
            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;

            // Plinth, legs, the seat board, the fur thrown over it.
            AddCube(root.transform, "Plinth", wood, new Vector3(0f, 0.06f, 0f), new Vector3(width + 0.16f, 0.12f, depth + 0.12f));
            foreach (float x in new[] { -halfW + 0.06f, halfW - 0.06f })
            {
                AddCube(root.transform, "LegFront", wood, new Vector3(x, 0.3f, halfD - 0.06f), new Vector3(0.12f, 0.36f, 0.12f));
            }

            AddCube(root.transform, "Seat", wood, new Vector3(0f, seatHeight, 0f), new Vector3(width, 0.08f, depth));
            AddCube(root.transform, "Fur", fur, new Vector3(0f, seatHeight + 0.06f, 0.04f), new Vector3(width - 0.12f, 0.05f, depth - 0.02f));
            AddCube(root.transform, "FurDrape", fur, new Vector3(0f, seatHeight - 0.12f, halfD + 0.02f), new Vector3(width - 0.2f, 0.28f, 0.04f));

            // Tall back: two posts with knobs (the carved beast heads to come), three slats between.
            foreach (float x in new[] { -halfW + 0.07f, halfW - 0.07f })
            {
                AddCube(root.transform, "BackPost", wood, new Vector3(x, 0.8f, -halfD + 0.07f), new Vector3(0.14f, 1.6f, 0.14f));
                AddCube(root.transform, "Knob", wood, new Vector3(x, 1.66f, -halfD + 0.07f), new Vector3(0.2f, 0.16f, 0.2f));
                AddCube(root.transform, "Armrest", wood, new Vector3(x, seatHeight + 0.26f, 0.02f), new Vector3(0.12f, 0.08f, depth - 0.04f));
                AddCube(root.transform, "ArmPost", wood, new Vector3(x, seatHeight + 0.13f, halfD - 0.08f), new Vector3(0.1f, 0.22f, 0.1f));
            }

            foreach (float y in new[] { 0.8f, 1.08f, 1.36f })
            {
                AddCube(root.transform, "BackSlat", wood, new Vector3(0f, y, -halfD + 0.07f), new Vector3(width - 0.2f, 0.16f, 0.06f));
            }

            AddCube(root.transform, "Crest", wood, new Vector3(0f, 1.56f, -halfD + 0.07f), new Vector3(width - 0.1f, 0.12f, 0.1f));

            var body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, seatHeight * 0.5f + 0.04f, 0f);
            body.size = new Vector3(width + 0.16f, seatHeight + 0.08f, depth + 0.12f);
            var back = root.AddComponent<BoxCollider>();
            back.center = new Vector3(0f, 0.86f, -halfD + 0.07f);
            back.size = new Vector3(width, 1.72f, 0.16f);
            return SavePiece(root, definition);
        }

        private static void AddCube(Transform parent, string name, Material material, Vector3 localPosition, Vector3 size)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = size;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        internal static Sprite RenderIcon(GameObject prefab, string iconPath = IconPath)
        {
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            byte[] png;
            try
            {
                // The very first render of a just-saved prefab came out empty (2026-12-11) - a second one works.
                Quaternion view = Quaternion.Euler(-20f, 0f, 0f) * Quaternion.Euler(0f, 210f, 0f);
                png = ItemIconRenderer.RenderIcon(prefab, view);
                if (IsEmpty(png))
                {
                    png = ItemIconRenderer.RenderIcon(prefab, view);
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }

            File.WriteAllBytes(iconPath, png);
            AssetDatabase.ImportAsset(iconPath);
            ItemIconRenderer.ConfigureSprite(iconPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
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

        internal static void AddToList(SerializedObject owner, string listName, Object item)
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
