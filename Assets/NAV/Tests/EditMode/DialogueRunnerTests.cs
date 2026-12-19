using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NAV.Story.Tests
{
    public class DialogueRunnerTests : StoryTestBase
    {
        private static DialogueGraph Graph(string start, params DialogueNode[] nodes)
        {
            var graph = ScriptableObject.CreateInstance<DialogueGraph>();
            graph.name = "TestGraph";
            graph.Set(start, nodes);
            return graph;
        }

        [Test]
        public void LinesFollowEachOtherAndEnd()
        {
            var (context, _) = StoryTestData.Context();
            var runner = new DialogueRunner(Graph("a",
                DialogueNode.Line("a", "Hello.", "b"),
                DialogueNode.Line("b", "Bye.", null)), context);
            int ended = 0;
            runner.Ended += () => ended++;

            runner.Start();
            Assert.AreEqual("a", runner.Current.Id);
            runner.Next();
            Assert.AreEqual("b", runner.Current.Id);
            runner.Next();
            Assert.IsFalse(runner.IsRunning);
            Assert.AreEqual(1, ended);
        }

        [Test]
        public void ConditionBranchesOnFlag()
        {
            var (context, _) = StoryTestData.Context();
            DialogueGraph graph = Graph("check",
                DialogueNode.Branch("check", new StoryCondition(StoryConditionType.FlagSet, "met"), "again", "first"),
                DialogueNode.Line("first", "Who are you?", null),
                DialogueNode.Line("again", "You again.", null));

            var runner = new DialogueRunner(graph, context);
            runner.Start();
            Assert.AreEqual("first", runner.Current.Id);

            context.Flags.Set("met", 1);
            runner = new DialogueRunner(graph, context);
            runner.Start();
            Assert.AreEqual("again", runner.Current.Id);
        }

        [Test]
        public void ActionNodeRunsAndPassesOn()
        {
            var (context, world) = StoryTestData.Context();
            var runner = new DialogueRunner(Graph("do",
                DialogueNode.Do("do", "line", new StoryAction(StoryActionType.SetFlag, "met", 1), new StoryAction(StoryActionType.GiveItem, "Wood", 2)),
                DialogueNode.Line("line", "Take this.", null)), context);

            runner.Start();
            Assert.AreEqual("line", runner.Current.Id);
            Assert.IsTrue(context.Flags.IsSet("met"));
            Assert.AreEqual(2, world.CountItem("Wood"));
        }

        [Test]
        public void ChoicesHideUnavailableAnswersAndRunTheirActions()
        {
            var (context, world) = StoryTestData.Context();
            DialogueGraph graph = Graph("ask",
                DialogueNode.Choice("ask", "Well?",
                    new DialogueChoice("Here is wood.", "thanks",
                        new[] { new StoryCondition(StoryConditionType.HasItem, "Wood", 5) },
                        new[] { new StoryAction(StoryActionType.TakeItem, "Wood", 5) }),
                    new DialogueChoice("Goodbye.", "end")),
                DialogueNode.Line("thanks", "Thank you!", null),
                DialogueNode.End("end"));

            var runner = new DialogueRunner(graph, context);
            runner.Start();
            Assert.AreEqual(1, runner.Choices.Count);
            Assert.AreEqual("Goodbye.", runner.Choices[0].Text);
            runner.Choose(0);
            Assert.IsFalse(runner.IsRunning);

            world.Items["Wood"] = 7;
            runner = new DialogueRunner(graph, context);
            runner.Start();
            Assert.AreEqual(2, runner.Choices.Count);
            runner.Choose(0);
            Assert.AreEqual("thanks", runner.Current.Id);
            Assert.AreEqual(2, world.CountItem("Wood"));
        }

        [Test]
        public void NextIsIgnoredOnAChoice()
        {
            var (context, _) = StoryTestData.Context();
            var runner = new DialogueRunner(Graph("ask",
                DialogueNode.Choice("ask", "Well?", new DialogueChoice("Ok.", null))), context);
            runner.Start();
            runner.Next();
            Assert.AreEqual("ask", runner.Current.Id);
            runner.Choose(5);
            Assert.AreEqual("ask", runner.Current.Id);
        }

        [Test]
        public void MissingNodeEndsWithAnError()
        {
            var (context, _) = StoryTestData.Context();
            var runner = new DialogueRunner(Graph("a", DialogueNode.Line("a", "Hi.", "nowhere")), context);
            runner.Start();
            Expect(LogType.Error, "no node 'nowhere'");
            runner.Next();
            Assert.IsFalse(runner.IsRunning);
        }

        [Test]
        public void SilentLoopIsCut()
        {
            var (context, _) = StoryTestData.Context();
            var runner = new DialogueRunner(Graph("a",
                DialogueNode.Do("a", "b", new StoryAction(StoryActionType.AddToFlag, "n", 1)),
                DialogueNode.Do("b", "a", new StoryAction(StoryActionType.AddToFlag, "n", 1))), context);
            Expect(LogType.Error, "a loop");
            runner.Start();
            Assert.IsFalse(runner.IsRunning);
            Assert.AreEqual(DialogueRunner.MaxSilentSteps, context.Flags.Get("n"));
        }

        [Test]
        public void StopEndsOnce()
        {
            var (context, _) = StoryTestData.Context();
            var runner = new DialogueRunner(Graph("a", DialogueNode.Line("a", "Hi.", null)), context);
            int ended = 0;
            runner.Ended += () => ended++;
            runner.Start();
            runner.Stop();
            runner.Stop();
            Assert.AreEqual(1, ended);
        }

        [Test]
        public void QuestStateConditionAndStartAction()
        {
            QuestDefinition quest = StoryTestData.Quest("wood", true, new QuestObjectiveDefinition(QuestObjectiveType.Deliver, "Wood", 5, "Bring wood"));
            var (context, _) = StoryTestData.Context(quest);
            DialogueGraph graph = Graph("check",
                DialogueNode.Branch("check", StoryCondition.Quest("wood", QuestState.NotStarted), "offer", "remind"),
                DialogueNode.Choice("offer", "Bring me wood?",
                    new DialogueChoice("I will.", null, null, new[] { new StoryAction(StoryActionType.StartQuest, "wood") })),
                DialogueNode.Line("remind", "Where is my wood?", null));

            var runner = new DialogueRunner(graph, context);
            runner.Start();
            Assert.AreEqual("offer", runner.Current.Id);
            runner.Choose(0);
            Assert.AreEqual(QuestState.Active, context.Quests.GetState("wood"));

            runner = new DialogueRunner(graph, context);
            runner.Start();
            Assert.AreEqual("remind", runner.Current.Id);
        }

        [Test]
        public void EncounterStageAndVillageRoomConditions()
        {
            var (context, world) = StoryTestData.Context();
            StoryCondition rescued = StoryCondition.Encounter("Herbalist", EncounterStage.Rescued);
            Assert.IsFalse(rescued.Evaluate(context));
            world.Encounters["Herbalist"] = EncounterStage.Rescued;
            Assert.IsTrue(rescued.Evaluate(context));
            world.Encounters["Herbalist"] = EncounterStage.Joined;
            Assert.IsTrue(rescued.Evaluate(context), "at least");

            var room = new StoryCondition(StoryConditionType.VillageHasRoom);
            Assert.IsFalse(room.Evaluate(context));
            world.VillageHasRoom = true;
            Assert.IsTrue(room.Evaluate(context));
        }

        [Test]
        public void HourBetweenWrapsOverMidnight()
        {
            var (context, world) = StoryTestData.Context();
            StoryCondition night = StoryCondition.Hours(21f, 5f);
            world.Hour = 23f;
            Assert.IsTrue(night.Evaluate(context));
            world.Hour = 3f;
            Assert.IsTrue(night.Evaluate(context));
            world.Hour = 12f;
            Assert.IsFalse(night.Evaluate(context));
        }

        [Test]
        public void ValidatorFindsBrokenLinksAndOrphans()
        {
            DialogueGraph graph = Graph("a",
                DialogueNode.Line("a", "Hi.", "missing"),
                DialogueNode.Line("orphan", "Nobody hears me.", null),
                DialogueNode.Line("a", "Duplicate.", null));
            List<string> problems = StoryValidator.Validate(graph);
            Assert.IsTrue(problems.Exists(p => p.Contains("'missing'")), string.Join("\n", problems));
            Assert.IsTrue(problems.Exists(p => p.Contains("orphan") && p.Contains("nothing leads")), string.Join("\n", problems));
            Assert.IsTrue(problems.Exists(p => p.Contains("two nodes")), string.Join("\n", problems));
        }

        [Test]
        public void ValidatorAcceptsAGoodGraph()
        {
            DialogueGraph graph = Graph("a",
                DialogueNode.Line("a", "Hi.", "ask"),
                DialogueNode.Choice("ask", null, new DialogueChoice("Bye.", "end")),
                DialogueNode.End("end"));
            CollectionAssert.IsEmpty(StoryValidator.Validate(graph));
        }
    }
}
