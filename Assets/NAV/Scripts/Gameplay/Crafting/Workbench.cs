using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Building;
using NAV.Gameplay.Environment;

namespace NAV.Gameplay.Crafting
{
    /// <summary>
    /// A world-space workbench that grants nearby players access to recipes gated by
    /// RecipeDefinition.RequiredWorkbenchTier. Proximity is a trigger volume, not a raycast
    /// interaction (unlike ItemPickup/ResourceNode) - crafting should work while the player is
    /// simply standing near the bench, not looking straight at it. CharacterController
    /// (Player's collider) inherits from Collider, so it raises the same OnTriggerEnter/Exit
    /// events as any other collider without needing a Rigidbody on either side.
    ///
    /// Valheim rules (2026-10-18):
    ///   - Build area: building pieces that RequireWorkbench can only be placed within
    ///     BuildRadius of a placed workbench (PlayerBuilding asks IsInBuildArea).
    ///   - Shelter: if the definition RequiresRoof, crafting only works while the bench is
    ///     under a roof - several rays cast straight up from above the bench must hit a placed
    ///     building piece (not the bench itself, terrain or trees). Re-checked twice a second;
    ///     when it changes, players in range are told so the crafting panel updates.
    ///     UsableTier is 0 while unsheltered.
    ///   - Fire (2026-12-28, the cauldron): if the definition RequiresFire, there must be an open fire right
    ///     under it - checked with the roof.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class Workbench : MonoBehaviour
    {
        /// <summary>Every enabled, real (not a build-ghost preview) workbench.</summary>
        public static readonly List<Workbench> AllWorkbenches = new();

        private const float ShelterCheckInterval = 0.5f;

        [SerializeField] private WorkbenchDefinition _definition;

        private readonly HashSet<PlayerCrafting> _playersInRange = new();
        private BuildingPiece _ownPiece;
        private float _nextShelterCheck;
        private bool _registered;

        /// <summary>The station's level: its definition's base Tier plus one per distinct
        /// WorkbenchExtension of its kind nearby (see WorkbenchExtension).</summary>
        public int Tier => _definition != null ? NAV.Gameplay.Demo.DemoMode.ClampStationLevel(_definition, _definition.Tier + _extensionLevels) : 0;
        public WorkbenchDefinition Definition => _definition;
        public string DisplayName => _definition != null ? _definition.DisplayName : name;
        public float BuildRadius => _definition != null ? _definition.BuildRadius : 0f;

        /// <summary>Under a roof (or the definition doesn't require one).</summary>
        public bool IsSheltered { get; private set; }

        /// <summary>Over an open fire (or the definition doesn't require one).</summary>
        public bool HasFire { get; private set; }

        /// <summary>The level crafting can use here: Tier when it has the roof and the fire it needs, else 0.</summary>
        public int UsableTier => IsSheltered && HasFire ? Tier : 0;

        // How far (m) the fire under it may be from its middle, along the ground.
        private const float FireReach = 0.6f;

        private int _extensionLevels;
        private readonly HashSet<string> _extensionIds = new();

        private void Awake()
        {
            if (_definition == null)
            {
                Debug.LogError($"{nameof(Workbench)} on '{name}' is missing its Definition.", this);
                enabled = false;
                return;
            }

            var range = GetComponent<SphereCollider>();
            range.isTrigger = true;
            range.radius = _definition.Range;
            _ownPiece = GetComponentInParent<BuildingPiece>();
            IsSheltered = !_definition.RequiresRoof;
            HasFire = !_definition.RequiresFire;
        }

        private void OnEnable()
        {
            _nextShelterCheck = 0f;
        }

        private void Update()
        {
            // A build-ghost preview also carries this component; it must never count as a bench.
            bool real = _ownPiece == null || _ownPiece.IsPlaced;
            if (real != _registered)
            {
                _registered = real;
                if (real)
                {
                    AllWorkbenches.Add(this);
                }
                else
                {
                    AllWorkbenches.Remove(this);
                }
            }

            if (!real || Time.time < _nextShelterCheck)
            {
                return;
            }

            _nextShelterCheck = Time.time + ShelterCheckInterval;
            bool sheltered = !_definition.RequiresRoof || HasRoof();
            bool fire = !_definition.RequiresFire || HeatSource.TryNearestOpen(transform.position, FireReach, out _);
            int extensions = CountExtensions();
            if (sheltered != IsSheltered || fire != HasFire || extensions != _extensionLevels)
            {
                IsSheltered = sheltered;
                HasFire = fire;
                _extensionLevels = extensions;
                foreach (PlayerCrafting crafting in _playersInRange)
                {
                    if (crafting != null)
                    {
                        crafting.NotifyWorkbenchChanged();
                    }
                }
            }
        }

        private int CountExtensions()
        {
            _extensionIds.Clear();
            float radiusSqr = _definition.ExtensionRadius * _definition.ExtensionRadius;
            foreach (WorkbenchExtension extension in WorkbenchExtension.All)
            {
                if (extension != null && extension.Upgrades == _definition
                    && (extension.transform.position - transform.position).sqrMagnitude <= radiusSqr)
                {
                    _extensionIds.Add(extension.ExtensionId);
                }
            }

            return _extensionIds.Count;
        }

        /// <summary>True if position is within this bench's build area.</summary>
        public bool IsInBuildArea(Vector3 position)
        {
            return (position - transform.position).sqrMagnitude <= BuildRadius * BuildRadius;
        }

        /// <summary>True if any real workbench's build area contains position (a station without one, the
        /// cauldron, doesn't count). With a kind, only
        /// stations of that kind at minLevel or higher count (oak pieces need the workbench at
        /// level 3); the level is the station's Tier - building doesn't need a roof.</summary>
        public static bool AnyBuildAreaContains(Vector3 position, WorkbenchDefinition kind = null, int minLevel = 0)
        {
            foreach (Workbench workbench in AllWorkbenches)
            {
                if (workbench != null && workbench.Definition.GivesBuildArea && workbench.IsInBuildArea(position)
                    && (kind == null || (workbench.Definition == kind && workbench.Tier >= minLevel)))
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasRoof() => RoofProbe.HasRoof(transform.position, _ownPiece);

        private void OnTriggerEnter(Collider other)
        {
            PlayerCrafting crafting = other.GetComponentInParent<PlayerCrafting>();
            if (crafting != null && _playersInRange.Add(crafting))
            {
                crafting.RegisterNearbyWorkbench(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerCrafting crafting = other.GetComponentInParent<PlayerCrafting>();
            if (crafting != null && _playersInRange.Remove(crafting))
            {
                crafting.UnregisterNearbyWorkbench(this);
            }
        }

        // A placed workbench can be demolished while the player stands inside its range -
        // OnTriggerExit never fires for a destroyed collider, so without this the player would
        // keep a stale registration and the crafting panel would not refresh.
        private void OnDisable()
        {
            if (_registered)
            {
                AllWorkbenches.Remove(this);
                _registered = false;
            }

            foreach (PlayerCrafting crafting in _playersInRange)
            {
                if (crafting != null)
                {
                    crafting.UnregisterNearbyWorkbench(this);
                }
            }

            _playersInRange.Clear();
        }
    }
}
