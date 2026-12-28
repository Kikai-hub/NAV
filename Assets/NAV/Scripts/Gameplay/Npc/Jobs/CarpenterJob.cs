using System.Collections.Generic;
using NAV.Gameplay.Building;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>
    /// The carpenter between houses (VILLAGE_PLAN V8): a building site always comes first (ConstructionSystem gives
    /// him a WorkPosition, NpcBrain then leaves this job). With no site he keeps the village stocked: at his workbench
    /// (a TradeStation, set up in his house when he moves in) he makes, from the community chests' stock, whatever
    /// of the trade's Stock list has fewer than its Keep in the chests - arrows, axes, hammers - one making at a time.
    /// Nothing needed: he rests; something needed but no wood for it: he says so. The materials of one house are never
    /// touched (developer, 2026-12-19: "держи запас") - only what lies over that goes into stock. Nothing is saved.
    ///
    /// Repairs (2026-12-28) come before the stock, and before a site that waits for materials: every damaged piece
    /// inside the village, whoever built it - the ones beside him first, then the worst off - he walks to and mends
    /// (BuildingPiece.Repair), for nothing, like the player's hammer. What stands outside the village is the player's.
    /// </summary>
    [RequireComponent(typeof(NpcBrain), typeof(NpcLocomotion))]
    public class CarpenterJob : MonoBehaviour, INpcJob
    {
        private enum Step
        {
            Pick,
            ToStation,
            Make,
            ToDamage,
            Mend,
            Rest,
        }

        private const float WalkTimeout = 60f;
        private const int AwayPieces = 4;
        private const float StockedRestSeconds = 60f;

        private NpcBrain _brain;
        private NpcLocomotion _legs;
        private NpcTradeDefinition _trade;
        private Step _step = Step.Pick;
        private float _stepStarted;
        private float _done;
        private float _restUntil;
        private string _status = "Waiting for work.";
        private TradeStation _station;
        private RecipeDefinition _making;
        private bool _asking;

        // Pieces within this of him (flat, m) are mended before a worse one across the village.
        private const float NearbyDamage = 5f;
        // From how far (flat, m) he can work on a piece - a roof is mended from below.
        private const float MendReach = 3f;
        private const float UnreachableSeconds = 120f;
        private const float DamageCheckSeconds = 1f;
        private BuildingPiece _damaged;
        private Vector3 _mendSpot;
        private readonly Dictionary<BuildingPiece, float> _unreachable = new();
        private static float _nextDamageCheck;
        private static bool _needsRepair;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDamageCheck()
        {
            _nextDamageCheck = 0f;
            _needsRepair = false;
        }

        /// <summary>Some piece inside the village is damaged (looked up once a second).</summary>
        public static bool VillageNeedsRepair
        {
            get
            {
                if (Time.time >= _nextDamageCheck)
                {
                    _nextDamageCheck = Time.time + DamageCheckSeconds;
                    _needsRepair = BuildingPiece.AllPieces.Exists(IsVillageDamage);
                }

                return _needsRepair;
            }
        }

        // A little wear (rain) isn't worth his while.
        private const float WornShare = 0.8f;

        private static bool IsVillageDamage(BuildingPiece piece) => piece != null && piece.IsDamaged && piece.HealthShare < WornShare
            && Settlement.Instance != null && Settlement.Instance.Contains(piece.transform.position);

        public Vector3 Anchor => _station != null ? _station.WorkSpot : NearestChestSpot();

        public string Status => _status;

        public NpcWorkStyle? StyleNow => null;

        public void Configure(NpcTradeDefinition trade) => _trade = trade;

        private void Awake()
        {
            _brain = GetComponent<NpcBrain>();
            _legs = GetComponent<NpcLocomotion>();
        }

        public void Stop()
        {
            _asking = false;
            _brain.StopAsking();
            _making = null;
            _damaged = null;
            _step = Step.Pick;
            _status = "Waiting for work."; // a building site, the evening, fear
            _legs.Stop();
        }

        /// <summary>With a building site: a few pieces of the house. Without: a few repairs, or else one thing for the
        /// stock at his bench.</summary>
        public void WorkAway()
        {
            ConstructionSystem construction = ConstructionSystem.Instance;
            if (_trade == null)
            {
                return;
            }

            if (!_brain.WorkPosition.HasValue)
            {
                int mended = 0;
                while (mended < AwayPieces && FindDamage(false) is BuildingPiece piece)
                {
                    piece.Repair();
                    mended++;
                }

                if (mended > 0)
                {
                    Debug.Log($"[Carpenter] {name} (away) mended {mended} piece(s).", this);
                    return;
                }
            }

            if (VillageStorage.ChestCount == 0)
            {
                return;
            }

            if (_brain.WorkPosition.HasValue)
            {
                int built = construction != null ? construction.BuildAway(_brain, AwayPieces) : 0;
                Debug.Log($"[Carpenter] {name} (away) built {built} piece(s).", this);
                return;
            }

            if (TradeStation.Nearest(NpcTradeKind.Carpenter, _brain.HomePosition ?? transform.position) == null)
            {
                return;
            }

            Dictionary<ItemDefinition, int> reserve = HouseReserve();
            foreach (NpcStockTarget target in _trade.Stock)
            {
                if (target == null || target.Recipe == null || target.Recipe.OutputItem == null
                    || VillageStorage.Count(target.Recipe.OutputItem) >= target.Keep
                    || !Spare(target.Recipe, reserve) || !VillageStorage.TryTake(target.Recipe.Ingredients))
                {
                    continue;
                }

                VillageStorage.Add(target.Recipe.OutputItem, target.Recipe.OutputAmount);
                Debug.Log($"[Carpenter] {name} (away) made {target.Recipe.OutputAmount} {target.Recipe.OutputItem.DisplayName}.", this);
                return;
            }
        }

        public void Think()
        {
            if (_trade == null)
            {
                Rest("I have no trade to follow.", 60f, true);
                return;
            }

            switch (_step)
            {
                case Step.Pick: Pick(); break;
                case Step.ToStation: ToStation(); break;
                case Step.Make: Make(); break;
                case Step.ToDamage: ToDamage(); break;
                case Step.Mend: Mend(); break;
                case Step.Rest:
                    if (_asking)
                    {
                        _brain.Ask(_status, 2f);
                    }

                    if (Time.time >= _restUntil || (VillageNeedsRepair && FindDamage(true) != null))
                    {
                        _step = Step.Pick;
                    }

                    break;
            }
        }

        private void Pick()
        {
            Settlement village = Settlement.Instance;
            if (TryGoMend())
            {
                return;
            }

            if (village == null || !village.IsFounded || VillageStorage.ChestCount == 0)
            {
                Rest("Without a community chest I have nothing to work from.", _trade.RestSeconds, true);
                return;
            }

            _station = TradeStation.Nearest(NpcTradeKind.Carpenter, _brain.HomePosition ?? transform.position);
            if (_station == null)
            {
                Rest("I need my workbench - build me one.", _trade.RestSeconds, true);
                return;
            }

            _asking = false;
            RecipeDefinition wanted = null;
            RecipeDefinition short_ = null;
            Dictionary<ItemDefinition, int> reserve = HouseReserve();
            foreach (NpcStockTarget target in _trade.Stock)
            {
                if (target == null || target.Recipe == null || target.Recipe.OutputItem == null
                    || VillageStorage.Count(target.Recipe.OutputItem) >= target.Keep)
                {
                    continue;
                }

                if (Spare(target.Recipe, reserve))
                {
                    wanted = target.Recipe;
                    break;
                }

                short_ ??= target.Recipe;
            }

            if (wanted == null)
            {
                if (short_ != null)
                {
                    // Not there at all, or only what the house keeps.
                    string line = VillageStorage.Has(short_.Ingredients)
                        ? "Not enough to spare for {0} - I keep a house's worth."
                        : "Not enough in the chests for {0}.";
                    Rest(NAV.Core.Localization.Loc.F(line, short_.OutputItem.DisplayName), _trade.RestSeconds, false);
                    _asking = true; // he asks with a gesture until materials come (Ask says the line)
                }
                else
                {
                    Rest("All stocked up.", StockedRestSeconds, true);
                }

                return;
            }

            _making = wanted;
            if (!_legs.MoveTo(_station.WorkSpot, false))
            {
                Rest("I can't get to my workbench.", _trade.RestSeconds, true);
                return;
            }

            Go(Step.ToStation, NAV.Core.Localization.Loc.F("Making {0}.", wanted.OutputItem.DisplayName));
            _brain.SetJobState(NpcBrainState.Walking);
        }

        private void ToStation()
        {
            if (_station == null || !_station.IsPlaced)
            {
                _step = Step.Pick;
                return;
            }

            Vector3 at = _station.WorkSpot;
            bool there = _legs.IsAt(at, 0.8f) || (!_legs.IsMoving && _legs.IsAt(at, 2f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(at, false)))
                {
                    Rest("I can't get to my workbench.", _trade.RestSeconds, true);
                }

                return;
            }

            _legs.Stop();
            _legs.FaceTowards(_station.transform.position, 360f);
            _done = Time.time + _trade.MakeSeconds / (1f + Settlement.WorkBonus);
            Go(Step.Make, _status);
            _brain.SetJobState(NpcBrainState.Working);
        }

        private void Make()
        {
            if (_station != null)
            {
                _legs.FaceTowards(_station.transform.position, 360f);
            }

            if (Time.time < _done)
            {
                return;
            }

            if (_making != null && Spare(_making, HouseReserve()) && VillageStorage.TryTake(_making.Ingredients))
            {
                int left = VillageStorage.Add(_making.OutputItem, _making.OutputAmount);
                Debug.Log($"[Carpenter] {name} made {_making.OutputAmount - left} {_making.OutputItem.DisplayName} for the community chests.", this);
                if (left > 0)
                {
                    _brain.Shout("The chests are full!");
                }
            }

            _making = null;
            _step = Step.Pick;
            _brain.SetJobState(NpcBrainState.Idle);
        }

        // ---- repairs ----

        /// <summary>The damaged piece to see to next: one close by, else the worst off. reachable: leaves out those he
        /// lately found no way to.</summary>
        private BuildingPiece FindDamage(bool reachable)
        {
            BuildingPiece best = null;
            float bestScore = float.MaxValue;
            foreach (BuildingPiece piece in BuildingPiece.AllPieces)
            {
                if (!IsVillageDamage(piece) || (reachable && _unreachable.TryGetValue(piece, out float until) && Time.time < until))
                {
                    continue;
                }

                Vector3 flat = piece.transform.position - transform.position;
                flat.y = 0f;
                float score = piece.HealthShare + (flat.sqrMagnitude <= NearbyDamage * NearbyDamage ? 0f : 1f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = piece;
                }
            }

            return best;
        }

        private bool TryGoMend()
        {
            while (FindDamage(true) is BuildingPiece piece)
            {
                if (FindMendSpot(piece, out Vector3 spot) && _legs.MoveTo(spot, false))
                {
                    _asking = false;
                    _brain.StopAsking();
                    _damaged = piece;
                    _mendSpot = spot;
                    Go(Step.ToDamage, NAV.Core.Localization.Loc.F("Mending: {0}.", piece.Definition.DisplayName));
                    _brain.SetJobState(NpcBrainState.Walking);
                    return true;
                }

                GiveUpOn(piece);
            }

            return false;
        }

        private void GiveUpOn(BuildingPiece piece)
        {
            // The destroyed ones go with it, so the list doesn't grow.
            foreach (BuildingPiece gone in new List<BuildingPiece>(_unreachable.Keys))
            {
                if (gone == null)
                {
                    _unreachable.Remove(gone);
                }
            }

            _unreachable[piece] = Time.time + UnreachableSeconds;
        }

        /// <summary>Ground he can walk to beside the piece, the nearest to him of eight ways round.</summary>
        private bool FindMendSpot(BuildingPiece piece, out Vector3 spot)
        {
            spot = default;
            Vector3 middle = piece.transform.position;
            float best = float.MaxValue;
            var path = new NavMeshPath();
            for (int i = 0; i < 16; i++)
            {
                // Round it closely, then a step farther out.
                Vector3 probe = middle + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (i < 8 ? 1.2f : 2.2f);
                if (ConstructionSystem.GroundHeight(probe, out float ground))
                {
                    probe.y = ground;
                }

                if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                {
                    continue;
                }

                Vector3 flat = hit.position - middle;
                flat.y = 0f;
                float distance = (hit.position - transform.position).sqrMagnitude;
                if (distance >= best || flat.sqrMagnitude > MendReach * MendReach
                    || !NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                {
                    continue;
                }

                best = distance;
                spot = hit.position;
            }

            return best < float.MaxValue;
        }

        private bool DamageGone => _damaged == null || !_damaged.IsPlaced || !_damaged.IsDamaged;

        private void ToDamage()
        {
            if (DamageGone)
            {
                _step = Step.Pick; // the player was quicker, or it fell
                return;
            }

            if (!_legs.IsAt(_mendSpot, 0.8f) && (_legs.IsMoving || !_legs.IsAt(_mendSpot, 1.6f)))
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(_mendSpot, false)))
                {
                    GiveUpOn(_damaged);
                    _step = Step.Pick;
                }

                return;
            }

            _legs.Stop();
            _done = Time.time + _trade.RepairSeconds / (1f + Settlement.WorkBonus);
            Go(Step.Mend, _status);
            _brain.SetJobState(NpcBrainState.Working);
        }

        private void Mend()
        {
            if (DamageGone)
            {
                _step = Step.Pick;
                return;
            }

            _legs.FaceTowards(_damaged.transform.position, 360f);
            if (Time.time < _done)
            {
                return;
            }

            _damaged.Repair();
            Debug.Log($"[Carpenter] {name} mended {_damaged.Definition.Id} at {_damaged.transform.position:F0}.", this);
            _damaged = null;
            _step = Step.Pick;
            _brain.SetJobState(NpcBrainState.Idle);
        }

        /// <summary>What one house costs (the dearest blueprint per material) - kept in the chests for building.</summary>
        private static Dictionary<ItemDefinition, int> HouseReserve()
        {
            var reserve = new Dictionary<ItemDefinition, int>();
            ConstructionSystem construction = ConstructionSystem.Instance;
            if (construction == null)
            {
                return reserve;
            }

            foreach (HouseBlueprint blueprint in construction.Blueprints)
            {
                if (blueprint == null)
                {
                    continue;
                }

                foreach (KeyValuePair<ItemDefinition, int> cost in blueprint.TotalCost(construction.Pieces))
                {
                    reserve.TryGetValue(cost.Key, out int amount);
                    reserve[cost.Key] = Mathf.Max(amount, cost.Value);
                }
            }

            return reserve;
        }

        /// <summary>The chests hold the recipe's ingredients over and above the house reserve.</summary>
        private static bool Spare(RecipeDefinition recipe, Dictionary<ItemDefinition, int> reserve)
        {
            foreach (RecipeIngredient ingredient in recipe.Ingredients)
            {
                if (ingredient.Item == null)
                {
                    continue;
                }

                reserve.TryGetValue(ingredient.Item, out int kept);
                if (VillageStorage.Count(ingredient.Item) - ingredient.Amount < kept)
                {
                    return false;
                }
            }

            return true;
        }

        private Vector3 NearestChestSpot()
        {
            CommunityChest best = null;
            float bestSqr = float.MaxValue;
            foreach (CommunityChest chest in CommunityChest.All)
            {
                if (chest == null || !chest.IsPlaced)
                {
                    continue;
                }

                float sqr = (chest.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = chest;
                }
            }

            return best != null ? best.transform.position + best.transform.forward * 1.5f : transform.position;
        }

        private void Go(Step step, string status)
        {
            _step = step;
            _stepStarted = Time.time;
            _status = status;
        }

        private void Rest(string reason, float seconds, bool shout)
        {
            if (shout && (_step != Step.Rest || _status != reason))
            {
                _brain.Shout(reason);
            }

            _status = reason;
            _step = Step.Rest;
            _restUntil = Time.time + seconds;
            _legs.MoveTo(Anchor, false);
            _brain.SetJobState(NpcBrainState.Idle);
        }
    }
}
