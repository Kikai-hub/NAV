using System;
using System.Collections.Generic;
using System.Linq;
using NAV.Core.Localization;
using NAV.Core.Save;
using NAV.Gameplay.Npc;
using NAV.Story;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Story > Validate Dialogues (VILLAGE_PLAN V5): every DialogueGraph and QuestDefinition in
    /// the project through StoryValidator (missing nodes, nodes nothing leads to, unknown quests...),
    /// plus what only the editor can check - item ids against the ItemDatabase, quest givers against
    /// the NPC definitions, and that every text has a Russian line in Strings.json (run NAV >
    /// Localization > Collect Strings first, then translate what is listed).
    /// </summary>
    internal static class StoryValidation
    {
        private const string ItemDatabasePath = "Assets/NAV/ScriptableObjects/Core/DefaultItemDatabase.asset";

        [MenuItem("NAV/Story/Validate Dialogues")]
        private static void ValidateMenu()
        {
            List<string> problems = Validate();
            if (problems.Count == 0)
            {
                Debug.Log("[Story] Validate Dialogues: OK.");
            }
            else
            {
                Debug.LogWarning($"[Story] Validate Dialogues: {problems.Count} problem(s):\n" + string.Join("\n", problems));
            }
        }

        public static List<string> Validate()
        {
            var problems = new List<string>();
            List<QuestDefinition> quests = Load<QuestDefinition>();
            List<DialogueGraph> graphs = Load<DialogueGraph>();
            var questsById = new Dictionary<string, QuestDefinition>(StringComparer.Ordinal);
            foreach (QuestDefinition quest in quests)
            {
                if (!string.IsNullOrEmpty(quest.Id) && !questsById.TryAdd(quest.Id, quest))
                {
                    problems.Add($"Two quests have the id '{quest.Id}'.");
                }
            }

            QuestDefinition FindQuest(string id) => id != null && questsById.TryGetValue(id, out QuestDefinition q) ? q : null;

            var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            if (items == null)
            {
                problems.Add($"No ItemDatabase at {ItemDatabasePath} - item ids not checked.");
            }

            var npcIds = new HashSet<string>(Load<NpcDefinition>().Select(n => n.Id), StringComparer.Ordinal);
            var texts = new HashSet<string>(StringComparer.Ordinal);

            foreach (DialogueGraph graph in graphs)
            {
                problems.AddRange(StoryValidator.Validate(graph, FindQuest));
                texts.UnionWith(StoryValidator.Texts(graph));
                foreach (DialogueNode node in graph.Nodes)
                {
                    if (node == null)
                    {
                        continue;
                    }

                    CheckItems(items, $"{graph.name}/{node.Id}", node.Actions, new[] { node.Condition }, problems);
                    foreach (DialogueChoice choice in node.Choices)
                    {
                        if (choice != null)
                        {
                            CheckItems(items, $"{graph.name}/{node.Id}", choice.Actions, choice.Conditions, problems);
                        }
                    }
                }
            }

            foreach (QuestDefinition quest in quests)
            {
                problems.AddRange(StoryValidator.Validate(quest));
                Add(texts, quest.Title);
                Add(texts, quest.Description);
                if (!string.IsNullOrEmpty(quest.GiverNpcId) && !npcIds.Contains(quest.GiverNpcId))
                {
                    problems.Add($"{quest.name}: giver '{quest.GiverNpcId}' is not an NPC definition id.");
                }

                foreach (QuestObjectiveDefinition objective in quest.Objectives)
                {
                    if (objective == null)
                    {
                        continue;
                    }

                    Add(texts, objective.Text);
                    bool itemTarget = objective.Type == QuestObjectiveType.Gather || objective.Type == QuestObjectiveType.Deliver;
                    if (itemTarget && items != null && items.Get(objective.Target) == null)
                    {
                        problems.Add($"{quest.name}: objective item '{objective.Target}' is not in the ItemDatabase.");
                    }

                    if (objective.Type == QuestObjectiveType.Talk && !npcIds.Contains(objective.Target))
                    {
                        problems.Add($"{quest.name}: Talk target '{objective.Target}' is not an NPC definition id.");
                    }
                }

                foreach (QuestItemReward reward in quest.ItemRewards)
                {
                    if (reward != null && items != null && items.Get(reward.ItemId) == null)
                    {
                        problems.Add($"{quest.name}: reward item '{reward.ItemId}' is not in the ItemDatabase.");
                    }
                }

                CheckItems(items, quest.name, quest.RewardActions, quest.OfferConditions, problems);
            }

            Dictionary<string, string> russian = LoadRussian();
            foreach (string text in texts.OrderBy(t => t, StringComparer.Ordinal))
            {
                if (!russian.TryGetValue(text, out string ru) || string.IsNullOrWhiteSpace(ru))
                {
                    problems.Add($"No Russian line for \"{text}\" (Collect Strings, then translate).");
                }
            }

            return problems;
        }

        private static void CheckItems(ItemDatabase items, string where, IEnumerable<StoryAction> actions, IEnumerable<StoryCondition> conditions, List<string> problems)
        {
            if (items == null)
            {
                return;
            }

            foreach (StoryAction action in actions)
            {
                bool namesItem = action != null && (action.Type == StoryActionType.GiveItem || action.Type == StoryActionType.TakeItem);
                if (namesItem && items.Get(action.Key) == null)
                {
                    problems.Add($"{where}: action {action.Type} on item '{action.Key}', which is not in the ItemDatabase.");
                }
            }

            foreach (StoryCondition condition in conditions)
            {
                if (condition != null && condition.Type == StoryConditionType.HasItem && items.Get(condition.Key) == null)
                {
                    problems.Add($"{where}: condition HasItem on '{condition.Key}', which is not in the ItemDatabase.");
                }
            }
        }

        private static void Add(HashSet<string> texts, string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                texts.Add(text);
            }
        }

        private static Dictionary<string, string> LoadRussian()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            var asset = Resources.Load<TextAsset>(Loc.ResourcePath);
            if (asset == null)
            {
                return result;
            }

            Loc.Table table = JsonUtility.FromJson<Loc.Table>(asset.text);
            foreach (Loc.Entry entry in table.entries)
            {
                if (!string.IsNullOrEmpty(entry.en))
                {
                    result[entry.en] = entry.ru;
                }
            }

            return result;
        }

        private static List<T> Load<T>() where T : UnityEngine.Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null)
                .ToList();
        }
    }
}
