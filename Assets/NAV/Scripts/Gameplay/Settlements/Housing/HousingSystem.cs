using System;
using NAV.Core.Localization;
using NAV.Gameplay.Building;
using NAV.Gameplay.Npc;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// Who lives where (VILLAGE_PLAN V7). Every couple of seconds: each house plot looks for its house -
    /// a placed bed within the plot's radius that is a home (HouseProbe: a roof over it, walls round it, a
    /// door near); a resident with no home moves into a free house on a plot that accepts their trade
    /// (their NpcBrain.HomePosition = the bed - they then sleep there and spend free time beside it); a
    /// resident whose house is gone (bed or roof demolished) becomes homeless again and sleeps at their
    /// camp. The trade's own station comes with the trades (V8) - until then a house is roof + walls +
    /// door + bed. Lines for the HUD go out through Message. On the Settlement object.
    /// </summary>
    public class HousingSystem : MonoBehaviour
    {
        private const float CheckSeconds = 2f;
        private const float BedMatch = 0.5f;

        private Settlement _settlement;
        private float _nextCheck;

        public static HousingSystem Instance { get; private set; }

        /// <summary>A line for the HUD, already translated.</summary>
        public event Action<string> Message;

        private void Awake()
        {
            _settlement = GetComponent<Settlement>();
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + CheckSeconds;
            Refresh();
        }

        /// <summary>Looks again now (after a load, a finished build).</summary>
        public void Refresh()
        {
            Settlement village = _settlement != null ? _settlement : Settlement.Instance;
            NpcManager npcs = NpcManager.Instance;
            if (village == null || !village.IsFounded || npcs == null)
            {
                return;
            }

            // 1. Each plot's house and who lives in it now.
            foreach (HousePlot plot in HousePlot.All)
            {
                if (!plot.IsPlaced || !village.Contains(plot.transform.position))
                {
                    plot.HouseBed = null;
                    plot.Occupant = null;
                    continue;
                }

                plot.HouseBed = FindHouseBed(plot, village.Definition);
                plot.Occupant = plot.HouseBed != null ? ResidentOfBed(npcs, plot.HouseBed) : null;
            }

            // 2. Residents: keep a home that still stands, lose one that doesn't, move into a free one.
            foreach (NpcActor resident in npcs.Residents)
            {
                if (resident == null || resident.State == NpcLifeState.Dead || resident.Definition == null)
                {
                    continue;
                }

                NpcBrain brain = resident.GetComponent<NpcBrain>();
                if (brain.HomePosition.HasValue)
                {
                    if (HomeStillStands(brain.HomePosition.Value))
                    {
                        EnsureHomeStation(resident, brain.HomePosition.Value);
                        continue;
                    }

                    brain.HomePosition = null;
                    Message?.Invoke(Loc.F("{0} has lost their home.", resident.DisplayName));
                }

                HousePlot free = FreePlotFor(resident.Definition);
                if (free != null)
                {
                    brain.HomePosition = free.HouseBed.transform.position;
                    free.Occupant = resident;
                    Debug.Log($"[Housing] {resident.name} moved into the house at {free.transform.position:F1}.", resident);
                    Message?.Invoke(Loc.F("{0} has moved into a new house.", resident.DisplayName));
                    EnsureHomeStation(resident, brain.HomePosition.Value);
                }
            }
        }

        // ---- the trade's station in the home (developer 2026-12-19: "травница ставит свой стол в доме, в котором
        // поселится (или плотник ставит там стол автоматически)") ----

        private const float StationSearch = 2.6f;
        private const float StationStep = 0.5f;
        private const float StationFromBed = 1.3f;
        private const float HouseReach = 5f;
        private static readonly Collider[] StationOverlaps = new Collider[32];

        /// <summary>A resident whose trade has a home station (the herbalist's table) gets one in their house if it has
        /// none yet: under the roof by the bed, clear of the door and the furniture, with room in front to work.</summary>
        private void EnsureHomeStation(NpcActor resident, Vector3 bedPosition)
        {
            BuildingPieceDefinition station = resident.Definition.Trade != null ? resident.Definition.Trade.HomeStation : null;
            if (station == null || station.Prefab == null)
            {
                return;
            }

            foreach (BuildingPiece piece in BuildingPiece.AllPieces)
            {
                if (piece != null && piece.Definition == station && (piece.transform.position - bedPosition).sqrMagnitude < HouseReach * HouseReach)
                {
                    return; // already there
                }
            }

            Bed bed = Bed.FindNear(bedPosition, 1f);
            Quaternion bedTurn = bed != null ? Quaternion.Euler(0f, bed.transform.eulerAngles.y, 0f) : Quaternion.identity;
            if (!FindStationSpot(bedPosition, bedTurn, station, out Vector3 spot, out Quaternion turn))
            {
                Debug.LogWarning($"[Housing] No room for {station.Id} in {resident.name}'s house at {bedPosition:F1}.", resident);
                return;
            }

            PiecePlacer.Place(station, spot, turn);
            Debug.Log($"[Housing] {station.Id} set up in {resident.name}'s house at {spot:F1}.", resident);
            Message?.Invoke(Loc.F("The carpenter has set up {0} in {1}'s house.", station.DisplayName, resident.DisplayName));
        }

        private static bool FindStationSpot(Vector3 bed, Quaternion bedTurn, BuildingPieceDefinition station, out Vector3 spot, out Quaternion turn)
        {
            Bounds size = PrefabBounds(station.Prefab);
            spot = default;
            turn = Quaternion.identity;
            float best = float.MaxValue;
            for (float x = -StationSearch; x <= StationSearch; x += StationStep)
            {
                for (float z = -StationSearch; z <= StationSearch; z += StationStep)
                {
                    Vector3 probe = bed + bedTurn * new Vector3(x, 0f, z);
                    float distance = new Vector2(x, z).magnitude;
                    // On the floor the bed stands on (not on the bed or a chest), under the roof, off the doorway.
                    if (distance < StationFromBed || distance >= best || !FloorUnderRoof(probe, out Vector3 floor)
                        || Mathf.Abs(floor.y - bed.y) > 0.35f || NearDoor(floor))
                    {
                        continue;
                    }

                    for (int side = 0; side < 4; side++)
                    {
                        Quaternion facing = bedTurn * Quaternion.Euler(0f, side * 90f, 0f);
                        if (IsClear(floor, facing, size) && IsClear(floor + facing * Vector3.forward * 0.9f, facing, new Bounds(Vector3.up * 0.9f, new Vector3(0.6f, 1.6f, 0.5f))))
                        {
                            best = distance;
                            spot = floor;
                            turn = facing;
                            break;
                        }
                    }
                }
            }

            return best < float.MaxValue;
        }

        /// <summary>The floor (or ground) here, with a building piece over it (the roof).</summary>
        private static bool FloorUnderRoof(Vector3 probe, out Vector3 floor)
        {
            floor = probe;
            if (!Physics.Raycast(probe + Vector3.up * 1.2f, Vector3.down, out RaycastHit down, 2.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            floor = down.point;
            return Physics.Raycast(floor + Vector3.up * 0.3f, Vector3.up, out RaycastHit up, 5f, ~0, QueryTriggerInteraction.Ignore)
                && up.collider.GetComponentInParent<BuildingPiece>() != null;
        }

        private static bool NearDoor(Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(point, 1.6f, StationOverlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (StationOverlaps[i].GetComponentInParent<BuildingDoor>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Nothing solid in this box (bounds relative to the floor point, turned) - walls, the bed, furniture.</summary>
        private static bool IsClear(Vector3 floor, Quaternion turn, Bounds local)
        {
            Vector3 centre = floor + turn * local.center + Vector3.up * 0.06f;
            Vector3 half = local.extents - new Vector3(0f, 0.06f, 0f);
            int count = Physics.OverlapBoxNonAlloc(centre, half, StationOverlaps, turn, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = StationOverlaps[i];
                if (other.GetComponentInParent<NpcActor>() == null && other.GetComponentInParent<CharacterController>() == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static Bounds PrefabBounds(GameObject prefab)
        {
            var bounds = new Bounds(Vector3.up * 0.5f, new Vector3(1f, 1f, 0.6f));
            bool any = false;
            foreach (Collider collider in prefab.GetComponentsInChildren<Collider>())
            {
                if (collider.isTrigger || collider is not BoxCollider box)
                {
                    continue;
                }

                Vector3 centre = prefab.transform.InverseTransformPoint(box.transform.TransformPoint(box.center));
                Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
                var part = new Bounds(centre, size);
                if (!any)
                {
                    bounds = part;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(part);
                }
            }

            return bounds;
        }

        /// <summary>A plot whose house is ready and empty and that takes this kind of resident - their
        /// own trade's plot first, then one for anyone.</summary>
        public HousePlot FreePlotFor(NpcDefinition definition)
        {
            HousePlot anyone = null;
            foreach (HousePlot plot in HousePlot.All)
            {
                if (plot.HouseBed == null || plot.Occupant != null || !plot.Accepts(definition))
                {
                    continue;
                }

                if (plot.Trade == definition.Id)
                {
                    return plot;
                }

                anyone ??= plot;
            }

            return anyone;
        }

        /// <summary>A placed bed within the plot that is a home (roof, walls, door).</summary>
        public static Bed FindHouseBed(HousePlot plot, SettlementDefinition rules)
        {
            Bed best = null;
            float bestSqr = plot.Radius * plot.Radius;
            foreach (Bed bed in Bed.All)
            {
                if (bed == null || !bed.IsPlaced)
                {
                    continue;
                }

                Vector3 d = bed.transform.position - plot.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= bestSqr && IsHome(bed, rules))
                {
                    bestSqr = d.sqrMagnitude;
                    best = bed;
                }
            }

            return best;
        }

        /// <summary>A bed in a house: a roof over it, enough walls round it, a door near (the chief's
        /// house rules - ChiefHouseProbe).</summary>
        public static bool IsHome(Bed bed, SettlementDefinition rules)
        {
            if (rules == null || !bed.IsSheltered)
            {
                return false;
            }

            BuildingPiece piece = bed.GetComponent<BuildingPiece>();
            return ChiefHouseProbe.CountWalls(bed.transform.position, piece, rules) >= rules.WallRaysNeeded
                && ChiefHouseProbe.HasDoorNear(bed.transform.position, rules.DoorDistance);
        }

        private bool HomeStillStands(Vector3 bedPosition)
        {
            Settlement village = _settlement != null ? _settlement : Settlement.Instance;
            foreach (HousePlot plot in HousePlot.All)
            {
                if (plot.HouseBed != null && (plot.HouseBed.transform.position - bedPosition).sqrMagnitude < BedMatch * BedMatch)
                {
                    return true;
                }
            }

            // A home given by hand (console `npc home`) outside any plot stays while its bed is a home.
            Bed bed = Bed.FindNear(bedPosition, BedMatch);
            return bed != null && bed.IsPlaced && IsHome(bed, village != null ? village.Definition : null) && !OnAnyPlot(bed);
        }

        private static bool OnAnyPlot(Bed bed)
        {
            foreach (HousePlot plot in HousePlot.All)
            {
                Vector3 d = bed.transform.position - plot.transform.position;
                d.y = 0f;
                if (plot.IsPlaced && d.sqrMagnitude <= plot.Radius * plot.Radius)
                {
                    return true;
                }
            }

            return false;
        }

        private static NpcActor ResidentOfBed(NpcManager npcs, Bed bed)
        {
            foreach (NpcActor resident in npcs.Residents)
            {
                if (resident == null || resident.State == NpcLifeState.Dead)
                {
                    continue;
                }

                Vector3? home = resident.GetComponent<NpcBrain>().HomePosition;
                if (home.HasValue && (home.Value - bed.transform.position).sqrMagnitude < BedMatch * BedMatch)
                {
                    return resident;
                }
            }

            return null;
        }
    }
}
