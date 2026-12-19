using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Survival;

namespace NAV.UI
{
    /// <summary>
    /// Observes PlayerInventory and renders its slots as a UI Toolkit panel, anchored to the
    /// left side of the screen so it can stay open alongside the crafting panel (right side)
    /// without covering the player. Owns no gameplay state - purely a view over Inventory
    /// (see ARCHITECTURE_v0.1.md's "UI observes gameplay state" rule), except for the LMB
    /// drag gesture itself, which only ever calls into Inventory/PlayerInventory's own
    /// public methods (MoveSlot, DropItem) rather than mutating state directly, and RMB, which
    /// uses the clicked item (PlayerFood eats food, PlayerEquipment equips tools/weapons).
    ///
    /// Two tabs (2026-12-11, SKILLS_AND_PERKS §6.2): Inventory and Skills (SkillsPanel). The
    /// inventory key opens the window on the last tab, the Skills key (J) opens it on Skills (again
    /// closes it); a chest/gravestone forces Inventory and greys Skills out while it is open.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class InventoryUIController : MonoBehaviour
    {
        private const float DragGhostHalfSize = 20f;

        [SerializeField] private PlayerInventory _playerInventory;
        [SerializeField] private PlayerInputHandler _inputHandler;

        [Tooltip("Optional. When assigned, right-clicking an edible item's slot eats one.")]
        [SerializeField] private PlayerFood _playerFood;

        [Tooltip("Optional. When assigned, right-clicking a tool/weapon equips or unequips it, and the held item's slot is highlighted.")]
        [SerializeField] private PlayerEquipment _playerEquipment;

        [Tooltip("Optional. While build mode is on, the inventory key opens the build menu (BuildMenuUIController) instead of this panel.")]
        [SerializeField] private NAV.Gameplay.Building.PlayerBuilding _building;
        [Tooltip("Optional - the container panel (chest/gravestone). A stack dropped on it goes into an open chest instead of being thrown into the world.")]
        [SerializeField] private GravestoneUIController _containerPanel;

        private UIDocument _document;
        private VisualElement _root;
        private VisualElement _slotContainer;
        private Label _weightLabel;
        private VisualElement _weightFill;
        private ItemTooltip _tooltip;
        private readonly List<VisualElement> _slotElements = new();
        private bool _visible;

        private VisualElement _dragGhost;

        // Tabs: the inventory's own content (grid + footer) and the Skills tab.
        private Label _title;
        private Button _inventoryTab;
        private Button _skillsTab;
        private readonly List<VisualElement> _inventoryContent = new();
        private SkillsPanel _skillsPanel;
        private bool _skillsTabActive;
        private int _dragSourceIndex = -1;

        /// <summary>Fires whenever this panel's shown/hidden state actually changes - lets
        /// GravestoneUIController close itself in lockstep when Inventory closes, without
        /// depending on input-event subscription order (see that class's own comment).</summary>
        public event Action<bool> VisibilityChanged;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();

            if (_playerInventory == null || _inputHandler == null)
            {
                Debug.LogError($"{nameof(InventoryUIController)} on '{name}' is missing a required reference (PlayerInventory/InputHandler).", this);
                enabled = false;
            }
        }

