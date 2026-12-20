using System.Collections.Generic;
using NAV.Core.Localization;
using NAV.Gameplay.Items;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// The village window (VILLAGE_PLAN V9, key V): its level and radius, every resident (trade, what they are doing,
    /// home, health), the community chests' stock and the building sites with what they miss. Esc or V closes it.
    /// Builds its own UIDocument (QuestJournal.uss for the parchment look); NAV > Settlement > Set Up Village UI
    /// puts it on "Story UI".
    /// </summary>
    public class VillagePanel : MonoBehaviour
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField] private PlayerInputHandler _input;

        private VisualElement _root;
        private ScrollView _list;
        private InputAction _toggle;
        private InputAction _close;
        private float _nextRefresh;

        public static bool IsOpen { get; private set; }

        /// <summary>The player has looked at the window this session (the village hints).</summary>
        public static bool WasOpened { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsOpen = false;
            WasOpened = false;
        }

        private void Awake()
        {
            if (_panelSettings == null || _input == null)
            {
                Debug.LogError($"{nameof(VillagePanel)} on '{name}' needs Panel Settings and the player's input handler.", this);
                enabled = false;
                return;
            }

            var documentObject = new GameObject("Village Document");
            documentObject.transform.SetParent(transform, false);
            var document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 42;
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

            var title = new Label("Village");
            title.AddToClassList("nav-title");
            window.Add(title);

            _list = new ScrollView(ScrollViewMode.Vertical);
            _list.AddToClassList("journal__list");
            window.Add(_list);
            Loc.Apply(_root);
        }

        private void OnDisable()
        {
            if (IsOpen)
            {
                SetOpen(false);
            }
        }

        private void Update()
        {
            if (_toggle == null && _input.Actions != null)
            {
                _toggle = _input.Actions.FindAction("Player/ToggleVillage");
                _close = _input.Actions.FindAction("Player/DialogueSkip");
                if (_toggle == null)
                {
                    Debug.LogError($"{nameof(VillagePanel)}: InputSystem_Actions has no Player/ToggleVillage.", this);
                    enabled = false;
                    return;
                }
            }

            bool blocked = DialogueUIController.IsOpen || QuestJournalUI.IsOpen || CarpenterPanel.IsOpen || NpcMenuUI.IsOpen || ChatUI.IsTyping || DevConsoleUI.IsOpen;
            if (_toggle != null && _toggle.WasPressedThisFrame() && !blocked)
            {
                SetOpen(!IsOpen);
            }
            else if (IsOpen && _close != null && _close.WasPressedThisFrame())
            {
                SetOpen(false);
            }

            if (IsOpen && Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1f;
                Rebuild();
            }
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen)
            {
                return;
            }

            IsOpen = open;
            WasOpened |= open;
            _root.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            _input.SetMenuOpen(open);
            _nextRefresh = 0f;
            if (open)
            {
                _list.scrollOffset = Vector2.zero; // from the top each time
            }
        }

        private void Rebuild()
        {
            // Redrawn each second - the player's place in the list stays.
            Vector2 scroll = _list.scrollOffset;
            _list.schedule.Execute(() => _list.scrollOffset = scroll);
            _list.Clear();
            Settlement village = Settlement.Instance;
            if (village == null || !village.IsFounded)
            {
                Line(_list, "journal__empty", Loc.T("There is no village yet. Build the chief's seat under a roof to found one."));
                return;
            }

            NpcManager npcs = NpcManager.Instance;
            int residents = 0;
            if (npcs != null)
            {
                foreach (NpcActor actor in npcs.Residents)
                {
                    if (actor != null && actor.State != NpcLifeState.Dead)
                    {
                        residents++;
                    }
                }
            }

            Line(_list, "journal__section", Loc.F("Level {0} - radius {1} m - residents {2}/{3}", village.Level, Mathf.RoundToInt(village.Radius), residents, village.MaxResidents));
            if (village.IsDormant)
            {
                Line(_list, "journal__ready", Loc.T("The chief's seat is gone - the village sleeps."));
            }

            Line(_list, "journal__section", Loc.T("Residents"));
            if (residents == 0)
            {
                Line(_list, "journal__empty", Loc.T("Nobody lives here yet - meet people in the world and invite them."));
            }

            if (npcs != null)
            {
                foreach (NpcActor actor in npcs.Residents)
                {
                    if (actor != null && actor.State != NpcLifeState.Dead)
                    {
                        Card(actor);
                    }
                }
            }

            Line(_list, "journal__section", Loc.F("Community chests ({0})", VillageStorage.ChestCount));
            var stock = new Dictionary<ItemDefinition, int>();
            foreach (Gameplay.Inventory.Inventory inventory in VillageStorage.Inventories)
            {
                foreach (ItemStack slot in inventory.Slots)
                {
                    if (slot != null && !slot.IsEmpty)
                    {
                        stock.TryGetValue(slot.Definition, out int amount);
                        stock[slot.Definition] = amount + slot.Quantity;
                    }
                }
            }

            if (stock.Count == 0)
            {
                Line(_list, "journal__empty", VillageStorage.ChestCount == 0 ? Loc.T("No community chest inside the fence.") : Loc.T("The chests are empty."));
            }

            foreach (KeyValuePair<ItemDefinition, int> entry in stock)
            {
                Line(_list, "journal__objective", $"• {entry.Key.DisplayName}  {entry.Value}");
            }

            ConstructionSystem system = ConstructionSystem.Instance;
            if (system != null && system.Sites.Count > 0)
            {
                Line(_list, "journal__section", Loc.T("Being built"));
                foreach (ConstructionSystem.Site site in system.Sites)
                {
                    string need = string.IsNullOrEmpty(site.Missing) ? string.Empty : "  - " + Loc.F("Need: {0}", site.Missing);
                    Line(_list, "journal__objective", $"• {site.Blueprint.DisplayName}  {site.NextIndex}/{site.Blueprint.Pieces.Count}{need}");
                }
            }
        }

        private void Card(NpcActor actor)
        {
            var card = new VisualElement();
            card.AddToClassList("journal__quest");
            _list.Add(card);
            var brain = actor.GetComponent<NpcBrain>();
            Line(card, "journal__quest-title", actor.DisplayName);

            string doing;
            if (actor.State == NpcLifeState.Downed)
            {
                doing = Loc.T("Down - needs help!");
            }
            else if (brain.State == NpcBrainState.Sleeping)
            {
                doing = Loc.T("Sleeping.");
            }
            else if (brain.State == NpcBrainState.Fleeing)
            {
                doing = Loc.T("Running from a beast.");
            }
            else if (brain.Activity != NpcActivity.Work)
            {
                doing = Loc.T("Resting.");
            }
            else if (brain.WorkPosition.HasValue)
            {
                doing = Loc.T("Building a house.");
            }
            else
            {
                doing = brain.Job != null ? Loc.T(brain.Job.Status) : Loc.T("Working.");
            }

            Line(card, "journal__quest-text", doing);
            string home = brain.HomePosition.HasValue ? Loc.T("has a home") : Loc.T("no home");
            Line(card, "journal__objective", $"{home}  -  {Loc.F("health {0}/{1}", Mathf.CeilToInt(actor.CurrentHealth), Mathf.CeilToInt(actor.MaxHealth))}");
        }

        private static void Line(VisualElement parent, string className, string text)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            label.AddToClassList(Loc.NoLocClass);
            parent.Add(label);
        }
    }
}
