using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;

namespace NAV.Editor
{
    /// <summary>
    /// Builds the bed building piece (STEAM_DEMO_PLAN stage 1b, developer 2026-11-30: sleep skips
    /// the night, the bed you slept in is your respawn point, available from tier 1). The visual
    /// is the developer's Tripo bed (TripoProps "WoodBed_A", since 2026-12-11); without it, the old
    /// placeholder from Unity cubes - a wooden frame with a headboard, a straw mattress, a fur
    /// blanket and a linen pillow.
    /// Prefabs/Build/WoodBed (BoxColliders + BuildingPiece + Bed), three materials under
    /// Materials/Building, the definition ScriptableObjects/Building/WoodBedPiece (10 wood +
    /// 2 hides, needs a workbench nearby), its icon, registration in BuildingPieceDatabase and
    /// the open scene's PlayerBuilding, and a PlayerSleep on the player (on its prefab when the
    /// scene's player is a prefab instance). Save the scene afterwards. Re-run to rebuild in place.
    /// The pivot is the centre of the 0.5 m tall bed body, so the floor is at local y = -0.25
    /// (Bed's wake offsets rely on that).
    /// </summary>
    internal static class BedSetup
    {
        private const string PrefabPath = "Assets/NAV/Prefabs/Build/WoodBed.prefab";
        private const string WorkbenchPrefabPath = "Assets/NAV/Prefabs/Build/WoodWorkbench.prefab";
        private const string StrawMaterialPath = "Assets/NAV/Materials/Building/BedStraw.mat";
        private const string LinenMaterialPath = "Assets/NAV/Materials/Building/BedLinen.mat";
        private const string FurMaterialPath = "Assets/NAV/Materials/Building/BedFur.mat";
        private const string DefinitionPath = "Assets/NAV/ScriptableObjects/Building/WoodBedPiece.asset";
        private const string WorkbenchDefinitionPath = "Assets/NAV/ScriptableObjects/Building/WoodWorkbenchPiece.asset";
        private const string HidePath = "Assets/NAV/ScriptableObjects/Items/Hide.asset";
        private const string DatabasePath = "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset";
        private const string IconPath = "Assets/NAV/Art/Icons/Icon_WoodBed.png";
        private const int WoodCost = 10;
        private const int HideCost = 2;

        private const float Width = 1.1f;
        private const float Length = 2.1f;
        private const float BodyHeight = 0.5f;

        // Tripo bed A (carved birds, fur blanket spread out); "WoodBed_B" is the sun-sign one with
        // a folded blanket - its mattress is lower, so it would need its own scale.
        private const string ModelKey = "WoodBed_A";
        private static readonly Vector3 ModelScale = new Vector3(1.75f, 1.81f, 2.1f);

        [MenuItem("NAV/Build/Build Bed")]
        private static void Build()
        {
            Material wood = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbenchPrefabPath).GetComponentInChildren<Renderer>().sharedMaterial;
            Material straw = GetOrCreateMaterial(wood, StrawMaterialPath, "BedStraw", new Color(0.7f, 0.6f, 0.38f), 0.1f);
            Material linen = GetOrCreateMaterial(wood, LinenMaterialPath, "BedLinen", new Color(0.86f, 0.82f, 0.72f), 0.15f);
            Material fur = GetOrCreateMaterial(wood, FurMaterialPath, "BedFur", new Color(0.3f, 0.22f, 0.16f), 0.05f);

            var definition = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(DefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<BuildingPieceDefinition>();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }

            GameObject prefab = BuildPrefab(wood, straw, linen, fur, definition);

            var workbenchDefinition = new SerializedObject(AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(WorkbenchDefinitionPath));
            Object woodItem = workbenchDefinition.FindProperty("_cost").GetArrayElementAtIndex(0).FindPropertyRelative("_item").objectReferenceValue;
            var hide = AssetDatabase.LoadAssetAtPath<ItemDefinition>(HidePath);
            if (woodItem == null || hide == null)
            {
                Debug.LogError($"BedSetup: wood (from {WorkbenchDefinitionPath}) or hide ({HidePath}) not found - the bed's cost is incomplete.");
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").stringValue = "WoodBedPiece";
            serialized.FindProperty("_displayName").stringValue = "Bed";
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_requiresWorkbench").boolValue = true;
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

            string sleepNote = AddPlayerSleep();
            AssetDatabase.SaveAssets();
            Debug.Log($"BedSetup: built {PrefabPath} and {DefinitionPath}" + (building != null ? $", added to '{building.name}'" : " (no PlayerBuilding in the open scene)") + $"; {sleepNote}. Save the scene.");
        }

