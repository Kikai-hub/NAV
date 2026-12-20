using System.Collections.Generic;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using UnityEngine;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>
    /// The carpenter between houses (VILLAGE_PLAN V8): a building site always comes first (ConstructionSystem gives
    /// him a WorkPosition, NpcBrain then leaves this job). With no site he keeps the village stocked: at his workbench
    /// (a TradeStation, set up in his house when he moves in) he makes, from the community chests' stock, whatever
    /// of the trade's Stock list has fewer than its Keep in the chests - arrows, axes, hammers - one making at a time.
    /// Nothing needed: he rests; something needed but no wood for it: he says so. The materials of one house are never
    /// touched (developer, 2026-12-19: "держи запас") - only what lies over that goes into stock. Nothing is saved.
    /// </summary>
    [RequireComponent(typeof(NpcBrain), typeof(NpcLocomotion))]
    public class CarpenterJob : MonoBehaviour, INpcJob
    {
        private enum Step
        {
            Pick,
            ToStation,
            Make,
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
            _step = Step.Pick;
            _status = "Waiting for work."; // a building site, the evening, fear
            _legs.Stop();
        }

        /// <summary>With a building site: a few pieces of the house. Without: one thing for the stock at his bench.</summary>
        public void WorkAway()
        {
            ConstructionSystem construction = ConstructionSystem.Instance;
            if (_trade == null || VillageStorage.ChestCount == 0)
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
                case Step.Rest:
                    if (_asking)
                    {
                        _brain.Ask(_status, 2f);
                    }

                    if (Time.time >= _restUntil)
                    {
                        _step = Step.Pick;
                    }

                    break;
            }
        }

        private void Pick()
        {
            Settlement village = Settlement.Instance;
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
