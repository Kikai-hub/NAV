using System.Collections.Generic;
using System.IO;
using NAV.Core.Save;
using NAV.Gameplay.Encounters;
using NAV.Gameplay.Npc;
using NAV.Story;
using NAV.World.Biomes;
using NAV.World.Generation;
using NAV.World.Generation.Hybrid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// Meetings in the world, VILLAGE_PLAN V6. NAV > Settlement > Set Up Encounters builds (in place):
    /// <list type="bullet">
    /// <item>the Herbalist NPC (ScriptableObjects/Npc/Herbalist, the NpcBase body for now) and her
    /// dialogue (ScriptableObjects/Story/Dialogue_Herbalist: a cry for help, thanks, the invitation -
    /// "come when you have a yard" / "no room yet" / "I'll follow you" - and her lines once she lives
    /// in the village);</item>
    /// <item>the meeting Enc_Herbalist (3 forest wolves around her) and its spot Prefabs/World/Poi/
    /// Poi_HerbalistCamp (a placeholder camp: bedroll, basket, herb bundles; NpcEncounterSite);</item>
    /// <item>the point of interest HerbalistCamp (3 per world, plains / forest / birch grove within
    /// 8 % of the world radius, lowest priority - the other POIs stay where they were) in the
    /// HybridWorldSettings list;</item>
    /// <item>in the open scene: the "Encounters" object (EncounterRegistry) wired to the SaveManager,
    /// and the Herbalist in the NpcManager's definitions.</item>
    /// </list>
    /// Save the scene afterwards. WorldGenerationVersion went to 17 with this (decision 13).
    /// </summary>
    internal static class EncounterSetup
    {
        private const string NpcFolder = "Assets/NAV/ScriptableObjects/Npc";
        private const string HerbalistPath = NpcFolder + "/Herbalist.asset";
        private const string VillagerPath = NpcFolder + "/Villager.asset";
        private const string StoryFolder = "Assets/NAV/ScriptableObjects/Story";
        private const string DialoguePath = StoryFolder + "/Dialogue_Herbalist.asset";
        private const string EncounterFolder = "Assets/NAV/ScriptableObjects/Settlement";
        private const string EncounterPath = EncounterFolder + "/Enc_Herbalist.asset";
        private const string PoiFolder = "Assets/NAV/ScriptableObjects/World/Poi";
        private const string PoiPath = PoiFolder + "/HerbalistCamp.asset";
        private const string CampPrefabPath = "Assets/NAV/Prefabs/World/Poi/Poi_HerbalistCamp.prefab";
        private const string WolfPrefabPath = "Assets/NAV/Prefabs/Creatures/ForestWolf.prefab";
        private const string WorldSettingsPath = "Assets/NAV/ScriptableObjects/World/HybridWorldSettings.asset";
        private const string FurMaterialPath = "Assets/NAV/Materials/Building/BedFur.mat";
        private const string StrawMaterialPath = "Assets/NAV/Materials/Building/BedStraw.mat";
        private const string WoodMaterialPath = "Assets/NAV/Materials/Building/PineLog_material.mat";
        private const string MossMaterialPath = "Assets/NAV/Materials/Building/Moss_material.mat";
        private static readonly string[] BiomePaths =
        {
            "Assets/NAV/ScriptableObjects/Biomes/PlainsBiome.asset",
            "Assets/NAV/ScriptableObjects/Biomes/ForestBiome.asset",
            "Assets/NAV/ScriptableObjects/Biomes/BirchGroveBiome.asset",
        };

        public const string HerbalistId = "Herbalist";

        [MenuItem("NAV/Settlement/Set Up Encounters")]
        private static void SetUp()
        {
            DialogueGraph dialogue = GetOrCreate<DialogueGraph>(DialoguePath);
            BuildHerbalistDialogue(dialogue);
            EditorUtility.SetDirty(dialogue);

            NpcDefinition herbalist = BuildHerbalist(dialogue);
            NpcEncounterDefinition encounter = GetOrCreate<NpcEncounterDefinition>(EncounterPath);
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPrefabPath);
            if (wolf == null)
            {
                Debug.LogError($"EncounterSetup: no wolf prefab at {WolfPrefabPath} - the herbalist has no trouble.");
            }

            encounter.EditorConfigure("Enc_Herbalist", herbalist, wolf, 3);
            EditorUtility.SetDirty(encounter);

            GameObject camp = BuildCampPrefab(encounter);
            PoiDefinition poi = BuildPoi(camp);
            AddToWorld(poi);
            AssetDatabase.SaveAssets();
            SetUpScene(herbalist);
            Debug.Log("EncounterSetup: herbalist, her dialogue, the wolf meeting, Poi_HerbalistCamp and the HerbalistCamp POI are set up. Save the scene.");
        }

        private static void BuildHerbalistDialogue(DialogueGraph graph)
        {
            const string thanked = "thanked_herbalist";
            DialogueChoice Answer(string text, string next, StoryCondition[] conditions = null, params StoryAction[] actions) => new(text, next, conditions, actions);
            StoryCondition village = new(StoryConditionType.VillageLevelAtLeast, null, 0);
            StoryCondition noVillage = new(StoryConditionType.VillageLevelAtLeast, null, 0, true);
            StoryCondition room = new(StoryConditionType.VillageHasRoom);
            StoryCondition noRoom = new(StoryConditionType.VillageHasRoom, null, 0, true);

            graph.Set("start", new[]
            {
                DialogueNode.Branch("start", new StoryCondition(StoryConditionType.SpeakerIsResident), "home", "check_joined"),
                DialogueNode.Branch("check_joined", StoryCondition.Encounter(HerbalistId, EncounterStage.Joined), "home", "check_invited"),
                DialogueNode.Branch("check_invited", StoryCondition.Encounter(HerbalistId, EncounterStage.Invited), "on_way", "check_rescued"),
                DialogueNode.Branch("check_rescued", StoryCondition.Encounter(HerbalistId, EncounterStage.Rescued), "check_thanked", "help"),

                DialogueNode.Line("help", "Wolves! Don't talk - drive them off, I beg you!", null),

                DialogueNode.Branch("check_thanked", new StoryCondition(StoryConditionType.FlagSet, thanked), "ask", "thanks"),
                DialogueNode.Line("thanks", "You came just in time... They would have torn me apart. I am {npc}, I gather herbs in these woods.", "set_thanked"),
                DialogueNode.Do("set_thanked", "ask", new StoryAction(StoryActionType.SetFlag, thanked, 1)),
                DialogueNode.Choice("ask", "My leg is bitten, I won't get far alone. What now, {player}?",
                    Answer("I have a village. Come and live with us.", "accept", new[] { village, room },
                        new StoryAction(StoryActionType.InviteNpc, HerbalistId)),
                    Answer("I have a village. Come and live with us.", "full", new[] { village, noRoom }),
                    Answer("Will you come with me?", "no_village", new[] { noVillage }),
                    Answer("Rest. I'll be back.", "wait")),
                DialogueNode.Line("accept", "A roof, people, a garden for my herbs... Yes! Go on, I'll limp after you to your gates.", null),
                DialogueNode.Line("full", "Your village has no room for one more yet. Build it up a little, then come back for me.", null),
                DialogueNode.Line("no_village", "Where to - the open field? Raise a seat for your chief and a fence round it, then I'll come.", null),
                DialogueNode.Line("wait", "I'll wait here. My leg won't carry me far anyway.", null),

                DialogueNode.Line("on_way", "I'm gathering my things - I'll be at your gates soon.", null),

                DialogueNode.Choice("home", "Good to see you, {player}. The village air does my leg good.",
                    Answer("How are you settling in?", "home_settle"),
                    Answer("Take care.", null)),
                DialogueNode.Line("home_settle", "Slowly. Once I have a hut and a garden, I'll make salves for everyone.", null),
            });
        }

        private static NpcDefinition BuildHerbalist(DialogueGraph dialogue)
        {
            var villager = AssetDatabase.LoadAssetAtPath<NpcDefinition>(VillagerPath);
            NpcDefinition herbalist = AssetDatabase.LoadAssetAtPath<NpcDefinition>(HerbalistPath);
            if (herbalist == null)
            {
                herbalist = villager != null ? Object.Instantiate(villager) : ScriptableObject.CreateInstance<NpcDefinition>();
                AssetDatabase.CreateAsset(herbalist, HerbalistPath);
            }

            var serialized = new SerializedObject(herbalist);
            serialized.FindProperty("_id").stringValue = HerbalistId;
            serialized.FindProperty("_displayName").stringValue = "Herbalist";
            serialized.FindProperty("_dialogue").objectReferenceValue = dialogue;
            if (villager != null && serialized.FindProperty("_prefab").objectReferenceValue == null)
            {
                serialized.FindProperty("_prefab").objectReferenceValue = villager.Prefab;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return herbalist;
        }

        private static GameObject BuildCampPrefab(NpcEncounterDefinition encounter)
        {
            var root = new GameObject("Poi_HerbalistCamp");
            try
            {
                root.AddComponent<PoiInstance>();
                var site = root.AddComponent<NpcEncounterSite>();
                var spot = new GameObject("NpcSpot").transform;
                spot.SetParent(root.transform, false);
                spot.localPosition = new Vector3(0f, 0f, 1.2f);

                Material fur = AssetDatabase.LoadAssetAtPath<Material>(FurMaterialPath);
                Material straw = AssetDatabase.LoadAssetAtPath<Material>(StrawMaterialPath);
                Material wood = AssetDatabase.LoadAssetAtPath<Material>(WoodMaterialPath);
                Material moss = AssetDatabase.LoadAssetAtPath<Material>(MossMaterialPath);

                // Placeholder camp (the art comes later): a bedroll, a basket, bundles of herbs drying.
                Part(root.transform, "Bedroll", PrimitiveType.Cube, new Vector3(-1.4f, 0.06f, -0.6f), new Vector3(0.8f, 0.12f, 1.9f), 15f, fur);
                Part(root.transform, "Basket", PrimitiveType.Cylinder, new Vector3(0.9f, 0.18f, -0.4f), new Vector3(0.5f, 0.18f, 0.5f), 0f, straw);
                Part(root.transform, "BasketHerbs", PrimitiveType.Sphere, new Vector3(0.9f, 0.36f, -0.4f), new Vector3(0.42f, 0.2f, 0.42f), 0f, moss);
                Part(root.transform, "DryingPole", PrimitiveType.Cylinder, new Vector3(0f, 0.9f, -1.6f), new Vector3(0.06f, 0.9f, 0.06f), 0f, wood);
                Transform bar = Part(root.transform, "DryingBar", PrimitiveType.Cylinder, new Vector3(0.6f, 1.7f, -1.6f), new Vector3(0.05f, 0.6f, 0.05f), 0f, wood);
                bar.localRotation = Quaternion.Euler(0f, 0f, 90f);
                for (int i = 0; i < 4; i++)
                {
                    Part(root.transform, $"HerbBundle{i}", PrimitiveType.Capsule, new Vector3(0.25f + i * 0.28f, 1.45f, -1.6f), new Vector3(0.12f, 0.2f, 0.12f), 0f, moss);
                }

                var siteSerialized = new SerializedObject(site);
                siteSerialized.FindProperty("_definition").objectReferenceValue = encounter;
                siteSerialized.FindProperty("_npcSpot").objectReferenceValue = spot;
                siteSerialized.ApplyModifiedPropertiesWithoutUndo();

                Directory.CreateDirectory(Path.GetDirectoryName(CampPrefabPath));
                return PrefabUtility.SaveAsPrefabAsset(root, CampPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, float yaw, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Small props: no colliders - nothing to trip the NavMesh or the player.
            Object.DestroyImmediate(part.GetComponent<Collider>());
            if (material != null)
            {
                part.GetComponent<Renderer>().sharedMaterial = material;
            }

            return part.transform;
        }

        private static PoiDefinition BuildPoi(GameObject camp)
        {
            PoiDefinition poi = GetOrCreate<PoiDefinition>(PoiPath);
            var biomes = new List<BiomeDefinition>();
            foreach (string path in BiomePaths)
            {
                var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(path);
                if (biome != null)
                {
                    biomes.Add(biome);
                }
                else
                {
                    Debug.LogError($"EncounterSetup: biome {path} not found.");
                }
            }

            // Lowest priority: placed after every other kind, so their spots don't move (VILLAGE_PLAN 12.3).
            poi.EditorConfigure("HerbalistCamp", "Herbalist's Camp", new Color(0.45f, 0.85f, 0.4f), 3, -10, biomes, true,
                new Vector2(0.5f, 150f), new Vector2(0f, 0.08f), 250f, 600f);
            var serialized = new SerializedObject(poi);
            serialized.FindProperty("_prefab").objectReferenceValue = camp;
            serialized.FindProperty("_clearRadius").floatValue = 10f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(poi);
            return poi;
        }

        internal static void AddToWorld(PoiDefinition poi)
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(WorldSettingsPath);
            if (settings == null)
            {
                Debug.LogError($"EncounterSetup: {WorldSettingsPath} not found - the camp is not placed in worlds.");
                return;
            }

            var serialized = new SerializedObject(settings);
            SerializedProperty list = serialized.FindProperty("_pointsOfInterest");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == poi)
                {
                    return;
                }
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = poi;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetUpScene(NpcDefinition herbalist)
        {
            var save = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            var npcs = Object.FindAnyObjectByType<NpcManager>(FindObjectsInactive.Include);
            if (save == null || npcs == null)
            {
                Debug.LogError("EncounterSetup: open the world scene (WorldGenTest) - SaveManager or NpcManager not found; scene objects not made.");
                return;
            }

            EncounterRegistry registry = Object.FindAnyObjectByType<EncounterRegistry>(FindObjectsInactive.Include);
            if (registry == null)
            {
                registry = new GameObject("Encounters").AddComponent<EncounterRegistry>();
            }

            var saveSerialized = new SerializedObject(save);
            saveSerialized.FindProperty("_encounters").objectReferenceValue = registry;
            saveSerialized.ApplyModifiedPropertiesWithoutUndo();

            var npcSerialized = new SerializedObject(npcs);
            SerializedProperty definitions = npcSerialized.FindProperty("_definitions");
            bool listed = false;
            for (int i = 0; i < definitions.arraySize; i++)
            {
                listed |= definitions.GetArrayElementAtIndex(i).objectReferenceValue == herbalist;
            }

            if (!listed)
            {
                definitions.arraySize++;
                definitions.GetArrayElementAtIndex(definitions.arraySize - 1).objectReferenceValue = herbalist;
            }

            npcSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(registry.gameObject.scene);
        }

        internal static T GetOrCreate<T>(string path) where T : ScriptableObject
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
