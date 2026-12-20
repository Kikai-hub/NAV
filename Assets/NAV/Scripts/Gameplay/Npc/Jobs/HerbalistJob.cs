using System.Collections.Generic;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>
    /// The herbalist's day (VILLAGE_PLAN V8):
    /// <list type="bullet">
    /// <item>first the people: a resident lying downed (bleeding out) - she runs to them and raises them; once a game
    /// day she also sees to the hurt ones (below 70 %) - TreatHealth back;</item>
    /// <item>else gathering: the herbs the world lays out (the trade's GatherItems - pickups, not the player's own drops)
    /// within the village's reach, picked by hand, 4-6 a trip; in winter they are under the snow - she stays in;</item>
    /// <item>home: the herbs into the community chest, then at her herb table (a TradeStation - a building piece; without one
    /// she asks for it) she brews from the chests' stock what the trade's recipes
    /// allow (the player's own remedy recipes - bandage, decoction, tea), CraftsPerTrip at most.</item>
    /// </list>
    /// Picking, brewing and treating play the gathering clip (bare hands). Nothing of it is saved.
    /// </summary>
    [RequireComponent(typeof(NpcBrain), typeof(NpcLocomotion))]
    public class HerbalistJob : MonoBehaviour, INpcJob
    {
        private enum Step
        {
            Seek,
            ToHerb,
            Pick,
            ToChest,
            ToTable,
            Brew,
            ToPatient,
            Treat,
            Rest,
        }

        private const float Reach = 1.6f;
        private const float ChestReach = 2.2f;
        private const float WalkTimeout = 90f;
        private const float BrewSeconds = 5f;
        private const float TreatSeconds = 4f;
        private const float HurtShare = 0.7f;
        private const float HomeRestSeconds = 15f;

        private NpcBrain _brain;
        private NpcLocomotion _legs;
        private NpcTradeDefinition _trade;
        private WorldClock _clock;
        private Step _step = Step.Seek;
        private float _stepStarted;
        private float _actionDone;
        private float _restUntil;
        private string _status = "Waiting for work.";
        private int _treatedDay = -1;

        private int _tripTarget;
        private int _picked;
        private ItemPickup _herb;
        private NpcActor _patient;
        private CommunityChest _chest;
        private TradeStation _table;
        private readonly Dictionary<ItemDefinition, int> _carried = new();
        private readonly List<ItemPickup> _skipped = new();

        public Vector3 Anchor
        {
            get
            {
                CommunityChest chest = NearestChest();
                if (chest != null)
                {
                    return chest.transform.position + chest.transform.forward * 1.5f;
                }

                Settlement village = Settlement.Instance;
                return village != null && village.IsFounded ? village.Centre : transform.position;
            }
        }

        public string Status => _status;

        /// <summary>Bare hands throughout - picking, brewing, treating all play the gathering clip.</summary>
        public NpcWorkStyle? StyleNow => null;

        public void Configure(NpcTradeDefinition trade) => _trade = trade;

        private void Awake()
        {
            _brain = GetComponent<NpcBrain>();
            _legs = GetComponent<NpcLocomotion>();
            _clock = FindAnyObjectByType<WorldClock>();
        }

        public void Stop()
        {
            _herb = null;
            _patient = null;
            _chest = null;
            _step = _carried.Count > 0 ? Step.ToChest : Step.Seek;
            _legs.Stop();
        }

        public void Think()
        {
            if (_trade == null)
            {
                Rest("I have no trade to follow.", 60f);
                return;
            }

            // The people first: a downed resident can't wait.
            if (_step != Step.ToPatient && _step != Step.Treat && FindPatient(true) is NpcActor downed)
            {
                BeginTreating(downed, "Hold on, I'm coming!");
                return;
            }

            switch (_step)
            {
                case Step.Seek: Seek(); break;
                case Step.ToHerb: ToHerb(); break;
                case Step.Pick: Pick(); break;
                case Step.ToChest: ToChest(); break;
                case Step.ToTable: ToTable(); break;
                case Step.Brew: Brew(); break;
                case Step.ToPatient: ToPatient(); break;
                case Step.Treat: Treat(); break;
                case Step.Rest: WaitOut(); break;
            }
        }

        // ---- the people ----

        /// <summary>A downed resident (downed), or - once a day - one hurt below HurtShare.</summary>
        private NpcActor FindPatient(bool downed)
        {
            NpcManager residents = NpcManager.Instance;
            Settlement village = Settlement.Instance;
            if (residents == null || village == null || !village.IsFounded)
            {
                return null;
            }

            float reach = village.Radius + _trade.RangeOutsideVillage;
            NpcActor best = null;
            float bestSqr = float.MaxValue;
            foreach (NpcActor actor in residents.Residents)
            {
                if (actor == null || actor.gameObject == gameObject)
                {
                    continue;
                }

                bool wanted = downed
                    ? actor.State == NpcLifeState.Downed
                    : actor.IsAlive && actor.CurrentHealth < actor.MaxHealth * HurtShare;
                Vector3 flat = actor.transform.position - village.Centre;
                flat.y = 0f;
                if (!wanted || flat.magnitude > reach)
                {
                    continue;
                }

                float sqr = (actor.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = actor;
                }
            }

            return best;
        }

        private void BeginTreating(NpcActor patient, string line)
        {
            _patient = patient;
            _herb = null;
            _brain.Shout(line);
            _legs.MoveTo(patient.transform.position, patient.State == NpcLifeState.Downed);
            Go(Step.ToPatient, NAV.Core.Localization.Loc.F("Going to treat {0}.", patient.DisplayName));
            _brain.SetJobState(NpcBrainState.Walking);
        }

        private void ToPatient()
        {
            if (_patient == null || (_patient.State != NpcLifeState.Downed && !_patient.IsAlive))
            {
                _patient = null;
                _step = Step.Seek;
                return;
            }

            Vector3 at = _patient.transform.position;
            if (_legs.IsAt(at, Reach + 0.4f) || (!_legs.IsMoving && _legs.IsAt(at, Reach + 1.5f)))
            {
                _legs.Stop();
                _legs.FaceTowards(at, 360f);
                _actionDone = Time.time + TreatSeconds;
                Go(Step.Treat, NAV.Core.Localization.Loc.F("Treating {0}.", _patient.DisplayName));
                _brain.SetJobState(NpcBrainState.Working);
                return;
            }

            if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(at, true)))
            {
                _patient = null;
                Rest("I can't get to them.", _trade.RestSeconds);
            }
            else if (!_legs.IsMoving)
            {
                _legs.MoveTo(at, _patient.State == NpcLifeState.Downed);
            }
        }

        private void Treat()
        {
            if (_patient == null)
            {
                _step = Step.Seek;
                return;
            }

            if (Time.time < _actionDone)
            {
                return;
            }

            if (_patient.State == NpcLifeState.Downed)
            {
                _patient.Recover(_trade.TreatHealth);
                _brain.Shout("There, there - you'll live.");
            }
            else if (_patient.IsAlive)
            {
                _patient.SetHealth(Mathf.Min(_patient.MaxHealth, _patient.CurrentHealth + _trade.TreatHealth));
                _brain.Shout("Mind that wound now.");
            }

            Debug.Log($"[Herbalist] {name} treated {_patient.name} ({_patient.CurrentHealth:0}/{_patient.MaxHealth:0}).", this);
            _patient = null;
            _step = _carried.Count > 0 ? Step.ToChest : Step.Seek;
            _brain.SetJobState(NpcBrainState.Idle);
        }

        // ---- gathering ----

        private void Seek()
        {
            Settlement village = Settlement.Instance;
            if (village == null || !village.IsFounded)
            {
                Rest("There is no village to work for.", 60f);
                return;
            }

            if (NearestChest() == null)
            {
                Rest("Where do I keep the herbs? We need a community chest.", _trade.RestSeconds);
                return;
            }

            // Once a game day she sees to the hurt.
            int day = _clock != null ? _clock.Day : 0;
            if (day != _treatedDay && FindPatient(false) is NpcActor hurt)
            {
                BeginTreating(hurt, "Let me see that wound.");
                return;
            }

            _treatedDay = day;
            SeasonSystem seasons = SeasonSystem.Instance;
            if (seasons != null && seasons.IsReady && seasons.CurrentSeason == Season.Winter)
            {
                if (_carried.Count > 0)
                {
                    GoHome();
                }
                else
                {
                    Rest("The herbs sleep under the snow.", _trade.RestSeconds * 2f);
                }

                return;
            }

            if (_tripTarget == 0)
            {
                _tripTarget = _trade.RollTargetsPerTrip();
                _picked = 0;
            }

            _herb = FindHerb(village);
            if (_herb == null)
            {
                if (_carried.Count > 0)
                {
                    GoHome();
                }
                else
                {
                    Rest("No herbs left near the village.", _trade.RestSeconds * 2f);
                }

                return;
            }

            if (!_legs.MoveTo(_herb.transform.position, false))
            {
                Skip(_herb);
                return;
            }

            Go(Step.ToHerb, "Gathering herbs.");
            _brain.SetJobState(NpcBrainState.Walking);
        }

        private ItemPickup FindHerb(Settlement village)
        {
            float reach = village.Radius + _trade.RangeOutsideVillage;
            ItemPickup best = null;
            float bestSqr = float.MaxValue;
            foreach (ItemPickup pickup in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
            {
                if (pickup == null || !pickup.isActiveAndEnabled || pickup.Quantity <= 0 || _skipped.Contains(pickup)
                    || ItemPickup.Dropped.Contains(pickup) || !IsHerb(pickup.Definition))
                {
                    continue; // only what grows - never what the player dropped
                }

                Vector3 flat = pickup.transform.position - village.Centre;
                flat.y = 0f;
                if (flat.magnitude > reach)
                {
                    continue;
                }

                float sqr = (pickup.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr && NavMesh.SamplePosition(pickup.transform.position, out NavMeshHit _, 2f, NavMesh.AllAreas))
                {
                    bestSqr = sqr;
                    best = pickup;
                }
            }

            return best;
        }

        private bool IsHerb(ItemDefinition item)
        {
            foreach (ItemDefinition herb in _trade.GatherItems)
            {
                if (herb == item)
                {
                    return true;
                }
            }

            return false;
        }

        private void ToHerb()
        {
            if (_herb == null || !_herb.isActiveAndEnabled)
            {
                _step = Step.Seek; // someone took it
                return;
            }

            Vector3 at = _herb.transform.position;
            if (_legs.IsAt(at, Reach) || (!_legs.IsMoving && _legs.IsAt(at, Reach + 1.2f)))
            {
                _legs.Stop();
                _legs.FaceTowards(at, 360f);
                _actionDone = Time.time + _trade.SecondsPerHit;
                Go(Step.Pick, "Picking herbs.");
                _brain.SetJobState(NpcBrainState.Working);
                return;
            }

            if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(at, false)))
            {
                Skip(_herb);
                _herb = null;
                _step = Step.Seek;
            }
        }

        private void Pick()
        {
            if (Time.time < _actionDone)
            {
                return;
            }

            if (_herb != null && _herb.isActiveAndEnabled && _herb.Quantity > 0)
            {
                _carried.TryGetValue(_herb.Definition, out int count);
                _carried[_herb.Definition] = count + Settlement.Boosted(_herb.Quantity);
                NAV.World.Plants.PlantRegrowth.Instance?.NotePicked(_herb); // it grows back in a few days
                _herb.gameObject.SetActive(false);
                Destroy(_herb.gameObject);
                _picked++;
            }

            _herb = null;
            _brain.SetJobState(NpcBrainState.Idle);
            if (_picked >= _tripTarget)
            {
                GoHome();
            }
            else
            {
                _step = Step.Seek;
            }
        }

        // ---- home: the chest and the brewing ----

        private void GoHome()
        {
            _chest = null;
            Go(Step.ToChest, "Carrying herbs home.");
        }

        private void ToChest()
        {
            if (_chest == null || !_chest.IsPlaced)
            {
                _chest = NearestChest();
                if (_chest == null || !_legs.MoveTo(_chest.transform.position, false))
                {
                    Rest(_chest == null ? "Where do I keep the herbs? We need a community chest." : "I can't get to the chest.", _trade.RestSeconds);
                    return;
                }

                _stepStarted = Time.time;
                _brain.SetJobState(NpcBrainState.Walking);
                return;
            }

            Vector3 chest = _chest.transform.position;
            bool there = _legs.IsAt(chest, ChestReach) || (!_legs.IsMoving && _legs.IsAt(chest, ChestReach + 1.5f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(chest, false)))
                {
                    Rest("I can't get to the chest.", _trade.RestSeconds);
                }

                return;
            }

            _legs.Stop();
            _legs.FaceTowards(chest, 360f);
            bool full = false;
            foreach (KeyValuePair<ItemDefinition, int> pair in _carried)
            {
                int left = _chest.Contents.AddItem(pair.Key, pair.Value);
                full |= (left > 0 ? VillageStorage.Add(pair.Key, left) : 0) > 0;
            }

            if (full)
            {
                _brain.Shout("The chests are full!");
            }

            _carried.Clear();
            _tripTarget = 0;
            _picked = 0;
            BeginBrewing();
        }

        /// <summary>To her table (developer 2026-12-19: "нет своего стола травницы") - without one she asks for it.</summary>
        private void BeginBrewing()
        {
            // Her own, in her house (set up there when she moved in), else any in the village.
            _table = TradeStation.Nearest(NpcTradeKind.Herbalist, _brain.HomePosition ?? transform.position);
            if (_table == null)
            {
                Rest("I need a herbalist's table to brew remedies - build me one.", HomeRestSeconds);
                return;
            }

            if (!_legs.MoveTo(_table.WorkSpot, false))
            {
                Rest("I can't get to my table.", _trade.RestSeconds);
                return;
            }

            Go(Step.ToTable, "Going to the herb table.");
            _brain.SetJobState(NpcBrainState.Walking);
        }

        private void ToTable()
        {
            if (_table == null || !_table.IsPlaced)
            {
                _table = null;
                BeginBrewing();
                return;
            }

            Vector3 at = _table.WorkSpot;
            bool there = _legs.IsAt(at, 0.8f) || (!_legs.IsMoving && _legs.IsAt(at, 2f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(at, false)))
                {
                    Rest("I can't get to my table.", _trade.RestSeconds);
                }

                return;
            }

            _legs.Stop();
            _legs.FaceTowards(_table.transform.position, 360f);
            _actionDone = Time.time + BrewSeconds;
            Go(Step.Brew, "Brewing remedies.");
            _brain.SetJobState(NpcBrainState.Working);
        }

        private void Brew()
        {
            if (Time.time < _actionDone)
            {
                return;
            }

            int made = BrewFromStock(out string brewed);
            if (made > 0)
            {
                _brain.Shout("Fresh remedies in the chest.");
            }

            Debug.Log($"[Herbalist] {name} brewed{(made > 0 ? brewed : " nothing (not enough herbs)")}.", this);
            Rest("Back from the meadows.", HomeRestSeconds, false);
        }

        /// <summary>Up to CraftsPerTrip remedies from the chests' stock; returns how many, and names them.</summary>
        private int BrewFromStock(out string names)
        {
            int made = 0;
            var brewed = new System.Text.StringBuilder();
            foreach (RecipeDefinition recipe in _trade.Recipes)
            {
                if (made >= _trade.CraftsPerTrip || recipe == null || recipe.OutputItem == null)
                {
                    continue;
                }

                if (VillageStorage.TryTake(recipe.Ingredients))
                {
                    VillageStorage.Add(recipe.OutputItem, recipe.OutputAmount);
                    brewed.Append($" {recipe.OutputAmount} {recipe.OutputItem.DisplayName};");
                    made++;
                }
            }

            names = brewed.ToString();
            return made;
        }

        // ---- away from the player ----

        /// <summary>A trip's herbs (none in winter), then the brewing at her table.</summary>
        public void WorkAway()
        {
            if (_trade == null || _trade.GatherItems.Count == 0 || NearestChest() == null)
            {
                return;
            }

            SeasonSystem seasons = SeasonSystem.Instance;
            int picked = 0;
            if (seasons == null || !seasons.IsReady || seasons.CurrentSeason != Season.Winter)
            {
                picked = _trade.RollTargetsPerTrip();
                for (int i = 0; i < picked; i++)
                {
                    VillageStorage.Add(_trade.GatherItems[Random.Range(0, _trade.GatherItems.Count)], Settlement.Boosted(1));
                }
            }

            int made = TradeStation.Nearest(NpcTradeKind.Herbalist, _brain.HomePosition ?? transform.position) != null
                ? BrewFromStock(out _) : 0;
            Debug.Log($"[Herbalist] {name} (away) picked {picked}, brewed {made}.", this);
        }

        // ---- helpers ----

        private CommunityChest NearestChest()
        {
            Settlement village = Settlement.Instance;
            CommunityChest best = null;
            float bestSqr = float.MaxValue;
            foreach (CommunityChest chest in CommunityChest.All)
            {
                if (chest == null || !chest.IsPlaced || chest.Contents == null || village == null || !village.Contains(chest.transform.position))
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

            return best;
        }

        private void Go(Step step, string status)
        {
            _step = step;
            _stepStarted = Time.time;
            _status = status;
        }

        private void Rest(string reason, float seconds, bool shout = true)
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

        private void WaitOut()
        {
            if (Time.time >= _restUntil)
            {
                _step = _carried.Count > 0 ? Step.ToChest : Step.Seek;
                _chest = null;
                _skipped.Clear();
            }
        }

        private void Skip(ItemPickup pickup)
        {
            if (pickup != null && !_skipped.Contains(pickup))
            {
                _skipped.Add(pickup);
            }
        }
    }
}
