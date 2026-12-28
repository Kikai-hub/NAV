using System.Collections.Generic;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using UnityEngine;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>Which job a trade does (VILLAGE_PLAN V8).</summary>
    public enum NpcTradeKind
    {
        None,
        Woodcutter,
        Hunter,
        Herbalist,
        Carpenter,
    }

    /// <summary>How the body works (NpcAnimator's WorkStyle - the controller's work states, NpcToolsSetup).</summary>
    public enum NpcWorkStyle
    {
        /// <summary>Hammering the ground (the builder).</summary>
        Hammer = 0,
        /// <summary>A side swing at an upright trunk (the woodcutter's axe).</summary>
        Chop = 1,
        /// <summary>Bending and picking with the hands (the herbalist).</summary>
        Gather = 2,
        /// <summary>Drawing, holding and loosing a bow (the hunter).</summary>
        Bow = 3,
    }

    /// <summary>One thing a trade keeps in the community chests: made by this recipe whenever fewer than Keep lie there.</summary>
    [System.Serializable]
    public class NpcStockTarget
    {
        public RecipeDefinition Recipe;
        [Min(1)] public int Keep = 1;
    }

    /// <summary>
    /// A trade's numbers (VILLAGE_PLAN V8, section 4): how far past the fence they work, how fast, and what one
    /// round of work gives the village - less than the player gets (a woodcutter brings 1-2 wood where the player
    /// gets ~4). NpcDefinition points at one; NpcManager gives a resident of that kind the matching job.
    /// </summary>
    [CreateAssetMenu(fileName = "Trade", menuName = "NAV/Npc/Trade Definition")]
    public class NpcTradeDefinition : ScriptableObject
    {
        [SerializeField] private NpcTradeKind _kind;

        [Header("Tools (developer 2026-12-19: each trade its own tool and work clip)")]
        [Tooltip("What they hold in working hours (a *_held prefab, as the player's hand shows it). Empty = bare hands.")]
        [SerializeField] private GameObject _toolPrefab;
        [Tooltip("Held in the left hand (the bow).")]
        [SerializeField] private bool _toolInLeftHand;
        [Tooltip("The tool's size on the resident (the residents are smaller than the hero; the hunting bow is 1.8 m as the hero holds it).")]
        [SerializeField, Min(0.1f)] private float _toolScale = 1f;
        [SerializeField] private NpcWorkStyle _workStyle;
        [Tooltip("Their station, set up in the house they move into (the carpenter's doing - HousingSystem): the herbalist's table. Empty = none.")]
        [SerializeField] private NAV.Gameplay.Building.BuildingPieceDefinition _homeStation;

        [Header("Where")]
        [Tooltip("How far past the village's radius (m) they go for work.")]
        [SerializeField, Min(0f)] private float _rangeOutsideVillage = 45f;
        [Tooltip("They leave alone whatever is this close (m) to a building piece - houses, stations, the fence.")]
        [SerializeField, Min(0f)] private float _keepAwayFromBuildings = 6f;

        [Header("How")]
        [Tooltip("Seconds between two blows / actions at the work target.")]
        [SerializeField, Min(0.2f)] private float _secondsPerHit = 3f;
        [Tooltip("Seconds of rest when there is nothing to do (no target, no saplings), before they look again.")]
        [SerializeField, Min(1f)] private float _restSeconds = 25f;

        [Tooltip("Targets per trip out (trees for the woodcutter) before they carry the yield home.")]
        [SerializeField, Min(1)] private int _targetsPerTripMin = 2;
        [SerializeField, Min(1)] private int _targetsPerTripMax = 3;
        [Tooltip("Blows to uproot a stump (the woodcutter clears the stump and plants a sapling in its place).")]
        [SerializeField, Min(0)] private int _stumpHits = 3;

        [Header("Hunting (the hunter)")]
        [Tooltip("The arrow he looses (its Ammo's projectile prefab is what flies).")]
        [SerializeField] private ItemDefinition _ammo;
        [SerializeField, Min(1f)] private float _shotDamage = 40f;
        [Tooltip("He looses from no farther than this (m).")]
        [SerializeField, Min(3f)] private float _shootRange = 18f;
        [Tooltip("Each of the prey's loot drops counts with its chance x this (the player gets the full chance).")]
        [SerializeField, Range(0f, 1f)] private float _lootChanceMultiplier = 0.6f;

        [Header("Gathering and brewing (the herbalist)")]
        [Tooltip("What they pick up in the wild (the herbs - pickups the world lays out).")]
        [SerializeField] private List<ItemDefinition> _gatherItems = new();
        [Tooltip("What they make from the chests' stock at home (the remedies - the player's own recipes).")]
        [SerializeField] private List<RecipeDefinition> _recipes = new();
        [Tooltip("Remedies made per trip home at most.")]
        [SerializeField, Min(0)] private int _craftsPerTrip = 2;
        [Tooltip("Health a treated resident gets back (a downed one is raised with it).")]
        [SerializeField, Min(1f)] private float _treatHealth = 40f;

        [Header("Stock (the carpenter)")]
        [Tooltip("What they keep in the community chests when there is nothing else to do - made at their station from the chests' stock.")]
        [SerializeField] private List<NpcStockTarget> _stock = new();
        [Tooltip("Seconds at the station for one making.")]
        [SerializeField, Min(1f)] private float _makeSeconds = 10f;
        [Tooltip("The carpenter: seconds of hammering to mend one damaged building piece.")]
        [SerializeField, Min(0.5f)] private float _repairSeconds = 6f;

        [Header("Yield (into the community chests)")]
        [SerializeField] private ItemDefinition _yieldItem;
        [SerializeField, Min(0)] private int _yieldMin = 1;
        [SerializeField, Min(0)] private int _yieldMax = 2;

        [Header("Away from the player (VILLAGE_PLAN 2.5)")]
        [Tooltip("Working game hours one round takes while nobody is near - a little slower than in sight.")]
        [SerializeField, Min(0.25f)] private float _awayRoundHours = 3f;
        [Tooltip("The hunter's game while away - its loot drops are what he brings.")]
        [SerializeField] private NAV.Gameplay.AI.CreatureDefinition _awayPrey;

        public float AwayRoundHours => _awayRoundHours;
        public NAV.Gameplay.AI.CreatureDefinition AwayPrey => _awayPrey;

        public NpcTradeKind Kind => _kind;
        public float RangeOutsideVillage => _rangeOutsideVillage;
        public float KeepAwayFromBuildings => _keepAwayFromBuildings;
        public float SecondsPerHit => _secondsPerHit;
        public float RestSeconds => _restSeconds;
        public ItemDefinition YieldItem => _yieldItem;
        public GameObject ToolPrefab => _toolPrefab;
        public bool ToolInLeftHand => _toolInLeftHand;
        public float ToolScale => _toolScale;
        public NpcWorkStyle WorkStyle => _workStyle;
        public NAV.Gameplay.Building.BuildingPieceDefinition HomeStation => _homeStation;

        public void EditorSetHomeStation(NAV.Gameplay.Building.BuildingPieceDefinition station) => _homeStation = station;

        public void EditorSetTool(NpcTradeKind kind, GameObject tool, bool leftHand, NpcWorkStyle style, float scale = 1f)
        {
            _toolScale = scale;
            _kind = kind;
            _toolPrefab = tool;
            _toolInLeftHand = leftHand;
            _workStyle = style;
        }
        public int StumpHits => _stumpHits;
        public IReadOnlyList<ItemDefinition> GatherItems => _gatherItems;
        public IReadOnlyList<NpcStockTarget> Stock => _stock;

        /// <summary>The hunter's cooking: at his rack after a hunt (Recipes, at most CraftsPerTrip).</summary>
        public void EditorConfigureCooking(List<RecipeDefinition> recipes, int craftsPerTrip)
        {
            _recipes = recipes;
            _craftsPerTrip = craftsPerTrip;
        }
        public float MakeSeconds => _makeSeconds;
        public float RepairSeconds => _repairSeconds;

        public void EditorConfigureStock(List<NpcStockTarget> stock, float makeSeconds)
        {
            _stock = stock;
            _makeSeconds = makeSeconds;
        }
        public IReadOnlyList<RecipeDefinition> Recipes => _recipes;
        public int CraftsPerTrip => _craftsPerTrip;
        public float TreatHealth => _treatHealth;

        public void EditorConfigureHerbalist(List<ItemDefinition> herbs, List<RecipeDefinition> recipes, float range, int herbsMin, int herbsMax)
        {
            _kind = NpcTradeKind.Herbalist;
            _gatherItems = herbs;
            _recipes = recipes;
            _rangeOutsideVillage = range;
            _targetsPerTripMin = herbsMin;
            _targetsPerTripMax = herbsMax;
            _secondsPerHit = 2.5f;
            _craftsPerTrip = 2;
            _treatHealth = 40f;
        }
        public ItemDefinition Ammo => _ammo;
        public float ShotDamage => _shotDamage;
        public float ShootRange => _shootRange;
        public float LootChanceMultiplier => _lootChanceMultiplier;

        public void EditorConfigureHunter(ItemDefinition ammo, float shotDamage, float shootRange, float lootChance, float range, int preyMin, int preyMax)
        {
            _kind = NpcTradeKind.Hunter;
            _ammo = ammo;
            _shotDamage = shotDamage;
            _shootRange = shootRange;
            _lootChanceMultiplier = lootChance;
            _rangeOutsideVillage = range;
            _targetsPerTripMin = preyMin;
            _targetsPerTripMax = preyMax;
            _secondsPerHit = 1.6f;
            _keepAwayFromBuildings = 0f;
        }

        /// <summary>How many targets this trip out.</summary>
        public int RollTargetsPerTrip() => Random.Range(_targetsPerTripMin, Mathf.Max(_targetsPerTripMin, _targetsPerTripMax) + 1);

        /// <summary>One round's yield, between min and max.</summary>
        public int RollYield() => Random.Range(_yieldMin, Mathf.Max(_yieldMin, _yieldMax) + 1);

        public void EditorConfigure(NpcTradeKind kind, ItemDefinition yieldItem, int yieldMin, int yieldMax, float secondsPerHit)
        {
            _kind = kind;
            _secondsPerHit = secondsPerHit;
            _rangeOutsideVillage = 45f;
            _targetsPerTripMin = 2;
            _targetsPerTripMax = 3;
            _stumpHits = 3;
            _yieldItem = yieldItem;
            _yieldMin = yieldMin;
            _yieldMax = yieldMax;
        }
    }
}