        private void Start()
        {
            // Everything here (not Awake/OnEnable) because it depends on state other
            // objects create in their own Awake/OnEnable - UIDocument builds its
            // rootVisualElement in OnEnable, and PlayerInventory creates Inventory in
            // Awake. Neither is guaranteed to have run yet at this object's Awake/OnEnable,
            // but Start is guaranteed to run only after every object's Awake+OnEnable has.
            VisualElement documentRoot = _document.rootVisualElement;
            if (documentRoot == null)
            {
                Debug.LogError($"{nameof(InventoryUIController)} on '{name}' has no rootVisualElement - check that its UIDocument has both Panel Settings and a Source Asset assigned.", this);
                enabled = false;
                return;
            }

            _root = documentRoot.Q<VisualElement>("inventory-root");
            _slotContainer = documentRoot.Q<VisualElement>("slot-container");
            _weightLabel = documentRoot.Q<Label>("weight-label");
            _weightFill = documentRoot.Q<VisualElement>("weight-fill");

            if (_root == null || _slotContainer == null || _weightLabel == null)
            {
                Debug.LogError($"{nameof(InventoryUIController)} on '{name}' could not find 'inventory-root'/'slot-container'/'weight-label' in its UIDocument's source asset.", this);
                enabled = false;
                return;
            }

            _playerInventory.Inventory.Changed += RefreshSlots;
            if (_playerEquipment != null)
            {
                _playerEquipment.Changed += RefreshSlots;
            }

            // On the whole screen, not the panel, so it can sit beside the panel's edge.
            _tooltip = new ItemTooltip(documentRoot);
            BuildSlots();
            BuildTabs(documentRoot);
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.ToggleInventoryPerformed += HandleToggleInventoryPerformed;
                _inputHandler.ToggleSkillsPerformed += HandleToggleSkillsPerformed;
            }
        }

        private void OnDisable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.ToggleInventoryPerformed -= HandleToggleInventoryPerformed;
                _inputHandler.ToggleSkillsPerformed -= HandleToggleSkillsPerformed;
            }
        }

        private void OnDestroy()
        {
            if (_playerInventory != null && _playerInventory.Inventory != null)
            {
                _playerInventory.Inventory.Changed -= RefreshSlots;
            }

            if (_playerEquipment != null)
            {
                _playerEquipment.Changed -= RefreshSlots;
            }
        }

        private void HandleToggleInventoryPerformed()
        {
            if (!_visible && _building != null && _building.IsBuildModeActive)
            {
                return;
            }

            SetVisible(!_visible);
        }

        /// <summary>Closes this panel if it's open. Safe to call when already closed.</summary>
        public void Hide()
        {
            if (_visible)
            {
                SetVisible(false);
            }
        }

        /// <summary>Opens this panel if it's closed. Safe to call when already open - used by
        /// GravestoneUIController to force Inventory open alongside its own panel without
        /// disturbing an already-in-progress drag if the player had it open already.</summary>
        public void Show()
        {
            if (!_visible)
            {
                SetVisible(true);
            }

            // Only the container panel calls this: its items go to and from the inventory grid.
            SelectTab(false);
        }

        // ---- tabs (Inventory | Skills) ----

        private void BuildTabs(VisualElement documentRoot)
        {
            VisualElement panel = documentRoot.Q<VisualElement>("inventory-panel");
            if (panel == null)
            {
                return;
            }

            _title = panel.Q<Label>(className: "nav-title");
            _inventoryContent.Add(_slotContainer);
            VisualElement footer = panel.Q<VisualElement>(className: "inventory-footer");
            if (footer != null)
            {
                _inventoryContent.Add(footer);
            }

            var tabs = new VisualElement();
            tabs.AddToClassList("window-tabs");
            _inventoryTab = new Button(() => SelectTab(false)) { text = NAV.Core.Localization.Loc.T("Inventory") };
            _skillsTab = new Button(() => SelectTab(true)) { text = NAV.Core.Localization.Loc.T("Skills") };
            foreach (Button tab in new[] { _inventoryTab, _skillsTab })
            {
                tab.AddToClassList("nav-button");
                tab.AddToClassList("window-tab");
                tabs.Add(tab);
            }

            panel.Insert(_title != null ? panel.IndexOf(_title) + 1 : 0, tabs);

            var skillsContent = new VisualElement();
            panel.Add(skillsContent);
            _skillsPanel = new SkillsPanel(skillsContent, _tooltip, () => _playerInventory.GetComponent<NAV.Gameplay.Skills.PlayerSkills>());
            _skillsPanel.PendingChanged += RefreshSkillsTabLabel;
            SelectTab(false);
        }

        private bool ContainerOpen => _containerPanel != null && _containerPanel.IsOpen;

        private void SelectTab(bool skills)
        {
            if (_skillsPanel == null)
            {
                return;
            }

            _skillsTabActive = skills && !ContainerOpen;
            foreach (VisualElement element in _inventoryContent)
            {
                element.style.display = _skillsTabActive ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (_skillsTabActive)
            {
                CancelDrag();
                _tooltip?.Hide();
                _skillsPanel.Show();
            }
            else
            {
                _skillsPanel.Hide();
            }

            if (_title != null)
            {
                _title.text = NAV.Core.Localization.Loc.T(_skillsTabActive ? "Skills" : "Inventory");
            }

            _inventoryTab.EnableInClassList("window-tab--active", !_skillsTabActive);
            _skillsTab.EnableInClassList("window-tab--active", _skillsTabActive);
            RefreshSkillsTabLabel();
        }

        private void RefreshSkillsTabLabel()
        {
            if (_skillsTab == null)
            {
                return;
            }

            int pending = _skillsPanel.PendingChoices;
            _skillsTab.text = NAV.Core.Localization.Loc.T("Skills") + (pending > 0 ? " (!)" : string.Empty);
            _skillsTab.SetEnabled(!ContainerOpen);
        }

        private void HandleToggleSkillsPerformed()
        {
            if (_skillsPanel == null)
            {
                return;
            }

            if (_visible && _skillsTabActive)
            {
                SetVisible(false);
                return;
            }

            if (!_visible)
            {
                if (_building != null && _building.IsBuildModeActive)
                {
                    return;
                }

                SetVisible(true);
            }

            SelectTab(true);
        }

        private void Update()
        {
            // XP bars live while the tab is shown; the (!) mark follows skill events; the tab
            // greys out while a chest is open beside the window.
            _skillsPanel?.Tick();
            if (_visible && _skillsTab != null && _skillsTab.enabledSelf == ContainerOpen)
            {
                if (ContainerOpen && _skillsTabActive)
                {
                    SelectTab(false);
                }

                RefreshSkillsTabLabel();
            }
        }

        private void SetVisible(bool visible)
        {
            _visible = visible;
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            _inputHandler.SetMenuOpen(visible);

            if (visible)
            {
                RefreshSlots();
            }
            else
            {
                CancelDrag();
                _tooltip?.Hide();
            }

            VisibilityChanged?.Invoke(visible);
        }

        private void BuildSlots()
        {
            _slotContainer.Clear();
            _slotElements.Clear();

            int capacity = _playerInventory.Inventory.Capacity;
            for (int i = 0; i < capacity; i++)
            {
                var slot = new VisualElement { userData = i };
                slot.AddToClassList("inventory-slot");
                slot.AddToClassList("nav-slot");

                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("inventory-slot__icon");
                icon.AddToClassList("nav-slot__icon");
                slot.Add(icon);

                var quantity = new Label { pickingMode = PickingMode.Ignore };
                quantity.AddToClassList("inventory-slot__quantity");
                quantity.AddToClassList("nav-slot__quantity");
                slot.Add(quantity);

                slot.RegisterCallback<PointerDownEvent>(OnSlotPointerDown);
                slot.RegisterCallback<PointerEnterEvent>(OnSlotPointerEnter);
                slot.RegisterCallback<PointerLeaveEvent>(_ => _tooltip.Hide());

                _slotContainer.Add(slot);
                _slotElements.Add(slot);
            }
        }

        private void RefreshSlots()
        {
            IReadOnlyList<ItemStack> slots = _playerInventory.Inventory.Slots;
            for (int i = 0; i < _slotElements.Count && i < slots.Count; i++)
            {
                VisualElement slotElement = _slotElements[i];
                slotElement.EnableInClassList("nav-slot--selected", _playerEquipment != null && _playerEquipment.IsSlotEquipped(i));
                VisualElement icon = slotElement.Q<VisualElement>(className: "inventory-slot__icon");
                Label quantity = slotElement.Q<Label>(className: "inventory-slot__quantity");

                ItemStack stack = slots[i];
                slotElement.EnableInClassList("nav-slot--empty", stack.IsEmpty);
                if (stack.IsEmpty)
                {
                    icon.style.backgroundImage = new StyleBackground();
                    quantity.text = string.Empty;
                }
                else
                {
                    icon.style.backgroundImage = new StyleBackground(stack.Definition.Icon);
                    quantity.text = stack.Quantity > 1 ? stack.Quantity.ToString() : string.Empty;
                }
            }

            RefreshWeightLabel();
        }

        private void RefreshWeightLabel()
        {
            Inventory inventory = _playerInventory.Inventory;
            bool hasLimit = inventory.MaxWeight > 0f;

            _weightLabel.text = hasLimit
                ? NAV.Core.Localization.Loc.F("{0:0.#} / {1:0} kg", inventory.TotalWeight, inventory.MaxWeight)
                : NAV.Core.Localization.Loc.F("{0:0.#} kg", inventory.TotalWeight);
            if (_playerEquipment != null && _playerEquipment.TotalArmor > 0f)
            {
                _weightLabel.text += "  ·  " + NAV.Core.Localization.Loc.F("Armour {0:0.#}", _playerEquipment.TotalArmor);
            }

            _weightLabel.EnableInClassList("inventory-weight--overloaded", inventory.IsOverloaded);
            if (_weightFill != null)
            {
                float fraction = hasLimit ? Mathf.Clamp01(inventory.TotalWeight / inventory.MaxWeight) : 0f;
                _weightFill.style.width = Length.Percent(fraction * 100f);
                _weightFill.EnableInClassList("nav-bar-small__fill--over", inventory.IsOverloaded);
            }
        }

        private void OnSlotPointerEnter(PointerEnterEvent evt)
        {
            if (_dragSourceIndex >= 0 || evt.currentTarget is not VisualElement slot)
            {
                return;
            }

            int index = (int)slot.userData;
            IReadOnlyList<ItemStack> slots = _playerInventory.Inventory.Slots;
            ItemDefinition item = index < slots.Count && !slots[index].IsEmpty ? slots[index].Definition : null;
            if (item == null)
            {
                _tooltip.Hide();
                return;
            }

            _tooltip.Show(item, slot, ItemTooltip.UseHint(item));
        }

        // --- Drag and drop (LMB): move/swap within the grid, or drop outside the panel to
        // throw the item into the world via PlayerInventory.DropItem. ---

        private void OnSlotPointerDown(PointerDownEvent evt)
        {
            if (evt.currentTarget is not VisualElement slot)
            {
                return;
            }

            // RMB: use the item - eat food (PlayerFood decides whether it's allowed) or
            // equip/unequip a tool/weapon (PlayerEquipment). Slots refresh off the Changed events.
            if (evt.button == 1)
            {
                if (_dragSourceIndex < 0)
                {
                    UseSlot((int)slot.userData);
                }

                evt.StopPropagation();
                return;
            }

            if (evt.button != 0)
            {
                return;
            }

            int index = (int)slot.userData;
            IReadOnlyList<ItemStack> slots = _playerInventory.Inventory.Slots;
            if (index < 0 || index >= slots.Count || slots[index].IsEmpty)
            {
                return;
            }

            _dragSourceIndex = index;
            _tooltip.Hide();
            slot.CapturePointer(evt.pointerId);
            slot.RegisterCallback<PointerMoveEvent>(OnSlotPointerMove);
            slot.RegisterCallback<PointerUpEvent>(OnSlotPointerUp);

            _dragGhost = new VisualElement { pickingMode = PickingMode.Ignore };
            _dragGhost.AddToClassList("inventory-drag-ghost");
            _dragGhost.style.backgroundImage = new StyleBackground(slots[index].Definition.Icon);
            _document.rootVisualElement.Add(_dragGhost);
            PositionGhost(evt.position);

            evt.StopPropagation();
        }

        private void OnSlotPointerMove(PointerMoveEvent evt)
        {
            PositionGhost(evt.position);
        }

        private void OnSlotPointerUp(PointerUpEvent evt)
        {
            if (evt.currentTarget is VisualElement slot)
            {
                slot.ReleasePointer(evt.pointerId);
                slot.UnregisterCallback<PointerMoveEvent>(OnSlotPointerMove);
                slot.UnregisterCallback<PointerUpEvent>(OnSlotPointerUp);
            }

            int sourceIndex = _dragSourceIndex;
            _dragSourceIndex = -1;

            if (_dragGhost != null)
            {
                _dragGhost.RemoveFromHierarchy();
                _dragGhost = null;
            }

            if (sourceIndex < 0)
            {
                return;
            }

            VisualElement picked = _document.rootVisualElement.panel.Pick(evt.position);
            VisualElement targetSlot = FindSlotAncestor(picked);

            if (targetSlot != null)
            {
                int targetIndex = (int)targetSlot.userData;
                if (targetIndex != sourceIndex)
                {
                    _playerInventory.Inventory.MoveSlot(sourceIndex, targetIndex);
                }
            }
            else if (_containerPanel != null && _containerPanel.TryReceiveFromPlayer(picked, sourceIndex))
            {
                // Released over the open container panel - it stored the stack in a chest, or
                // ignored it for a take-only container (gravestone). Never thrown into the world.
            }
            else if (!_root.worldBound.Contains(evt.position))
            {
                // Released outside the whole panel (over the game world) - throw the stack.
                IReadOnlyList<ItemStack> slots = _playerInventory.Inventory.Slots;
                if (sourceIndex < slots.Count && !slots[sourceIndex].IsEmpty)
                {
                    _playerInventory.DropItem(sourceIndex, slots[sourceIndex].Quantity);
                }
            }
            // Else: released inside the panel but not on a slot (title/padding) - cancel.
        }

        private void UseSlot(int index)
        {
            IReadOnlyList<ItemStack> slots = _playerInventory.Inventory.Slots;
            if (index < 0 || index >= slots.Count || slots[index].IsEmpty)
            {
                return;
            }

            ItemDefinition item = slots[index].Definition;
            if (item.IsEdible && _playerFood != null)
            {
                _playerFood.TryEatFromSlot(index);
            }
            else if (item.IsHealing)
            {
                PlayerHealth health = _playerInventory.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    health.TryUseHealing(_playerInventory.Inventory, index);
                }
            }
            else if (item.IsAntidote)
            {
                // The antidote works on the player's poison (same object as the inventory).
                PlayerPoison poison = _playerInventory.GetComponent<PlayerPoison>();
                if (poison != null)
                {
                    poison.TryDrinkAntidote(_playerInventory.Inventory, index);
                }
            }
            else if ((item.IsEquippable || item.IsArmor) && _playerEquipment != null)
            {
                _playerEquipment.ToggleFromSlot(index);
            }
        }

        private void CancelDrag()
        {
            _dragSourceIndex = -1;
            if (_dragGhost != null)
            {
                _dragGhost.RemoveFromHierarchy();
                _dragGhost = null;
            }
        }

        private static VisualElement FindSlotAncestor(VisualElement element)
        {
            while (element != null)
            {
                if (element.ClassListContains("inventory-slot"))
                {
                    return element;
                }

                element = element.parent;
            }

            return null;
        }

        private void PositionGhost(Vector2 position)
        {
            if (_dragGhost == null)
            {
                return;
            }

            _dragGhost.style.left = position.x - DragGhostHalfSize;
            _dragGhost.style.top = position.y - DragGhostHalfSize;
        }
    }
}
