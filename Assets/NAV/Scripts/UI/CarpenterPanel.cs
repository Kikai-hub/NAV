using System.Collections.Generic;
using System.Text;
using NAV.Core.Localization;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using NAV.Gameplay.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// The carpenter's "Build a house" window (VILLAGE_PLAN V7), opened from his dialogue
    /// (StoryState.ProfessionPanelRequested "Carpenter"): the house to build (blueprint) with its
    /// materials - needed / in the community chests -, every house plot with no house and no site yet
    /// (its trade, how far) with a Build button, and the sites under way (pieces done, what is missing).
    /// Esc closes it. Builds its own UIDocument (QuestJournal.uss for the parchment look).
    /// </summary>
    public class CarpenterPanel : MonoBehaviour
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField] private PlayerInputHandler _input;

        private VisualElement _root;
        private ScrollView _list;
        private Label _hint;
        private InputAction _close;
        private bool _dirty;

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
                Debug.LogError($"{nameof(CarpenterPanel)} on '{name}' needs Panel Settings and the player's input handler.", this);
                enabled = false;
                return;
            }

            var documentObject = new GameObject("Carpenter Document");
            documentObject.transform.SetParent(transform, false);
            var document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 45;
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

            var title = new Label("Build a house");
            title.AddToClassList("nav-title");
            window.Add(title);

            _list = new ScrollView(ScrollViewMode.Vertical);
            _list.AddToClassList("journal__list");
            window.Add(_list);
            Loc.Apply(_root);

            // While a house is being placed: what to press, and why it can't stand here (if so).
            _hint = new Label { pickingMode = PickingMode.Ignore };
            _hint.AddToClassList(Loc.NoLocClass);
            _hint.style.position = Position.Absolute;
            _hint.style.left = 0;
            _hint.style.right = 0;
            _hint.style.bottom = 150;
            _hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _hint.style.fontSize = 16;
            _hint.style.color = new Color(0.96f, 0.92f, 0.82f);
            _hint.style.display = DisplayStyle.None;
            documentRoot.Add(_hint);
        }

        private void OnEnable()
        {
            StoryState.ProfessionPanelRequested += HandleRequested;
        }

        private void OnDisable()
        {
            StoryState.ProfessionPanelRequested -= HandleRequested;
            WatchSystem(null);
            if (IsOpen)
            {
                SetOpen(false);
            }
        }

        private void HandleRequested(string professionId)
        {
            if (professionId == ConstructionSystem.CarpenterId)
            {
                SetOpen(true);
            }
        }

        private ConstructionSystem _watched;

        private void WatchSystem(ConstructionSystem system)
        {
            if (system == _watched)
            {
                return;
            }

            if (_watched != null)
            {
                _watched.Changed -= MarkDirty;
            }

            _watched = system;
            if (_watched != null)
            {
                _watched.Changed += MarkDirty;
            }
        }

        private void MarkDirty() => _dirty = true;

        public void SetOpen(bool open)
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

        private float _nextRefresh;

        private void Update()
        {
            if (_close == null && _input.Actions != null)
            {
                _close = _input.Actions.FindAction("Player/DialogueSkip");
            }

            UpdatePlacingHint();
            if (!IsOpen)
            {
                return;
            }

            if (_close != null && _close.WasPressedThisFrame() && !DialogueUIController.IsOpen)
            {
                SetOpen(false);
                return;
            }

            WatchSystem(ConstructionSystem.Instance);
            if (_dirty || Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1f; // stock in the chests changes without events
                _dirty = false;
                Rebuild();
            }
        }

        private void Rebuild()
        {
            _list.Clear();
            ConstructionSystem system = ConstructionSystem.Instance;
            Settlement village = Settlement.Instance;
            if (system == null || village == null || !village.IsFounded)
            {
                Line("journal__empty", Loc.T("There is no village to build in."));
                return;
            }

            if (system.Blueprints.Count == 0)
            {
                Line("journal__empty", Loc.T("No house blueprints."));
                return;
            }

            // The houses he can build, each with its materials and "choose a place".
            Line("journal__section", Loc.T("Houses"));
            foreach (HouseBlueprint blueprint in system.Blueprints)
            {
                if (blueprint == null)
                {
                    continue;
                }

                var card = new VisualElement();
                card.AddToClassList("journal__quest");
                _list.Add(card);
                Text(card, "journal__quest-title", blueprint.DisplayName);
                Text(card, "journal__quest-text", Loc.F("{0} pieces. Materials from the community chests ({1}):", blueprint.Pieces.Count, VillageStorage.ChestCount));
                foreach (KeyValuePair<ItemDefinition, int> cost in blueprint.TotalCost(system.Pieces))
                {
                    int have = VillageStorage.Count(cost.Key);
                    Label line = Text(card, "journal__objective", $"{(have >= cost.Value ? "✓" : "•")} {cost.Key.DisplayName}  {have}/{cost.Value}");
                    line.EnableInClassList("journal__objective--done", have >= cost.Value);
                }

                HouseBlueprint chosen = blueprint;
                var place = new Button(() =>
                {
                    if (BlueprintPlacer.Instance == null)
                    {
                        return;
                    }

                    SetOpen(false);
                    BlueprintPlacer.Instance.Begin(chosen);
                }) { text = Loc.T("Choose a place") };
                place.AddToClassList("journal__button");
                place.AddToClassList(Loc.NoLocClass);
                card.Add(place);
            }

            if (VillageStorage.ChestCount == 0)
            {
                Line("journal__ready", Loc.T("Build a community chest inside the fence and put the materials in it - the carpenter takes them from there."));
            }

            // Sites under way.
            if (system.Sites.Count > 0)
            {
                Line("journal__section", Loc.T("Being built"));
                foreach (ConstructionSystem.Site site in system.Sites)
                {
                    var row = new VisualElement();
                    row.AddToClassList("journal__quest");
                    _list.Add(row);
                    Text(row, "journal__quest-title", $"{site.Blueprint.DisplayName}  {site.NextIndex}/{site.Blueprint.Pieces.Count}");
                    if (!string.IsNullOrEmpty(site.Missing))
                    {
                        Text(row, "journal__objective", Loc.F("Need: {0}", site.Missing));
                    }
                }

                if (ConstructionSystem.Carpenter == null)
                {
                    Line("journal__empty", Loc.T("Nobody to build it - the village has no carpenter."));
                }
            }
        }

        private void UpdatePlacingHint()
        {
            bool placing = BlueprintPlacer.IsPlacing;
            _hint.style.display = placing ? DisplayStyle.Flex : DisplayStyle.None;
            if (!placing)
            {
                return;
            }

            if (_close != null && _close.WasPressedThisFrame() && !IsOpen && !DialogueUIController.IsOpen)
            {
                BlueprintPlacer.Instance.Cancel();
                return;
            }

            string problem = BlueprintPlacer.Instance.Problem;
            string keys = Loc.T("LMB - build here, R / wheel - turn, RMB / Esc - cancel");
            _hint.text = problem == null ? keys : problem + "\n" + keys;
            _hint.style.color = problem == null ? new Color(0.75f, 0.95f, 0.6f) : new Color(1f, 0.55f, 0.45f);
        }

        private void Line(string className, string text) => Text(_list, className, text);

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
