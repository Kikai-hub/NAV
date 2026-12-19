using System.Text;
using NAV.Core.Localization;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Gameplay.Story;
using NAV.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// The quest journal (VILLAGE_PLAN V5, key L - Player/ToggleJournal, rebindable): a simple
    /// window over QuestLog - the quests in progress (title, giver, description, each objective
    /// with its count, "return to ..." when ready) and below them the finished ones. Esc or L
    /// closes it. Redrawn on QuestLog.Changed. Builds its own UIDocument.
    /// </summary>
    public class QuestJournalUI : MonoBehaviour
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField] private PlayerInputHandler _input;

        private VisualElement _root;
        private ScrollView _list;
        private InputAction _toggle;
        private InputAction _close;
        private QuestLog _watched;
        private bool _dirty = true;

        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
        }

        private void Awake()
        {
            if (_panelSettings == null || _input == null)
            {
                Debug.LogError($"{nameof(QuestJournalUI)} on '{name}' needs Panel Settings and the player's input handler.", this);
                enabled = false;
                return;
            }

            // Its own child: the dialogue window and the journal share the "Story UI" object, and one
            // GameObject can't hold two UIDocuments.
            var documentObject = new GameObject("Journal Document");
            documentObject.transform.SetParent(transform, false);
            var document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 40;
            VisualElement documentRoot = document.rootVisualElement;
            documentRoot.pickingMode = PickingMode.Ignore;
            if (_style != null)
            {
                documentRoot.styleSheets.Add(_style);
            }

            _root = new VisualElement { pickingMode = PickingMode.Ignore };
            _root.AddToClassList("journal");
            _root.style.display = DisplayStyle.None;
            documentRoot.Add(_root);

            var window = new VisualElement();
            window.AddToClassList("journal__window");
            window.AddToClassList("nav-window");
            window.AddToClassList("nav-window--parchment");
            _root.Add(window);

            var title = new Label("Journal");
            title.AddToClassList("nav-title");
            window.Add(title);

            _list = new ScrollView(ScrollViewMode.Vertical);
            _list.AddToClassList("journal__list");
            window.Add(_list);

            Loc.Apply(_root);
        }

        private void OnDisable()
        {
            Watch(null);
            if (IsOpen)
            {
                SetOpen(false);
            }
        }

        private void Update()
        {
            StoryState story = StoryState.Instance;
            Watch(story != null ? story.Quests : null);

            if (_toggle == null && _input.Actions != null)
            {
                _toggle = _input.Actions.FindAction("Player/ToggleJournal");
                _close = _input.Actions.FindAction("Player/DialogueSkip");
                if (_toggle == null)
                {
                    Debug.LogError($"{nameof(QuestJournalUI)}: InputSystem_Actions has no Player/ToggleJournal.", this);
                    enabled = false;
                    return;
                }
            }

            bool blocked = DialogueUIController.IsOpen || ChatUI.IsTyping || DevConsoleUI.IsOpen;
            if (_toggle != null && _toggle.WasPressedThisFrame() && !blocked)
            {
                SetOpen(!IsOpen);
            }
            else if (IsOpen && _close != null && _close.WasPressedThisFrame())
            {
                SetOpen(false);
            }

            if (IsOpen && _dirty)
            {
                Rebuild(story);
            }
        }

        private void Watch(QuestLog log)
        {
            if (log == _watched)
            {
                return;
            }

            if (_watched != null)
            {
                _watched.Changed -= HandleChanged;
            }

            _watched = log;
            if (_watched != null)
            {
                _watched.Changed += HandleChanged;
            }

            _dirty = true;
        }

        private void HandleChanged(QuestEntry entry) => _dirty = true;

        private void SetOpen(bool open)
        {
            if (open == IsOpen)
            {
                return;
            }

            IsOpen = open;
            _root.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            _input.SetMenuOpen(open);
            _dirty = true;
        }

        private void Rebuild(StoryState story)
        {
            _dirty = false;
            _list.Clear();
            if (story == null || story.Quests == null)
            {
                AddLine("journal__empty", Loc.T("No story in this world."));
                return;
            }

            bool any = false;
            AddLine("journal__section", Loc.T("In progress"));
            foreach (QuestEntry entry in story.Quests.Entries)
            {
                if (entry.State == QuestState.Active || entry.State == QuestState.ReadyToTurnIn)
                {
                    AddQuest(entry);
                    any = true;
                }
            }

            if (!any)
            {
                AddLine("journal__empty", Loc.T("Nothing yet. Talk to people - someone always needs a hand."));
            }

            bool header = false;
            foreach (QuestEntry entry in story.Quests.Entries)
            {
                if (entry.State != QuestState.Completed && entry.State != QuestState.Failed)
                {
                    continue;
                }

                if (!header)
                {
                    AddLine("journal__section", Loc.T("Finished"));
                    header = true;
                }

                string mark = entry.State == QuestState.Completed ? "✓" : "✗";
                AddLine("journal__done", $"{mark} {Loc.T(entry.Definition.Title)}");
            }
        }

        private void AddQuest(QuestEntry entry)
        {
            QuestDefinition quest = entry.Definition;
            var card = new VisualElement();
            card.AddToClassList("journal__quest");
            _list.Add(card);

            Label title = Text(card, "journal__quest-title", Loc.T(quest.Title));
            string giver = GiverName(quest.GiverNpcId);
            if (!string.IsNullOrEmpty(giver))
            {
                title.text += "  ·  " + giver;
            }

            if (!string.IsNullOrWhiteSpace(quest.Description))
            {
                Text(card, "journal__quest-text", Loc.T(quest.Description));
            }

            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                QuestObjectiveDefinition objective = quest.Objectives[i];
                if (objective == null)
                {
                    continue;
                }

                var line = new StringBuilder(entry.ObjectiveDone(i) ? "✓ " : "• ");
                line.Append(Loc.T(objective.Text));
                if (objective.Count > 1)
                {
                    line.Append($"  {Mathf.Min(entry.Progress[i], objective.Count)}/{objective.Count}");
                }

                Label label = Text(card, "journal__objective", line.ToString());
                label.EnableInClassList("journal__objective--done", entry.ObjectiveDone(i));
            }

            if (entry.State == QuestState.ReadyToTurnIn)
            {
                Text(card, "journal__ready", string.IsNullOrEmpty(giver) ? Loc.T("Done - return to the one who asked.") : Loc.F("Done - return to {0}.", giver));
            }
        }

        private static string GiverName(string npcId)
        {
            NpcManager npcs = NpcManager.Instance;
            NpcDefinition definition = npcs != null ? npcs.DefinitionById(npcId) : null;
            return definition != null ? definition.DisplayName : string.Empty;
        }

        private void AddLine(string className, string text) => Text(_list, className, text);

        private static Label Text(VisualElement parent, string className, string text)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            label.AddToClassList(Loc.NoLocClass);
            parent.Add(label);
            return label;
        }
    }
}
