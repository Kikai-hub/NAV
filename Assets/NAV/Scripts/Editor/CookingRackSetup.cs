using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Survival;
using NAV.Presentation.Building;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Cooking > Set Up Cooking Rack (developer, 2026-12-28): the таганок - crossed branches with a bar, three places
    /// for food, built over a campfire from wood anywhere. Takes over what the campfire's spit could cook and removes the spit;
    /// the main menu's campfire gets one too, with meat on it. Run it with WorldGenTest open, after Set Up Cooking and
    /// Set Up Meats. Other tools add dishes with AddRecipe. Safe to run again.
    /// </summary>
    internal static class CookingRackSetup
    {
        private const string RackPath = "Assets/NAV/Prefabs/Build/CookingRack.prefab";
        private const string CampfirePath = "Assets/NAV/Prefabs/Build/Campfire.prefab";
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string PieceDatabasePath = "Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset";
        private const string Items = "Assets/NAV/ScriptableObjects/Items/";
        private const int Places = 3;
        private const float BarHeight = 1.02f;
        private const float PlaceGap = 0.36f;

        [MenuItem("NAV/Cooking/Set Up Cooking Rack")]
        public static void SetUp()
        {
            var building = Object.FindAnyObjectByType<PlayerBuilding>(FindObjectsInactive.Include);
            var wood = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "Wood.asset");
            if (EditorApplication.isPlaying || building == null || wood == null)
            {
                Debug.LogError("CookingRackSetup: exit Play Mode and open WorldGenTest (it needs PlayerBuilding).");
                return;
            }

            List<(ItemDefinition raw, ItemDefinition cooked, float seconds)> dishes = Dishes();
            BuildingPieceDefinition piece = OakSetup.Piece("CookingRack", "Cooking Rack", new[] { (wood, 4) }, null, 0, Build, root => Equip(root, dishes));
            var serialized = new SerializedObject(piece);
            serialized.FindProperty("_requiresWorkbench").boolValue = false; // anywhere, like the campfire
            serialized.FindProperty("_standsOverFire").boolValue = true;
            serialized.FindProperty("_maxHealth").floatValue = 40f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            CreatureLootSetup.AddToList(new SerializedObject(AssetDatabase.LoadAssetAtPath<BuildingPieceDatabase>(PieceDatabasePath)), "_pieces", piece);
            CreatureLootSetup.AddToList(new SerializedObject(building), "_knownPieces", piece);
            RemoveSpit();
            EditorSceneManager.MarkSceneDirty(building.gameObject.scene);
            EditorSceneManager.SaveScene(building.gameObject.scene);
            AssetDatabase.SaveAssets();
            string menu = PatchMenu(piece.Prefab);
            Debug.Log($"CookingRackSetup: the rack cooks {dishes.Count} things; the campfire has no spit any more; menu: {menu}.");
        }

        /// <summary>Adds or changes one thing the rack can cook.</summary>
        internal static void AddRecipe(ItemDefinition raw, ItemDefinition cooked, float seconds)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RackPath) == null)
            {
                Debug.LogWarning($"CookingRackSetup: no {RackPath} yet - {raw.name} not added (run Set Up Cooking Rack, then this again).");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(RackPath);
            try
            {
                var serialized = new SerializedObject(root.GetComponent<CookingStation>());
                SerializedProperty list = serialized.FindProperty("_recipes");
                int at = 0;
                while (at < list.arraySize && list.GetArrayElementAtIndex(at).FindPropertyRelative("_input").objectReferenceValue != raw)
                {
                    at++;
                }

                if (at == list.arraySize)
                {
                    list.arraySize++;
                }

                Write(list.GetArrayElementAtIndex(at), raw, cooked, seconds);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RackPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Write(SerializedProperty entry, ItemDefinition raw, ItemDefinition cooked, float seconds)
        {
            entry.FindPropertyRelative("_input").objectReferenceValue = raw;
            entry.FindPropertyRelative("_output").objectReferenceValue = cooked;
            entry.FindPropertyRelative("_cookSeconds").floatValue = seconds;
        }

        /// <summary>What the rack cooks already, or - the first time - the campfire's spit.</summary>
        private static List<(ItemDefinition, ItemDefinition, float)> Dishes()
        {
            var dishes = new List<(ItemDefinition, ItemDefinition, float)>();
            var rack = AssetDatabase.LoadAssetAtPath<GameObject>(RackPath);
            GameObject from = rack != null ? rack : AssetDatabase.LoadAssetAtPath<GameObject>(CampfirePath);
            var station = from.GetComponentInChildren<CookingStation>(true);
            if (station == null)
            {
                Debug.LogError($"CookingRackSetup: nothing to cook found on {from.name}.");
                return dishes;
            }

            SerializedProperty list = new SerializedObject(station).FindProperty("_recipes");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                dishes.Add(((ItemDefinition)entry.FindPropertyRelative("_input").objectReferenceValue, (ItemDefinition)entry.FindPropertyRelative("_output").objectReferenceValue,
                    entry.FindPropertyRelative("_cookSeconds").floatValue));
            }

            return dishes;
        }

        // Pivot on the ground in the middle of the fire.
        private static void Build(Transform root)
        {
            Material bark = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/Building/PineLog_material.mat") ?? OakSetup.Mat("Rack_Bark_material", new Color(0.35f, 0.23f, 0.14f), 0.1f);
            Material rope = OakSetup.Mat("Rack_Rope_material", new Color(0.55f, 0.44f, 0.27f), 0.05f);
            foreach (float side in new[] { -1f, 1f })
            {
                // Two branches crossed under the bar, their tips sticking out above it, and a third propping them from outside.
                var cross = new Vector3(side * 0.74f, BarHeight - 0.05f, 0f);
                foreach (float lean in new[] { -1f, 1f })
                {
                    var foot = new Vector3(side * 0.78f, 0f, lean * 0.3f);
                    Vector3 along = cross - foot;
                    Stick(root, bark, foot, foot + along * 1.16f, 0.05f - 0.006f * lean);
                }

                Stick(root, bark, new Vector3(side * 1.02f, 0f, 0.05f * side), cross + Vector3.down * 0.04f, 0.04f);
                CreatureLootSetup.AddPart(root, PrimitiveType.Sphere, "Binding", rope, cross, new Vector3(0f, 0f, 12f * side), new Vector3(0.085f, 0.1f, 0.1f));
                var solid = new GameObject("Foot");
                solid.transform.SetParent(root, false);
                solid.transform.localPosition = new Vector3(side * 0.78f, 0.5f, 0f);
                solid.AddComponent<BoxCollider>().size = new Vector3(0.12f, 1f, 0.45f);
            }

            Stick(root, bark, new Vector3(-0.98f, BarHeight - 0.015f, 0f), new Vector3(0.96f, BarHeight + 0.015f, 0.01f), 0.045f);
            // The bar with the food under it can be aimed at; the fire below stays free.
            var bar = new GameObject("Bar");
            bar.transform.SetParent(root, false);
            bar.transform.localPosition = new Vector3(0f, BarHeight - 0.16f, 0f);
            bar.AddComponent<BoxCollider>().size = new Vector3(1.4f, 0.42f, 0.16f);
            for (int i = 0; i < Places; i++)
            {
                var hook = new GameObject($"Hook{i + 1}").transform;
                hook.SetParent(root, false);
                hook.localPosition = new Vector3((i - (Places - 1) * 0.5f) * PlaceGap, BarHeight - 0.11f, 0f);
                hook.localEulerAngles = new Vector3(0f, i * 35f - 20f, 0f);
                var rig = new GameObject("Rope").transform;
                rig.SetParent(hook, false);
                CreatureLootSetup.AddPart(rig, PrimitiveType.Cylinder, "Loop", rope, new Vector3(0f, 0.11f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.012f, 0.06f));
                CreatureLootSetup.AddPart(rig, PrimitiveType.Cylinder, "Line", rope, new Vector3(0f, 0.045f, 0f), Vector3.zero, new Vector3(0.012f, 0.06f, 0.012f));
                rig.gameObject.SetActive(false);
            }
        }

        private static void Stick(Transform root, Material bark, Vector3 from, Vector3 to, float thickness)
        {
            Vector3 along = to - from;
            CreatureLootSetup.AddPart(root, PrimitiveType.Cylinder, "Branch", bark, (from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, along).eulerAngles,
                new Vector3(thickness, along.magnitude * 0.5f, thickness));
        }

        private static void Equip(GameObject root, List<(ItemDefinition raw, ItemDefinition cooked, float seconds)> dishes)
        {
            var station = root.AddComponent<CookingStation>();
            var serialized = new SerializedObject(station);
            serialized.FindProperty("_placeCount").intValue = Places;
            serialized.FindProperty("_burnt").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "Charcoal.asset");
            SerializedProperty list = serialized.FindProperty("_recipes");
            list.arraySize = dishes.Count;
            for (int i = 0; i < dishes.Count; i++)
            {
                Write(list.GetArrayElementAtIndex(i), dishes[i].raw, dishes[i].cooked, dishes[i].seconds);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<CookingRackView>().EditorConfigure(station, Hooks(root.transform));
        }

        private static Transform[] Hooks(Transform root)
        {
            var hooks = new Transform[Places];
            for (int i = 0; i < Places; i++)
            {
                hooks[i] = root.Find($"Hook{i + 1}");
            }

            return hooks;
        }

        private static void RemoveSpit()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CampfirePath);
            try
            {
                Transform spit = root.transform.Find("Spit");
                if (spit != null)
                {
                    Object.DestroyImmediate(spit.gameObject);
                    PrefabUtility.SaveAsPrefabAsset(root, CampfirePath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>The menu's campfire is a copy of its own: its floating meat goes, a rack with roasts comes.</summary>
        private static string PatchMenu(GameObject rack)
        {
            Scene menu = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject top in menu.GetRootGameObjects())
                {
                    foreach (Transform child in top.GetComponentsInChildren<Transform>(true))
                    {
                        if (child.name != "FireLight" || child.parent == null || !child.parent.name.StartsWith("Campfire"))
                        {
                            continue;
                        }

                        Transform fire = child.parent;
                        HangInMenu(fire, rack);
                        EditorSceneManager.MarkSceneDirty(menu);
                        EditorSceneManager.SaveScene(menu);
                        return "rack hung over the campfire";
                    }
                }

                return "NO campfire found";
            }
            finally
            {
                EditorSceneManager.CloseScene(menu, true);
            }
        }

        /// <summary>For the menu's diorama: the rack as scenery over the fire, meat on it.</summary>
        internal static void HangInMenu(Transform fire, GameObject rack = null)
        {
            rack = rack != null ? rack : AssetDatabase.LoadAssetAtPath<GameObject>(RackPath);
            foreach (string old in new[] { "Spit", "MenuRack" })
            {
                Transform found = fire.Find(old);
                if (found == null)
                {
                    continue;
                }

                if (PrefabUtility.IsPartOfPrefabInstance(found) && !PrefabUtility.IsAddedGameObjectOverride(found.gameObject))
                {
                    found.gameObject.SetActive(false);
                }
                else
                {
                    Object.DestroyImmediate(found.gameObject);
                }
            }

            GameObject scenery = Object.Instantiate(rack, fire);
            scenery.name = "MenuRack";
            scenery.transform.localPosition = Vector3.down * 0.2f;
            Transform[] hooks = Hooks(scenery.transform);
            string[] shown = { "RawMeat", "CookedMeat", "RoastBoarMeat" };
            for (int i = 0; i < hooks.Length; i++)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Items}{shown[i]}.asset");
                hooks[i].GetChild(0).gameObject.SetActive(true);
                CookingRackView.Hang(item, hooks[i]);
            }

            foreach (System.Type type in new[] { typeof(CookingRackView), typeof(CookingStation), typeof(BuildingPiece), typeof(Collider) })
            {
                foreach (Component component in scenery.GetComponentsInChildren(type, true))
                {
                    Object.DestroyImmediate(component);
                }
            }
        }
    }
}
