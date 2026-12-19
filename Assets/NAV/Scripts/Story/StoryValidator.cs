using System;
using System.Collections.Generic;

namespace NAV.Story
{
    /// <summary>
    /// Checks dialogue graphs and quests for mistakes that would break a conversation in play
    /// (NAV > Story > Validate Dialogues adds the localization and item checks on top):
    /// missing/duplicate ids, links to nodes that don't exist, nodes nothing leads to, empty texts,
    /// answers without a target, unknown quests.
    /// </summary>
    public static class StoryValidator
    {
        public static List<string> Validate(DialogueGraph graph, Func<string, QuestDefinition> quests = null)
        {
            var problems = new List<string>();
            if (graph == null)
            {
                problems.Add("No graph.");
                return problems;
            }

            string name = graph.name;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DialogueNode node in graph.Nodes)
            {
                if (node == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(node.Id))
                {
                    problems.Add($"{name}: a {node.Type} node has no id.");
                }
                else if (!ids.Add(node.Id))
                {
                    problems.Add($"{name}: two nodes are called '{node.Id}'.");
                }
            }

            if (graph.Find(graph.StartNode) == null)
            {
                problems.Add($"{name}: the start node '{graph.StartNode}' does not exist.");
            }

            foreach (DialogueNode node in graph.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.Id))
                {
                    continue;
                }

