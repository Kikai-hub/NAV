using System;
using System.Collections.Generic;
using NAV.Core.Localization;
using NAV.Core.Save;
using NAV.Gameplay.AI;
using NAV.Gameplay.Building;
using NAV.Gameplay.Encounters;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;
using NAV.Story;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;
using NAV.World.Trees;
using UnityEngine;

namespace NAV.Gameplay.Story
{
    /// <summary>
    /// The world's story (VILLAGE_PLAN V5) in the scene: owns the flags and the quest log (NAV.Story,
    /// plain C#) and is their IStoryWorld - the player's inventory, the village, the clock and the
    /// seasons. Turns game events into quest events (a creature died, a piece was built, a sapling
    /// planted, the inventory changed, a resident was talked to) and raises Message lines for the
    /// HUD ("New quest: ...", "... - done, go back to ...", "Quest completed: ..."). Saved by
    /// SaveManager (SaveGameData.Flags / Quests). One per world scene; NAV > Story > Set Up Story adds it.
    /// </summary>
    public class StoryState : MonoBehaviour, IStoryWorld
    {
        [SerializeField] private QuestDatabase _quests;
        [SerializeField] private ItemDatabase _items;
        [SerializeField] private PlayerInventory _playerInventory;
        [Tooltip("Optional - found in the scene when empty.")]
        [SerializeField] private PlayerBuilding _building;
        [Tooltip("Optional - found in the scene when empty.")]
        [SerializeField] private WorldClock _clock;

        private Inventory.Inventory _watchedInventory;
        private TreeGrowthSystem _trees;
        private bool _inventoryDirty;
        private float _nextTreeSearch;

        public static StoryState Instance { get; private set; }

        public WorldFlags Flags { get; private set; }
        public QuestLog Quests { get; private set; }
        public StoryContext Context { get; private set; }
        public QuestDatabase Database => _quests;

        /// <summary>A line for the HUD, already translated.</summary>
        public event Action<string> Message;

        private void Awake()
        {
            if (_quests == null || _items == null || _playerInventory == null)
            {
                Debug.LogError($"{nameof(StoryState)} on '{name}' is missing a required reference (quests, items, player inventory).", this);
                enabled = false;
                return;
            }

            if (Instance != null && Instance != this)
            {
                Debug.LogError($"{nameof(StoryState)}: a second one on '{name}' - only one per scene.", this);
            }

            Instance = this;
            Flags = new WorldFlags();
            Quests = new QuestLog(_quests);
            Context = new StoryContext(Flags, Quests, this);
            Quests.StateChanged += HandleQuestStateChanged;

            if (_building == null)
            {
                _building = FindAnyObjectByType<PlayerBuilding>();
            }

            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }
        }

        private void OnEnable()
        {
            Creature.AnyDied += HandleCreatureDied;
            if (_building != null)
            {
                _building.PieceBuilt += HandlePieceBuilt;
            }
        }

