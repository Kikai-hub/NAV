using System.Collections.Generic;
using System.IO;
using NAV.Core.Save;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Gameplay.Story;
using NAV.Presentation.Npc;
using NAV.Story;
using NAV.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace NAV.Editor
{
    /// <summary>
    /// Dialogues and quests, VILLAGE_PLAN V5. NAV > Story > Set Up Story:
    /// <list type="bullet">
    /// <item>ScriptableObjects/Story: QuestDatabase, the test quest Q_BringWood ("Wood for the
    /// winter": deliver 5 wood to the Villager, reward 3 resin) and Dialogue_Villager (greeting on
    /// the first meeting, the offer, a reminder, the hand-in, thanks afterwards) - rebuilt in place;</item>
    /// <item>the Villager definition gets the dialogue; the NpcBase prefab gets NpcQuestMarker (! / ?);</item>
    /// <item>in the open scene: a "Story" object (StoryState) and a "Story UI" object
    /// (DialogueUIController, QuestJournalUI) wired to the HUD's panel settings and the player.</item>
    /// </list>
    /// Save the scene afterwards. NAV > Story > Validate Dialogues checks every graph and quest.
    /// </summary>
    internal static class StorySetup
    {
        private const string Folder = "Assets/NAV/ScriptableObjects/Story";
        private const string DatabasePath = Folder + "/QuestDatabase.asset";
        private const string QuestPath = Folder + "/Q_BringWood.asset";
        private const string DialoguePath = Folder + "/Dialogue_Villager.asset";
        private const string VillagerPath = "Assets/NAV/ScriptableObjects/Npc/Villager.asset";
        private const string NpcPrefabPath = "Assets/NAV/Prefabs/Npc/NpcBase.prefab";
        private const string DialogueStylePath = "Assets/NAV/Scripts/UI/DialoguePanel.uss";
        private const string JournalStylePath = "Assets/NAV/Scripts/UI/QuestJournal.uss";

        public const string BringWood = "Q_BringWood";
        private const string Wood = "wood";
        private const string Resin = "Resin";
        private const string MetFlag = "met_villager";

        [MenuItem("NAV/Story/Set Up Story")]
        private static void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }

            QuestDefinition quest = GetOrCreate<QuestDefinition>(QuestPath);
            quest.Set(BringWood, "Wood for the winter",
                "Winters here are long, and the villager's woodpile is thin. Bring five logs of wood.",
                "Villager", true,
                new[] { new QuestObjectiveDefinition(QuestObjectiveType.Deliver, Wood, 5, "Bring wood") },
                new[] { new QuestItemReward(Resin, 3) },
                null,
                new[] { new StoryAction(StoryActionType.SetFlag, "helped_villager", 1) });
            EditorUtility.SetDirty(quest);

            QuestDatabase database = GetOrCreate<QuestDatabase>(DatabasePath);
            var quests = new List<QuestDefinition>(database.Quests);
            quests.RemoveAll(q => q == null);
            if (!quests.Contains(quest))
            {
                quests.Add(quest);
            }

            database.Set(quests);
            EditorUtility.SetDirty(database);

            DialogueGraph dialogue = GetOrCreate<DialogueGraph>(DialoguePath);
            BuildVillagerDialogue(dialogue);
            EditorUtility.SetDirty(dialogue);

            var villager = AssetDatabase.LoadAssetAtPath<NpcDefinition>(VillagerPath);
            if (villager != null)
            {
                var serialized = new SerializedObject(villager);
                serialized.FindProperty("_dialogue").objectReferenceValue = dialogue;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError($"StorySetup: {VillagerPath} not found - the Villager has no dialogue.");
            }

            AddQuestMarker();
            AssetDatabase.SaveAssets();
            SetUpScene(database);
            Debug.Log("StorySetup: quests, the Villager's dialogue, quest marks and the scene's Story objects are set up. Save the scene.");
        }

        private static void BuildVillagerDialogue(DialogueGraph graph)
        {
            DialogueChoice Answer(string text, string next, params StoryAction[] actions) => new(text, next, null, actions);

            graph.Set("start", new[]
            {
                DialogueNode.Branch("start", StoryCondition.Quest(BringWood, QuestState.ReadyToTurnIn), "turnin", "check_active"),
                DialogueNode.Branch("check_active", StoryCondition.Quest(BringWood, QuestState.Active), "remind", "check_done"),
                DialogueNode.Branch("check_done", StoryCondition.Quest(BringWood, QuestState.Completed), "thanks_again", "check_met"),
                DialogueNode.Branch("check_met", new StoryCondition(StoryConditionType.FlagSet, MetFlag), "offer", "greet"),

                DialogueNode.Line("greet", "Good day, {player}. I don't think we've met - I am {npc}.", "set_met"),
                DialogueNode.Do("set_met", "offer", new StoryAction(StoryActionType.SetFlag, MetFlag, 1)),
                DialogueNode.Choice("offer", "Our winters are long and the woodpile is thin. Could you bring me five logs of wood?",
                    Answer("I'll bring them.", "accept", new StoryAction(StoryActionType.StartQuest, BringWood)),
                    Answer("What's in it for me?", "reward_info"),
                    Answer("Not now.", "later")),
                DialogueNode.Line("reward_info", "I'll share some resin - good for torches and glue. And my thanks, of course.", "offer"),
                DialogueNode.Line("accept", "Thank you! The forest is full of wood - just mind the wolves.", null),
                DialogueNode.Line("later", "Well, come back if you change your mind.", null),

                DialogueNode.Choice("remind", "Did you bring the wood?",
                    Answer("Not yet, I'm on it.", "remind_ok"),
                    Answer("Remind me, what was it?", "remind_info")),
                DialogueNode.Line("remind_ok", "Take your time - but winter won't wait.", null),
                DialogueNode.Line("remind_info", "Five logs of wood. The forest has plenty.", null),

                DialogueNode.Choice("turnin", "Is that wood I see? Five logs, just as I asked!",
                    Answer("Here, take them.", "turnin_thanks", new StoryAction(StoryActionType.TurnInQuest, BringWood)),
                    Answer("Later.", null)),
                DialogueNode.Line("turnin_thanks", "Bless you! Here is the resin, as promised.", null),

                DialogueNode.Line("thanks_again", "The woodpile is full thanks to you. Stay warm, {player}.", null),
            });
        }

        private static void AddQuestMarker()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(NpcPrefabPath);
            try
            {
                var bubble = root.GetComponent<NpcSpeechBubble>();
                NpcQuestMarker marker = root.GetComponent<NpcQuestMarker>();
                if (marker == null)
                {
                    marker = root.AddComponent<NpcQuestMarker>();
                }

                if (bubble != null)
                {
                    var bubbleSerialized = new SerializedObject(bubble);
                    var markerSerialized = new SerializedObject(marker);
                    markerSerialized.FindProperty("_font").objectReferenceValue = bubbleSerialized.FindProperty("_font").objectReferenceValue;
                    markerSerialized.FindProperty("_textShader").objectReferenceValue = bubbleSerialized.FindProperty("_textShader").objectReferenceValue;
                    markerSerialized.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    Debug.LogError("StorySetup: NpcBase has no NpcSpeechBubble to copy the font and text shader from - set NpcQuestMarker's by hand.");
                }

                PrefabUtility.SaveAsPrefabAsset(root, NpcPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetUpScene(QuestDatabase database)
        {
            var save = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            var inventory = Object.FindAnyObjectByType<PlayerInventory>(FindObjectsInactive.Include);
            var input = Object.FindAnyObjectByType<PlayerInputHandler>(FindObjectsInactive.Include);
            var chat = Object.FindAnyObjectByType<ChatUI>(FindObjectsInactive.Include);
            if (save == null || inventory == null || input == null || chat == null)
            {
                Debug.LogError("StorySetup: open the world scene (WorldGenTest) - SaveManager, PlayerInventory, PlayerInputHandler or ChatUI not found; scene objects not made.");
                return;
            }

            Object items = new SerializedObject(save).FindProperty("_itemDatabase").objectReferenceValue;
            Object panelSettings = new SerializedObject(chat).FindProperty("_panelSettings").objectReferenceValue;

            StoryState story = Object.FindAnyObjectByType<StoryState>(FindObjectsInactive.Include);
            if (story == null)
            {
                story = new GameObject("Story").AddComponent<StoryState>();
            }

            var storySerialized = new SerializedObject(story);
            storySerialized.FindProperty("_quests").objectReferenceValue = database;
            storySerialized.FindProperty("_items").objectReferenceValue = items;
            storySerialized.FindProperty("_playerInventory").objectReferenceValue = inventory;
            storySerialized.ApplyModifiedPropertiesWithoutUndo();

            var saveSerialized = new SerializedObject(save);
            saveSerialized.FindProperty("_story").objectReferenceValue = story;
            saveSerialized.ApplyModifiedPropertiesWithoutUndo();

            DialogueUIController dialogueUi = Object.FindAnyObjectByType<DialogueUIController>(FindObjectsInactive.Include);
            GameObject uiObject = dialogueUi != null ? dialogueUi.gameObject : new GameObject("Story UI");
            if (dialogueUi == null)
            {
                dialogueUi = uiObject.AddComponent<DialogueUIController>();
            }

            QuestJournalUI journal = uiObject.GetComponent<QuestJournalUI>();
            if (journal == null)
            {
                journal = uiObject.AddComponent<QuestJournalUI>();
            }
            Wire(dialogueUi, panelSettings, AssetDatabase.LoadAssetAtPath<StyleSheet>(DialogueStylePath), input);
            Wire(journal, panelSettings, AssetDatabase.LoadAssetAtPath<StyleSheet>(JournalStylePath), input);

            EditorSceneManager.MarkSceneDirty(story.gameObject.scene);
        }

        private static void Wire(Component component, Object panelSettings, StyleSheet style, PlayerInputHandler input)
        {
            var serialized = new SerializedObject(component);
            serialized.FindProperty("_panelSettings").objectReferenceValue = panelSettings;
            serialized.FindProperty("_style").objectReferenceValue = style;
            serialized.FindProperty("_input").objectReferenceValue = input;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
    }
}
