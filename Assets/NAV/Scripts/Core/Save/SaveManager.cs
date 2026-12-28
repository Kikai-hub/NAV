using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NAV.Core.Characters;
using NAV.Gameplay.Building;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Survival;
using NAV.World.Encounters;
using NAV.World.Generation;
using NAV.World.TimeOfDay;
using NAV.World.Weather;

namespace NAV.Core.Save
{
    /// <summary>
    /// The gameplay scene's save/load bootstrapper. Lives under Core/Save but reaches into
    /// World (WorldGenerator) and Gameplay (player state, placed buildings) - ARCHITECTURE_v0.1.md
    /// lists "service/bootstrap" as a Core responsibility, and this is that integration point (see
    /// SceneLoader for the project's first, narrower example of the same idea), not scattered
    /// Core/Gameplay coupling elsewhere.
    ///
    /// On Start: if SaveSystem.PendingLoadSaveId was set before this scene loaded (by
    /// MainMenuUIController's Load list), loads that save and regenerates the world from its
    /// stored seed; otherwise starts a brand new game with a fresh random seed. Either way, this
    /// is the only thing that calls WorldGenerator.Generate() in the real play flow -
    /// WorldGenerator's own Generate-On-Start must be off (see UNITY_SETUP_NEXT_STEPS.md's Save
    /// step) so a second, wrongly-seeded generation doesn't immediately overwrite this one.
    ///
    /// Increment 1 scope (developer's explicit choice, see PROJECT_STATE.md): world seed + player
    /// (position/rotation/health/inventory) + placed buildings. NOT saved: which resource nodes
    /// were already gathered/depleted - regenerating from seed respawns every resource fresh on
    /// every load, a known, deliberate limitation.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        [SerializeField] private WorldGenerator _worldGenerator;
        [SerializeField] private PlayerMotor _playerMotor;
        [SerializeField] private PlayerHealth _playerHealth;
        [Tooltip("Optional - when assigned, respawning after death returns the player to the world's generated spawn point.")]
        [SerializeField] private PlayerDeath _playerDeath;
        [SerializeField] private PlayerInventory _playerInventory;
        [Tooltip("Optional - when assigned, active food and its remaining time are saved/restored.")]
        [SerializeField] private PlayerFood _playerFood;
        [Tooltip("Optional - when assigned, the held (main hand) item is saved/restored.")]
        [SerializeField] private PlayerEquipment _playerEquipment;
        [Tooltip("Optional - when assigned, recipe discovery (items had, station levels reached) is saved/restored.")]
        [SerializeField] private NAV.Gameplay.Crafting.PlayerCrafting _playerCrafting;
        [Tooltip("Optional - when assigned, the in-game day and time of day are saved/restored.")]
        [SerializeField] private WorldClock _worldClock;
        [Tooltip("Optional - when assigned, the current weather and its remaining time are saved/restored.")]
        [SerializeField] private WeatherSystem _weatherSystem;
        [Tooltip("Optional - when assigned, the forest's wrath and the Leshy's kills are saved/restored.")]
        [SerializeField] private ForestWrath _forestWrath;
        [Tooltip("Optional - when assigned, the explored map is saved/restored.")]
        [SerializeField] private NAV.Presentation.Map.MapExploration _map;
        [SerializeField] private ItemDatabase _itemDatabase;
        [SerializeField] private BuildingPieceDatabase _buildingPieceDatabase;
        [Tooltip("Optional - the player's village (found in the scene when empty).")]
        [SerializeField] private NAV.Gameplay.Settlements.Settlement _settlement;
        [Tooltip("Optional - planted trees (found in the scene when empty).")]
        [SerializeField] private NAV.World.Trees.TreeGrowthSystem _treeGrowth;
        [Tooltip("Optional - village residents (found in the scene when empty).")]
        [SerializeField] private NAV.Gameplay.Npc.NpcManager _npcs;
        [Tooltip("Optional - the world's story flags and quests (found in the scene when empty).")]
        [SerializeField] private NAV.Gameplay.Story.StoryState _story;
        [Tooltip("Optional - the meetings in the world (found in the scene when empty).")]
        [SerializeField] private NAV.Gameplay.Encounters.EncounterRegistry _encounters;
        private NAV.World.Plants.PlantRegrowth _regrowth;
        [Tooltip("Optional - the carpenter's building sites (found in the scene when empty).")]
        [SerializeField] private NAV.Gameplay.Settlements.Housing.ConstructionSystem _construction;
        [Tooltip("How often this world autosaves into its own save slot (overwriting the previous autosave, never creating a second file).")]
        [SerializeField] private float _autosaveIntervalSeconds = 180f;

