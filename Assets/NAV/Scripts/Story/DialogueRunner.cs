using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    /// <summary>
    /// Walks a DialogueGraph (VILLAGE_PLAN V5) - plain C#, no UI, tested in Edit Mode. Condition and
    /// Action nodes are passed through on their own; the runner stops on a Line (wait for
    /// <see cref="Next"/>) or a Choice (wait for <see cref="Choose"/>, only the answers whose
    /// conditions hold are offered). An empty or missing next, an End node or a Choice with no
    /// answer available ends it. The UI (DialogueUIController) shows <see cref="Current"/> and
    /// <see cref="Choices"/>, translating the texts itself.
    /// </summary>
    public sealed class DialogueRunner
    {
        /// <summary>Most nodes passed without stopping before the runner gives up (a loop of Condition/Action nodes).</summary>
        public const int MaxSilentSteps = 64;

        private readonly DialogueGraph _graph;
        private readonly StoryContext _context;
        private readonly List<DialogueChoice> _choices = new();

        public DialogueRunner(DialogueGraph graph, StoryContext context)
        {
            _graph = graph != null ? graph : throw new ArgumentNullException(nameof(graph));
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public DialogueGraph Graph => _graph;

        /// <summary>The Line or Choice shown now; null when not running.</summary>
        public DialogueNode Current { get; private set; }

        /// <summary>The answers offered on the current Choice node (empty on a Line).</summary>
        public IReadOnlyList<DialogueChoice> Choices => _choices;

        public bool IsRunning => Current != null;

        /// <summary>The conversation has ended (by the graph or <see cref="Stop"/>).</summary>
        public event Action Ended;

        /// <summary>A Line or a Choice came up.</summary>
        public event Action<DialogueNode> NodeShown;

        public void Start()
        {
            GoTo(_graph.StartNode);
        }

        /// <summary>On a Line: goes on. Ignored on a Choice.</summary>
        public void Next()
        {
            if (Current == null || Current.Type != DialogueNodeType.Line)
            {
                return;
            }

            GoTo(Current.Next);
        }

        /// <summary>Picks the offered answer at this index (of <see cref="Choices"/>).</summary>
        public void Choose(int index)
        {
            if (Current == null || Current.Type != DialogueNodeType.Choice || index < 0 || index >= _choices.Count)
            {
                return;
            }

            DialogueChoice choice = _choices[index];
            StoryAction.ExecuteAll(choice.Actions, _context);
            GoTo(choice.Next);
        }

        /// <summary>Ends the conversation now (skip, the NPC was hit, the player walked off).</summary>
        public void Stop()
        {
            if (Current == null)
            {
                return;
            }

            Finish();
        }

        private void GoTo(string id)
        {
            for (int step = 0; step < MaxSilentSteps; step++)
            {
                if (string.IsNullOrEmpty(id))
                {
                    Finish();
                    return;
                }

                DialogueNode node = _graph.Find(id);
                if (node == null)
                {
                    StoryLog.Error($"[Dialogue] '{_graph.name}': no node '{id}' - the conversation ends.");
                    Finish();
                    return;
                }

                switch (node.Type)
                {
                    case DialogueNodeType.Line:
                        Show(node);
                        return;
                    case DialogueNodeType.Choice:
                        _choices.Clear();
                        foreach (DialogueChoice choice in node.Choices)
                        {
                            if (choice != null && StoryCondition.All(choice.Conditions, _context))
                            {
                                _choices.Add(choice);
                            }
                        }

                        if (_choices.Count == 0)
                        {
                            StoryLog.Warning($"[Dialogue] '{_graph.name}': no answer available at '{id}' - the conversation ends.");
                            Finish();
                            return;
                        }

                        Current = node;
                        NodeShown?.Invoke(node);
                        return;
                    case DialogueNodeType.Condition:
                        id = node.Condition != null && node.Condition.Evaluate(_context) ? node.Next : node.NextIfFalse;
                        break;
                    case DialogueNodeType.Action:
                        StoryAction.ExecuteAll(node.Actions, _context);
                        id = node.Next;
                        break;
                    case DialogueNodeType.End:
                        Finish();
                        return;
                    default:
                        StoryLog.Error($"[Dialogue] '{_graph.name}': node '{id}' has unknown type {node.Type}.");
                        Finish();
                        return;
                }
            }

            StoryLog.Error($"[Dialogue] '{_graph.name}': more than {MaxSilentSteps} nodes without a line - a loop? The conversation ends.");
            Finish();
        }

        private void Show(DialogueNode node)
        {
            _choices.Clear();
            Current = node;
            NodeShown?.Invoke(node);
        }

        private void Finish()
        {
            // Raised also when the graph ends before showing anything (a start that only runs actions).
            Current = null;
            _choices.Clear();
            Ended?.Invoke();
        }
    }
}
