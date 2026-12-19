using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    public enum DialogueNodeType
    {
        /// <summary>Someone says Text; Next follows on "next".</summary>
        Line,
        /// <summary>The player picks one of the Choices (Text, if any, is the NPC's question shown above them).</summary>
        Choice,
        /// <summary>No text: Next when Condition holds, Next If False otherwise.</summary>
        Condition,
        /// <summary>No text: runs Actions, then Next.</summary>
        Action,
        /// <summary>The conversation ends.</summary>
        End,
    }

    public enum DialogueSpeaker
    {
        Npc,
        Player,
    }

    /// <summary>One answer the player may pick.</summary>
    [Serializable]
    public class DialogueChoice
    {
        [Tooltip("English text (the localization key). {player} / {npc} are replaced.")]
        [SerializeField, TextArea(1, 3)] private string _text;
        [SerializeField] private string _next;
        [Tooltip("The answer is offered only when all of these hold.")]
        [SerializeField] private List<StoryCondition> _conditions = new();
        [Tooltip("Run when the answer is picked, before going to Next.")]
        [SerializeField] private List<StoryAction> _actions = new();

        public DialogueChoice()
        {
        }

        public DialogueChoice(string text, string next, IEnumerable<StoryCondition> conditions = null, IEnumerable<StoryAction> actions = null)
        {
            _text = text;
            _next = next;
            if (conditions != null)
            {
                _conditions.AddRange(conditions);
            }

            if (actions != null)
            {
                _actions.AddRange(actions);
            }
        }

        public string Text => _text;
        public string Next => _next;
        public IReadOnlyList<StoryCondition> Conditions => _conditions;
        public IReadOnlyList<StoryAction> Actions => _actions;
    }

    [Serializable]
    public class DialogueNode
    {
        [Tooltip("Unique within the graph; other nodes point to it by this id.")]
        [SerializeField] private string _id;
        [SerializeField] private DialogueNodeType _type;
        [SerializeField] private DialogueSpeaker _speaker;
        [Tooltip("English text (the localization key). {player} / {npc} are replaced.")]
        [SerializeField, TextArea(2, 5)] private string _text;
        [Tooltip("The node after this one (Line, Action, Condition when true). Empty = the conversation ends.")]
        [SerializeField] private string _next;
        [SerializeField] private List<DialogueChoice> _choices = new();
        [SerializeField] private StoryCondition _condition = new();
        [SerializeField] private string _nextIfFalse;
        [SerializeField] private List<StoryAction> _actions = new();

        public DialogueNode()
        {
        }

        public DialogueNode(string id, DialogueNodeType type)
        {
            _id = id;
            _type = type;
        }

        public static DialogueNode Line(string id, string text, string next, DialogueSpeaker speaker = DialogueSpeaker.Npc) =>
            new(id, DialogueNodeType.Line) { _text = text, _next = next, _speaker = speaker };

        public static DialogueNode Choice(string id, string text, params DialogueChoice[] choices)
        {
            var node = new DialogueNode(id, DialogueNodeType.Choice) { _text = text };
            node._choices.AddRange(choices);
            return node;
        }

        public static DialogueNode Branch(string id, StoryCondition condition, string next, string nextIfFalse) =>
            new(id, DialogueNodeType.Condition) { _condition = condition, _next = next, _nextIfFalse = nextIfFalse };

        public static DialogueNode Do(string id, string next, params StoryAction[] actions)
        {
            var node = new DialogueNode(id, DialogueNodeType.Action) { _next = next };
            node._actions.AddRange(actions);
            return node;
        }

        public static DialogueNode End(string id) => new(id, DialogueNodeType.End);

        public string Id => _id;
        public DialogueNodeType Type => _type;
        public DialogueSpeaker Speaker => _speaker;
        public string Text => _text;
        public string Next => _next;
        public IReadOnlyList<DialogueChoice> Choices => _choices;
        public StoryCondition Condition => _condition;
        public string NextIfFalse => _nextIfFalse;
        public IReadOnlyList<StoryAction> Actions => _actions;
    }

    /// <summary>
    /// A conversation (VILLAGE_PLAN V5): nodes pointing to each other by id, starting at Start
    /// Node. One graph per NPC is enough - Condition nodes branch on flags and quest states
    /// (offer a quest, remind about it, take it back, thank). Texts are English localization
    /// keys (NAV > Localization > Collect Strings picks up every _text). NAV > Story > Validate
    /// Dialogues checks the graphs. Run by DialogueRunner.
    /// </summary>
    [CreateAssetMenu(fileName = "Dialogue", menuName = "NAV/Story/Dialogue Graph")]
    public class DialogueGraph : ScriptableObject
    {
        [SerializeField] private string _startNode;
        [SerializeField] private List<DialogueNode> _nodes = new();

        private Dictionary<string, DialogueNode> _byId;

        public string StartNode => _startNode;
        public IReadOnlyList<DialogueNode> Nodes => _nodes;

        /// <summary>Fills the graph from code (editor builders, tests).</summary>
        public void Set(string startNode, IEnumerable<DialogueNode> nodes)
        {
            _startNode = startNode;
            _nodes = new List<DialogueNode>(nodes);
            _byId = null;
        }

        public DialogueNode Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (_byId == null)
            {
                _byId = new Dictionary<string, DialogueNode>(StringComparer.Ordinal);
                foreach (DialogueNode node in _nodes)
                {
                    if (node != null && !string.IsNullOrEmpty(node.Id))
                    {
                        _byId[node.Id] = node;
                    }
                }
            }

            return _byId.TryGetValue(id, out DialogueNode found) ? found : null;
        }

        private void OnValidate()
        {
            _byId = null;
        }
    }
}