        private void Awake()
        {
            if (_worldGenerator == null || _playerMotor == null || _playerHealth == null
                || _playerInventory == null || _itemDatabase == null || _buildingPieceDatabase == null)
            {
                Debug.LogError($"{nameof(SaveManager)} on '{name}' is missing a required reference.", this);
                enabled = false;
            }

            if (_settlement == null)
            {
                _settlement = FindAnyObjectByType<NAV.Gameplay.Settlements.Settlement>();
            }

            if (_treeGrowth == null)
            {
                _treeGrowth = FindAnyObjectByType<NAV.World.Trees.TreeGrowthSystem>();
            }

            if (_npcs == null)
            {
                _npcs = FindAnyObjectByType<NAV.Gameplay.Npc.NpcManager>();
            }

            if (_story == null)
            {
                _story = FindAnyObjectByType<NAV.Gameplay.Story.StoryState>();
            }

            if (_encounters == null)
            {
                _encounters = FindAnyObjectByType<NAV.Gameplay.Encounters.EncounterRegistry>();
            }

            if (_regrowth == null)
            {
                _regrowth = FindAnyObjectByType<NAV.World.Plants.PlantRegrowth>();
            }

            if (_construction == null)
            {
                _construction = FindAnyObjectByType<NAV.Gameplay.Settlements.Housing.ConstructionSystem>();
            }
        }

        // The character playing this world (picked at the menu campfire, 2026-11-17): their things,
        // food, health and recipes are theirs and travel between worlds - saved to their own file in
        // Characters/. Null when this scene was started directly (editor tests): the world then
        // keeps the player's things itself in SaveGameData.Player, as before profiles.
        private CharacterProfile _character;

        // Where every character that has been here last stood (kept for the others while one plays).
        private List<CharacterPlaceSaveData> _characterPlaces = new();

        // The world's last character, kept as it was while no character plays (editor tests).
        private string _worldCharacterId;

        // Every character's story in this world (quests, flags) - the playing one's is live in
        // StoryState, the others' are kept as loaded. The world-level story (no character) likewise.
        private List<CharacterStorySaveData> _characterStories = new();
        private List<NAV.Story.FlagSaveData> _worldFlags = new();
        private List<NAV.Story.QuestSaveData> _worldQuests = new();

        // A world from before profiles whose things could not be moved into an Old Belongings
        // stone (no gravestone prefab) - written back into Player so nothing is lost.
        private PlayerSaveData _unmovedOldPlayer;

        // Every character's bed in this world (their respawn point, PlayerSleep) - kept for the
        // others while one plays, the current one's refreshed on save.
        private List<BedBindingSaveData> _beds = new();
        private PlayerSleep _playerSleep;

        private string BedOwnerId => _character != null ? _character.Id : string.Empty;

        private void Start()
        {
            _character = CharacterProfileStore.Current;
            _playerSleep = _playerMotor.GetComponent<PlayerSleep>();
            string pendingId = SaveSystem.PendingLoadSaveId;
            SaveSystem.PendingLoadSaveId = null;

            if (!string.IsNullOrEmpty(pendingId))
            {
                LoadFrom(pendingId);
            }
            else
            {
                StartNewGame();
            }

            _sessionReady = true;
            if (_playerSleep != null)
            {
                // Valheim-style: waking up in the morning saves the game.
                _playerSleep.Slept += Autosave;
            }

            StartCoroutine(AutosaveLoop());
        }

        private void OnDestroy()
        {
            if (_playerSleep != null)
            {
                _playerSleep.Slept -= Autosave;
            }
        }

        private void ApplyBeds(List<BedBindingSaveData> beds)
        {
            _beds = beds ?? new List<BedBindingSaveData>();
            if (_playerSleep == null)
            {
                return;
            }

            BedBindingSaveData mine = _beds.Find(b => b.CharacterId == BedOwnerId);
            _playerSleep.RestoreBed(mine != null, mine != null ? mine.Position : Vector3.zero);
        }

        private List<BedBindingSaveData> BuildBedsData()
        {
            if (_playerSleep != null)
            {
                _beds.RemoveAll(b => b.CharacterId == BedOwnerId);
                if (_playerSleep.HasBed)
                {
                    _beds.Add(new BedBindingSaveData { CharacterId = BedOwnerId, Position = _playerSleep.BedPosition });
                }
            }

            return _beds;
        }

        // Set once Start has loaded the save (or made the new world). Before that the scene holds
        // the default player, empty inventory and no buildings - quitting during the loading
        // screen used to autosave exactly that over the player's real save (found 2026-11-13).
        private bool _sessionReady;

        private void OnApplicationQuit()
        {
            Autosave();
        }

