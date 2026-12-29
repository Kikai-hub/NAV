using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The wood porch, крыльцо (roadmap 2026-10-24, made 2026-12-29) - NAV > Building > Set Up Porch: cheap steps for
    /// tier 1. On a slope a floor stands up to 1.5 m above the ground at the door and the player (step 0.3 m) couldn't
    /// get in. Twelve 25 cm steps, 2 m wide; the root is the middle of the top back edge, the steps go down to +Z. What
    /// is not needed goes into the ground. One snap point: the top edge, onto a floor's edge (Leads Out).
    /// </summary>
    internal static class PorchSetup
    {
        private const string Materials = "Assets/NAV/Materials/Building/";
        private const int Steps = 12;
        private const float Rise = 0.25f;
        private const float Tread = 0.3f;

        [MenuItem("NAV/Building/Set Up Porch")]
        internal static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("PorchSetup: exit Play Mode first.");
                return;
            }

            var wood = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/NAV/ScriptableObjects/Items/Wood.asset");
            BuildingPieceDefinition piece = OakSetup.Piece("WoodPorch", "Wood Porch", new[] { (wood, 4) }, null, 0, BuildModel, null);
            var serialized = new SerializedObject(piece);
            serialized.FindProperty("_leadsOut").boolValue = true;
            serialized.FindProperty("_rotsInRain").boolValue = true;
            serialized.FindProperty("_maxHealth").floatValue = 100f;
            serialized.FindProperty("_structureMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<StructureMaterial>("Assets/NAV/ScriptableObjects/Building/Structure_Spruce.asset");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(piece);

            CreatureLootSetup.AddToList(new SerializedObject(AssetDatabase.LoadAssetAtPath<BuildingPieceDatabase>(
                "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset")), "_pieces", piece);
            PlayerBuilding building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            if (building != null)
            {
                CreatureLootSetup.AddToList(new SerializedObject(building), "_knownPieces", piece);
                EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
                EditorSceneManager.SaveScene(building.gameObject.scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("PorchSetup: done.", piece);
        }

        private static void BuildModel(Transform root)
        {
            Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Materials}{name}.mat");
            Material plank = Load("Plank_material"), log = Load("PineLog_material"), end = Load("LogEnd_material");
            for (int i = 0; i < Steps; i++)
            {
                float top = -Rise * (i + 1);
                float z = Tread * i;
                // Solid: a block down to the step below; seen: two boards on a cross log.
                var solid = new GameObject($"Step{i}");
                solid.transform.SetParent(root, false);
                var box = solid.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, top - Rise * 0.5f, z + Tread * 0.5f);
                box.size = new Vector3(2f, Rise, Tread + 0.02f);
                for (int board = 0; board < 2; board++)
                {
                    Look(root, PrimitiveType.Cube, $"Board{i}{board}", (i + board) % 2 == 0 ? plank : log,
                        new Vector3(0f, top - 0.03f, z + Tread * (0.27f + 0.5f * board)), Vector3.zero, new Vector3(1.94f + 0.05f * board, 0.06f, Tread * 0.47f));
                }

                Look(root, PrimitiveType.Cylinder, $"Bearer{i}", log, new Vector3(0f, top - 0.15f, z + Tread * 0.5f), new Vector3(0f, 0f, 90f), new Vector3(0.2f, 0.92f, 0.2f));
            }

            // The strings: a log down each side, along the steps.
            float run = Steps * Tread, drop = Steps * Rise;
            float length = Mathf.Sqrt(run * run + drop * drop) + 0.15f;
            float slope = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
            foreach (float x in new[] { -0.98f, 0.98f })
            {
                var middle = new Vector3(x, -drop * 0.5f - 0.16f, run * 0.5f);
                Look(root, PrimitiveType.Cylinder, "String", log, middle, new Vector3(90f + slope, 0f, 0f), new Vector3(0.18f, length * 0.5f, 0.18f));
                Vector3 along = Quaternion.Euler(slope, 0f, 0f) * Vector3.forward * (length * 0.5f + 0.005f);
                Look(root, PrimitiveType.Cylinder, "StringEnd", end, middle + along, new Vector3(90f + slope, 0f, 0f), new Vector3(0.165f, 0.006f, 0.165f));
            }

            OakSetup.Snap(root, "SnapPoint_Top", Vector3.zero, 0f, BuildingSnapPoint.SnapKind.Edge);
        }

        private static void Look(Transform root, PrimitiveType type, string name, Material material, Vector3 at, Vector3 euler, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(root, false);
            part.transform.localPosition = at;
            part.transform.localEulerAngles = euler;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
