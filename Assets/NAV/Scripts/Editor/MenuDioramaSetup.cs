using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > UI > Build Main Menu Diorama (2026-11-13, the developer's reference: a forest clearing at
    /// sunset - a log house on the right, a campfire with logs to sit on, birches and spruces framing,
    /// a misty valley with a lake and far hills, the menu on the left). Built only from what the game
    /// already has: the world's trees/bushes/flowers/rocks/stumps/logs, the player's own building
    /// pieces (the house is the one from a real test build - its pieces' offsets, mirrored where it
    /// was unfinished), the campfire piece, the Fantasy Skybox sunset sky, the world's terrain layers
    /// and water material. Gameplay components are stripped from every placed copy (no resource
    /// nodes, building logic or cooking in the menu). Rebuilds from scratch each time (the
    /// "MenuDiorama" root in the MainMenu scene); the terrain is Art/Menu/MenuTerrain.asset.
    /// </summary>
    internal static class MenuDioramaSetup
    {
        private const string ScenePath = "Assets/Scenes/MainMenu.unity";
        private const string TerrainPath = "Assets/NAV/Art/Menu/MenuTerrain.asset";
        private const string RootName = "MenuDiorama";
        private const float TerrainBaseY = -40f;
        private const float TerrainHeight = 80f;
        private const float TerrainSize = 400f;
        private const float WaterY = -12.5f;

        private static Random _rnd;
        private static Terrain _terrain;
        private static Transform _root;

        [MenuItem("NAV/UI/Build Main Menu Diorama")]
        private static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("MenuDioramaSetup: leave Play Mode first.");
                return;
            }

            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(ScenePath);
            }

            _rnd = new Random(1112);
            GameObject old = GameObject.Find(RootName);
            if (old != null)
            {
                Object.DestroyImmediate(old);
            }

            _root = new GameObject(RootName).transform;
            BuildTerrain();
            BuildWater();
            BuildHouse(new Vector3(8.5f, 0f, 14f), 44f); // the door (the blueprint's -z side) to the camera
            BuildCampfire(new Vector3(1.6f, 0f, 9.5f));
            BuildTrees();
            BuildGroundCover();
            BuildGrass();
            BuildWildlife();
            BuildLeshy(new Vector3(25.5f, 0f, 23f), 228f);
            SetUpLightSkyFog();
            SetUpCamera();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("MenuDioramaSetup: the main menu diorama is built and the scene saved.");
        }

        // ---- Terrain and water ----

        private static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>World height (m) at x/z: a flat clearing, a valley falling away behind it with
        /// a lake, hills framing left and right, a ridge on the horizon.</summary>
        private static float Height(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * 0.03f + 11f, z * 0.03f + 7f);
            float n2 = Mathf.PerlinNoise(x * 0.008f + 3f, z * 0.008f + 5f);
            float valley = Smooth(22f, 60f, z) * (1f - Smooth(150f, 210f, z));
            float sides = Smooth(28f, 80f, Mathf.Abs(x - 4f));
            float ridge = Smooth(140f, 230f, z);
            float h = 0.25f * (n - 0.5f);
            h -= 17f * valley * (1f - sides * 0.6f);
            h += 10f * sides * (0.5f + n);
            h += 26f * ridge * (0.55f + 0.6f * n2);
            return h;
        }

        private static void BuildTerrain()
        {
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
            if (data == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/NAV/Art/Menu"))
                {
                    AssetDatabase.CreateFolder("Assets/NAV/Art", "Menu");
                }

                data = new TerrainData();
                AssetDatabase.CreateAsset(data, TerrainPath);
            }

            data.heightmapResolution = 257;
            data.alphamapResolution = 256;
            data.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);
            var origin = new Vector3(-TerrainSize / 2f, TerrainBaseY, -60f);
            int res = data.heightmapResolution;
            var heights = new float[res, res];
            for (int iz = 0; iz < res; iz++)
            {
                for (int ix = 0; ix < res; ix++)
                {
                    float x = origin.x + ix / (float)(res - 1) * TerrainSize;
                    float z = origin.z + iz / (float)(res - 1) * TerrainSize;
                    heights[iz, ix] = Mathf.Clamp01((Height(x, z) - TerrainBaseY) / TerrainHeight);
                }
            }

            data.SetHeights(0, 0, heights);

            var layers = new[]
            {
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/NAV/Art/Terrain/PlainsLayer.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/NAV/Art/Terrain/ForestLayer.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/NAV/Art/Terrain/GroveLayer.terrainlayer"),
                // The plains' own ground variants (PlainsBiome) - the grass takes their colours.
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/NAV/Art/Terrain/Variants/PlainsBLayer.terrainlayer"),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/NAV/Art/Terrain/Variants/PlainsCLayer.terrainlayer"),
            };
            data.terrainLayers = layers;
            int ar = data.alphamapResolution;
            var alpha = new float[ar, ar, layers.Length];
            for (int iz = 0; iz < ar; iz++)
            {
                for (int ix = 0; ix < ar; ix++)
                {
                    float x = origin.x + ix / (float)(ar - 1) * TerrainSize;
                    float z = origin.z + iz / (float)(ar - 1) * TerrainSize;
                    // Trodden earth round the fire and on the way to the house; forest floor on the
                    // slopes and far away; meadow grass elsewhere.
                    float fire = 1f - Smooth(1.5f, 3.6f, Vector2.Distance(new Vector2(x, z), new Vector2(1.6f, 9.5f)));
                    float path = 1f - Smooth(0.6f, 1.6f, DistanceToSegment(new Vector2(x, z), new Vector2(2.5f, 10f), new Vector2(7.5f, 12.5f)));
                    float forest = Mathf.Clamp01(Smooth(45f, 80f, z) * 0.8f + Smooth(32f, 65f, Mathf.Abs(x)) * 0.7f);
                    float earth = Mathf.Max(fire, path * 0.8f);
                    alpha[iz, ix, 1] = Mathf.Max(earth, forest * (1f - earth));
                    float open = 1f - alpha[iz, ix, 1];
                    float b = Smooth(0.52f, 0.7f, Mathf.PerlinNoise(x * 0.06f + 31f, z * 0.06f + 3f));
                    float c = Smooth(0.55f, 0.72f, Mathf.PerlinNoise(x * 0.05f + 7f, z * 0.05f + 19f)) * (1f - b);
                    alpha[iz, ix, 3] = open * b;
                    alpha[iz, ix, 4] = open * c;
                    alpha[iz, ix, 0] = open * Mathf.Max(0f, 1f - b - c);
                }
            }

            data.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "MenuTerrain";
            go.transform.SetParent(_root, false);
            go.transform.position = origin;
            _terrain = go.GetComponent<Terrain>();
            _terrain.drawInstanced = true;
            // The game's ground material (2026-12-15 textures).
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Art/Terrain/NAV_TerrainLit.mat");
            if (ground != null)
            {
                _terrain.materialTemplate = ground;
            }
            _terrain.basemapDistance = 400f;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        private static float GroundY(float x, float z) => _terrain.SampleHeight(new Vector3(x, 0f, z)) + _terrain.transform.position.y;

        private static void BuildWater()
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "MenuLake";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(_root, false);
            water.transform.position = new Vector3(0f, WaterY, 110f);
            water.transform.localScale = new Vector3(30f, 1f, 16f);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/NAV/Materials/World/NAVWater.mat");
            if (material != null)
            {
                water.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        // ---- Placing the game's own prefabs ----

        // ---- The game's grass, animals and the watcher in the trees (developer, 2026-12-20) ----

        private static void BuildGrass()
        {
            var profile = AssetDatabase.LoadAssetAtPath<NAV.World.Generation.Grass.GpuGrassProfile>("Assets/NAV/ScriptableObjects/World/GpuGrassProfile.asset");
            if (profile == null)
            {
                Debug.LogWarning("MenuDioramaSetup: no GPU grass profile - the menu has no grass.");
                return;
            }

            var holder = new GameObject("MenuGrass");
            holder.transform.SetParent(_root, false);
            var grass = holder.AddComponent<NAV.World.Generation.Grass.MenuGrassGround>();
            var so = new SerializedObject(grass);
            so.FindProperty("_terrain").objectReferenceValue = _terrain;
            so.FindProperty("_profile").objectReferenceValue = profile;
            // Bare: the fire, the path to the house, under the house.
            var bare = new[] { new Vector3(1.6f, 9.5f, 2.6f), new Vector3(3.8f, 10.5f, 0.7f), new Vector3(5.4f, 11.4f, 0.7f), new Vector3(8.5f, 14f, 3.4f) };
            so.FindProperty("_density").floatValue = 1f;
            SerializedProperty list = so.FindProperty("_bare");
            list.arraySize = bare.Length;
            for (int i = 0; i < bare.Length; i++)
            {
                list.GetArrayElementAtIndex(i).vector3Value = bare[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWildlife()
        {
            var animals = new GameObject("Wildlife").transform;
            animals.SetParent(_root, false);
            const string C = "Assets/NAV/Prefabs/Creatures/";
            // Both deer graze on the left under the trees; one wolf watches from the right (developer, 2026-12-20).
            Graze(Animal(C + "Deer.prefab", new Vector3(-3.9f, 0f, 13f), 105f, 0.1f, animals), 0f);
            Graze(Animal(C + "Deer.prefab", new Vector3(-5.6f, 0f, 9.2f), 75f, 0.55f, animals), 6f);
            Animal(C + "ForestWolf.prefab", new Vector3(17.6f, 0f, 17.5f), 250f, 0.7f, animals);
            Animal(C + "WildBoar.prefab", new Vector3(13f, 0f, 11.5f), 260f, 0.4f, animals);

            const string V = "Assets/NAV/Prefabs/World/Vegetation/";
            Place(V + "NSK_bush02.prefab", new Vector3(12.1f, 0f, 10.6f), 210f, 1.1f, animals);
        }

        private static void Graze(GameObject deer, float offset)
        {
            if (deer == null)
            {
                return;
            }

            foreach (var idle in deer.GetComponentsInChildren<NAV.Presentation.Camera.MenuIdleOffset>(true))
            {
                var pose = new SerializedObject(idle);
                pose.FindProperty("_restPose").boolValue = true;
                pose.ApplyModifiedPropertiesWithoutUndo();
            }

            var bones = deer.GetComponentsInChildren<Transform>(true);
            string[] names = { "spine.006", "spine.007", "spine.008" };
            float[] bend = { 48f, 38f, 14f };
            var so = new SerializedObject(deer.AddComponent<NAV.Presentation.Camera.MenuGraze>());
            SerializedProperty neck = so.FindProperty("_neck");
            SerializedProperty angles = so.FindProperty("_bend");
            neck.arraySize = angles.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                neck.GetArrayElementAtIndex(i).objectReferenceValue = System.Array.Find(bones, t => t.name == names[i]);
                angles.GetArrayElementAtIndex(i).floatValue = bend[i];
            }

            so.FindProperty("_offset").floatValue = offset;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A creature as scenery: its model and animator (idle), nothing that thinks or moves it.</summary>
        private static GameObject Animal(string path, Vector3 position, float yaw, float offset, Transform parent)
        {
            GameObject go = Place(path, position, yaw, 1f, parent);
            if (go == null)
            {
                return null;
            }

            StripCreature(go);
            foreach (Animator animator in go.GetComponentsInChildren<Animator>(true))
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var idle = new SerializedObject(animator.gameObject.AddComponent<NAV.Presentation.Camera.MenuIdleOffset>());
                idle.FindProperty("_offset").floatValue = offset;
                idle.FindProperty("_speed").floatValue = 0.8f;
                idle.ApplyModifiedPropertiesWithoutUndo();
            }

            return go;
        }

        private static void StripCreature(GameObject go)
        {
            foreach (Joint joint in go.GetComponentsInChildren<Joint>(true))
            {
                Object.DestroyImmediate(joint);
            }

            for (int pass = 0; pass < 4; pass++)
            {
                foreach (Component component in go.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || component is Transform || component is Renderer || component is MeshFilter
                        || component is Animator || component is LODGroup)
                    {
                        continue;
                    }

                    if (component is MonoBehaviour || component is Rigidbody || component is Collider
                        || component is UnityEngine.AI.NavMeshAgent || component is AudioSource || component is ParticleSystem)
                    {
                        Object.DestroyImmediate(component);
                    }
                }
            }
        }

        private const float LeshySunk = 1.6f;

        /// <summary>Leshy far off between the trees: the big form, still, half lost in the haze, two faint eyes.</summary>
        private static void BuildLeshy(Vector3 at, float yaw)
        {
            GameObject leshy = Animal("Assets/NAV/Prefabs/Bosses/Leshy.prefab", at, yaw, 0.2f, _root);
            if (leshy == null)
            {
                return;
            }

            leshy.name = "MenuLeshy";
            // One held pose of the idle: he stands and looks (no yawning, no sway).
            foreach (var idle in leshy.GetComponentsInChildren<NAV.Presentation.Camera.MenuIdleOffset>(true))
            {
                var so = new SerializedObject(idle);
                so.FindProperty("_offset").floatValue = 0f;
                so.FindProperty("_speed").floatValue = 0f;
                so.FindProperty("_onGround").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Half behind the crest: only his upper body shows over the hill (developer, 2026-12-20).
            leshy.transform.position += Vector3.down * LeshySunk;
        }

        private static readonly string[] StripNamespaces = { "NAV.Gameplay", "NAV.World", "NAV.Network", "Photon" };

        /// <summary>A copy of a game prefab with everything gameplay taken off (it is scenery here).</summary>
        private static GameObject Place(string path, Vector3 position, float yaw, float scale = 1f, Transform parent = null, bool onGround = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"MenuDioramaSetup: no prefab at {path}.");
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent != null ? parent : _root);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Strip(go);
            if (onGround)
            {
                position.y = GroundY(position.x, position.z) + position.y;
            }

            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale *= scale;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static void Strip(GameObject go)
        {
            // Several passes: a component can be required by another and only goes once that one has.
            for (int pass = 0; pass < 4; pass++)
            {
                foreach (Component component in go.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || component is Transform)
                    {
                        continue;
                    }

                    string full = component.GetType().FullName ?? string.Empty;
                    bool gameplay = Array.Exists(StripNamespaces, ns => full.StartsWith(ns, StringComparison.Ordinal));
                    if (gameplay || (pass > 0 && (component is Rigidbody || component is Collider)) || component is UnityEngine.AI.NavMeshObstacle)
                    {
                        Object.DestroyImmediate(component);
                    }
                }
            }
        }

        /// <summary>Moves a placed prop so the lowest point of its meshes rests on the terrain (a little sunk) -
        /// their pivots are not at the bottom, so placed by pivot they hung in the air (developer, 2026-12-20).</summary>
        private static void SetOnGround(GameObject go, float sink = 0.04f)
        {
            if (go == null)
            {
                return;
            }

            bool any = false;
            Bounds bounds = default;
            foreach (MeshRenderer renderer in go.GetComponentsInChildren<MeshRenderer>())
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

            if (!any)
            {
                return;
            }

            // The lowest ground under it, so no end is left in the air.
            Vector3 c = bounds.center;
            float ground = Mathf.Min(GroundY(c.x, c.z), Mathf.Min(
                Mathf.Min(GroundY(c.x + bounds.extents.x * 0.6f, c.z), GroundY(c.x - bounds.extents.x * 0.6f, c.z)),
                Mathf.Min(GroundY(c.x, c.z + bounds.extents.z * 0.6f), GroundY(c.x, c.z - bounds.extents.z * 0.6f))));
            go.transform.position += Vector3.up * (ground - sink - bounds.min.y);
        }

        private static float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

        // ---- The house (the pieces' offsets from a real build, 2 x 2 foundations) ----

        private static void BuildHouse(Vector3 centre, float yaw)
        {
            var blueprint = AssetDatabase.FindAssets("t:HouseBlueprint").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<NAV.Gameplay.Settlements.Housing.HouseBlueprint>).FirstOrDefault();
            var pieces = AssetDatabase.LoadAssetAtPath<NAV.Core.Save.BuildingPieceDatabase>("Assets/NAV/ScriptableObjects/Core/BuildingPieceDatabase.asset");
            if (blueprint == null || pieces == null)
            {
                Debug.LogWarning("MenuDioramaSetup: no house blueprint - the menu has no house.");
                return;
            }

            var house = new GameObject("House").transform;
            house.SetParent(_root, false);
            Vector3 middle = Vector3.zero;
            foreach (var piece in blueprint.Pieces)
            {
                middle += new Vector3(piece.Position.x, 0f, piece.Position.z) / blueprint.Pieces.Count;
            }

            float ground = float.MaxValue;
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector3 corner = centre + Quaternion.Euler(0f, yaw, 0f) * new Vector3(i * 2f, 0f, j * 2f);
                    ground = Mathf.Min(ground, GroundY(corner.x, corner.z));
                }
            }

            house.position = new Vector3(centre.x, ground, centre.z);
            house.rotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var piece in blueprint.Pieces)
            {
                var definition = pieces.Get(piece.PieceId);
                if (definition == null || definition.Prefab == null)
                {
                    continue;
                }

                GameObject go = Place(AssetDatabase.GetAssetPath(definition.Prefab), Vector3.zero, 0f, 1f, house, false);
                if (go != null)
                {
                    go.transform.localPosition = piece.Position - middle;
                    go.transform.localRotation = piece.Rotation;
                }
            }

            for (int i = 0; i < 4; i++)
            {
                GameObject log = Place("Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Props/Logs/Prefabs/UNS_Log.prefab", Vector3.zero, 0f, 0.45f, house, false);
                if (log != null)
                {
                    log.transform.localPosition = new Vector3(-2.9f, 0f, -1.2f + (i % 2) * 0.4f + (i / 2) * 0.2f);
                    SetOnGround(log);
                    log.transform.position += Vector3.up * ((i / 2) * 0.3f);
                }
            }
        }

        // ---- The campfire and its seats ----

        private static void BuildCampfire(Vector3 at)
        {
            GameObject fire = Place("Assets/NAV/Prefabs/Build/Campfire.prefab", at + new Vector3(0f, 0.2f, 0f), 20f);
            if (fire != null)
            {
                foreach (Transform t in fire.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Meat_Ready")
                    {
                        t.gameObject.SetActive(false);
                    }

                    if (t.name == "Meat_Cooking")
                    {
                        t.gameObject.SetActive(true);
                    }
                }

                Light light = fire.GetComponentInChildren<Light>(true);
                if (light != null)
                {
                    light.enabled = true;
                    light.gameObject.SetActive(true);
                    light.intensity = Mathf.Max(light.intensity, 2.5f);
                    light.range = Mathf.Max(light.range, 7f);
                }
            }

            SetOnGround(fire);

            const string Log = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Props/Logs/Prefabs/UNS_Log.prefab";
            SetOnGround(Place(Log, at + new Vector3(-2.2f, 0.05f, -0.6f), 75f, 0.8f));
            SetOnGround(Place(Log, at + new Vector3(2.0f, 0.05f, 0.9f), 100f, 0.8f));
            SetOnGround(Place(Log, at + new Vector3(0.4f, 0.05f, -2.4f), 10f, 0.7f));
            SetOnGround(Place("Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Props/Logs/Prefabs/UNS_Stump.prefab", at + new Vector3(-1.4f, 0f, 2.3f), 30f, 0.9f));
            SetOnGround(Place("Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Stump.prefab", at + new Vector3(4.6f, 0f, -3.6f), 200f, 1.1f), 0.45f);
        }

        // ---- Trees: framing near, lining the valley, a forest on the far hills ----

        private static readonly string[] Spruces =
        {
            "Assets/NAV/Prefabs/World/UNS_Spruce_WoodNode.prefab",
            "Assets/NAV/Prefabs/World/Vegetation/HP_Larch_Tree_WoodNode.prefab",
        };

        private static readonly string[] Birches =
        {
            "Assets/NAV/Prefabs/World/Vegetation/Birch_A_WoodNode.prefab",
            "Assets/NAV/Prefabs/World/Vegetation/Birch_B_WoodNode.prefab",
            "Assets/NAV/Prefabs/World/Vegetation/Birch_C_WoodNode.prefab",
        };

        private static void BuildTrees()
        {
            var trees = new GameObject("Trees").transform;
            trees.SetParent(_root, false);

            // Framing: big spruces on the left behind the menu, a birch on the right edge.
            var frame = new (string Path, Vector3 At, float Scale)[]
            {
                (Spruces[0], new Vector3(-7.5f, 0f, 8f), 1.25f),
                (Spruces[0], new Vector3(-11f, 0f, 15f), 1.35f),
                (Spruces[1], new Vector3(-5.5f, 0f, 19f), 1.1f),
                (Spruces[0], new Vector3(-14f, 0f, 5f), 1.3f),
                (Birches[0], new Vector3(6.2f, 0f, 3.2f), 1.25f),
                (Birches[1], new Vector3(10.5f, 0f, 6.5f), 1.1f),
                (Spruces[0], new Vector3(14f, 0f, 20f), 1.2f),
                (Birches[2], new Vector3(-3.5f, 0f, 14f), 1f),
                (Spruces[1], new Vector3(-1.5f, 0f, 30f), 1.05f),
            };
            foreach (var (path, at, scale) in frame)
            {
                Place(path, at, R(0f, 360f), scale, trees);
            }

            // Along the valley's shoulders.
            for (int i = 0; i < 40; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var at = new Vector3(side * R(12f, 45f), 0f, R(24f, 70f));
                Place(i % 5 == 0 ? Birches[i % 3] : Spruces[i % 2], at, R(0f, 360f), R(0.9f, 1.4f), trees);
            }

            // The far forest on the hills beyond the lake.
            for (int i = 0; i < 120; i++)
            {
                var at = new Vector3(R(-150f, 150f), 0f, R(120f, 300f));
                if (GroundY(at.x, at.z) < WaterY + 1f)
                {
                    continue;
                }

                Place(Spruces[i % 2], at, R(0f, 360f), R(1.4f, 2.4f), trees);
            }
        }

        // ---- Grass, flowers, ferns and stones in the foreground ----

        private static void BuildGroundCover()
        {
            var cover = new GameObject("GroundCover").transform;
            cover.SetParent(_root, false);
            const string Flower = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Vegetation/Flowers/Prefabs/UNS_Flower.prefab";
            string[] flowers =
            {
                Flower,
                "Assets/NAV/Prefabs/World/Vegetation/CornflowerDetail.prefab",
                "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Dandelion_02.prefab",
                "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Plantain.prefab",
            };
            string[] bushes =
            {
                "Assets/NAV/Prefabs/World/Vegetation/NSK_bush02.prefab",
                "Assets/NAV/Prefabs/World/Vegetation/NSK_bush03.prefab",
                "Assets/NAV/Prefabs/World/Vegetation/NSK_bush06.prefab",
                "Assets/Silver_Cats/Hand_Painted_Nature_Kit_LITE/Prefabs/Fern.prefab",
            };

            for (int i = 0; i < 90; i++)
            {
                var at = new Vector3(R(-14f, 16f), 0f, R(0f, 14f));
                if (Vector2.Distance(new Vector2(at.x, at.z), new Vector2(1.6f, 9.5f)) < 3f)
                {
                    continue;
                }

                Place(flowers[i % flowers.Length], at, R(0f, 360f), R(0.9f, 1.3f), cover);
            }

            for (int i = 0; i < 26; i++)
            {
                var at = new Vector3(R(-16f, 18f), 0f, R(2f, 26f));
                if (Vector2.Distance(new Vector2(at.x, at.z), new Vector2(1.6f, 9.5f)) < 4f || Vector2.Distance(new Vector2(at.x, at.z), new Vector2(8.5f, 14f)) < 4.5f
                    || DistanceToSegment(new Vector2(at.x, at.z), new Vector2(-1.5f, -1f), new Vector2(8.5f, 14f)) < 3f)
                {
                    continue;
                }

                Place(bushes[i % bushes.Length], at, R(0f, 360f), R(0.8f, 1.2f), cover);
            }

            for (int i = 0; i < 14; i++)
            {
                var at = new Vector3(R(-12f, 14f), 0f, R(1f, 22f));
                Place("Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Rocks/River/Prefabs/UNS_Tiny_Rock_01.prefab", at, R(0f, 360f), R(0.8f, 1.6f), cover);
            }

            Place("Assets/NAV/Prefabs/World/SM_Rocks_03.prefab", new Vector3(-6f, -0.2f, 12f), 40f, 0.8f, cover);
            Place("Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/Vegetation/Mushrooms/Prefabs/UNS_Mushroom_Patch.prefab", new Vector3(5.5f, 0f, 4.5f), 0f, 1f, cover);
        }

        // ---- Sunset light, sky and haze ----

        private static void SetUpLightSkyFog()
        {
            Light sun = null;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            }

            if (sun != null)
            {
                // Low sun ahead and a little right (over the valley), light coming towards the camera.
                sun.transform.rotation = Quaternion.Euler(24f, 214f, 0f);
                sun.color = new Color(1f, 0.83f, 0.6f);
                sun.intensity = 1.6f;
                sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun;
            }

            var sky = AssetDatabase.LoadAssetAtPath<Material>(FindSky("FS003_Sunset"));
            if (sky != null)
            {
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.86f, 0.72f, 0.58f);
            RenderSettings.fogDensity = 0.0042f;
            DynamicGI.UpdateEnvironment();

            // Golden-hour grading and its strong sun shafts (SunShaftsVolume) suit the sunset scene.
            UnityEngine.Rendering.Volume volume = null;
            foreach (var candidate in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include))
            {
                if (candidate.name != MenuMistObjectName)
                {
                    volume = candidate;
                    break;
                }
            }

            var golden = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/NAV/Settings/PostProcess/NAV_GoldenHour.asset");
            if (volume != null && golden != null)
            {
                volume.sharedProfile = golden;
            }

            SetUpMenuMist();
        }

        // ---- Menu-only valley mist ----

        private const string MenuMistObjectName = "MenuMist";
        private const string MenuMistProfilePath = "Assets/NAV/Settings/PostProcess/NAV_MenuMist.asset";

        /// <summary>How far below the clearing the valley mist starts in the menu (m). The golden-hour
        /// profile's ValleyMist lies at sea level, and the whole diorama is built at sea level - so the
        /// clearing stood in the thickest mist and the forest behind it was 50-80 % hidden. The
        /// developer (2026-11-17): lower it by 20 m - the clearing is like a hillside in the game, the
        /// lake (-12.5 m) still sits in the mist.</summary>
        private const float MenuMistBaseHeight = -20f;

        /// <summary>A global Volume "MenuMist" (priority 10, profile NAV_MenuMist) that overrides only
        /// the valley mist's base height for the menu; the shared NAV_GoldenHour profile, and so the
        /// game, are unchanged.</summary>
        private static void SetUpMenuMist()
        {
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(MenuMistProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile, MenuMistProfilePath);
            }

            if (!profile.TryGet(out NAV.Presentation.Lighting.ValleyMistVolume mist))
            {
                mist = profile.Add<NAV.Presentation.Lighting.ValleyMistVolume>(false);
                mist.name = nameof(NAV.Presentation.Lighting.ValleyMistVolume);
                AssetDatabase.AddObjectToAsset(mist, profile);
            }

            mist.active = true;
            mist.baseHeight.overrideState = true;
            mist.baseHeight.value = MenuMistBaseHeight;
            EditorUtility.SetDirty(mist);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            // Explicit null checks: Unity's fake-null objects slip past "??".
            GameObject holder = GameObject.Find(MenuMistObjectName);
            if (holder == null)
            {
                holder = new GameObject(MenuMistObjectName);
            }

            var volume = holder.GetComponent<UnityEngine.Rendering.Volume>();
            if (volume == null)
            {
                volume = holder.AddComponent<UnityEngine.Rendering.Volume>();
            }

            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
        }

        /// <summary>Adds (or updates) only the menu's valley-mist override, without rebuilding the
        /// diorama.</summary>
        [MenuItem("NAV/UI/Set Up Menu Mist")]
        private static void SetUpMenuMistOnly()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("MenuDioramaSetup: leave Play Mode first.");
                return;
            }

            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                EditorSceneManager.OpenScene(ScenePath);
            }

            SetUpMenuMist();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"MenuDioramaSetup: menu valley mist lowered to {MenuMistBaseHeight} m, scene saved.");
        }

        private static string FindSky(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Material", new[] { "Assets/Fantasy Skybox FREE" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                {
                    return path;
                }
            }

            return null;
        }

        private static void SetUpCamera()
        {
            Camera camera = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (camera == null)
            {
                return;
            }

            camera.transform.position = new Vector3(-1.5f, GroundY(-1.5f, -1f) + 2.9f, -1f);
            camera.transform.rotation = Quaternion.Euler(7f, 12f, 0f);
            camera.fieldOfView = 52f;
            camera.farClipPlane = 600f;
            camera.clearFlags = CameraClearFlags.Skybox;
            if (camera.GetComponent<NAV.Presentation.Camera.MenuCameraDrift>() == null)
            {
                camera.gameObject.AddComponent<NAV.Presentation.Camera.MenuCameraDrift>();
            }
        }
    }
}