        /// <summary>Reads the name/seed MainMenuUIController's Create World screen set before
        /// this scene loaded. An empty name means that screen wasn't used (e.g. testing this
        /// scene directly without going through Main Menu) - falls back to a fully random seed
        /// and a default name, same safety net WorldGenerator's own Generate-On-Start provides
        /// for standalone testing.</summary>
        private void StartNewGame()
        {
            NAV.Gameplay.Tutorial.TutorialProgress.Restore(null); // a new world starts the hints again
            _characterStories = new List<CharacterStorySaveData>();
            _worldFlags = new List<NAV.Story.FlagSaveData>();
            _worldQuests = new List<NAV.Story.QuestSaveData>();
            if (_story != null)
            {
                _story.Restore(null, null); // a new world: no flags, no quests
            }

            if (_encounters != null)
            {
                _encounters.Restore(null);
            }

            if (_construction != null)
            {
                _construction.Restore(null);
            }
            string name = SaveSystem.PendingNewGameName;
            SaveSystem.PendingNewGameName = null;

            int seed = string.IsNullOrEmpty(name) ? new System.Random().Next() : SaveSystem.PendingNewGameSeed;
            if (string.IsNullOrEmpty(name))
            {
                name = "New World";
            }

            _worldGenerator.Generate(seed);

            if (_worldGenerator.HasSpawnPoint)
            {
                _playerMotor.PlaceAt(_worldGenerator.SpawnPoint, _playerMotor.transform.rotation);
            }

            ApplyRespawnPoint();
            ApplyBeds(null);
            if (_settlement != null)
            {
                _settlement.Restore(null);
            }

            if (_treeGrowth != null)
            {
                _treeGrowth.Restore(null, 1);
            }

            if (_npcs != null)
            {
                _npcs.Restore(null, 1);
            }

            if (_character != null)
            {
                ApplyState(_character.State);
            }

            SaveSystem.CurrentSaveId = Guid.NewGuid().ToString();
            SaveSystem.CurrentSeed = seed;
            SaveSystem.CurrentWorldName = name;

            Debug.Log($"{nameof(SaveManager)}: started a new game '{name}' (seed {seed}, save id {SaveSystem.CurrentSaveId}).", this);
        }

        private void LoadFrom(string saveId)
        {
            SaveGameData data = SaveSystem.Load(saveId);
            if (data == null)
            {
                Debug.LogError($"{nameof(SaveManager)}: could not load save '{saveId}' - starting a new game instead.", this);
                StartNewGame();
                return;
            }

            // Depleted ids are spawn indices of the generation they were recorded in - with a
            // different generation they'd point at other trees/rocks, so they're dropped and every
            // resource comes back instead.
            bool outdatedWorld = SaveSystem.IsWorldGenerationOutdated(data);
            if (outdatedWorld)
            {
                Debug.LogWarning($"{nameof(SaveManager)}: save '{data.WorldName}' was made with world generation v{data.WorldGenerationVersion}, current is v{SaveSystem.WorldGenerationVersion} - terrain may differ, gathered resources are reset.", this);
            }

            _worldGenerator.Generate(data.WorldSeed, !outdatedWorld && data.DepletedResourceIds != null ? new HashSet<int>(data.DepletedResourceIds) : null, prime: false);
            ApplyRespawnPoint();

            if (_worldClock != null && data.Day > 0)
            {
                _worldClock.SetTime(data.Day, data.Hour);
            }

            if (_weatherSystem != null && !string.IsNullOrEmpty(data.WeatherId))
            {
                _weatherSystem.Restore(data.WeatherId, data.WeatherRemainingSeconds);
            }

            data.Player ??= new PlayerSaveData();
            _characterPlaces = data.CharacterPlaces ?? new List<CharacterPlaceSaveData>();
            _worldCharacterId = data.CharacterId;
            ResolveStartPose(data, out Vector3 playerPosition, out Quaternion playerRotation);
            if (outdatedWorld)
            {
                playerPosition = _worldGenerator.LiftAboveGround(playerPosition);
            }

            _playerMotor.PlaceAt(playerPosition, playerRotation);
            _worldGenerator.PrimeAround(playerPosition);
            ApplyBuildings(data.Buildings);
            // The local NavMesh was built with the world, before the loaded buildings stood - without a
            // rebuild creatures and residents walked through loaded houses and missed their doors (V4).
            if (data.Buildings != null && data.Buildings.Count > 0)
            {
                _worldGenerator.RequestNavMeshRebuild();
            }

            ApplyBeds(data.Beds);
            if (_settlement != null)
            {
                // After the buildings: the chief's seat is one of them.
                _settlement.Restore(data.Settlement);
            }

            if (_treeGrowth != null)
            {
                // After the clock: a tree's stage comes from the time since it was planted.
                _treeGrowth.Restore(data.PlantedTrees, data.NextPlantedTreeId);
            }

            if (_npcs != null)
            {
                // After the buildings: a resident's home is found by its bed.
                _npcs.Restore(data.Residents, data.NextNpcId);
            }

            if (_construction != null)
            {
                // After the buildings: the pieces built so far are among them, the rest stand as ghosts again.
                _construction.Restore(data.Constructions);
            }

            ApplyGravestones(data.Gravestones);
            if (_character == null)
            {
                ApplyState(ToState(data.Player));
            }
            else
            {
                MoveOldBelongingsOut(data.Player);
                ApplyState(_character.State);
            }

            ApplyDroppedItems(data.DroppedItems);
            NAV.Gameplay.Tutorial.TutorialProgress.Restore(data.CompletedHints);
            if (_encounters != null)
            {
                _encounters.Restore(data.Encounters);
            }

            if (_regrowth != null)
            {
                // A regenerated world (new generation version) has its herbs back anyway - nothing waits.
                _regrowth.Restore(SaveSystem.IsWorldGenerationOutdated(data) ? null : data.RegrowingPlants);
            }

            _characterStories = data.CharacterStories ?? new List<CharacterStorySaveData>();
            _worldFlags = data.Flags ?? new List<NAV.Story.FlagSaveData>();
            _worldQuests = data.Quests ?? new List<NAV.Story.QuestSaveData>();
            if (_story != null)
            {
                // After the player's things: item objectives count the inventory. A character
                // new to this world starts with no story here - the residents don't know them.
                CharacterStorySaveData mine = _character != null ? _characterStories.Find(s => s.CharacterId == _character.Id) : null;
                if (_character != null)
                {
                    _story.Restore(mine?.Flags, mine?.Quests);
                }
                else
                {
                    _story.Restore(_worldFlags, _worldQuests);
                }
            }
            if (_forestWrath != null)
            {
                _forestWrath.Restore(data.ForestWrath, data.LeshyDefeats, data.LeshyCooldownSeconds);
            }

            if (_map != null)
            {
                _map.Restore(data.ExploredMap);
            }

            SaveSystem.CurrentSaveId = data.SaveId;
            SaveSystem.CurrentSeed = data.WorldSeed;
            SaveSystem.CurrentWorldName = data.WorldName;

            Debug.Log($"{nameof(SaveManager)}: loaded save '{data.WorldName}' (seed {data.WorldSeed}).", this);
        }

