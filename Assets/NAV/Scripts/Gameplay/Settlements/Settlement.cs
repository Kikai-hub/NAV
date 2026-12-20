using System;
using UnityEngine;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.World.Generation;

namespace NAV.Gameplay.Settlements
{
    /// <summary>
    /// The player's village (VILLAGE_PLAN_v0.2 V1 + V3; GDD 19). One per world, a scene service
    /// like SeasonSystem (Instance while a world is open). Founded when a chief's seat is built in a
    /// house (roof, walls, door - ChiefHouseProbe): the seat's spot becomes the centre and a fence
    /// with two gates rises at the level's radius (SettlementDefinition). Inside the ring no
    /// creature is spawned (SpawnExclusionZones), and the NavMesh around the player is rebuilt so
    /// the fence counts. A demolished seat leaves the village dormant - fence and level stay, a new
    /// seat in a house inside the ring wakes it. Saved as SettlementSaveData (SaveManager).
    /// Residents, houses and jobs are later stages of the plan (V4+).
    /// </summary>
    public class Settlement : MonoBehaviour
    {
        // A loaded seat is looked for this close to where it was saved.
        private const float SeatMatchDistance = 0.5f;

        [SerializeField] private SettlementDefinition _definition;
        [Tooltip("Ground height, sea level and the NavMesh. Found in the scene when empty.")]
        [SerializeField] private WorldGenerator _world;
        [Tooltip("Whose built pieces can found the village. Found in the scene when empty.")]
        [SerializeField] private PlayerBuilding _playerBuilding;
        [Tooltip("Placeholder fence post/rail: its visual mesh is stretched (the palisade stake).")]
        [SerializeField] private GameObject _fencePostPrefab;
        [Tooltip("The gate put in both gaps of the fence (a prefab with a BuildingDoor).")]
        [SerializeField] private GameObject _gatePrefab;

        [Header("Debug (read only)")]
        [SerializeField] private bool _debugFounded;
        [SerializeField] private int _debugLevel;
        [SerializeField] private float _debugRadius;
        [SerializeField] private bool _debugDormant;

        private SettlementFence _fence;
        private ChiefSeat _seat;

        /// <summary>The world's village service while a world is open (null in the menu).</summary>
        public static Settlement Instance { get; private set; }

        public SettlementDefinition Definition => _definition;
        public bool IsFounded { get; private set; }
        public Vector3 Centre { get; private set; }
        public int Level { get; private set; }
        public float GateYaw { get; private set; }
        public ChiefSeat Seat => _seat;

        /// <summary>Founded, but its chief's seat is gone - nothing is lost, a new seat wakes it.</summary>
        public bool IsDormant => IsFounded && _seat == null;

        public float Radius => _definition != null ? _definition.Get(Level).Radius : 0f;
        public int MaxResidents => _definition != null ? _definition.Get(Level).MaxResidents : 0;

        /// <summary>Bosses defeated in this world (VILLAGE_PLAN V10) - each raises the village a level, also one
        /// defeated before the village was founded.</summary>
        public int BossesDefeated { get; private set; }

        /// <summary>The residents' work bonus now (0 without a village).</summary>
        public static float WorkBonus => Instance != null && Instance.IsFounded && Instance._definition != null
            ? Instance._definition.Get(Instance.Level).WorkBonus
            : 0f;

        /// <summary>An amount of work's yield with the village's bonus (the fraction is a chance of one more).</summary>
        public static int Boosted(int amount)
        {
            float boosted = amount * (1f + WorkBonus);
            int whole = Mathf.FloorToInt(boosted);
            return whole + (UnityEngine.Random.value < boosted - whole ? 1 : 0);
        }

        private void HandleCreatureDied(NAV.Gameplay.AI.Creature creature)
        {
            if (creature == null || creature.GetComponent<NAV.Gameplay.Bosses.BossActor>() == null)
            {
                return;
            }

            BossesDefeated++;
            SetLevel(BossesDefeated);
        }
        public SettlementFence Fence => _fence;

        /// <summary>
        /// True if a beast stepping from -> to would get into the village (developer, 2026-12-19: wolves walked in
        /// through the shut gates - the NavMesh leaves the gateways open for the residents): crossing the fence line
        /// inwards, anywhere but at an open gate. Going out is free.
        /// </summary>
        public bool KeepsBeastOut(Vector3 from, Vector3 to)
        {
            if (!IsFounded || _fence == null)
            {
                return false;
            }

            float line = Radius + BeastMargin;
            return FlatDistance(from, Centre) >= line && FlatDistance(to, Centre) < line
                && !_fence.OpenGateNear(to, GateReach);
        }

