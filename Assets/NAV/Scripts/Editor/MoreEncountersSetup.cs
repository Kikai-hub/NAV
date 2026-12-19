using System.Collections.Generic;
using System.IO;
using NAV.Gameplay.Encounters;
using NAV.Gameplay.Npc;
using NAV.Story;
using NAV.World.Biomes;
using NAV.World.Generation;
using NAV.World.Generation.Hybrid;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The other three meetings of VILLAGE_PLAN V6 (the herbalist is EncounterSetup) -
    /// NAV > Settlement > Set Up More Encounters builds, in place:
    /// <list type="bullet">
    /// <item><b>Woodcutter</b> pinned under an oak trunk (OakLog - chop it away with an axe); camp: a chopping
    /// stump and a pile of logs; POI WoodcutterCamp (forest, birch grove, dense forest).</item>
    /// <item><b>Hunter</b> wounded by a boar that is still there and angry (WildBoar, provoked); camp: a hide
    /// on a drying frame and a fire ring; POI HunterCamp (forest, plains, birch grove).</item>
    /// <item><b>Carpenter</b> with a broken cart - their quest Q_CarpenterCart (deliver 12 wood) mends it;
    /// camp: the cart with a wheel off; POI CarpenterCart (plains, forest).</item>
    /// </list>
    /// For each: the dialogue (Dialogue_&lt;Trade&gt;: the trouble, thanks - a man's or a woman's words where
    /// Russian differs, the invitation with "no village" / "no room" / "I'll come", on the way, at home),
    /// the encounter (Enc_&lt;Trade&gt;), the camp prefab (placeholder primitives) and the POI (3 per world,
    /// within 8 % of the radius, priorities -11..-13 - after every older kind, so their spots don't move)
    /// in HybridWorldSettings; the NPC definitions (NpcBodySetup) get their dialogue and are listed in the
    /// scene's NpcManager. Run NAV > Npc > Build Npc Bodies first. Save the scene afterwards.
    /// </summary>
    internal static class MoreEncountersSetup
    {
        private const string NpcFolder = "Assets/NAV/ScriptableObjects/Npc";
        private const string StoryFolder = "Assets/NAV/ScriptableObjects/Story";
        private const string EncounterFolder = "Assets/NAV/ScriptableObjects/Settlement";
        private const string PoiFolder = "Assets/NAV/ScriptableObjects/World/Poi";
        private const string PrefabFolder = "Assets/NAV/Prefabs/World/Poi";
        private const string BiomeFolder = "Assets/NAV/ScriptableObjects/Biomes";
        private const string QuestDatabasePath = StoryFolder + "/QuestDatabase.asset";
        private const string CarpenterQuestPath = StoryFolder + "/Q_CarpenterCart.asset";
        private const string OakLogPath = "Assets/NAV/Prefabs/World/Felling/OakLog.prefab";
        private const string BoarPath = "Assets/NAV/Prefabs/Creatures/WildBoar.prefab";
        private const string FurMaterialPath = "Assets/NAV/Materials/Building/BedFur.mat";
        private const string WoodMaterialPath = "Assets/NAV/Materials/Building/PineLog_material.mat";
        private const string PlankMaterialPath = "Assets/NAV/Materials/Building/Plank_material.mat";
        private const string LogEndMaterialPath = "Assets/NAV/Materials/Building/LogEnd_material.mat";
        private const string MossMaterialPath = "Assets/NAV/Materials/Building/Moss_material.mat";

        public const string CarpenterQuest = "Q_CarpenterCart";

        [MenuItem("NAV/Settlement/Set Up More Encounters")]
        private static void SetUp()
        {
            Material fur = AssetDatabase.LoadAssetAtPath<Material>(FurMaterialPath);
            Material wood = AssetDatabase.LoadAssetAtPath<Material>(WoodMaterialPath);
            Material plank = AssetDatabase.LoadAssetAtPath<Material>(PlankMaterialPath) ?? wood;
            Material logEnd = AssetDatabase.LoadAssetAtPath<Material>(LogEndMaterialPath) ?? wood;
            Material moss = AssetDatabase.LoadAssetAtPath<Material>(MossMaterialPath);
            var oakLog = AssetDatabase.LoadAssetAtPath<GameObject>(OakLogPath);
            var boar = AssetDatabase.LoadAssetAtPath<GameObject>(BoarPath);
            if (oakLog == null || boar == null)
            {
                Debug.LogError($"MoreEncountersSetup: {OakLogPath} or {BoarPath} not found.");
                return;
            }

            var built = new List<NpcDefinition>();

            // ---- Woodcutter: pinned under a trunk ----
            NpcDefinition woodcutter = Npc("Woodcutter");
            if (woodcutter != null)
            {
                DialogueGraph dialogue = Graph("Woodcutter");
                BuildWoodcutterDialogue(dialogue);
                woodcutter = SetDialogue(woodcutter, dialogue);
                NpcEncounterDefinition encounter = Encounter("Woodcutter", woodcutter, null, 0);
                encounter.EditorConfigureTrouble(EncounterTrouble.PinnedUnderLog, false, oakLog, null,
                    "Help! I'm stuck under the trunk!", "Phew... my legs are free!", 0.5f, 6f);
                GameObject camp = Camp("Woodcutter", encounter, new Vector3(0f, 0f, 1.4f), root =>
                {
                    EncounterSetup.Part(root, "ChoppingStump", PrimitiveType.Cylinder, new Vector3(1.6f, 0.25f, -0.8f), new Vector3(0.6f, 0.25f, 0.6f), 0f, logEnd);
                    for (int i = 0; i < 3; i++)
                    {
                        Transform log = EncounterSetup.Part(root, $"PileLog{i}", PrimitiveType.Cylinder,
                            new Vector3(-1.6f, 0.2f + (i == 2 ? 0.32f : 0f), -1.2f + (i == 2 ? 0.17f : i * 0.36f)), new Vector3(0.32f, 0.9f, 0.32f), 0f, wood);
                        log.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    }
                });
                AddPoi("WoodcutterCamp", "Woodcutter's Camp", new Color(0.7f, 0.5f, 0.3f), -11, camp, 10f, "ForestBiome", "BirchGroveBiome", "DenseForestBiome");
                built.Add(woodcutter);
            }

            // ---- Hunter: an angry boar ----
            NpcDefinition hunter = Npc("Hunter");
            if (hunter != null)
            {
                DialogueGraph dialogue = Graph("Hunter");
                BuildHunterDialogue(dialogue);
                hunter = SetDialogue(hunter, dialogue);
                NpcEncounterDefinition encounter = Encounter("Hunter", hunter, boar, 1);
                encounter.EditorConfigureTrouble(EncounterTrouble.Beasts, true, null, null,
                    "Help! The boar!", "That beast won't bother anyone again.", 0.55f, 7f);
                GameObject camp = Camp("Hunter", encounter, new Vector3(0f, 0f, 1.3f), root =>
                {
                    EncounterSetup.Part(root, "FramePoleL", PrimitiveType.Cylinder, new Vector3(-0.8f, 0.8f, -1.6f), new Vector3(0.06f, 0.8f, 0.06f), 0f, wood);
                    EncounterSetup.Part(root, "FramePoleR", PrimitiveType.Cylinder, new Vector3(0.8f, 0.8f, -1.6f), new Vector3(0.06f, 0.8f, 0.06f), 0f, wood);
                    Transform bar = EncounterSetup.Part(root, "FrameBar", PrimitiveType.Cylinder, new Vector3(0f, 1.5f, -1.6f), new Vector3(0.05f, 0.85f, 0.05f), 0f, wood);
                    bar.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    EncounterSetup.Part(root, "Hide", PrimitiveType.Cube, new Vector3(0f, 1.0f, -1.6f), new Vector3(1.2f, 0.9f, 0.04f), 0f, fur);
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = i / 7f * Mathf.PI * 2f;
                        EncounterSetup.Part(root, $"FireStone{i}", PrimitiveType.Sphere, new Vector3(1.6f + Mathf.Cos(angle) * 0.45f, 0.08f, 0.2f + Mathf.Sin(angle) * 0.45f), new Vector3(0.22f, 0.16f, 0.2f), 0f, moss);
                    }
                });
                AddPoi("HunterCamp", "Hunter's Camp", new Color(0.75f, 0.35f, 0.3f), -12, camp, 10f, "ForestBiome", "PlainsBiome", "BirchGroveBiome");
                built.Add(hunter);
            }

            // ---- Carpenter: a broken cart, a quest ----
            NpcDefinition carpenter = Npc("Carpenter");
            if (carpenter != null)
            {
                BuildCarpenterQuest();
                DialogueGraph dialogue = Graph("Carpenter");
                BuildCarpenterDialogue(dialogue);
                carpenter = SetDialogue(carpenter, dialogue);
                NpcEncounterDefinition encounter = Encounter("Carpenter", carpenter, null, 0);
                encounter.EditorConfigureTrouble(EncounterTrouble.NeedsItems, false, null, CarpenterQuest,
                    "My wheel... what do I do now?", "It runs again!", 0.9f, 6f);
                GameObject camp = Camp("Carpenter", encounter, new Vector3(1.6f, 0f, 0.6f), root =>
                {
                    EncounterSetup.Part(root, "CartBed", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f), new Vector3(1.2f, 0.12f, 2.2f), 0f, plank);
                    EncounterSetup.Part(root, "CartSideL", PrimitiveType.Cube, new Vector3(-0.58f, 0.95f, 0f), new Vector3(0.06f, 0.35f, 2.2f), 0f, plank);
                    EncounterSetup.Part(root, "CartSideR", PrimitiveType.Cube, new Vector3(0.58f, 0.95f, 0f), new Vector3(0.06f, 0.35f, 2.2f), 0f, plank);
                    Transform shaft = EncounterSetup.Part(root, "Shaft", PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 1.9f), new Vector3(0.07f, 0.8f, 0.07f), 0f, wood);
                    shaft.localRotation = Quaternion.Euler(80f, 0f, 0f);
                    foreach (Vector3 at in new[] { new Vector3(-0.68f, 0.45f, 0.75f), new Vector3(0.68f, 0.45f, 0.75f), new Vector3(-0.68f, 0.45f, -0.75f) })
                    {
                        Transform wheel = EncounterSetup.Part(root, "Wheel", PrimitiveType.Cylinder, at, new Vector3(0.9f, 0.04f, 0.9f), 0f, wood);
                        wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    }

                    // The broken one lies on the ground; the corner of the cart sags.
                    EncounterSetup.Part(root, "BrokenWheel", PrimitiveType.Cylinder, new Vector3(1.3f, 0.04f, -1.2f), new Vector3(0.9f, 0.04f, 0.9f), 20f, wood);
                    root.Find("CartBed").localRotation = Quaternion.Euler(4f, 0f, -6f);
                });
                AddPoi("CarpenterCart", "Carpenter's Cart", new Color(0.85f, 0.7f, 0.45f), -13, camp, 8f, "PlainsBiome", "ForestBiome");
                built.Add(carpenter);
            }

            AssetDatabase.SaveAssets();
            foreach (NpcDefinition npc in built)
            {
                EncounterSetup.SetUpScene(npc);
            }

            Debug.Log($"MoreEncountersSetup: {built.Count} meetings (woodcutter, hunter, carpenter) set up. Save the scene.");
        }

        // ---- dialogues ----

        private static DialogueChoice Answer(string text, string next, StoryCondition[] conditions = null, params StoryAction[] actions) =>
            new(text, next, conditions, actions);

        private static readonly StoryCondition Village = new(StoryConditionType.VillageLevelAtLeast, null, 0);
        private static readonly StoryCondition NoVillage = new(StoryConditionType.VillageLevelAtLeast, null, 0, true);
        private static readonly StoryCondition Room = new(StoryConditionType.VillageHasRoom);
        private static readonly StoryCondition NoRoom = new(StoryConditionType.VillageHasRoom, null, 0, true);
        private static readonly StoryCondition Female = new(StoryConditionType.SpeakerFemale);

        /// <summary>The shared tail: the invitation (village with room / full / none / later), on the way, at home.</summary>
        private static IEnumerable<DialogueNode> Invitation(string id, string ask, string accept, string full, string noVillage, string wait,
            string onWay, string homeGreeting, string homeQuestion, string homeAnswer)
        {
            yield return DialogueNode.Choice("ask", ask,
                Answer("I have a village. Come and live with us.", "accept", new[] { Village, Room }, new StoryAction(StoryActionType.InviteNpc, id)),
                Answer("I have a village. Come and live with us.", "full", new[] { Village, NoRoom }),
                Answer("Will you come with me?", "no_village", new[] { NoVillage }),
                Answer("Rest. I'll be back.", "wait"));
            yield return DialogueNode.Line("accept", accept, null);
            yield return DialogueNode.Line("full", full, null);
            yield return DialogueNode.Line("no_village", noVillage, null);
            yield return DialogueNode.Line("wait", wait, null);
            yield return DialogueNode.Line("on_way", onWay, null);
            yield return DialogueNode.Choice("home", homeGreeting, Answer(homeQuestion, "home_answer"), Answer("Take care.", null));
            yield return DialogueNode.Line("home_answer", homeAnswer, null);
        }

        private static IEnumerable<DialogueNode> Stages(string id, string rescuedNext, string waitingNext)
        {
            // Who already lives here talks as a resident, however they came (2026-12-19: a carpenter with no meeting
            // record kept offering his cart quest and never got to "build us a house").
            yield return DialogueNode.Branch("start", new StoryCondition(StoryConditionType.SpeakerIsResident), "home", "check_joined");
            yield return DialogueNode.Branch("check_joined", StoryCondition.Encounter(id, EncounterStage.Joined), "home", "check_invited");
            yield return DialogueNode.Branch("check_invited", StoryCondition.Encounter(id, EncounterStage.Invited), "on_way", "check_rescued");
            yield return DialogueNode.Branch("check_rescued", StoryCondition.Encounter(id, EncounterStage.Rescued), rescuedNext, waitingNext);
        }

        /// <summary>Thanks once (a man's or a woman's words), then the invitation.</summary>
        private static IEnumerable<DialogueNode> Thanks(string flag, string male, string female)
        {
            yield return DialogueNode.Branch("check_thanked", new StoryCondition(StoryConditionType.FlagSet, flag), "ask", "thanks_who");
            yield return DialogueNode.Branch("thanks_who", Female, "thanks_f", "thanks_m");
            yield return DialogueNode.Line("thanks_m", male, "set_thanked");
            yield return DialogueNode.Line("thanks_f", female, "set_thanked");
            yield return DialogueNode.Do("set_thanked", "ask", new StoryAction(StoryActionType.SetFlag, flag, 1));
        }

        private static void BuildWoodcutterDialogue(DialogueGraph graph)
        {
            var nodes = new List<DialogueNode>();
            nodes.AddRange(Stages("Woodcutter", "check_thanked", "stuck"));
            nodes.Add(DialogueNode.Line("stuck", "The trunk is right on my legs! Take an axe and chop it off me, quickly!", null));
            nodes.AddRange(Thanks("thanked_woodcutter",
                "Thank you, {player}! I thought I'd die under that trunk. I'm {npc} - felling trees is my trade.",
                "Thank you, {player}! I was sure I'd never get out from under it. I'm {npc} - felling trees is my trade."));
            nodes.AddRange(Invitation("Woodcutter",
                "My leg hurts, but it will mend. Where are you headed, {player}?",
                "A village needs an axe. I'll come - and there will be firewood for every hearth.",
                "No room for one more yet? Build it up - I'll wait.",
                "Where to - the open field? Set up a chief's seat and a fence, then call me.",
                "I'll sit here a while. The leg needs rest.",
                "I'm sharpening my axe - see you at the gates.",
                "Good day, {player}. The axe is sharp, the woodpile grows.",
                "How is the work?",
                "Trees fall, logs pile up. Soon I'll plant saplings where they stood."));
            graph.Set("start", nodes);
            EditorUtility.SetDirty(graph);
        }

        private static void BuildHunterDialogue(DialogueGraph graph)
        {
            var nodes = new List<DialogueNode>();
            nodes.AddRange(Stages("Hunter", "check_thanked", "stuck"));
            nodes.Add(DialogueNode.Line("stuck", "The boar! Watch out for the boar - it has already got me!", null));
            nodes.AddRange(Thanks("thanked_hunter",
                "What a beast... Thank you, {player}. I'm {npc}. The boar caught me unawares - and I call myself a hunter!",
                "What a beast... Thank you, {player}. I'm {npc}. The boar caught me unawares - and I call myself a huntress!"));
            nodes.AddRange(Invitation("Hunter",
                "I can walk, if slowly. What do you say, {player}?",
                "A village means meat on the table every day. Lead on - I'll follow.",
                "Your village is full for now. Make room and I'll come.",
                "A hunter needs a hearth to come back to. Build a village first.",
                "I'll bind my wound and wait.",
                "I'll pack my bow and furs - see you at the gates.",
                "Good hunting, {player}?",
                "How is the hunt?",
                "There is game enough in these woods. Nobody in the village will go hungry."));
            graph.Set("start", nodes);
            EditorUtility.SetDirty(graph);
        }

        private static void BuildCarpenterDialogue(DialogueGraph graph)
        {
            var nodes = new List<DialogueNode>();
            nodes.AddRange(Stages("Carpenter", "ask", "check_quest"));
            nodes.Add(DialogueNode.Branch("check_quest", StoryCondition.Quest(CarpenterQuest, QuestState.ReadyToTurnIn), "turnin", "check_active"));
            nodes.Add(DialogueNode.Branch("check_active", StoryCondition.Quest(CarpenterQuest, QuestState.Active), "remind", "check_done"));
            // Done once, never offered again: straight to the move.
            nodes.Add(DialogueNode.Branch("check_done", StoryCondition.Quest(CarpenterQuest, QuestState.Completed), "ask", "offer"));
            nodes.Add(DialogueNode.Choice("offer", "The wheel broke right in the middle of the road... I need wood for a new one. Will you bring me twelve logs?",
                Answer("I'll bring them.", "offer_yes", null, new StoryAction(StoryActionType.StartQuest, CarpenterQuest)),
                Answer("Not now.", "offer_no")));
            nodes.Add(DialogueNode.Line("offer_yes", "Thank you! I'll wait here by my cart.", null));
            nodes.Add(DialogueNode.Line("offer_no", "As you can see, I'm not going anywhere.", null));
            nodes.Add(DialogueNode.Line("remind", "Twelve logs for a wheel - I'll have it done in no time.", null));
            nodes.Add(DialogueNode.Choice("turnin", "That's the wood! Give it here.",
                Answer("Here, take it.", "fixed", null, new StoryAction(StoryActionType.TurnInQuest, CarpenterQuest)),
                Answer("Later.", null)));
            nodes.Add(DialogueNode.Line("fixed", "There - the wheel turns again! I'm {npc}, a carpenter.", "ask"));
            nodes.AddRange(Invitation("Carpenter",
                "The cart is whole - and where to now? Where do you live, {player}?",
                "A village that needs building? A carpenter's dream. I'll come.",
                "Your village is full. Make room for one more and I'll come.",
                "Nothing to build there yet? Raise a chief's seat and a fence - then I'll come with my tools.",
                "I'll mend the harness meanwhile.",
                "I'll load my tools onto the cart and drive over.",
                "Good day, {player}! Any work for my hands?",
                "What can you build?",
                "Houses, fences, a bridge - just say the word."));

            // At home he builds houses (V7): his own greeting gets a third answer that opens his panel.
            DialogueNode greeting = nodes.Find(n => n.Id == "home");
            nodes.Remove(greeting);
            nodes.Add(DialogueNode.Choice("home", greeting.Text,
                Answer("Build us a house.", "home_build", null, new StoryAction(StoryActionType.OpenProfessionPanel, "Carpenter")),
                Answer("What can you build?", "home_answer"),
                Answer("Take care.", null)));
            nodes.Add(DialogueNode.Line("home_build", "Choose where it should stand - and make sure the community chests hold enough wood.", null));
            graph.Set("start", nodes);
            EditorUtility.SetDirty(graph);
        }

        private static void BuildCarpenterQuest()
        {
            QuestDefinition quest = EncounterSetup.GetOrCreate<QuestDefinition>(CarpenterQuestPath);
            quest.Set(CarpenterQuest, "A wheel for the cart",
                "A carpenter's cart broke a wheel on the road. Bring twelve logs for a new one.",
                "Carpenter", true,
                new[] { new QuestObjectiveDefinition(QuestObjectiveType.Deliver, "wood", 12, "Bring wood") });
            EditorUtility.SetDirty(quest);

            QuestDatabase database = EncounterSetup.GetOrCreate<QuestDatabase>(QuestDatabasePath);
            var quests = new List<QuestDefinition>(database.Quests);
            quests.RemoveAll(q => q == null);
            if (!quests.Contains(quest))
            {
                quests.Add(quest);
            }

            database.Set(quests);
            EditorUtility.SetDirty(database);
        }

        // ---- assets ----

        private static NpcDefinition Npc(string trade)
        {
            var npc = AssetDatabase.LoadAssetAtPath<NpcDefinition>($"{NpcFolder}/{trade}.asset");
            if (npc == null)
            {
                Debug.LogError($"MoreEncountersSetup: {NpcFolder}/{trade}.asset not found - run NAV > Npc > Build Npc Bodies first.");
            }

            return npc;
        }

        private static DialogueGraph Graph(string trade) => EncounterSetup.GetOrCreate<DialogueGraph>($"{StoryFolder}/Dialogue_{trade}.asset");

        private static NpcDefinition SetDialogue(NpcDefinition npc, DialogueGraph dialogue)
        {
            var serialized = new SerializedObject(npc);
            serialized.FindProperty("_dialogue").objectReferenceValue = dialogue;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        private static NpcEncounterDefinition Encounter(string trade, NpcDefinition npc, GameObject threat, int threatCount)
        {
            NpcEncounterDefinition encounter = EncounterSetup.GetOrCreate<NpcEncounterDefinition>($"{EncounterFolder}/Enc_{trade}.asset");
            encounter.EditorConfigure($"Enc_{trade}", npc, threat, threatCount);
            EditorUtility.SetDirty(encounter);
            return encounter;
        }

        private static GameObject Camp(string trade, NpcEncounterDefinition encounter, Vector3 npcSpot, System.Action<Transform> props)
        {
            string path = $"{PrefabFolder}/Poi_{trade}Camp.prefab";
            var root = new GameObject($"Poi_{trade}Camp");
            try
            {
                root.AddComponent<PoiInstance>();
                var site = root.AddComponent<NpcEncounterSite>();
                var spot = new GameObject("NpcSpot").transform;
                spot.SetParent(root.transform, false);
                spot.localPosition = npcSpot;
                props(root.transform);

                var serialized = new SerializedObject(site);
                serialized.FindProperty("_definition").objectReferenceValue = encounter;
                serialized.FindProperty("_npcSpot").objectReferenceValue = spot;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Directory.CreateDirectory(PrefabFolder);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddPoi(string id, string displayName, Color color, int priority, GameObject prefab, float clearRadius, params string[] biomeNames)
        {
            PoiDefinition poi = EncounterSetup.GetOrCreate<PoiDefinition>($"{PoiFolder}/{id}.asset");
            var biomes = new List<BiomeDefinition>();
            foreach (string biomeName in biomeNames)
            {
                var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>($"{BiomeFolder}/{biomeName}.asset");
                if (biome != null)
                {
                    biomes.Add(biome);
                }
                else
                {
                    Debug.LogError($"MoreEncountersSetup: biome {biomeName} not found.");
                }
            }

            // Lower than every older kind: placed after them, so their spots don't move (VILLAGE_PLAN 12.3).
            poi.EditorConfigure(id, displayName, color, 3, priority, biomes, true, new Vector2(0.5f, 150f), new Vector2(0f, 0.08f), 250f, 600f);
            var serialized = new SerializedObject(poi);
            serialized.FindProperty("_prefab").objectReferenceValue = prefab;
            serialized.FindProperty("_clearRadius").floatValue = clearRadius;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(poi);
            EncounterSetup.AddToWorld(poi);
        }
    }
}