        /// <summary>Where the player appears in a loaded world. Without a character: where the
        /// player stood. With one: where that character last stood here; in a world from before
        /// profiles (no character has been here yet) where its player stood; otherwise - a world
        /// new to this character - at the world's spawn point.</summary>
        private void ResolveStartPose(SaveGameData data, out Vector3 position, out Quaternion rotation)
        {
            position = data.Player.Position;
            rotation = data.Player.Rotation;
            if (_character == null)
            {
                return;
            }

            CharacterPlaceSaveData place = _characterPlaces.Find(p => p.CharacterId == _character.Id);
            if (place != null)
            {
                position = place.Position;
                rotation = place.Rotation;
            }
            else if ((_characterPlaces.Count > 0 || data.Player.Position == Vector3.zero) && _worldGenerator.HasSpawnPoint)
            {
                position = _worldGenerator.SpawnPoint;
                rotation = _playerMotor.transform.rotation;
            }
        }

        /// <summary>The things the world itself kept for its player - a save from before character
        /// profiles, or one played without a character (editor tests) - go into an "Old
        /// Belongings" stone beside where that player stood, so the character entering the world
        /// neither loses them nor gets a copy. Recipes learnt there join the character's.</summary>
        private void MoveOldBelongingsOut(PlayerSaveData oldPlayer)
        {
            CharacterStateSaveData state = _character.State;
            MergeDiscovery(state, oldPlayer);
            if (oldPlayer.InventorySlots == null || oldPlayer.InventorySlots.Count == 0)
            {
                return;
            }

            Gravestone prefab = _playerDeath != null ? _playerDeath.GravestonePrefab : null;
            if (prefab == null)
            {
                Debug.LogError($"{nameof(SaveManager)}: this world holds {oldPlayer.InventorySlots.Count} stack(s) from before character profiles, but there is no PlayerDeath gravestone prefab to put them in - they stay in the world's save.", this);
                _unmovedOldPlayer = oldPlayer;
                return;
            }

            var contents = new Inventory(_playerInventory.Inventory.Capacity);
            ApplySlots(contents, oldPlayer.InventorySlots);
            if (contents.IsEmpty)
            {
                return;
            }

            Quaternion facing = oldPlayer.Rotation == default ? Quaternion.identity : oldPlayer.Rotation;
            Vector3 at = oldPlayer.Position + facing * Vector3.right * 1.3f;
            at.y = _worldGenerator.GroundHeight(at.x, at.z);
            Gravestone stone = Gravestone.Spawn(prefab, at, facing, contents);
            stone.OldBelongings = true;
            Debug.Log($"{nameof(SaveManager)}: moved {oldPlayer.InventorySlots.Count} stack(s) the world kept from before character profiles into an Old Belongings stone at {at}.", this);
        }