        private const float BeastMargin = 0.4f;
        private const float GateReach = 3.5f;

        /// <summary>A line for the player (English key, translated by the HUD).</summary>
        public event Action<string> Message;

        /// <summary>The village was founded by the player (not on load).</summary>
        public event Action<Settlement> Founded;

        /// <summary>The level changed (the fence has already moved).</summary>
        public event Action<Settlement> LevelChanged;

        private void Awake()
        {
            if (_definition == null || _fencePostPrefab == null)
            {
                Debug.LogError($"{nameof(Settlement)} on '{name}' needs a SettlementDefinition and a fence post prefab (NAV > Settlement > Set Up Village).", this);
                enabled = false;
                return;
            }

            if (_world == null)
            {
                _world = FindAnyObjectByType<WorldGenerator>();
            }

            var fenceObject = new GameObject("VillageFence");
            fenceObject.transform.SetParent(transform, false);
            _fence = fenceObject.AddComponent<SettlementFence>();
            _fence.Grown += RequestNavMeshRebuild;
        }

        private void RequestNavMeshRebuild()
        {
            if (_world != null)
            {
                _world.RequestNavMeshRebuild();
            }
        }

        private void OnEnable()
        {
            Instance = this;
            NAV.Gameplay.AI.Creature.AnyDied += HandleCreatureDied;
        }

        private void Start()
        {
            if (_playerBuilding == null)
            {
                _playerBuilding = FindAnyObjectByType<PlayerBuilding>();
            }

            if (_playerBuilding != null)
            {
                _playerBuilding.PieceBuilt += HandlePieceBuilt;
            }
            else
            {
                Debug.LogWarning($"{nameof(Settlement)}: no PlayerBuilding in the scene - a built chief's seat won't found the village (E on it still does).", this);
            }
        }

        private void OnDisable()
        {
            NAV.Gameplay.AI.Creature.AnyDied -= HandleCreatureDied;
            if (Instance == this)
            {
                Instance = null;
            }

            if (_playerBuilding != null)
            {
                _playerBuilding.PieceBuilt -= HandlePieceBuilt;
            }

            NAV.Core.SpawnExclusionZones.Remove(this);
            BindSeat(null);
        }

        private void HandlePieceBuilt(BuildingPiece piece)
        {
            if (piece != null && piece.TryGetComponent(out ChiefSeat seat))
            {
                TryFound(seat);
            }
            else if (piece != null && Contains(piece.transform.position))
            {
                // A new wall or door in the village: the residents' NavMesh should know it (12.1).
                RequestNavMeshRebuild();
            }
        }

        /// <summary>Why this seat can't found (or wake) the village right now, or null if it can.</summary>
        public string FindFoundingProblem(ChiefSeat seat)
        {
            if (seat == null || !seat.IsPlaced)
            {
                return "The chief's seat must be built first.";
            }

            if (IsFounded && !IsDormant)
            {
                return seat == _seat ? null : "The village is already founded.";
            }

            if (IsDormant && FlatDistance(seat.transform.position, Centre) > Radius)
            {
                return "Put the chief's seat inside your village's fence.";
            }

            return ChiefHouseProbe.FindProblem(seat.transform.position, seat.Piece, _definition);
        }

        /// <summary>Founds the village at this seat (or wakes a dormant one with it); otherwise
        /// tells the player why not (Message). The player is the one who built/used the seat.</summary>
        public bool TryFound(ChiefSeat seat)
        {
            string problem = FindFoundingProblem(seat);
            if (problem != null)
            {
                Message?.Invoke(problem);
                return false;
            }

            if (IsDormant)
            {
                BindSeat(seat);
                Debug.Log($"[Settlement] Woken by a new chief's seat at {seat.transform.position}.", this);
                Message?.Invoke("The village wakes again.");
                return true;
            }

            if (IsFounded)
            {
                return true; // this very seat, already the chief's
            }

            // The first gate faces where the player stands, so they walk straight out of it.
            Vector3 towards = _playerBuilding != null ? _playerBuilding.transform.position - seat.transform.position : seat.transform.forward;
            float gateYaw = towards.sqrMagnitude > 0.01f ? Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg : seat.transform.eulerAngles.y;
            Apply(true, seat.transform.position, BossesDefeated, gateYaw, true);
            BindSeat(seat);
            Debug.Log($"[Settlement] Founded at {Centre}, radius {Radius} m, {_fence.PostCount} fence parts, {_fence.GateCount} gates.", this);
            Message?.Invoke("The village is founded!");
            Founded?.Invoke(this);
            return true;
        }

