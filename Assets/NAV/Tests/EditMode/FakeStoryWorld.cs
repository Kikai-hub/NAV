using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story.Tests
{
    /// <summary>An inventory of item counts and a few world values - IStoryWorld for tests.</summary>
    public sealed class FakeStoryWorld : IStoryWorld
    {
        public readonly Dictionary<string, int> Items = new();
        public readonly List<string> Invited = new();

        public int VillageLevel { get; set; } = -1;
        public float Hour { get; set; } = 12f;
        public int Season { get; set; }

        public int CountItem(string itemId) => Items.TryGetValue(itemId, out int count) ? count : 0;

        public int GiveItem(string itemId, int amount)
        {
            Items[itemId] = CountItem(itemId) + amount;
            return amount;
        }

        public int TakeItem(string itemId, int amount)
        {
            int taken = Mathf.Min(amount, CountItem(itemId));
            Items[itemId] = CountItem(itemId) - taken;
            return taken;
        }

        public bool VillageHasRoom { get; set; }

        public bool SpeakerFemale { get; set; }
        public bool SpeakerIsResident { get; set; }

        public readonly Dictionary<string, EncounterStage> Encounters = new();

        public EncounterStage EncounterStageOf(string npcId) => Encounters.TryGetValue(npcId, out EncounterStage stage) ? stage : EncounterStage.Waiting;

        public bool HasProfession(string professionId) => false;

        public void InviteNpc(string npcId)
        {
            Invited.Add(npcId);
            Encounters[npcId] = EncounterStage.Invited;
        }

        public void OpenProfessionPanel(string professionId)
        {
        }
    }

    internal static class StoryTestData
    {
        public static QuestDefinition Quest(string id, bool turnIn, params QuestObjectiveDefinition[] objectives)
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.name = id;
            quest.Set(id, "Title " + id, "Description", "giver", turnIn, objectives, new[] { new QuestItemReward("Coin", 3) });
            return quest;
        }

        public static (StoryContext Context, FakeStoryWorld World) Context(params QuestDefinition[] quests)
        {
            var byId = new Dictionary<string, QuestDefinition>();
            foreach (QuestDefinition quest in quests)
            {
                byId[quest.Id] = quest;
            }

            var world = new FakeStoryWorld();
            var log = new QuestLog(id => id != null && byId.TryGetValue(id, out QuestDefinition q) ? q : null);
            return (new StoryContext(new WorldFlags(), log, world), world);
        }
    }
}