        private static void MergeDiscovery(CharacterStateSaveData state, PlayerSaveData oldPlayer)
        {
            if (oldPlayer.DiscoveredItemIds != null)
            {
                foreach (string id in oldPlayer.DiscoveredItemIds)
                {
                    if (!state.DiscoveredItemIds.Contains(id))
                    {
                        state.DiscoveredItemIds.Add(id);
                    }
                }
            }

            if (oldPlayer.StationLevels != null)
            {
                foreach (StationLevelSaveData station in oldPlayer.StationLevels)
                {
                    StationLevelSaveData known = state.StationLevels.Find(s => s.StationId == station.StationId);
                    if (known == null)
                    {
                        state.StationLevels.Add(new StationLevelSaveData { StationId = station.StationId, Level = station.Level });
                    }
                    else if (station.Level > known.Level)
                    {
                        known.Level = station.Level;
                    }
                }
            }
        }

        /// <summary>The world-kept player's things in the character's shape.</summary>
        private static CharacterStateSaveData ToState(PlayerSaveData player)
        {
            return new CharacterStateSaveData
            {
                HasState = true,
                CurrentHealth = player.CurrentHealth,
                InventorySlots = player.InventorySlots,
                ActiveFoods = player.ActiveFoods,
                RestedSeconds = player.RestedSeconds,
                MainHandItemId = player.MainHandItemId,
                WornArmorItemIds = player.WornArmorItemIds,
                DiscoveredItemIds = player.DiscoveredItemIds,
                StationLevels = player.StationLevels,
                Skills = player.Skills ?? new List<SkillSaveData>()
            };
        }

        // Skills live on the player's own object (PlayerSkills) - no extra reference to wire.
        private NAV.Gameplay.Skills.PlayerSkills Skills => _playerMotor != null ? _playerMotor.GetComponent<NAV.Gameplay.Skills.PlayerSkills>() : null;

        /// <summary>Puts a character's things on the player: food before health (its max-health
        /// bonus), inventory before what is held and worn (those must be in it). A character that
        /// has never been saved from a world keeps the fresh player as it is.</summary>
        private void ApplyState(CharacterStateSaveData state)
        {
            if (state == null)
            {
                return;
            }

            // Skills first: their max-health/stamina perks must be on before health is set.
            Skills?.Restore(state.Skills);

            if (state.HasState)
            {
                ApplyFoods(state.ActiveFoods);
                if (_playerMotor.TryGetComponent(out PlayerRest rest))
                {
                    rest.SetRemaining(state.RestedSeconds);
                }

                _playerHealth.SetHealth(state.CurrentHealth);
            }

            if (state.InventorySlots != null)
            {
                ApplySlots(_playerInventory.Inventory, state.InventorySlots);
            }

            if (_playerEquipment != null && !string.IsNullOrEmpty(state.MainHandItemId))
            {
                _playerEquipment.Restore(_itemDatabase.Get(state.MainHandItemId));
            }

            if (_playerEquipment != null && state.WornArmorItemIds != null)
            {
                _playerEquipment.RestoreArmor(state.WornArmorItemIds.ConvertAll(id => _itemDatabase.Get(id)));
            }

            if (_playerCrafting != null && (state.HasState || state.DiscoveredItemIds.Count > 0 || state.StationLevels.Count > 0))
            {
                var stations = new List<KeyValuePair<string, int>>();
                if (state.StationLevels != null)
                {
                    foreach (StationLevelSaveData station in state.StationLevels)
                    {
                        stations.Add(new KeyValuePair<string, int>(station.StationId, station.Level));
                    }
                }

                _playerCrafting.RestoreDiscovery(state.DiscoveredItemIds, stations);
            }
        }

        /// <summary>Restores saved slots into an inventory (the player's, or a chest's).
        /// Unknown item ids and out-of-range slots are skipped.</summary>
        private void ApplySlots(Inventory inventory, List<InventorySlotSaveData> slots)
        {
            foreach (InventorySlotSaveData slot in slots)
            {
                ItemDefinition definition = _itemDatabase.Get(slot.ItemId);
                if (definition != null && slot.SlotIndex >= 0 && slot.SlotIndex < inventory.Capacity)
                {
                    inventory.SetSlot(slot.SlotIndex, definition, slot.Quantity);
                }
            }
        }

