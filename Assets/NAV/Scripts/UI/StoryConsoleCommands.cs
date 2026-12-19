using System;
using System.Text;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Gameplay.Story;
using NAV.Story;
using UnityEngine;

namespace NAV.UI
{
    /// <summary>
    /// Story commands for the developer console (VILLAGE_PLAN V5):
    ///   quests                              - every quest with its state and progress
    ///   quest.start &lt;id&gt; / quest start &lt;id&gt;  - takes a quest
    ///   quest turnin &lt;id&gt; | fail &lt;id&gt; | reset - hands in a ready quest, fails one, forgets all quests and flags
    ///   flag [key [value]]                  - lists the flags, shows one or sets it
    ///   dialogue.play [npc id]              - opens the conversation with the nearest resident (of that kind)
    /// </summary>
    public static class StoryConsoleCommands
    {
        private const string NoStory = "No StoryState in this scene (NAV > Story > Set Up Story).";

        public static void Register(Func<PlayerMotor> player)
        {
            DevConsole.Register("quests", "quests", "Lists the quests: state and objective progress.", _ => Story is StoryState s ? List(s) : NoStory);
            DevConsole.Register("quest", "quest start|turnin|fail <id> | quest reset",
                "Takes a quest, hands in a ready one, fails one, or forgets every quest and flag.", args => Story is StoryState s ? Quest(s, args) : NoStory);
            DevConsole.Register("quest.start", "quest.start <id>", "Takes a quest.", args => Story is StoryState s ? Quest(s, Prepend("start", args)) : NoStory);
            DevConsole.Register("flag", "flag [key [value]]", "Lists the story flags, shows one or sets it.", args => Story is StoryState s ? Flag(s, args) : NoStory);
            DevConsole.Register("dialogue.play", "dialogue.play [npc id]", "Opens the conversation with the nearest resident (of that NPC id).", args => Play(player(), args));
        }

        private static StoryState Story => StoryState.Instance != null && StoryState.Instance.enabled ? StoryState.Instance : null;

        private static string[] Prepend(string first, string[] rest)
        {
            var all = new string[rest.Length + 1];
            all[0] = first;
            Array.Copy(rest, 0, all, 1, rest.Length);
            return all;
        }

        private static string List(StoryState story)
        {
            var text = new StringBuilder();
            foreach (QuestDefinition quest in story.Database.Quests)
            {
                if (quest == null)
                {
                    continue;
                }

                QuestEntry entry = story.Quests.Get(quest.Id);
                text.Append($"{quest.Id} ({NAV.Core.Localization.Loc.T(quest.Title)}): {story.Quests.GetState(quest.Id)}");
                if (entry != null)
                {
                    for (int i = 0; i < entry.Progress.Length; i++)
                    {
                        QuestObjectiveDefinition objective = quest.Objectives[i];
                        text.Append($"  [{objective.Type} {objective.Target} {entry.Progress[i]}/{objective.Count}]");
                    }
                }
                else if (story.Quests.IsOffered(quest, story.Context))
                {
                    text.Append("  (offered by ").Append(quest.GiverNpcId).Append(')');
                }

                text.AppendLine();
            }

            return text.Length > 0 ? text.ToString().TrimEnd() : "No quests in the database.";
        }

        private static string Quest(StoryState story, string[] args)
        {
            if (args.Length == 0)
            {
                return List(story);
            }

            string command = args[0].ToLowerInvariant();
            if (command == "reset")
            {
                story.Restore(null, null);
                return "Every quest and flag forgotten.";
            }

            if (args.Length < 2)
            {
                throw new ArgumentException("Which quest?");
            }

            string id = args[1];
            if (story.Quests.Lookup(id) == null)
            {
                throw new ArgumentException($"No quest '{id}' (quests lists them).");
            }

            switch (command)
            {
                case "start":
                    return story.Quests.Start(id, story.Context) ? $"Started {id}." : $"{id} was already taken ({story.Quests.GetState(id)}).";
                case "turnin":
                    return story.Quests.TurnIn(id, story.Context) ? $"Handed in {id}." : $"{id} is not ready ({story.Quests.GetState(id)}).";
                case "fail":
                    story.Quests.Fail(id);
                    return $"{id}: {story.Quests.GetState(id)}.";
                default:
                    throw new ArgumentException($"Unknown '{args[0]}'.");
            }
        }

        private static string Flag(StoryState story, string[] args)
        {
            if (args.Length == 0)
            {
                var text = new StringBuilder();
                foreach (var pair in story.Flags.All)
                {
                    text.AppendLine($"{pair.Key} = {pair.Value}");
                }

                return text.Length > 0 ? text.ToString().TrimEnd() : "No flags set.";
            }

            if (args.Length == 1)
            {
                return $"{args[0]} = {story.Flags.Get(args[0])}";
            }

            if (!int.TryParse(args[1], out int value))
            {
                throw new ArgumentException("The value must be a whole number.");
            }

            story.Flags.Set(args[0], value);
            story.Quests.Refresh(story.Context);
            return $"{args[0]} = {value}";
        }

        private static string Play(PlayerMotor player, string[] args)
        {
            if (player == null)
            {
                return "No player.";
            }

            NpcManager npcs = NpcManager.Instance;
            if (npcs == null)
            {
                return "No NpcManager in this scene.";
            }

            string wanted = args.Length > 0 ? args[0] : null;
            NpcActor best = null;
            float bestDistance = float.MaxValue;
            foreach (NpcActor npc in npcs.Residents)
            {
                if (npc == null || npc.Definition == null || (wanted != null && !string.Equals(npc.Definition.Id, wanted, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                float distance = (npc.transform.position - player.transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = npc;
                    bestDistance = distance;
                }
            }

            if (best == null)
            {
                return wanted == null ? "No residents (village found, then spawn one)." : $"No resident '{wanted}'.";
            }

            if (best.Definition.Dialogue == null)
            {
                return $"{best.Definition.Id} has no dialogue (NpcDefinition.Dialogue).";
            }

            if (Mathf.Sqrt(bestDistance) > 5f)
            {
                return $"{best.name} is {Mathf.Sqrt(bestDistance):0} m away - come within 5 m (the talk ends farther than 6 m).";
            }

            if (NpcInteractable.ConversationHandler == null)
            {
                return "No dialogue window in this scene (NAV > Story > Set Up Story).";
            }

            return NpcInteractable.ConversationHandler(best, player.gameObject) ? $"Talking to {best.name}." : $"{best.name} can't talk now (asleep, fleeing, down?).";
        }
    }
}
