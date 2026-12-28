using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Core.Save
{
    /// <summary>
    /// Everything one save slot holds. Deliberately NOT the whole world (per the developer's own
    /// scope call, see PROJECT_STATE.md) - the terrain itself is regenerated deterministically
    /// from WorldSeed on load (see WorldGenerator.Generate(int)); only the state that generation
    /// can't reproduce on its own is stored here: player, placed buildings, time, weather and
    /// which resource nodes are already gathered (as spawn-index ids). Still NOT saved: partly
    /// hit (not yet depleted) nodes, items lying on the ground, creatures.
    /// </summary>
    [Serializable]
    public class SaveGameData
    {
        /// <summary>SaveSystem.FormatVersion this file was written with. 0 = a save from before
        /// versioning existed (2026-10-21) - SaveSystem.Migrate upgrades it on read.</summary>
        public int FormatVersion;

        /// <summary>SaveSystem.WorldGenerationVersion at the time of saving. When it differs from
        /// the current one, the terrain regenerated from WorldSeed is not the terrain this save
        /// was made on (see SaveSystem.IsWorldGenerationOutdated).</summary>
        public int WorldGenerationVersion;

        public string SaveId;
        public string WorldName;
        public long SavedAtUnixSeconds;
        public int WorldSeed;

        /// <summary>WorldClock day (1+) and hour (0..24). Day 0 = a save made before the
        /// day/night cycle existed - the clock keeps its new-game start time.</summary>
        public int Day;
        public float Hour;

        /// <summary>WeatherDefinition.Id and seconds left before the next weather roll. Empty
        /// for saves from before weather existed - the initial weather is kept.</summary>
        public string WeatherId;
        public float WeatherRemainingSeconds;

        /// <summary>Since character profiles (2026-11-17) the player's things (inventory, food,
        /// health, recipes) live in the character's own file (Characters/), not here. Player then
        /// only keeps the last position; its item lists are filled only when the world is played
        /// without a character (the gameplay scene started directly in the editor) or in saves
        /// from before profiles - SaveManager moves those items into an "Old Belongings" stone the
        /// first time a character enters the world.</summary>
        public PlayerSaveData Player = new();

        /// <summary>CharacterProfile.Id of whoever played this world last (the Load list starts
        /// the world with that character). Empty in older saves.</summary>
        public string CharacterId;

        /// <summary>Where each character that has been in this world last stood.</summary>
        public List<CharacterPlaceSaveData> CharacterPlaces = new();

        public List<BuildingSaveData> Buildings = new();

        /// <summary>Spawn-index ids of resource nodes gathered until depleted (see
        /// WorldGenerator.GetDepletedResourceIds) - skipped when the world is regenerated on
        /// load. Like the terrain itself, only valid while generation settings are unchanged.</summary>
        public List<int> DepletedResourceIds = new();

        /// <summary>The forest's wrath (ForestWrath), how many times the Leshy was killed and the
        /// seconds before he can come again. 0 in saves from before 2026-11-06.</summary>
        public float ForestWrath;
        public int LeshyDefeats;
        public float LeshyCooldownSeconds;

        /// <summary>The map's explored cells (MapExploration), one bit per 4 m cell in 512 m tiles.
        /// Empty in saves from before 2026-11-10 - the map starts unexplored.</summary>
        public List<ExploredTileSaveData> ExploredMap = new();
        public List<GravestoneSaveData> Gravestones = new();
        /// <summary>First-steps hints already done in this world (2026-11-13).</summary>
        public List<string> CompletedHints = new();
        /// <summary>Items lying in the world that were dropped, looted or refunded (2026-11-13).</summary>
        public List<DroppedItemSaveData> DroppedItems = new();
        /// <summary>Each character's bed here - their respawn point (2026-11-30). Empty in older
        /// saves: nobody has slept yet.</summary>
        public List<BedBindingSaveData> Beds = new();

        /// <summary>The player's village (VILLAGE_PLAN V1/V3, 2026-12-11). Founded = false in
        /// older saves and in worlds without one.</summary>
        public SettlementSaveData Settlement = new();

        /// <summary>Trees planted by the player or residents (TreeGrowthSystem, 2026-12-12) and
        /// the next free id. Empty in older saves.</summary>
        public List<PlantedTreeSaveData> PlantedTrees = new();
        public int NextPlantedTreeId;

        /// <summary>Village residents (NpcManager, 2026-12-12) and the next free resident id.
        /// Empty in older saves. The dead are not kept.</summary>
        public List<ResidentSaveData> Residents = new();
        public int NextNpcId;

        // VILLAGE_PLAN V5: story flags and taken quests are each character's own in this world
        // (2026-12-18: a new character is a stranger to the residents) - CharacterStories. Flags /
        // Quests here are only for a scene started without a character (editor tests).
        public List<NAV.Story.FlagSaveData> Flags = new();
        public List<NAV.Story.QuestSaveData> Quests = new();
        public List<CharacterStorySaveData> CharacterStories = new();

        // VILLAGE_PLAN V6: what became of each meeting in the world (world-level, not per character).
        public List<EncounterSaveData> Encounters = new();

        // VILLAGE_PLAN V8: picked wild herbs waiting to grow back (PlantRegrowth).
        public List<NAV.World.Plants.RegrowingPlantSaveData> RegrowingPlants = new();

        // VILLAGE_PLAN V7: the carpenter's building sites (the pieces built so far are in Buildings).
        public List<ConstructionSaveData> Constructions = new();
    }

    /// <summary>One resident: who (NpcDefinition id + own id), where, health, whether down (and
    /// how long is left to save them), and their places - home (their bed's house), work spot and
    /// the camp a homeless one stays at.</summary>
    [Serializable]
    public class ResidentSaveData
    {
        public int NpcId;
        public string DefinitionId;
        /// <summary>Which of the definition's bodies (NpcDefinition.Bodies) - man or woman (2026-12-18).</summary>
        public int BodyIndex;
        public Vector3 Position;
        public float Yaw;
        public float Health;
        public int LifeState;
        public float BleedOutHoursLeft;
        public bool HasHome;
        public Vector3 HomePosition;
        public bool HasWork;
        public Vector3 WorkPosition;
        public Vector3 CampPosition;
        /// <summary>Unfinished away-from-the-player round, in working hours (0 in older saves).</summary>
        public float AwayWorkHours;
        /// <summary>Told to rest (their menu) - stays so after a load.</summary>
        public bool Resting;
    }

    /// <summary>One planted tree: species, where, and when it was planted (clock day and hour) -
    /// its stage is worked out from that, nothing grows "per tree". BonusDays = growth added by
    /// the console for tests. A planted tree that is felled is removed from the list.</summary>
    [Serializable]
    public class PlantedTreeSaveData
    {
        public int Id;
        public string SpeciesId;
        public Vector3 Position;
        public float Yaw;
        public int PlantedDay;
        public float PlantedHour;
        public float BonusDays;
    }

    /// <summary>The village: the fence's centre and gate direction (the fence is rebuilt from
    /// these, not saved post by post), its level, and where its chief's seat stood (the seat itself
    /// is a building piece in Buildings - this finds it again). Residents, building sites and the
    /// rest of the village plan come in later stages.</summary>
    [Serializable]
    public class SettlementSaveData
    {
        public bool Founded;
        public Vector3 Centre;
        public int Level;
        public float GateYaw;
        public Vector3 SeatPosition;
        public int BossesDefeated;
    }

    /// <summary>The bed a character last slept in here = their respawn point (PlayerSleep,
    /// 2026-11-30). CharacterId "" = played without a character (editor tests).</summary>
    [Serializable]
    public class BedBindingSaveData
    {
        public string CharacterId;
        public Vector3 Position;
    }

    [Serializable]
    public class DroppedItemSaveData
    {
        public string ItemId;
        public int Quantity;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    /// <summary>A carpenter's building site (VILLAGE_PLAN V7): which house, where the plot's post stood, how far.</summary>
    [Serializable]
    public class ConstructionSaveData
    {
        public string BlueprintId;
        public Vector3 Origin;
        public float Yaw;
        public int NextIndex;
    }

    /// <summary>A meeting in the world (VILLAGE_PLAN V6), keyed by its point of interest.</summary>
    [Serializable]
    public class EncounterSaveData
    {
        public string Key;
        public string NpcId;
        /// <summary>NAV.Story.EncounterStage.</summary>
        public int Stage;
        /// <summary>The NPC's body (man / woman) at this spot - kept when they move to the village.</summary>
        public int BodyIndex;
        public Vector3 Position;
        /// <summary>Invited: the absolute game hour (day x 24 + hour) they reach the village gate.</summary>
        public double ArrivalHours;
    }

    /// <summary>A character's story in one world - what they've set and taken here (V5, 2026-12-18).</summary>
    [Serializable]
    public class CharacterStorySaveData
    {
        public string CharacterId;
        public List<NAV.Story.FlagSaveData> Flags = new();
        public List<NAV.Story.QuestSaveData> Quests = new();
    }

    /// <summary>A character's last position in one world (2026-11-17).</summary>
    [Serializable]
    public class CharacterPlaceSaveData
    {
        public string CharacterId;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    /// <summary>A gravestone left in the world with what it holds (2026-11-12).</summary>
    [Serializable]
    public class GravestoneSaveData
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public int Capacity;
        public List<InventorySlotSaveData> Slots = new();

        /// <summary>True for the "Old Belongings" stone holding the things a world kept from
        /// before character profiles (2026-11-17), false for a death's gravestone.</summary>
        public bool OldBelongings;

        /// <summary>Who died here - shown above the stone (empty in older saves).</summary>
        public string OwnerName;
    }

    /// <summary>One explored map tile: its key and its cells' bits (Base64).</summary>
    [Serializable]
    public class ExploredTileSaveData
    {
        public int X;
        public int Y;
        public string Bits;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float CurrentHealth;
        public List<InventorySlotSaveData> InventorySlots = new();
        public List<ActiveFoodSaveData> ActiveFoods = new();

        /// <summary>Seconds of the rested bonus left (PlayerRest); 0 in older saves.</summary>
        public float RestedSeconds;

        /// <summary>ItemDefinition.Id held in the main hand (PlayerEquipment), or empty. Restored
        /// after the inventory, and only if that item is actually in it.</summary>
        public string MainHandItemId;

        /// <summary>ItemDefinition.Ids of the worn armour (PlayerEquipment), restored the same way.</summary>
        public List<string> WornArmorItemIds = new();

        /// <summary>Recipe discovery (PlayerCrafting): every item id the player has had, and
        /// the highest level reached at each station kind. Empty in older saves - recipes are
        /// then rediscovered from the inventory and the next station use.</summary>
        public List<string> DiscoveredItemIds = new();
        public List<StationLevelSaveData> StationLevels = new();

        /// <summary>Skills (PlayerSkills) - empty in older saves (every skill at 0).</summary>
        public List<SkillSaveData> Skills = new();
    }

    /// <summary>
    /// One skill of a character (SkillDefinition.Id): level, XP into the next level, and the perk
    /// chosen at each stage of its ladder (-1 none, 0 A, 1 B - by stage index, so a respec can be
    /// added later without changing this shape). An id the game no longer has is kept as it is.
    /// </summary>
    [Serializable]
    public class SkillSaveData
    {
        public string Id;
        public int Level;
        public float Xp;
        public List<int> Perks = new();
    }

    /// <summary>Highest level the player has reached at a station kind (WorkbenchDefinition asset name).</summary>
    [Serializable]
    public class StationLevelSaveData
    {
        public string StationId;
        public int Level;
    }

    /// <summary>One active food (PlayerFood) and its remaining seconds. Restored before
    /// CurrentHealth so the food's max-health bonus exists when health is clamped on load.</summary>
    [Serializable]
    public class ActiveFoodSaveData
    {
        public string ItemId;
        public float RemainingSeconds;
    }

    /// <summary>One occupied inventory slot. ItemId (ItemDefinition.Id), not a direct asset
    /// reference - JSON can't hold a Unity object reference, so ItemDatabase resolves this back
    /// to the real ItemDefinition on load.</summary>
    [Serializable]
    public class InventorySlotSaveData
    {
        public int SlotIndex;
        public string ItemId;
        public int Quantity;
    }

    /// <summary>One placed building piece. PieceId (BuildingPieceDefinition.Id), resolved back
    /// via BuildingPieceDatabase on load, same reasoning as InventorySlotSaveData.ItemId.</summary>
    [Serializable]
    public class BuildingSaveData
    {
        public string PieceId;
        public Vector3 Position;
        public Quaternion Rotation;

        /// <summary>A campfire's spit (2026-11-13): the item put on it (empty = nothing), the
        /// seconds of cooking left, and whether it is done and waiting to be taken.</summary>
        public string CookingInputId;
        public float CookingSeconds;
        public bool CookingReady;

        /// <summary>Occupied slots of the piece's IStoredContents (a chest, a processing
        /// station's loaded inputs and fuel); empty for every
        /// other piece and for saves from before chests existed.</summary>
        public List<InventorySlotSaveData> ContainerSlots = new();

        /// <summary>Damage the piece has taken; 0 = intact, also in saves from before 2026-12-28.</summary>
        public float Damage;

        /// <summary>The piece's own state (IPieceState - a house plot's trade, V7); empty for most pieces.</summary>
        public string State;
    }
}