        /// <summary>The occupied slots of an inventory as save data.</summary>
        private static List<InventorySlotSaveData> BuildSlotsData(Inventory inventory)
        {
            var result = new List<InventorySlotSaveData>();
            IReadOnlyList<ItemStack> slots = inventory.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty)
                {
                    result.Add(new InventorySlotSaveData
                    {
                        SlotIndex = i,
                        ItemId = slots[i].Definition.Id,
                        Quantity = slots[i].Quantity
                    });
                }
            }

            return result;
        }

        /// <summary>Respawn after death goes to the world's spawn point (deterministic per seed,
        /// so it's recomputed rather than saved) instead of the scene's start position.</summary>
        private void ApplyRespawnPoint()
        {
            if (_playerDeath != null && _worldGenerator.HasSpawnPoint)
            {
                _playerDeath.SetRespawnPoint(_worldGenerator.SpawnPoint, _playerMotor.transform.rotation);
            }
        }

        private void ApplyFoods(List<ActiveFoodSaveData> foods)
        {
            // Null for saves made before food existed - nothing to restore.
            if (_playerFood == null || foods == null)
            {
                return;
            }

            foreach (ActiveFoodSaveData food in foods)
            {
                _playerFood.RestoreFood(_itemDatabase.Get(food.ItemId), food.RemainingSeconds);
            }
        }

        private void ApplyBuildings(List<BuildingSaveData> buildings)
        {
            if (buildings == null)
            {
                return;
            }

            foreach (BuildingSaveData saved in buildings)
            {
                BuildingPieceDefinition definition = _buildingPieceDatabase.Get(saved.PieceId);
                if (definition == null || definition.Prefab == null)
                {
                    continue;
                }

                GameObject instance = Instantiate(definition.Prefab, saved.Position, saved.Rotation);
                BuildingPiece piece = instance.GetComponent<BuildingPiece>();
                if (piece != null)
                {
                    piece.Configure(definition);
                    piece.RestoreDamage(saved.Damage);
                }

                var storage = instance.GetComponentInChildren<IStoredContents>(true);
                if (storage != null && saved.ContainerSlots != null)
                {
                    ApplySlots(storage.Contents, saved.ContainerSlots);
                }

                var spit = instance.GetComponentInChildren<CookingStation>(true);
                if (spit != null && !string.IsNullOrEmpty(saved.CookingInputId))
                {
                    spit.RestoreState(saved.CookingInputId, saved.CookingSeconds, saved.CookingReady);
                }

                var pieceState = instance.GetComponentInChildren<IPieceState>(true);
                if (pieceState != null && !string.IsNullOrEmpty(saved.State))
                {
                    pieceState.RestoreState(saved.State);
                }
            }
        }

        // Dropped items above this many aren't saved (a guard against a runaway save file).
        private const int MaxSavedDroppedItems = 1000;

        private List<DroppedItemSaveData> BuildDroppedItemsData()
        {
            var items = new List<DroppedItemSaveData>();
            foreach (ItemPickup pickup in ItemPickup.Dropped)
            {
                // Skip what has fallen out of the world (under unloaded terrain).
                if (pickup == null || pickup.Definition == null || pickup.Quantity <= 0 || pickup.transform.position.y < -500f)
                {
                    continue;
                }

                items.Add(new DroppedItemSaveData
                {
                    ItemId = pickup.Definition.Id,
                    Quantity = pickup.Quantity,
                    Position = pickup.transform.position,
                    Rotation = pickup.transform.rotation
                });

                if (items.Count >= MaxSavedDroppedItems)
                {
                    break;
                }
            }

            return items;
        }

        private void ApplyDroppedItems(List<DroppedItemSaveData> items)
        {
            if (items == null)
            {
                return;
            }

            foreach (DroppedItemSaveData saved in items)
            {
                ItemDefinition definition = _itemDatabase.Get(saved.ItemId);
                if (definition != null && saved.Quantity > 0)
                {
                    ItemPickup.Restore(definition, saved.Quantity, saved.Position, saved.Rotation);
                }
            }
        }

        private IEnumerator AutosaveLoop()
        {
            var wait = new WaitForSeconds(_autosaveIntervalSeconds);
            while (true)
            {
                yield return wait;
                Autosave();
            }
        }

        /// <summary>Gathers current player/building state and overwrites this session's own save
        /// file (SaveSystem.CurrentSaveId) - never a second file, per the developer's "the world
        /// autosaves into its own old save" requirement. Public so PauseUIController's "Leave to
        /// Main Menu" (and any future manual Save button) can trigger the same thing on demand.</summary>
        public void Autosave()
        {
            if (!_sessionReady)
            {
                return;
            }

            // The character first (also a guest's - their things are theirs), then the world.
            if (_character != null)
            {
                _character.State = BuildState();
                _character.LastPlayedUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                CharacterProfileStore.Save(_character);
                UpdateCharacterPlace();
            }

            // A guest in someone else's online world doesn't save it (the host does).
            if (string.IsNullOrEmpty(SaveSystem.CurrentSaveId) || SaveSystem.SavingSuspended)
            {
                return;
            }

            var data = new SaveGameData
            {
                SaveId = SaveSystem.CurrentSaveId,
                WorldName = SaveSystem.CurrentWorldName,
                SavedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                WorldSeed = SaveSystem.CurrentSeed,
                Day = _worldClock != null ? _worldClock.Day : 0,
                Hour = _worldClock != null ? _worldClock.Hour : 0f,
                WeatherId = _weatherSystem != null && _weatherSystem.Current != null ? _weatherSystem.Current.Id : null,
                WeatherRemainingSeconds = _weatherSystem != null ? _weatherSystem.RemainingSeconds : 0f,
                Player = BuildPlayerData(),
                CharacterId = _character != null ? _character.Id : _worldCharacterId,
                CharacterPlaces = _characterPlaces,
                Buildings = BuildBuildingsData(),
                DepletedResourceIds = _worldGenerator.GetDepletedResourceIds(),
                ForestWrath = _forestWrath != null ? _forestWrath.Wrath : 0f,
                LeshyDefeats = _forestWrath != null ? _forestWrath.Defeats : 0,
                LeshyCooldownSeconds = _forestWrath != null ? _forestWrath.CooldownSeconds : 0f,
                ExploredMap = _map != null ? _map.Save() : new List<ExploredTileSaveData>(),
                Gravestones = BuildGravestonesData(),
                CompletedHints = NAV.Gameplay.Tutorial.TutorialProgress.Save(),
                DroppedItems = BuildDroppedItemsData(),
                Beds = BuildBedsData(),
                Settlement = _settlement != null ? _settlement.Save() : new SettlementSaveData(),
                PlantedTrees = _treeGrowth != null ? _treeGrowth.Save() : new List<PlantedTreeSaveData>(),
                NextPlantedTreeId = _treeGrowth != null ? _treeGrowth.NextId : 1,
                Residents = _npcs != null ? _npcs.Save() : new List<ResidentSaveData>(),
                NextNpcId = _npcs != null ? _npcs.NextId : 1,
                Flags = _character == null && _story != null ? _story.SaveFlags() : _worldFlags,
                Quests = _character == null && _story != null ? _story.SaveQuests() : _worldQuests,
                CharacterStories = BuildCharacterStories(),
                Encounters = _encounters != null ? _encounters.Save() : new List<EncounterSaveData>(),
                RegrowingPlants = _regrowth != null ? _regrowth.Save() : new List<NAV.World.Plants.RegrowingPlantSaveData>(),
                Constructions = _construction != null ? _construction.Save() : new List<ConstructionSaveData>()
            };

            SaveSystem.Save(data);
            Debug.Log($"{nameof(SaveManager)}: autosaved '{data.SaveId}'.", this);
        }

        /// <summary>The world's Player: the last position, and - only while no character plays
        /// (editor tests), or for things that could not be moved out - the player's things.</summary>
        private PlayerSaveData BuildPlayerData()
        {
            var player = new PlayerSaveData
            {
                Position = _playerMotor.transform.position,
                Rotation = _playerMotor.transform.rotation
            };

            CharacterStateSaveData state = _character == null ? BuildState() : _unmovedOldPlayer != null ? ToState(_unmovedOldPlayer) : null;
            if (state != null)
            {
                player.CurrentHealth = state.CurrentHealth;
                player.InventorySlots = state.InventorySlots;
                player.ActiveFoods = state.ActiveFoods;
                player.RestedSeconds = state.RestedSeconds;
                player.MainHandItemId = state.MainHandItemId;
                player.WornArmorItemIds = state.WornArmorItemIds;
                player.DiscoveredItemIds = state.DiscoveredItemIds;
                player.StationLevels = state.StationLevels;
                player.Skills = state.Skills;
            }

            return player;
        }

        /// <summary>The player's things as they are now - what a character carries between worlds.</summary>
        private CharacterStateSaveData BuildState()
        {
            var state = new CharacterStateSaveData
            {
                HasState = true,
                CurrentHealth = _playerHealth.CurrentHealth,
                InventorySlots = BuildSlotsData(_playerInventory.Inventory)
            };

            if (_playerEquipment != null && _playerEquipment.MainHand != null)
            {
                state.MainHandItemId = _playerEquipment.MainHand.Id;
            }

            if (_playerEquipment != null)
            {
                foreach (ItemDefinition worn in _playerEquipment.Worn.Values)
                {
                    state.WornArmorItemIds.Add(worn.Id);
                }
            }

            if (_playerCrafting != null)
            {
                state.DiscoveredItemIds = new List<string>(_playerCrafting.DiscoveredItems);
                foreach (KeyValuePair<string, int> station in _playerCrafting.StationLevels)
                {
                    state.StationLevels.Add(new StationLevelSaveData { StationId = station.Key, Level = station.Value });
                }
            }
            else if (_character != null)
            {
                // Without a PlayerCrafting the scene can't change recipe knowledge - keep it.
                state.DiscoveredItemIds = _character.State.DiscoveredItemIds;
                state.StationLevels = _character.State.StationLevels;
            }

            NAV.Gameplay.Skills.PlayerSkills skills = Skills;
            if (skills != null)
            {
                state.Skills = skills.BuildSaveData();
            }
            else if (_character != null)
            {
                // A scene without PlayerSkills can't change skills - keep the character's.
                state.Skills = _character.State.Skills;
            }

            if (_playerMotor.TryGetComponent(out PlayerRest rest))
            {
                state.RestedSeconds = rest.RemainingSeconds;
            }

            if (_playerFood != null)
            {
                foreach (PlayerFood.ActiveFood food in _playerFood.ActiveFoods)
                {
                    state.ActiveFoods.Add(new ActiveFoodSaveData
                    {
                        ItemId = food.Item.Id,
                        RemainingSeconds = food.Remaining
                    });
                }
            }

            return state;
        }

        /// <summary>The characters' stories with the playing one's taken from StoryState now.</summary>
        private List<CharacterStorySaveData> BuildCharacterStories()
        {
            if (_character != null && _story != null)
            {
                CharacterStorySaveData mine = _characterStories.Find(s => s.CharacterId == _character.Id);
                if (mine == null)
                {
                    mine = new CharacterStorySaveData { CharacterId = _character.Id };
                    _characterStories.Add(mine);
                }

                mine.Flags = _story.SaveFlags();
                mine.Quests = _story.SaveQuests();
            }

            return _characterStories;
        }

        /// <summary>Records where the playing character stands in this world.</summary>
        private void UpdateCharacterPlace()
        {
            CharacterPlaceSaveData place = _characterPlaces.Find(p => p.CharacterId == _character.Id);
            if (place == null)
            {
                place = new CharacterPlaceSaveData { CharacterId = _character.Id };
                _characterPlaces.Add(place);
            }

            place.Position = _playerMotor.transform.position;
            place.Rotation = _playerMotor.transform.rotation;
        }

        private List<GravestoneSaveData> BuildGravestonesData()
        {
            var stones = new List<GravestoneSaveData>();
            foreach (Gravestone stone in Gravestone.All)
            {
                if (stone == null || stone.Contents == null || stone.Contents.IsEmpty)
                {
                    continue;
                }

                stones.Add(new GravestoneSaveData
                {
                    // Where it stands, not where the waves carried it this frame - a stone over
                    // water floats up again after loading (Gravestone.Restore).
                    Position = stone.RestingPosition,
                    Rotation = stone.RestingRotation,
                    Capacity = stone.Contents.Capacity,
                    Slots = BuildSlotsData(stone.Contents),
                    OldBelongings = stone.OldBelongings,
                    OwnerName = stone.OwnerName
                });
            }

            return stones;
        }

        private void ApplyGravestones(List<GravestoneSaveData> stones)
        {
            if (stones == null || stones.Count == 0)
            {
                return;
            }

            Gravestone prefab = _playerDeath != null ? _playerDeath.GravestonePrefab : null;
            if (prefab == null)
            {
                Debug.LogError($"{nameof(SaveManager)}: the save has {stones.Count} gravestone(s) but there is no PlayerDeath gravestone prefab to restore them with.", this);
                return;
            }

            foreach (GravestoneSaveData saved in stones)
            {
                var contents = new Inventory(Mathf.Max(1, saved.Capacity));
                if (saved.Slots != null)
                {
                    ApplySlots(contents, saved.Slots);
                }

                if (!contents.IsEmpty)
                {
                    Gravestone stone = Gravestone.Restore(prefab, saved.Position, saved.Rotation, contents);
                    stone.OldBelongings = saved.OldBelongings;
                    stone.OwnerName = saved.OwnerName;
                }
            }
        }

        private List<BuildingSaveData> BuildBuildingsData()
        {
            var buildings = new List<BuildingSaveData>();
            foreach (BuildingPiece piece in BuildingPiece.AllPieces)
            {
                if (piece == null || piece.Definition == null)
                {
                    continue;
                }

                var storage = piece.GetComponentInChildren<IStoredContents>(true);
                var spit = piece.GetComponentInChildren<CookingStation>(true);
                var pieceState = piece.GetComponentInChildren<IPieceState>(true);
                buildings.Add(new BuildingSaveData
                {
                    PieceId = piece.Definition.Id,
                    Position = piece.transform.position,
                    Rotation = piece.transform.rotation,
                    Damage = piece.DamageTaken,
                    ContainerSlots = storage != null ? BuildSlotsData(storage.Contents) : new List<InventorySlotSaveData>(),
                    CookingInputId = spit != null ? spit.SavedInputId : null,
                    CookingSeconds = spit != null ? spit.SavedSeconds : 0f,
                    CookingReady = spit != null && spit.SavedReady,
                    State = pieceState != null ? pieceState.SaveState() : null
                });
            }

            return buildings;
        }
    }
}
