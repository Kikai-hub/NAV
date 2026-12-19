using System;
using UnityEngine;

namespace NAV.Story
{
    public enum QuestEventType
    {
        /// <summary>The player talked to an NPC (Target = NPC definition id).</summary>
        Talked,
        /// <summary>A creature died (Target = its definition asset name).</summary>
        Killed,
        /// <summary>The player built a piece (Target = piece id).</summary>
        Built,
        /// <summary>The player planted a sapling (Target = tree species id).</summary>
        Planted,
        /// <summary>The player's inventory changed - item objectives look again.</summary>
        InventoryChanged,
    }

    /// <summary>Something that happened in the game that objectives may count (StoryState turns game events into these).</summary>
    public readonly struct QuestEvent
    {
        public QuestEvent(QuestEventType type, string target, int amount = 1)
        {
            Type = type;
            Target = target;
            Amount = amount;
        }

        public QuestEventType Type { get; }
        public string Target { get; }
        public int Amount { get; }

        public override string ToString() => $"{Type} {Target} x{Amount}";
    }

    /// <summary>
    /// One kind of objective: how its progress (a number from 0 to Count, kept in QuestLog) moves.
    /// Stateless - one instance per type (<see cref="QuestObjectives.For"/>).
    /// </summary>
    public interface IQuestObjective
    {
        /// <summary>New progress after a game event.</summary>
        int OnEvent(QuestObjectiveDefinition definition, int progress, in QuestEvent questEvent);

        /// <summary>New progress looked up from the world (item counts); others return progress as it is.</summary>
        int Refresh(QuestObjectiveDefinition definition, int progress, IStoryWorld world);

        /// <summary>Whatever happens at the hand-in (Deliver takes the items); false when it can't be done now.</summary>
        bool OnTurnIn(QuestObjectiveDefinition definition, IStoryWorld world);
    }

    public static class QuestObjectives
    {
        private static readonly IQuestObjective TalkObjective = new CountEvents(QuestEventType.Talked, false);
        private static readonly IQuestObjective KillObjective = new CountEvents(QuestEventType.Killed, false);
        private static readonly IQuestObjective BuildObjective = new CountEvents(QuestEventType.Built, false);
        private static readonly IQuestObjective PlantObjective = new CountEvents(QuestEventType.Planted, true);
        private static readonly IQuestObjective GatherObjective = new CarryItems(false);
        private static readonly IQuestObjective DeliverObjective = new CarryItems(true);
        private static readonly IQuestObjective StubObjective = new NotMadeYet();

        public static IQuestObjective For(QuestObjectiveType type)
        {
            switch (type)
            {
                case QuestObjectiveType.Talk: return TalkObjective;
                case QuestObjectiveType.Gather: return GatherObjective;
                case QuestObjectiveType.Deliver: return DeliverObjective;
                case QuestObjectiveType.Kill: return KillObjective;
                case QuestObjectiveType.Build: return BuildObjective;
                case QuestObjectiveType.Plant: return PlantObjective;
                default: return StubObjective;
            }
        }

        /// <summary>Counts matching events up to Count (talks, kills, pieces, saplings).</summary>
        private sealed class CountEvents : IQuestObjective
        {
            private readonly QuestEventType _counts;
            private readonly bool _emptyTargetMatchesAny;

            public CountEvents(QuestEventType counts, bool emptyTargetMatchesAny)
            {
                _counts = counts;
                _emptyTargetMatchesAny = emptyTargetMatchesAny;
            }

            public int OnEvent(QuestObjectiveDefinition definition, int progress, in QuestEvent questEvent)
            {
                if (questEvent.Type != _counts || progress >= definition.Count)
                {
                    return progress;
                }

                bool matches = string.IsNullOrEmpty(definition.Target)
                    ? _emptyTargetMatchesAny
                    : string.Equals(definition.Target, questEvent.Target, StringComparison.Ordinal);
                return matches ? Mathf.Min(definition.Count, progress + Mathf.Max(1, questEvent.Amount)) : progress;
            }

            public int Refresh(QuestObjectiveDefinition definition, int progress, IStoryWorld world) => progress;

            public bool OnTurnIn(QuestObjectiveDefinition definition, IStoryWorld world) => true;
        }

        /// <summary>Progress = how many the player carries now (can go back down when they drop some).</summary>
        private sealed class CarryItems : IQuestObjective
        {
            private readonly bool _handOver;

            public CarryItems(bool handOver)
            {
                _handOver = handOver;
            }

            public int OnEvent(QuestObjectiveDefinition definition, int progress, in QuestEvent questEvent) => progress;

            public int Refresh(QuestObjectiveDefinition definition, int progress, IStoryWorld world) =>
                Mathf.Clamp(world.CountItem(definition.Target), 0, definition.Count);

            public bool OnTurnIn(QuestObjectiveDefinition definition, IStoryWorld world)
            {
                if (world.CountItem(definition.Target) < definition.Count)
                {
                    return false;
                }

                if (_handOver)
                {
                    world.TakeItem(definition.Target, definition.Count);
                }

                return true;
            }
        }

        private sealed class NotMadeYet : IQuestObjective
        {
            public int OnEvent(QuestObjectiveDefinition definition, int progress, in QuestEvent questEvent) => progress;

            public int Refresh(QuestObjectiveDefinition definition, int progress, IStoryWorld world) => progress;

            public bool OnTurnIn(QuestObjectiveDefinition definition, IStoryWorld world) => true;
        }
    }
}