                string where = $"{name}/{node.Id}";
                switch (node.Type)
                {
                    case DialogueNodeType.Line:
                        if (string.IsNullOrWhiteSpace(node.Text))
                        {
                            problems.Add($"{where}: a line without text.");
                        }

                        CheckLink(graph, where, node.Next, true, problems);
                        break;
                    case DialogueNodeType.Choice:
                        if (node.Choices.Count == 0)
                        {
                            problems.Add($"{where}: a choice without answers.");
                        }

                        if (node.Choices.Count > 4)
                        {
                            problems.Add($"{where}: {node.Choices.Count} answers - the window shows at most 4.");
                        }

                        for (int i = 0; i < node.Choices.Count; i++)
                        {
                            DialogueChoice choice = node.Choices[i];
                            if (choice == null || string.IsNullOrWhiteSpace(choice.Text))
                            {
                                problems.Add($"{where}: answer {i + 1} has no text.");
                                continue;
                            }

                            CheckLink(graph, $"{where} answer {i + 1}", choice.Next, true, problems);
                            CheckConditions(choice.Conditions, $"{where} answer {i + 1}", quests, problems);
                            CheckActions(choice.Actions, $"{where} answer {i + 1}", quests, problems);
                        }

                        break;
                    case DialogueNodeType.Condition:
                        CheckConditions(new[] { node.Condition }, where, quests, problems);
                        CheckLink(graph, where + " (true)", node.Next, true, problems);
                        CheckLink(graph, where + " (false)", node.NextIfFalse, true, problems);
                        break;
                    case DialogueNodeType.Action:
                        if (node.Actions.Count == 0)
                        {
                            problems.Add($"{where}: an action node that does nothing.");
                        }

                        CheckActions(node.Actions, where, quests, problems);
                        CheckLink(graph, where, node.Next, true, problems);
                        break;
                }
            }

            foreach (string unreachable in Unreachable(graph))
            {
                problems.Add($"{name}/{unreachable}: nothing leads to this node.");
            }

            return problems;
        }

        /// <summary>Every English text a graph shows (for the localization check).</summary>
        public static IEnumerable<string> Texts(DialogueGraph graph)
        {
            foreach (DialogueNode node in graph.Nodes)
            {
                if (node == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(node.Text))
                {
                    yield return node.Text;
                }

                foreach (DialogueChoice choice in node.Choices)
                {
                    if (choice != null && !string.IsNullOrWhiteSpace(choice.Text))
                    {
                        yield return choice.Text;
                    }
                }
            }
        }

        public static List<string> Validate(QuestDefinition quest)
        {
            var problems = new List<string>();
            if (string.IsNullOrWhiteSpace(quest.Id))
            {
                problems.Add($"{quest.name}: no id.");
            }

            if (string.IsNullOrWhiteSpace(quest.Title))
            {
                problems.Add($"{quest.name}: no title.");
            }

            if (quest.Objectives.Count == 0)
            {
                problems.Add($"{quest.name}: no objectives.");
            }

            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                QuestObjectiveDefinition objective = quest.Objectives[i];
                if (objective == null)
                {
                    problems.Add($"{quest.name}: objective {i + 1} is empty.");
                    continue;
                }

                bool needsTarget = objective.Type != QuestObjectiveType.Plant && objective.Type != QuestObjectiveType.Visit && objective.Type != QuestObjectiveType.Escort;
                if (needsTarget && string.IsNullOrWhiteSpace(objective.Target))
                {
                    problems.Add($"{quest.name}: objective {i + 1} ({objective.Type}) has no target.");
                }

                if (objective.Type == QuestObjectiveType.Visit || objective.Type == QuestObjectiveType.Escort)
                {
                    problems.Add($"{quest.name}: objective {i + 1} is {objective.Type}, which is not made yet - it never completes.");
                }

                if (string.IsNullOrWhiteSpace(objective.Text))
                {
                    problems.Add($"{quest.name}: objective {i + 1} has no journal text.");
                }
            }

            if (quest.TurnInAtGiver && string.IsNullOrWhiteSpace(quest.GiverNpcId))
            {
                problems.Add($"{quest.name}: handed in at the giver, but has no giver.");
            }

            return problems;
        }

        private static void CheckLink(DialogueGraph graph, string where, string next, bool emptyAllowed, List<string> problems)
        {
            if (string.IsNullOrEmpty(next))
            {
                if (!emptyAllowed)
                {
                    problems.Add($"{where}: leads nowhere.");
                }

                return;
            }

            if (graph.Find(next) == null)
            {
                problems.Add($"{where}: leads to '{next}', which does not exist.");
            }
        }

        private static void CheckConditions(IEnumerable<StoryCondition> conditions, string where, Func<string, QuestDefinition> quests, List<string> problems)
        {
            foreach (StoryCondition condition in conditions)
            {
                if (condition == null)
                {
                    continue;
                }

                bool needsKey = condition.Type != StoryConditionType.VillageLevelAtLeast && condition.Type != StoryConditionType.HourBetween
                    && condition.Type != StoryConditionType.Season && condition.Type != StoryConditionType.VillageHasRoom && condition.Type != StoryConditionType.SpeakerFemale && condition.Type != StoryConditionType.SpeakerIsResident;
                if (needsKey && string.IsNullOrWhiteSpace(condition.Key))
                {
                    problems.Add($"{where}: condition {condition.Type} has no key.");
                }

                if (condition.Type == StoryConditionType.QuestState && quests != null && !string.IsNullOrWhiteSpace(condition.Key) && quests(condition.Key) == null)
                {
                    problems.Add($"{where}: condition on quest '{condition.Key}', which does not exist.");
                }
            }
        }

        private static void CheckActions(IEnumerable<StoryAction> actions, string where, Func<string, QuestDefinition> quests, List<string> problems)
        {
            foreach (StoryAction action in actions)
            {
                if (action == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(action.Key))
                {
                    problems.Add($"{where}: action {action.Type} has no key.");
                    continue;
                }

                bool namesQuest = action.Type == StoryActionType.StartQuest || action.Type == StoryActionType.TurnInQuest;
                if (namesQuest && quests != null && quests(action.Key) == null)
                {
                    problems.Add($"{where}: action {action.Type} on quest '{action.Key}', which does not exist.");
                }
            }
        }

        private static IEnumerable<string> Unreachable(DialogueGraph graph)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var open = new Stack<string>();
            if (graph.Find(graph.StartNode) != null)
            {
                open.Push(graph.StartNode);
            }

            while (open.Count > 0)
            {
                string id = open.Pop();
                if (!seen.Add(id))
                {
                    continue;
                }

                DialogueNode node = graph.Find(id);
                if (node == null)
                {
                    continue;
                }

                void Visit(string next)
                {
                    if (!string.IsNullOrEmpty(next) && graph.Find(next) != null && !seen.Contains(next))
                    {
                        open.Push(next);
                    }
                }

                Visit(node.Next);
                Visit(node.NextIfFalse);
                foreach (DialogueChoice choice in node.Choices)
                {
                    Visit(choice?.Next);
                }
            }

            foreach (DialogueNode node in graph.Nodes)
            {
                if (node != null && !string.IsNullOrWhiteSpace(node.Id) && !seen.Contains(node.Id))
                {
                    yield return node.Id;
                }
            }
        }
    }
}
