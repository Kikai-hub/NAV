using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NAV.Story.Tests
{
    public class QuestLogTests : StoryTestBase
    {
        [Test]
        public void DeliverQuestBecomesReadyAndIsHandedIn()
        {
            QuestDefinition quest = StoryTestData.Quest("wood", true, new QuestObjectiveDefinition(QuestObjectiveType.Deliver, "Wood", 5, "Bring wood"));
            var (context, world) = StoryTestData.Context(quest);

            Assert.IsTrue(context.Quests.Start("wood", context));
            Assert.AreEqual(QuestState.Active, context.Quests.GetState("wood"));

            world.Items["Wood"] = 3;
            context.Quests.Handle(new QuestEvent(QuestEventType.InventoryChanged, null), context);
            Assert.AreEqual(3, context.Quests.Get("wood").Progress[0]);
            Assert.AreEqual(QuestState.Active, context.Quests.GetState("wood"));

            world.Items["Wood"] = 6;
            context.Quests.Refresh(context);
            Assert.AreEqual(QuestState.ReadyToTurnIn, context.Quests.GetState("wood"));

            Assert.IsTrue(context.Quests.TurnIn("wood", context));
            Assert.AreEqual(QuestState.Completed, context.Quests.GetState("wood"));
            Assert.AreEqual(1, world.CountItem("Wood"), "five handed over");
            Assert.AreEqual(3, world.CountItem("Coin"), "reward given");
        }

        [Test]
        public void LosingItemsBeforeHandInGoesBackToActive()
        {
            QuestDefinition quest = StoryTestData.Quest("wood", true, new QuestObjectiveDefinition(QuestObjectiveType.Deliver, "Wood", 5, "Bring wood"));
            var (context, world) = StoryTestData.Context(quest);
            world.Items["Wood"] = 5;
            context.Quests.Start("wood", context);
            Assert.AreEqual(QuestState.ReadyToTurnIn, context.Quests.GetState("wood"), "already carrying them at the start");

            world.Items["Wood"] = 2;
            Expect(LogType.Warning, "can't be handed in");
            context.Quests.Refresh(context);
            Assert.AreEqual(QuestState.Active, context.Quests.GetState("wood"));
            Assert.IsFalse(context.Quests.TurnIn("wood", context));
            Assert.AreEqual(2, world.CountItem("Wood"));
        }

        [Test]
        public void KillQuestCountsOnlyItsTargetAndCompletesWithoutHandIn()
        {
            QuestDefinition quest = StoryTestData.Quest("wolves", false, new QuestObjectiveDefinition(QuestObjectiveType.Kill, "Wolf", 2, "Kill wolves"));
            var (context, world) = StoryTestData.Context(quest);
            context.Quests.Start("wolves", context);

            context.Quests.Handle(new QuestEvent(QuestEventType.Killed, "Deer"), context);
            context.Quests.Handle(new QuestEvent(QuestEventType.Killed, "Wolf"), context);
            Assert.AreEqual(1, context.Quests.Get("wolves").Progress[0]);
            context.Quests.Handle(new QuestEvent(QuestEventType.Killed, "Wolf"), context);
            Assert.AreEqual(QuestState.Completed, context.Quests.GetState("wolves"));
            Assert.AreEqual(3, world.CountItem("Coin"));

            context.Quests.Handle(new QuestEvent(QuestEventType.Killed, "Wolf"), context);
            Assert.AreEqual(2, context.Quests.Get("wolves").Progress[0], "no counting after completion");
        }

        [Test]
        public void TalkBuildPlantObjectives()
        {
            QuestDefinition quest = StoryTestData.Quest("mix", true,
                new QuestObjectiveDefinition(QuestObjectiveType.Talk, "Elder", 1, "Talk to the elder"),
                new QuestObjectiveDefinition(QuestObjectiveType.Build, "Wall", 2, "Build walls"),
                new QuestObjectiveDefinition(QuestObjectiveType.Plant, null, 1, "Plant a tree"));
            var (context, _) = StoryTestData.Context(quest);
            context.Quests.Start("mix", context);

            context.Quests.Handle(new QuestEvent(QuestEventType.Talked, "Elder"), context);
            context.Quests.Handle(new QuestEvent(QuestEventType.Built, "Wall"), context);
            context.Quests.Handle(new QuestEvent(QuestEventType.Built, "Wall"), context);
            Assert.AreEqual(QuestState.Active, context.Quests.GetState("mix"));
            context.Quests.Handle(new QuestEvent(QuestEventType.Planted, "Birch"), context);
            Assert.AreEqual(QuestState.ReadyToTurnIn, context.Quests.GetState("mix"));
        }

        [Test]
        public void StartingTwiceOrUnknownFails()
        {
            QuestDefinition quest = StoryTestData.Quest("wood", true, new QuestObjectiveDefinition(QuestObjectiveType.Gather, "Wood", 1, "Wood"));
            var (context, _) = StoryTestData.Context(quest);
            Assert.IsTrue(context.Quests.Start("wood", context));
            Expect(LogType.Warning, "already taken");
            Assert.IsFalse(context.Quests.Start("wood", context));
            Expect(LogType.Error, "No quest 'nope'");
            Assert.IsFalse(context.Quests.Start("nope", context));
        }

        [Test]
        public void SaveAndRestoreKeepsStateAndProgress()
        {
            QuestDefinition quest = StoryTestData.Quest("wolves", true, new QuestObjectiveDefinition(QuestObjectiveType.Kill, "Wolf", 3, "Kill wolves"));
            var (context, _) = StoryTestData.Context(quest);
            context.Quests.Start("wolves", context);
            context.Quests.Handle(new QuestEvent(QuestEventType.Killed, "Wolf"), context);
            context.Flags.Set("met", 2);

            List<QuestSaveData> saved = context.Quests.Save();
            List<FlagSaveData> flags = context.Flags.Save();
            string json = JsonUtility.ToJson(new Wrapper { Quests = saved, Flags = flags });
            Wrapper loaded = JsonUtility.FromJson<Wrapper>(json);

            var (fresh, _) = StoryTestData.Context(quest);
            fresh.Quests.Restore(loaded.Quests);
            fresh.Flags.Restore(loaded.Flags);
            Assert.AreEqual(QuestState.Active, fresh.Quests.GetState("wolves"));
            Assert.AreEqual(1, fresh.Quests.Get("wolves").Progress[0]);
            Assert.AreEqual(2, fresh.Flags.Get("met"));
        }

        [Test]
        public void RestoreSkipsUnknownQuests()
        {
            var (context, _) = StoryTestData.Context();
            Expect(LogType.Warning, "no longer exists");
            context.Quests.Restore(new[] { new QuestSaveData { Id = "gone", State = 1 } });
            Assert.AreEqual(0, context.Quests.Entries.Count);
        }

        [Test]
        public void OfferedOnlyWhenNotTakenAndConditionsHold()
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Set("late", "Late", "", "giver", true,
                new[] { new QuestObjectiveDefinition(QuestObjectiveType.Gather, "Wood", 1, "Wood") },
                null, new[] { new StoryCondition(StoryConditionType.FlagSet, "ready") });
            var (context, _) = StoryTestData.Context(quest);
            Assert.IsFalse(context.Quests.IsOffered(quest, context));
            context.Flags.Set("ready", 1);
            Assert.IsTrue(context.Quests.IsOffered(quest, context));
            context.Quests.Start("late", context);
            Assert.IsFalse(context.Quests.IsOffered(quest, context));
        }

        [Test]
        public void FlagsZeroMeansUnset()
        {
            var flags = new WorldFlags();
            flags.Add("n", 2);
            flags.Add("n", -2);
            Assert.AreEqual(0, flags.Count);
            Assert.IsFalse(flags.IsSet("n"));
        }

        [System.Serializable]
        private class Wrapper
        {
            public List<QuestSaveData> Quests;
            public List<FlagSaveData> Flags;
        }
    }
}
