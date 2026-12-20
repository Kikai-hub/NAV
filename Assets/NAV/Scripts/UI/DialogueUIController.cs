using System.Collections.Generic;
using NAV.Core.Characters;
using NAV.Core.Localization;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Gameplay.Story;
using NAV.Presentation.Camera;
using NAV.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// The conversation window (VILLAGE_PLAN V5): E on a resident with a dialogue opens it
    /// (NpcInteractable.ConversationHandler). Bottom of the screen: the speaker's name, the line
    /// typed out letter by letter, up to four numbered answers. While it is open the player stands
    /// still (PlayerInputHandler.SetMovementLocked + SetMenuOpen for the cursor), the camera turns
    /// to the resident (ThirdPersonCameraController.SetFocus) and the resident waits facing the
    /// player (NpcBrain.BeginConversation). Keys (InputSystem_Actions, Player map): DialogueNext
    /// (Space / Enter / E / LMB - first finishes the typing, then goes on), DialogueChoice (1-4),
    /// DialogueSkip (Esc - ends the talk; the pause menu leaves Esc to it). It closes by itself
    /// when the resident is hurt, flees or the player ends up farther than Max Distance.
    /// Runs NAV.Story.DialogueRunner against StoryState; builds its own UIDocument.
    /// </summary>
    public class DialogueUIController : MonoBehaviour
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField] private PlayerInputHandler _input;
        [Tooltip("Optional - found in the scene when empty.")]
        [SerializeField] private ThirdPersonCameraController _camera;
        [SerializeField, Min(5f)] private float _lettersPerSecond = 55f;
        [Tooltip("The talk ends when the player is farther than this from the resident (m).")]
        [SerializeField, Min(2f)] private float _maxDistance = 6f;

        private readonly List<Button> _choiceButtons = new();
        private VisualElement _root;
        private Label _name;
        private Label _text;
        private VisualElement _choices;
        private Label _hint;

        private InputAction _next;
        private InputAction _skip;
        private InputAction _choice;

        private DialogueRunner _runner;
        private NpcActor _npc;
        private NpcBrain _brain;
        private Transform _player;
        private string _fullText = string.Empty;
        private float _typeStarted;
        private int _openedFrame;

        /// <summary>A conversation is on screen (the pause menu, the journal and the chat leave their keys to it).</summary>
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
                Debug.LogError($"{nameof(DialogueUIController)} on '{name}' needs Panel Settings and the player's input handler.", this);
                enabled = false;
                return;
            }

            if (_camera == null)
            {
                _camera = FindAnyObjectByType<ThirdPersonCameraController>();
            }

            // Its own child: the dialogue window and the journal share the "Story UI" object, and one
            // GameObject can't hold two UIDocuments.
            var documentObject = new GameObject("Dialogue Document");
            documentObject.transform.SetParent(transform, false);
            var document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 60;
            VisualElement documentRoot = document.rootVisualElement;
            documentRoot.pickingMode = PickingMode.Ignore;
            if (_style != null)
            {
                documentRoot.styleSheets.Add(_style);
            }

            _root = new VisualElement { pickingMode = PickingMode.Ignore };
            _root.AddToClassList("dialogue");
            _root.style.display = DisplayStyle.None;
            documentRoot.Add(_root);

            var box = new VisualElement();
            box.AddToClassList("dialogue__box");
            box.AddToClassList("nav-parchment");
            _root.Add(box);

            _name = new Label();
            _name.AddToClassList("dialogue__name");
            _name.AddToClassList(Loc.NoLocClass);
            box.Add(_name);

            _text = new Label();
            _text.AddToClassList("dialogue__text");
            _text.AddToClassList(Loc.NoLocClass);
            box.Add(_text);

            _choices = new VisualElement();
            _choices.AddToClassList("dialogue__choices");
            box.Add(_choices);
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var button = new Button(() => Choose(index));
                button.AddToClassList("dialogue__choice");
                button.AddToClassList(Loc.NoLocClass);
                _choices.Add(button);
                _choiceButtons.Add(button);
            }

            _hint = new Label();
            _hint.AddToClassList("dialogue__hint");
            _hint.AddToClassList(Loc.NoLocClass);
            box.Add(_hint);
        }

        private void OnEnable()
        {
            NpcInteractable.ConversationHandler = Open;
        }

        private void OnDisable()
        {
            if (NpcInteractable.ConversationHandler == (System.Func<NpcActor, GameObject, bool>)Open)
            {
                NpcInteractable.ConversationHandler = null;
            }

            Close();
        }

        /// <summary>Opens a conversation with the resident; false when it can't start (no story, they can't talk now).</summary>
        public bool Open(NpcActor npc, GameObject interactor)
        {
            StoryState story = StoryState.Instance;
            if (npc == null || npc.Definition == null || npc.Definition.Dialogue == null || story == null || IsOpen)
            {
                return false;
            }

            if (!FindActions())
            {
                return false;
            }

            NpcBrain brain = npc.GetComponent<NpcBrain>();
            Transform player = interactor != null ? interactor.transform : _input.transform;
            if (brain == null || !brain.BeginConversation(player))
            {
                return false;
            }

            _npc = npc;
            _brain = brain;
            _player = player;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _input.SetMenuOpen(true);
            _input.SetMovementLocked(true);
            if (_camera != null)
            {
                _camera.SetFocus(npc.transform);
            }

            _root.style.display = DisplayStyle.Flex;
            _fullText = string.Empty;
            _text.text = string.Empty;

            // Talk objectives count the meeting before the graph looks at quest states.
            story.SpeakerFemale = npc.Definition.Body(npc.BodyIndex)?.Female ?? false;
            story.SpeakerIsResident = npc.TryGetComponent(out NAV.Gameplay.Npc.NpcBrain mind) && !mind.IsWild;
            story.ReportTalked(npc.Definition.Id);
            _runner = new DialogueRunner(npc.Definition.Dialogue, story.Context);
            _runner.NodeShown += Show;
            _runner.Ended += Close;
            _runner.Start();
            return true;
        }

        private bool FindActions()
        {
            InputActionAsset actions = _input.Actions;
            _next = actions != null ? actions.FindAction("Player/DialogueNext") : null;
            _skip = actions != null ? actions.FindAction("Player/DialogueSkip") : null;
            _choice = actions != null ? actions.FindAction("Player/DialogueChoice") : null;
            if (_next == null || _skip == null || _choice == null)
            {
                Debug.LogError($"{nameof(DialogueUIController)}: InputSystem_Actions has no Player/DialogueNext, DialogueSkip or DialogueChoice.", this);
                return false;
            }

            return true;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_npc == null || !_npc.IsAlive || _brain == null || _brain.State != NpcBrainState.Talking
                || (_player != null && (_player.position - _npc.transform.position).sqrMagnitude > _maxDistance * _maxDistance))
            {
                _runner?.Stop();
                Close();
                return;
            }

            UpdateTyping();
            if (Time.frameCount == _openedFrame)
            {
                return; // the E that opened the talk is not its first "next"
            }

            if (_skip.WasPressedThisFrame())
            {
                _runner.Stop();
                return;
            }

            if (_choice.WasPressedThisFrame())
            {
                int index = _choice.GetBindingIndexForControl(_choice.activeControl);
                if (index >= 0)
                {
                    Choose(index);
                    return;
                }
            }

            if (_next.WasPressedThisFrame())
            {
                if (!TypingDone)
                {
                    _typeStarted = -1000f;
                    UpdateTyping();
                }
                else
                {
                    _runner.Next();
                }
            }
        }

        private bool TypingDone => VisibleLetters >= _fullText.Length;

        private int VisibleLetters => Mathf.Min(_fullText.Length, Mathf.FloorToInt((Time.unscaledTime - _typeStarted) * _lettersPerSecond));

        private void UpdateTyping()
        {
            int letters = VisibleLetters;
            if (_text.text.Length != letters)
            {
                _text.text = _fullText.Substring(0, letters);
                if (letters % 3 == 1)
                {
                    bool female = _npc != null && _npc.Definition != null && (_npc.Definition.Body(_npc.BodyIndex)?.Female ?? false);
                    NAV.Presentation.Audio.VillageAudio.Blip(female); // the speaker's mumble as the line types out
                }
            }

            bool choosing = _runner != null && _runner.Current != null && _runner.Current.Type == DialogueNodeType.Choice;
            _choices.style.display = choosing && TypingDone ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Choose(int index)
        {
            if (_runner == null || _runner.Current == null || _runner.Current.Type != DialogueNodeType.Choice || !TypingDone)
            {
                return;
            }

            _runner.Choose(index);
        }

        private void Show(DialogueNode node)
        {
            bool npcSpeaks = node.Type == DialogueNodeType.Choice || node.Speaker == DialogueSpeaker.Npc;
            _name.text = npcSpeaks ? NpcName : PlayerName;
            _name.EnableInClassList("dialogue__name--player", !npcSpeaks);

            // A Choice without its own text keeps the line before it on screen.
            if (!string.IsNullOrWhiteSpace(node.Text))
            {
                _fullText = Fill(node.Text);
                _typeStarted = Time.unscaledTime;
                _text.text = string.Empty;
            }

            for (int i = 0; i < _choiceButtons.Count; i++)
            {
                bool shown = node.Type == DialogueNodeType.Choice && i < _runner.Choices.Count;
                _choiceButtons[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (shown)
                {
                    _choiceButtons[i].text = $"{i + 1}. {Fill(_runner.Choices[i].Text)}";
                }
            }

            _hint.text = node.Type == DialogueNodeType.Choice
                ? Loc.F("{0} - end the talk", KeyName(_skip))
                : Loc.F("{0} - next    {1} - end the talk", KeyName(_next), KeyName(_skip));
            UpdateTyping();
        }

        private string Fill(string english) => Loc.T(english).Replace("{player}", PlayerName).Replace("{npc}", NpcName);

        private string NpcName => _npc != null ? _npc.DisplayName : string.Empty;

        private static string PlayerName
        {
            get
            {
                CharacterProfile profile = CharacterProfileStore.Current;
                return profile != null && !string.IsNullOrWhiteSpace(profile.Name) ? profile.Name : Loc.T("Traveller");
            }
        }

        private static string KeyName(InputAction action)
        {
            if (action == null || action.bindings.Count == 0)
            {
                return "?";
            }

            return InputControlPath.ToHumanReadableString(action.bindings[0].effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        private void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (_runner != null)
            {
                _runner.NodeShown -= Show;
                _runner.Ended -= Close;
                _runner = null;
            }

            if (_brain != null)
            {
                _brain.EndConversation();
            }

            if (_camera != null)
            {
                _camera.SetFocus(null);
            }

            _input.SetMovementLocked(false);
            _input.SetMenuOpen(false);
            _root.style.display = DisplayStyle.None;
            _npc = null;
            _brain = null;
            _player = null;
        }
    }
}
