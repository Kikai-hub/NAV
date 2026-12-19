using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    /// <summary>A quest the player has taken: its state and each objective's progress.</summary>
    public sealed class QuestEntry
    {
        internal QuestEntry(QuestDefinition definition, QuestState state, int[] progress)
        {
            Definition = definition;
            State = state;
            Progress = progress;
        }

        public QuestDefinition Definition { get; }
        public QuestState State { get; internal set; }

        /// <summary>Progress per objective (index = the definition's objective index).</summary>
        public int[] Progress { get; }

        public bool ObjectiveDone(int index) => Progress[index] >= Definition.Objectives[index].Count;

        public bool AllObjectivesDone
        {
            get
            {
                for (int i = 0; i < Progress.Length; i++)
                {
                    if (!ObjectiveDone(i))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }

    /// <summary>
    /// The quests of this world (VILLAGE_PLAN V5) - plain C#, tested in Edit Mode. Start puts a
    /// quest in Active; game events (<see cref="Handle"/>) and item counts (<see cref="Refresh"/>)
    /// move its objectives; all done -> ReadyToTurnIn (or Completed at once without a hand-in),
    /// and back to Active if carried items are lost before the hand-in; <see cref="TurnIn"/> runs
    /// the objectives' hand-in (Deliver takes the items) and gives the reward. Saved with the world.
    /// </summary>
    public sealed class QuestLog
    {
        private readonly Func<string, QuestDefinition> _lookup;
        private readonly Dictionary<string, QuestEntry> _entries = new(StringComparer.Ordinal);
        private readonly List<QuestEntry> _order = new();

        public QuestLog(Func<string, QuestDefinition> lookup)
        {
            _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
        }

        public QuestLog(QuestDatabase database)
            : this(database != null ? (Func<string, QuestDefinition>)database.Get : throw new ArgumentNullException(nameof(database)))
        {
        }

        /// <summary>The giver offers this quest now (the ! over their head): not taken yet and its offer conditions hold.</summary>
        public bool IsOffered(QuestDefinition definition, StoryContext context) =>
            definition != null && GetState(definition.Id) == QuestState.NotStarted && StoryCondition.All(definition.OfferConditions, context);

        /// <summary>Taken quests in the order they were taken.</summary>
        public IReadOnlyList<QuestEntry> Entries => _order;

        /// <summary>A quest started, moved (progress or state), completed... - the journal and markers redraw.</summary>
        public event Action<QuestEntry> Changed;

        /// <summary>A quest's state changed (old state is passed second).</summary>
        public event Action<QuestEntry, QuestState> StateChanged;

        public QuestState GetState(string questId) =>
            !string.IsNullOrEmpty(questId) && _entries.TryGetValue(questId, out QuestEntry entry) ? entry.State : QuestState.NotStarted;

        public QuestEntry Get(string questId) =>
            !string.IsNullOrEmpty(questId) && _entries.TryGetValue(questId, out QuestEntry entry) ? entry : null;

        public QuestDefinition Lookup(string questId) => _lookup(questId);

        /// <summary>Takes the quest. False when there is no such quest or it was already taken.</summary>
        public bool Start(string questId, StoryContext context)
        {
            QuestDefinition definition = _lookup(questId);
            if (definition == null)
            {
                StoryLog.Error($"[Quests] No quest '{questId}'.");
                return false;
            }

            if (_entries.ContainsKey(definition.Id))
            {
                StoryLog.Warning($"[Quests] '{definition.Id}' was already taken ({GetState(definition.Id)}).");
                return false;
            }

            var entry = new QuestEntry(definition, QuestState.NotStarted, new int[definition.Objectives.Count]);
            _entries[definition.Id] = entry;
            _order.Add(entry);
            SetState(entry, QuestState.Active);
            for (int i = 0; i < entry.Progress.Length; i++)
            {
                QuestObjectiveDefinition objective = definition.Objectives[i];
                if (objective != null && context != null)
                {
                    entry.Progress[i] = QuestObjectives.For(objective.Type).Refresh(objective, 0, context.World);
                }
            }

            StoryLog.Info($"[Quests] Started '{definition.Id}'.");
            Evaluate(entry, context);
            Changed?.Invoke(entry);
            return true;
        }

        /// <summary>A game event: every active quest's objectives may count it.</summary>
        public void Handle(in QuestEvent questEvent, StoryContext context)
        {
            if (questEvent.Type == QuestEventType.InventoryChanged)
            {
                Refresh(context);
                return;
            }

            for (int e = 0; e < _order.Count; e++)
            {
                QuestEntry entry = _order[e];
                if (entry.State != QuestState.Active && entry.State != QuestState.ReadyToTurnIn)
                {
                    continue;
                }

                bool moved = false;
                for (int i = 0; i < entry.Progress.Length; i++)
                {
                    QuestObjectiveDefinition objective = entry.Definition.Objectives[i];
                    if (objective == null)
                    {
                        continue;
                    }

                    int progress = QuestObjectives.For(objective.Type).OnEvent(objective, entry.Progress[i], questEvent);
                    if (progress != entry.Progress[i])
                    {
                        entry.Progress[i] = progress;
                        moved = true;
                    }
                }

                if (moved)
                {
                    Evaluate(entry, context);
                    Changed?.Invoke(entry);
                }
            }
        }

        /// <summary>Item objectives look at the inventory again.</summary>
        public void Refresh(StoryContext context)
        {
            if (context == null)
            {
                return;
            }

            for (int e = 0; e < _order.Count; e++)
            {
                QuestEntry entry = _order[e];
                if (entry.State != QuestState.Active && entry.State != QuestState.ReadyToTurnIn)
                {
                    continue;
                }

                bool moved = false;
                for (int i = 0; i < entry.Progress.Length; i++)
                {
                    QuestObjectiveDefinition objective = entry.Definition.Objectives[i];
                    if (objective == null)
                    {
                        continue;
                    }

                    int progress = QuestObjectives.For(objective.Type).Refresh(objective, entry.Progress[i], context.World);
                    if (progress != entry.Progress[i])
                    {
                        entry.Progress[i] = progress;
                        moved = true;
                    }
                }

                if (moved)
                {
                    Evaluate(entry, context);
                    Changed?.Invoke(entry);
                }
            }
        }

        /// <summary>Hands a ready quest in: Deliver objectives take their items, the reward is given. False when not ready.</summary>
        public bool TurnIn(string questId, StoryContext context)
        {
            QuestEntry entry = Get(questId);
            if (entry == null || entry.State != QuestState.ReadyToTurnIn)
            {
                StoryLog.Warning($"[Quests] '{questId}' can't be handed in ({GetState(questId)}).");
                return false;
            }

            // Check first, take after - a hand-in never takes half the items.
            Refresh(context);
            if (entry.State != QuestState.ReadyToTurnIn)
            {
                return false;
            }

            foreach (QuestObjectiveDefinition objective in entry.Definition.Objectives)
            {
                if (objective != null && !QuestObjectives.For(objective.Type).OnTurnIn(objective, context.World))
                {
                    StoryLog.Error($"[Quests] '{questId}': objective {objective.Type} {objective.Target} failed at the hand-in.");
                    return false;
                }
            }

            Complete(entry, context);
            return true;
        }

        /// <summary>Marks a taken quest failed (a dead giver, a missed season - for later content).</summary>
        public void Fail(string questId)
        {
            QuestEntry entry = Get(questId);
            if (entry == null || entry.State == QuestState.Completed || entry.State == QuestState.Failed)
            {
                return;
            }

            SetState(entry, QuestState.Failed);
            Changed?.Invoke(entry);
        }

        private void Evaluate(QuestEntry entry, StoryContext context)
        {
            bool done = entry.AllObjectivesDone;
            if (entry.State == QuestState.Active && done)
            {
                if (entry.Definition.TurnInAtGiver)
                {
                    SetState(entry, QuestState.ReadyToTurnIn);
                }
                else
                {
                    Complete(entry, context);
                }
            }
            else if (entry.State == QuestState.ReadyToTurnIn && !done)
            {
                SetState(entry, QuestState.Active);
            }
        }

        private void Complete(QuestEntry entry, StoryContext context)
        {
            SetState(entry, QuestState.Completed);
            if (context != null)
            {
                foreach (QuestItemReward reward in entry.Definition.ItemRewards)
                {
                    if (reward != null && !string.IsNullOrEmpty(reward.ItemId))
                    {
                        context.World.GiveItem(reward.ItemId, reward.Amount);
                    }
                }

                StoryAction.ExecuteAll(entry.Definition.RewardActions, context);
            }

            StoryLog.Info($"[Quests] Completed '{entry.Definition.Id}'.");
            Changed?.Invoke(entry);
        }

        private void SetState(QuestEntry entry, QuestState state)
        {
            QuestState old = entry.State;
            if (old == state)
            {
                return;
            }

            entry.State = state;
            StateChanged?.Invoke(entry, old);
        }

        // ---- save ----

        public List<QuestSaveData> Save()
        {
            var list = new List<QuestSaveData>(_order.Count);
            foreach (QuestEntry entry in _order)
            {
                list.Add(new QuestSaveData { Id = entry.Definition.Id, State = (int)entry.State, Progress = new List<int>(entry.Progress) });
            }

            return list;
        }

        /// <summary>A loaded world's quests (null = a new world, none taken). Unknown quests are skipped with a warning.</summary>
        public void Restore(IEnumerable<QuestSaveData> saved)
        {
            _entries.Clear();
            _order.Clear();
            if (saved != null)
            {
                foreach (QuestSaveData data in saved)
                {
                    QuestDefinition definition = data != null ? _lookup(data.Id) : null;
                    if (definition == null)
                    {
                        StoryLog.Warning($"[Quests] The save has quest '{data?.Id}' which no longer exists - skipped.");
                        continue;
                    }

                    if (_entries.ContainsKey(definition.Id))
                    {
                        continue;
                    }

                    var progress = new int[definition.Objectives.Count];
                    for (int i = 0; i < progress.Length && data.Progress != null && i < data.Progress.Count; i++)
                    {
                        progress[i] = Mathf.Clamp(data.Progress[i], 0, definition.Objectives[i] != null ? definition.Objectives[i].Count : 0);
                    }

                    QuestState state = Enum.IsDefined(typeof(QuestState), data.State) ? (QuestState)data.State : QuestState.Active;
                    var entry = new QuestEntry(definition, state, progress);
                    _entries[definition.Id] = entry;
                    _order.Add(entry);
                }
            }

            Changed?.Invoke(null);
        }
    }

    [Serializable]
    public class QuestSaveData
    {
        public string Id;
        public int State;
        public List<int> Progress = new();
    }
}
