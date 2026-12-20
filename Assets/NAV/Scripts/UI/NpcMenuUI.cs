using NAV.Core.Localization;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Npc.Jobs;
using NAV.Gameplay.Player;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using NAV.World.Seasons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// A village resident's menu (VILLAGE_PLAN V9, developer 2026-12-20): E on them - talk, and three orders:
    /// follow me / stay here, rest / go to work, what do you need for your work. The resident waits while it is
    /// open; Esc or walking away closes it. Builds its own UIDocument (QuestJournal.uss, as the carpenter's window).
    /// </summary>
    public class NpcMenuUI : MonoBehaviour
    {
        private const float MaxDistance = 6f;

        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField] private PlayerInputHandler _input;

        private VisualElement _root;
        private Label _title;
        private Label _status;
        private Label _needs;
        private VisualElement _buttons;
        private InputAction _close;
        private NpcActor _npc;
        private NpcBrain _brain;
        private GameObject _player;
        private int _openedFrame;

        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        private void Awake()
        {
            if (_panelSettings == null || _input == null)
            {
                Debug.LogError($"{nameof(NpcMenuUI)} on '{name}' needs Panel Settings and the player's input handler.", this);
                enabled = false;
                return;
            }

            var documentObject = new GameObject("Npc Menu Document");
            documentObject.transform.SetParent(transform, false);
            var document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 50;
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
            window.style.width = 420;
            window.style.height = StyleKeyword.Auto;
            _root.Add(window);

            _title = Text(window, "nav-title");
            _status = Text(window, "journal__quest-text");
            _needs = Text(window, "journal__objective");
            _buttons = new VisualElement();
            window.Add(_buttons);
        }

        private void OnEnable() => NpcInteractable.MenuHandler = Open;

        private void OnDisable()
        {
            if (NpcInteractable.MenuHandler == (System.Func<NpcActor, GameObject, bool>)Open)
            {
                NpcInteractable.MenuHandler = null;
            }

            Close(true);
        }

        public bool Open(NpcActor npc, GameObject interactor)
        {
            var brain = npc != null ? npc.GetComponent<NpcBrain>() : null;
            if (!enabled || IsOpen || brain == null || interactor == null || !brain.BeginConversation(interactor.transform))
            {
                return false; // asleep or fleeing: the plain talk answers that
            }

            _npc = npc;
            _brain = brain;
            _player = interactor;
            _openedFrame = Time.frameCount;
            IsOpen = true;
            _input.SetMenuOpen(true);
            _root.style.display = DisplayStyle.Flex;
            _needs.style.display = DisplayStyle.None;
            Rebuild();
            return true;
        }

        /// <summary>Closes the menu; endTalk = the resident goes back to what they were doing.</summary>
        public void Close(bool endTalk)
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _root.style.display = DisplayStyle.None;
            _input.SetMenuOpen(false);
            if (endTalk && _brain != null)
            {
                _brain.EndConversation();
            }

            _npc = null;
            _brain = null;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_close == null && _input.Actions != null)
            {
                _close = _input.Actions.FindAction("Player/DialogueSkip");
            }

            if (_npc == null || !_npc.IsAlive || _brain.State == NpcBrainState.Fleeing
                || (_npc.transform.position - _player.transform.position).sqrMagnitude > MaxDistance * MaxDistance
                || (_close != null && _close.WasPressedThisFrame() && Time.frameCount != _openedFrame))
            {
                Close(true);
            }
        }

        private void Rebuild()
        {
            _title.text = _npc.DisplayName;
            _status.text = OrderLine();
            _buttons.Clear();

            Button("Talk", () =>
            {
                NpcActor npc = _npc;
                GameObject player = _player;
                Close(false);
                if (npc.TryGetComponent(out NpcInteractable interactable))
                {
                    interactable.Talk(player);
                }
            });

            if (_brain.Order == NpcOrder.Follow)
            {
                Button("Stay here", () => Order(NpcOrder.Stay));
            }
            else
            {
                Button("Follow me", () => Order(NpcOrder.Follow));
            }

            if (_brain.Order == NpcOrder.Follow || _brain.Order == NpcOrder.Stay)
            {
                Button("Go back to your business", () => Order(NpcOrder.None));
            }

            if (_npc.Definition != null && _npc.Definition.Trade != null)
            {
                if (_brain.Order == NpcOrder.Rest)
                {
                    Button("Get back to work", () => Order(NpcOrder.None));
                }
                else
                {
                    Button("Take a rest", () => Order(NpcOrder.Rest));
                }

                Button("What do you need for your work?", () =>
                {
                    _needs.text = Needs();
                    _needs.style.display = DisplayStyle.Flex;
                });
            }

            Button("Leave", () => Close(true));
        }

        /// <summary>Gives the order; the menu closes and they set about it.</summary>
        private void Order(NpcOrder order)
        {
            NpcBrain brain = _brain;
            Transform player = _player.transform;
            Close(true);
            brain.SetOrder(order, player);
            brain.Shout(order == NpcOrder.Follow ? "Lead the way." : order == NpcOrder.Stay ? "I'll wait here."
                : order == NpcOrder.Rest ? "A rest would do me good." : "Back to it, then.");
        }

        private string OrderLine()
        {
            switch (_brain.Order)
            {
                case NpcOrder.Follow: return Loc.T("Walking with you.");
                case NpcOrder.Stay: return Loc.T("Waiting where you told them.");
                case NpcOrder.Rest: return Loc.T("Resting.");
                default:
                    return _brain.Job != null ? Loc.T(_brain.Job.Status) : Loc.T("Going about their day.");
            }
        }

        /// <summary>What their trade lacks right now, a line each.</summary>
        private string Needs()
        {
            NpcTradeDefinition trade = _npc.Definition.Trade;
            var needs = new System.Text.StringBuilder();
            void Add(string line) => needs.Append(needs.Length > 0 ? "\n" : string.Empty).Append("• ").Append(line);

            Settlement village = Settlement.Instance;
            if (village == null || !village.IsFounded)
            {
                Add(Loc.T("A village: build the Chief's Seat."));
            }
            else if (VillageStorage.ChestCount == 0)
            {
                Add(Loc.T("A community chest inside the fence."));
            }

            if (trade.HomeStation != null && TradeStation.Nearest(trade.Kind, _brain.HomePosition ?? _npc.transform.position) == null)
            {
                Add(Loc.F("My own station: {0}.", trade.HomeStation.DisplayName));
            }

            if (_brain.IsHomeless)
            {
                Add(Loc.T("A house with a bed."));
            }

            SeasonSystem seasons = SeasonSystem.Instance;
            if (trade.Kind == NpcTradeKind.Herbalist && seasons != null && seasons.IsReady && seasons.CurrentSeason == Season.Winter)
            {
                Add(Loc.T("Spring - the herbs sleep under the snow."));
            }

            if (trade.Kind == NpcTradeKind.Carpenter && ConstructionSystem.Instance != null)
            {
                foreach (ConstructionSystem.Site site in ConstructionSystem.Instance.Sites)
                {
                    if (!string.IsNullOrEmpty(site.Missing))
                    {
                        Add(Loc.F("Need: {0}", site.Missing));
                        break;
                    }
                }
            }

            return needs.Length > 0 ? needs.ToString() : Loc.T("I have all I need.");
        }

        private void Button(string key, System.Action onClick)
        {
            var button = new Button(onClick) { text = Loc.T(key) };
            button.AddToClassList("journal__button");
            button.style.alignSelf = Align.Stretch;
            button.AddToClassList(Loc.NoLocClass);
            _buttons.Add(button);
        }

        private static Label Text(VisualElement parent, string className)
        {
            var label = new Label();
            label.AddToClassList(className);
            label.AddToClassList(Loc.NoLocClass);
            label.style.whiteSpace = WhiteSpace.Normal;
            parent.Add(label);
            return label;
        }
    }
}