        /// <summary>Sets the level (the fence moves to that level's radius, without growing).
        /// Bosses raise it (VILLAGE_PLAN V10); the console sets it for tests.</summary>
        public void SetLevel(int level)
        {
            if (!IsFounded)
            {
                return;
            }

            level = Mathf.Clamp(level, 0, _definition != null ? _definition.LevelCount - 1 : level);
            if (level == Level)
            {
                return;
            }

            float oldRadius = Radius;
            Apply(true, Centre, level, GateYaw, false);
            if (Radius > oldRadius)
            {
                Message?.Invoke(NAV.Core.Localization.Loc.F("The village has grown: room for {0} residents, and they work better.", MaxResidents));
            }

            LevelChanged?.Invoke(this);
        }

        /// <summary>True if position is inside the fence (flat distance) of a founded village.</summary>
        public bool Contains(Vector3 position) => IsFounded && FlatDistance(position, Centre) <= Radius;

        /// <summary>Debug (console "village found"): founds the village around a point without a
        /// seat or house - it starts dormant; the fence grows as in play.</summary>
        public void DebugFoundAt(Vector3 centre, float gateYaw)
        {
            BindSeat(null);
            Apply(true, centre, BossesDefeated, gateYaw, true);
            Founded?.Invoke(this);
        }

        /// <summary>Debug: removes the village (fence, level) as if it was never founded.</summary>
        public void Abandon()
        {
            Apply(false, Vector3.zero, 0, 0f, false);
            BindSeat(null);
        }

        public SettlementSaveData Save()
        {
            return new SettlementSaveData
            {
                BossesDefeated = BossesDefeated,
                Founded = IsFounded,
                Centre = Centre,
                Level = Level,
                GateYaw = GateYaw,
                SeatPosition = _seat != null ? _seat.transform.position : Centre,
            };
        }

        /// <summary>After the buildings are loaded (the seat is one of them). Null = no village
        /// (a new world, or a save from before villages).</summary>
        public void Restore(SettlementSaveData data)
        {
            BossesDefeated = data != null ? data.BossesDefeated : 0;
            if (data == null || !data.Founded)
            {
                Abandon();
                return;
            }

            Apply(true, data.Centre, data.Level, data.GateYaw, false);
            BindSeat(ChiefSeat.FindNear(data.SeatPosition, SeatMatchDistance));
            Debug.Log($"[Settlement] Loaded: level {Level}, radius {Radius} m{(IsDormant ? ", dormant (no chief's seat)" : "")}.", this);
        }

        private void Apply(bool founded, Vector3 centre, int level, float gateYaw, bool grow)
        {
            if (_fence == null)
            {
                return; // misconfigured (logged in Awake)
            }

            IsFounded = founded;
            Centre = centre;
            Level = level;
            GateYaw = gateYaw;

            if (!founded)
            {
                _fence.Clear();
                NAV.Core.SpawnExclusionZones.Remove(this);
            }
            else
            {
                // Pieces instantiated this frame (a load) must be in the physics scene for the
                // fence to step around them.
                Physics.SyncTransforms();
                float sea = _world != null ? _world.SeaHeight : float.MinValue;
                Func<float, float, float> ground = _world != null ? _world.GroundHeight : (Func<float, float, float>)((x, z) => centre.y);
                _fence.Build(_definition, _fencePostPrefab, _gatePrefab, centre, Radius, gateYaw, ground, sea, grow);
                NAV.Core.SpawnExclusionZones.Set(this, centre, Radius);
                // A growing fence is still under the ground: the NavMesh is rebuilt once it stands.
                if (!_fence.IsGrowing)
                {
                    RequestNavMeshRebuild();
                }
            }

#if UNITY_EDITOR
            _debugFounded = IsFounded;
            _debugLevel = Level;
            _debugRadius = Radius;
            _debugDormant = IsDormant;
#endif
        }

        private void BindSeat(ChiefSeat seat)
        {
            if (_seat != null)
            {
                _seat.Removed -= HandleSeatRemoved;
            }

            _seat = seat;
            if (_seat != null)
            {
                _seat.Removed += HandleSeatRemoved;
            }

#if UNITY_EDITOR
            _debugDormant = IsDormant;
#endif
        }

        private void HandleSeatRemoved(ChiefSeat seat)
        {
            if (seat != _seat)
            {
                return;
            }

            BindSeat(null);
            // Unloading the scene also switches the seat off - only a live world hears about it.
            if (isActiveAndEnabled && IsFounded)
            {
                Debug.Log("[Settlement] The chief's seat is gone - the village is dormant.", this);
                Message?.Invoke("The chief's seat is gone. The village sleeps until a new one stands in your house inside the fence.");
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