        /// <summary>Rebuilds only the prefab (same path, same GUID) and its icon - used by
        /// NAV > World > Apply Tripo Props; definition, database and player stay as they are.</summary>
        internal static void RebuildPrefabAndIcon()
        {
            var definition = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(DefinitionPath);
            if (definition == null)
            {
                Debug.LogError("BedSetup: no WoodBedPiece yet - run NAV > Build > Build Bed first.");
                return;
            }

            Material wood = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbenchPrefabPath).GetComponentInChildren<Renderer>().sharedMaterial;
            GameObject prefab = BuildPrefab(wood, AssetDatabase.LoadAssetAtPath<Material>(StrawMaterialPath),
                AssetDatabase.LoadAssetAtPath<Material>(LinenMaterialPath), AssetDatabase.LoadAssetAtPath<Material>(FurMaterialPath), definition);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_icon").objectReferenceValue = RenderIcon(prefab);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static GameObject BuildPrefab(Material wood, Material straw, Material linen, Material fur, BuildingPieceDefinition definition)
        {
            var root = new GameObject("WoodBed");
            float floor = -BodyHeight * 0.5f;
            float halfW = Width * 0.5f - 0.04f;
            float halfL = Length * 0.5f - 0.04f;

            if (TripoProps.Has(ModelKey))
            {
                // The developer's Tripo bed (headboard towards -Z like the cubes): stretched to the
                // bed's length and width, its mattress top at the body's top, headboard ~1.14 m.
                TripoProps.Add(root.transform, ModelKey, new Vector3(0f, floor, 0f), Quaternion.identity, ModelScale, false);
            }
            else
            {
                BuildCubes(root.transform, wood, straw, linen, fur, floor, halfW, halfL);
            }

            var body = root.AddComponent<BoxCollider>();
            body.size = new Vector3(Width, BodyHeight, Length);
            var head = root.AddComponent<BoxCollider>();
            head.center = new Vector3(0f, floor + 0.55f, -halfL);
            head.size = new Vector3(Width + 0.04f, 1.1f, 0.14f);

            var piece = root.AddComponent<BuildingPiece>();
            var pieceSerialized = new SerializedObject(piece);
            pieceSerialized.FindProperty("_definition").objectReferenceValue = definition;
            pieceSerialized.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<Bed>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // The placeholder from cubes, used while the Tripo model is not in the project.
        private static void BuildCubes(Transform root, Material wood, Material straw, Material linen, Material fur, float floor, float halfW, float halfL)
        {
            // Legs (frame corners), side and foot rails, the board the mattress lies on.
            foreach (float x in new[] { -halfW, halfW })
            {
                foreach (float z in new[] { -halfL, halfL })
                {
                    AddCube(root.transform, "Leg", wood, new Vector3(x, floor + 0.15f, z), new Vector3(0.12f, 0.3f, 0.12f));
                }

                AddCube(root.transform, "SideRail", wood, new Vector3(x, floor + 0.22f, 0f), new Vector3(0.08f, 0.16f, Length - 0.1f));
            }

            AddCube(root.transform, "FootRail", wood, new Vector3(0f, floor + 0.22f, halfL), new Vector3(Width - 0.1f, 0.16f, 0.08f));
            AddCube(root.transform, "Board", wood, new Vector3(0f, floor + 0.2f, 0f), new Vector3(Width - 0.12f, 0.04f, Length - 0.12f));

            // Headboard: two tall posts and a plank between them.
            foreach (float x in new[] { -halfW, halfW })
            {
                AddCube(root.transform, "HeadPost", wood, new Vector3(x, floor + 0.55f, -halfL), new Vector3(0.12f, 1.1f, 0.12f));
            }

            AddCube(root.transform, "HeadBoard", wood, new Vector3(0f, floor + 0.72f, -halfL), new Vector3(Width - 0.1f, 0.42f, 0.06f));

            // Bedding: straw mattress, fur blanket over the lower part, linen pillow at the head.
            AddCube(root.transform, "Mattress", straw, new Vector3(0f, floor + 0.3f, 0.02f), new Vector3(Width - 0.14f, 0.16f, Length - 0.16f));
            AddCube(root.transform, "Blanket", fur, new Vector3(0f, floor + 0.4f, 0.38f), new Vector3(Width - 0.06f, 0.05f, 1.2f));
            AddCube(root.transform, "Pillow", linen, new Vector3(0f, floor + 0.42f, -0.72f), new Vector3(0.62f, 0.1f, 0.36f));
        }

        /// <summary>Puts a PlayerSleep on the scene's player - on its prefab when it is an instance.</summary>
        private static string AddPlayerSleep()
        {
            PlayerMotor motor = Object.FindAnyObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            if (motor == null)
            {
                return "no player in the open scene - PlayerSleep NOT added";
            }

            if (motor.GetComponent<PlayerSleep>() != null)
            {
                return "the player already has PlayerSleep";
            }

            if (PrefabUtility.IsPartOfPrefabInstance(motor.gameObject))
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(motor.gameObject);
                string path = AssetDatabase.GetAssetPath(source);
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                PlayerMotor inPrefab = contents.GetComponentInChildren<PlayerMotor>(true);
                if (inPrefab != null && inPrefab.GetComponent<PlayerSleep>() == null)
                {
                    inPrefab.gameObject.AddComponent<PlayerSleep>();
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                }

                PrefabUtility.UnloadPrefabContents(contents);
                return $"PlayerSleep added to the player prefab {path}";
            }

            Undo.AddComponent<PlayerSleep>(motor.gameObject);
            EditorSceneManager.MarkSceneDirty(motor.gameObject.scene);
            return $"PlayerSleep added to '{motor.name}' in the scene";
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

        private static Material GetOrCreateMaterial(Material template, string path, string name, Color color, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(template) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", null);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite RenderIcon(GameObject prefab)
        {
            // New URP materials compile asynchronously - rendered at once, the icon comes out empty.
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            byte[] png;
            try
            {
                png = ItemIconRenderer.RenderIcon(prefab, Quaternion.Euler(-28f, 0f, 0f) * Quaternion.Euler(0f, 145f, 0f));
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
            }

            File.WriteAllBytes(IconPath, png);
            AssetDatabase.ImportAsset(IconPath);
            ItemIconRenderer.ConfigureSprite(IconPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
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