        private void OnDisable()
        {
            Creature.AnyDied -= HandleCreatureDied;
            if (_building != null)
            {
                _building.PieceBuilt -= HandlePieceBuilt;
            }

            if (_trees != null)
            {
                _trees.Planted -= HandlePlanted;
                _trees = null;
            }

            WatchInventory(null);
            if (_watchedRegistry != null)
            {
                _watchedRegistry.Message -= Relay;
                _watchedRegistry = null;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // The inventory and the tree system may be created after this wakes.
            WatchInventory(_playerInventory.Inventory);
            if (_trees == null && Time.unscaledTime >= _nextTreeSearch)
            {
                _nextTreeSearch = Time.unscaledTime + 2f;
                if (!TreeGrowthSystemFound(out TreeGrowthSystem trees))
                {
                    return;
                }

                _trees = trees;
                _trees.Planted += HandlePlanted;
            }
        }

        private EncounterRegistry _watchedRegistry;

        // The meetings' lines ("X has come to the village") go out with the story's.
        private void WatchRegistry()
        {
            EncounterRegistry registry = EncounterRegistry.Instance;
            if (registry == _watchedRegistry)
            {
                return;
            }

            if (_watchedRegistry != null)
            {
                _watchedRegistry.Message -= Relay;
            }

            _watchedRegistry = registry;
            if (_watchedRegistry != null)
            {
                _watchedRegistry.Message += Relay;
            }
        }

        private void Relay(string line) => Message?.Invoke(line);

        private void LateUpdate()
        {
            WatchRegistry();
            if (_inventoryDirty)
            {
                _inventoryDirty = false;
                Quests.Refresh(Context);
            }
        }

        private static bool TreeGrowthSystemFound(out TreeGrowthSystem trees)
        {
            trees = FindAnyObjectByType<TreeGrowthSystem>();
            return trees != null;
        }

        private void WatchInventory(Inventory.Inventory inventory)
        {
            if (inventory == _watchedInventory)
            {
                return;
            }

            if (_watchedInventory != null)
            {
                _watchedInventory.Changed -= HandleInventoryChanged;
            }

            _watchedInventory = inventory;
            if (_watchedInventory != null)
            {
                _watchedInventory.Changed += HandleInventoryChanged;
                _inventoryDirty = true;
            }
        }

        // ---- game events -> quest events ----

        private void HandleInventoryChanged() => _inventoryDirty = true;

        private void HandleCreatureDied(Creature creature)
        {
            // A village hunter's kill (VILLAGE_PLAN V8) is not the player's.
            if (creature != null && creature.Definition != null && creature.KilledBy is not NAV.Gameplay.Npc.Jobs.INpcJob and not Creature)
            {
                Quests.Handle(new QuestEvent(QuestEventType.Killed, creature.Definition.name), Context);
            }
        }

        private void HandlePieceBuilt(BuildingPiece piece)
        {
            if (piece != null && piece.Definition != null)
            {
                Quests.Handle(new QuestEvent(QuestEventType.Built, piece.Definition.Id), Context);
            }
        }

        private void HandlePlanted(TreeSpeciesDefinition species, Vector3 position)
        {
            Quests.Handle(new QuestEvent(QuestEventType.Planted, species != null ? species.Id : null), Context);
        }

        /// <summary>The player spoke with an NPC (its definition id) - Talk objectives count it.</summary>
        public void ReportTalked(string npcId)
        {
            if (!string.IsNullOrEmpty(npcId))
            {
                Quests.Handle(new QuestEvent(QuestEventType.Talked, npcId), Context);
            }
        }

        private void HandleQuestStateChanged(QuestEntry entry, QuestState old)
        {
            string title = Loc.T(entry.Definition.Title);
            switch (entry.State)
            {
                case QuestState.Active when old == QuestState.NotStarted:
                    Message?.Invoke(Loc.F("New quest: {0}", title));
                    break;
                case QuestState.ReadyToTurnIn:
                    Message?.Invoke(Loc.F("{0} - done. Return to the one who asked.", title));
                    break;
                case QuestState.Completed:
                    Message?.Invoke(Loc.F("Quest completed: {0}", title));
                    break;
                case QuestState.Failed:
                    Message?.Invoke(Loc.F("Quest failed: {0}", title));
                    break;
            }
        }

        // ---- offers (the ! / ? over a giver's head) ----

        /// <summary>A quest this NPC offers now, or null.</summary>
        public QuestDefinition OfferedBy(string npcId)
        {
            if (string.IsNullOrEmpty(npcId) || Quests == null)
            {
                return null;
            }

            foreach (QuestDefinition quest in _quests.Quests)
            {
                if (quest != null && quest.GiverNpcId == npcId && Quests.IsOffered(quest, Context))
                {
                    return quest;
                }
            }

            return null;
        }

        /// <summary>A quest ready to be handed in to this NPC.</summary>
        public bool AwaitsTurnIn(string npcId)
        {
            if (string.IsNullOrEmpty(npcId) || Quests == null)
            {
                return false;
            }

            foreach (QuestEntry entry in Quests.Entries)
            {
                if (entry.State == QuestState.ReadyToTurnIn && entry.Definition.GiverNpcId == npcId)
                {
                    return true;
                }
            }

            return false;
        }

        // ---- IStoryWorld ----

        public int CountItem(string itemId)
        {
            ItemDefinition item = Item(itemId);
            return item != null && _playerInventory.Inventory != null ? _playerInventory.Inventory.GetTotalQuantity(item) : 0;
        }

        public int GiveItem(string itemId, int amount)
        {
            ItemDefinition item = Item(itemId);
            if (item == null || amount <= 0 || _playerInventory.Inventory == null)
            {
                return 0;
            }

            int left = _playerInventory.Inventory.AddItem(item, amount);
            if (left > 0)
            {
                // Full pockets: the rest lands at the player's feet.
                Transform player = _playerInventory.transform;
                ItemPickup.SpawnInWorld(item, left, player.position + player.forward * 0.8f + Vector3.up * 0.5f, Quaternion.identity, Vector3.zero);
            }

            return amount;
        }

        public int TakeItem(string itemId, int amount)
        {
            ItemDefinition item = Item(itemId);
            return item != null && amount > 0 && _playerInventory.Inventory != null ? _playerInventory.Inventory.RemoveItem(item, amount) : 0;
        }

        public int VillageLevel => Settlement.Instance != null && Settlement.Instance.IsFounded ? Settlement.Instance.Level : -1;

        public float Hour => _clock != null ? _clock.Hour : 12f;

        public int Season => SeasonSystem.Instance != null ? (int)SeasonSystem.Instance.CurrentSeason : 0;

        // Trades come with VILLAGE_PLAN V8.
        public bool HasProfession(string professionId) => false;

        /// <summary>Set by the dialogue window for the one being talked to (StoryConditionType.SpeakerFemale).</summary>
        public bool SpeakerFemale { get; set; }

        /// <summary>Set by the dialogue window: the one being talked to lives in the village.</summary>
        public bool SpeakerIsResident { get; set; }

        public bool VillageHasRoom => EncounterRegistry.Instance != null && EncounterRegistry.Instance.VillageHasRoom;

        public EncounterStage EncounterStageOf(string npcId) =>
            EncounterRegistry.Instance != null ? EncounterRegistry.Instance.StageOfNpc(npcId) : EncounterStage.Waiting;

        public void InviteNpc(string npcId)
        {
            if (EncounterRegistry.Instance == null)
            {
                Debug.LogError($"[Story] Invite '{npcId}': no EncounterRegistry in the scene.", this);
                return;
            }

            if (EncounterRegistry.Instance.Invite(npcId))
            {
                NpcDefinition npc = NpcManager.Instance != null ? NpcManager.Instance.DefinitionById(npcId) : null;
                Message?.Invoke(Loc.F("{0} is on the way to your village.", npc != null ? npc.DisplayName : npcId));
            }
        }

        /// <summary>A dialogue asked for a trade's panel (the carpenter's "build a house", V7) - the UI opens it.</summary>
        public static event Action<string> ProfessionPanelRequested;

        public void OpenProfessionPanel(string professionId)
        {
            if (ProfessionPanelRequested == null)
            {
                Debug.LogWarning($"[Story] Profession panel '{professionId}' - no panel in this scene.", this);
                return;
            }

            ProfessionPanelRequested.Invoke(professionId);
        }

        private ItemDefinition Item(string itemId)
        {
            ItemDefinition item = _items.Get(itemId);
            if (item == null && !string.IsNullOrEmpty(itemId))
            {
                Debug.LogError($"[Story] No item '{itemId}' in the item database.", this);
            }

            return item;
        }

        // ---- save ----

        public List<FlagSaveData> SaveFlags() => Flags != null ? Flags.Save() : new List<FlagSaveData>();

        public List<QuestSaveData> SaveQuests() => Quests != null ? Quests.Save() : new List<QuestSaveData>();

        /// <summary>A loaded world's story (nulls = a new world).</summary>
        public void Restore(List<FlagSaveData> flags, List<QuestSaveData> quests)
        {
            if (Flags == null)
            {
                return;
            }

            Flags.Restore(flags);
            Quests.Restore(quests);
            _inventoryDirty = true;
        }
    }
}
