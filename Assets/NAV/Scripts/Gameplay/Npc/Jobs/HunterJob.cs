using System.Collections.Generic;
using NAV.Gameplay.AI;
using NAV.Gameplay.Bosses;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>
    /// The hunter's day (VILLAGE_PLAN V8): out past the fence after game - neutral animals (deer) and the ones that
    /// leave people be until hurt (a peaceful boar); never predators, never a boss. A trip:
    /// <list type="number">
    /// <item>the nearest such animal outside the village, within RangeOutsideVillage past the fence;</item>
    /// <item>he stalks it to ShootRange with a clear line and looses real arrows (ArrowProjectile from the trade's
    /// ammo, ShotDamage) - a kill is his (Creature.KilledBy): no loot on the ground, no quest kill for the player;</item>
    /// <item>he walks to the carcass and butchers it: each of its loot drops with its chance x LootChanceMultiplier
    /// (less than the player gets);</item>
    /// <item>after 1-2 animals (or when there is no more game) he carries it home to the nearest community chest.</item>
    /// </list>
    /// A beast coming at him (a wolf, a boar he angered) - NpcBrain runs him home and stops the job. Nothing of it is
    /// saved - a load starts him afresh. Cooking at his own rack comes with the stations.
    /// </summary>
    [RequireComponent(typeof(NpcBrain), typeof(NpcLocomotion))]
    public class HunterJob : MonoBehaviour, INpcJob
    {
        private enum Step
        {
            Seek,
            Stalk,
            Aim,
            ToCarcass,
            Butcher,
            ToChest,
            ToRack,
            Cook,
            Rest,
        }

        private const float StalkTimeout = 70f;
        private const float RepathSeconds = 1f;
        private const float ArrowSpeed = 38f;
        private const float EyeHeight = 1.5f;
        private const float CarcassReach = 2f;
        private const float ButcherSeconds = 4f;
        private const float ChestReach = 2.2f;
        private const float WalkTimeout = 120f;
        private const float HomeRestSeconds = 15f;
        private const int MaxBlacklist = 16;

        private NpcBrain _brain;
        private NpcLocomotion _legs;
        private NpcTradeDefinition _trade;
        private Step _step = Step.Seek;
        private float _stepStarted;
        private float _nextAction;
        private float _restUntil;
        private string _status = "Waiting for work.";
        private readonly List<Creature> _blacklist = new();

        private int _tripTarget;
        private int _tripKills;
        private Creature _prey;
        private Vector3 _lastPath;
        private float _nextRepath;
        private Vector3 _carcass;
        private CreatureDefinition _carcassKind;
        private CommunityChest _chest;
        private readonly Dictionary<ItemDefinition, int> _carried = new();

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

        /// <summary>Butchering a kill: picking with the hands, the bow put away.</summary>
        public NpcWorkStyle? StyleNow => _step is Step.Butcher or Step.Cook ? NpcWorkStyle.Gather : (NpcWorkStyle?)null;

        /// <summary>Where the arrow leaves: the bow in his hand (NpcToolView sets it), else in front of his chest.</summary>
        public Transform ArrowOrigin { get; set; }

        /// <summary>An arrow was loosed now - the body plays the release (NpcToolView).</summary>
        public event System.Action Loosed;

        public void Configure(NpcTradeDefinition trade) => _trade = trade;

        private void Awake()
        {
            _brain = GetComponent<NpcBrain>();
            _legs = GetComponent<NpcLocomotion>();
        }

        public void Stop()
        {
            _prey = null;
            _step = _carried.Count > 0 ? Step.ToChest : Step.Seek;
            _chest = null;
            _legs.Stop();
        }

        /// <summary>A hunt's loot from the trade's AwayPrey (half the game in winter), then the cooking at his rack.</summary>
        public void WorkAway()
        {
            if (_trade == null || _trade.AwayPrey == null || NearestChest() == null)
            {
                return;
            }

            NAV.World.Seasons.SeasonSystem seasons = NAV.World.Seasons.SeasonSystem.Instance;
            bool winter = seasons != null && seasons.IsReady && seasons.CurrentSeason == NAV.World.Seasons.Season.Winter;
            int kills = winter ? 1 : _trade.RollTargetsPerTrip();
            int brought = 0;
            for (int i = 0; i < kills; i++)
            {
                foreach (ResourceNodeDrop drop in _trade.AwayPrey.LootDrops)
                {
                    if (drop.Item != null && Random.value <= drop.Chance * _trade.LootChanceMultiplier * (1f + Settlement.WorkBonus))
                    {
                        VillageStorage.Add(drop.Item, drop.Amount);
                        brought += drop.Amount;
                    }
                }
            }

            int cooked = 0;
            if (TradeStation.Nearest(NpcTradeKind.Hunter, _brain.HomePosition ?? transform.position) != null)
            {
                for (; cooked < _trade.CraftsPerTrip; cooked++)
                {
                    NAV.Gameplay.Crafting.RecipeDefinition dish = NextDish();
                    if (dish == null || !VillageStorage.TryTake(dish.Ingredients))
                    {
                        break;
                    }

                    VillageStorage.Add(dish.OutputItem, dish.OutputAmount);
                }
            }

            Debug.Log($"[Hunter] {name} (away) brought {brought} from {kills} kill(s), cooked {cooked}.", this);
        }

        public void Think()
        {
            if (_trade == null || _trade.Ammo == null || _trade.Ammo.Ammo == null || _trade.Ammo.Ammo.ProjectilePrefab == null)
            {
                Rest("I have no arrows to hunt with.", 60f);
                return;
            }

            switch (_step)
            {
                case Step.Seek: Seek(); break;
                case Step.Stalk: Stalk(); break;
                case Step.Aim: Aim(); break;
                case Step.ToCarcass: ToCarcass(); break;
                case Step.Butcher: Butcher(); break;
                case Step.ToChest: ToChest(); break;
                case Step.ToRack: ToRack(); break;
                case Step.Cook: Cook(); break;
                case Step.Rest: WaitOut(); break;
            }
        }

        // ---- finding game ----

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
                Rest("Where do I put the meat? We need a community chest.", _trade.RestSeconds);
                return;
            }

            if (_tripTarget == 0)
            {
                _tripTarget = _trade.RollTargetsPerTrip();
                _tripKills = 0;
            }

            _prey = FindPrey(village);
            if (_prey == null)
            {
                if (_carried.Count > 0)
                {
                    GoHome();
                }
                else
                {
                    Rest("No game near the village.", _trade.RestSeconds * 2f);
                }

                return;
            }

            _nextRepath = 0f;
            Go(Step.Stalk, "Stalking game.");
            _brain.SetJobState(NpcBrainState.Walking);
        }

        private Creature FindPrey(Settlement village)
        {
            float reach = village.Radius + _trade.RangeOutsideVillage;
            Creature best = null;
            float bestSqr = float.MaxValue;
            foreach (Creature creature in Creature.All)
            {
                if (!IsGame(creature) || _blacklist.Contains(creature))
                {
                    continue;
                }

                Vector3 flat = creature.transform.position - village.Centre;
                flat.y = 0f;
                float distance = flat.magnitude;
                if (distance <= village.Radius || distance > reach)
                {
                    continue; // inside the fence (not there) or too far
                }

                float sqr = (creature.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = creature;
                }
            }

            return best;
        }

        /// <summary>A neutral animal, or one that leaves people be until hurt (a peaceful boar) - never a predator or a boss.</summary>
        private static bool IsGame(Creature creature) =>
            creature != null && creature.IsAlive && !creature.IsRemoteCopy && creature.Definition != null
            && (!creature.Definition.IsHostile || creature.IsPeaceful)
            && creature.GetComponent<BossActor>() == null;

        // ---- the stalk and the shot ----

        private void Stalk()
        {
            if (!IsGame(_prey))
            {
                PreyGone();
                return;
            }

            Vector3 target = _prey.transform.position;
            float distance = Vector3.Distance(transform.position, target);
            if (distance <= _trade.ShootRange && ClearShot(_prey))
            {
                _legs.Stop();
                _nextAction = Time.time + _trade.SecondsPerHit; // drawing the bow
                Go(Step.Aim, "Taking aim.");
                _brain.SetJobState(NpcBrainState.Working);
                return;
            }

            if (Time.time - _stepStarted > StalkTimeout)
            {
                Blacklist(_prey);
                _prey = null;
                _step = Step.Seek;
                return;
            }

            if (Time.time >= _nextRepath && (!_legs.IsMoving || (target - _lastPath).sqrMagnitude > 9f))
            {
                _nextRepath = Time.time + RepathSeconds;
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 4f, NavMesh.AllAreas) && _legs.MoveTo(hit.position, false))
                {
                    _lastPath = target;
                }
                else if (!_legs.IsMoving)
                {
                    Blacklist(_prey);
                    _prey = null;
                    _step = Step.Seek;
                }
            }
        }

        private void Aim()
        {
            if (_prey == null || !_prey.IsAlive)
            {
                PreyGone();
                return;
            }

            _legs.FaceTowards(_prey.transform.position, 540f);
            if (Time.time < _nextAction)
            {
                return;
            }

            if (Vector3.Distance(transform.position, _prey.transform.position) > _trade.ShootRange * 1.2f || !ClearShot(_prey))
            {
                // It moved off - after it again.
                Go(Step.Stalk, "Stalking game.");
                _nextRepath = 0f;
                _brain.SetJobState(NpcBrainState.Walking);
                return;
            }

            Loose(_prey);
            _nextAction = Time.time + _trade.SecondsPerHit;
        }

        private void Loose(Creature prey)
        {
            // From the bow, a little in front of it (not from his head - 2026-12-19).
            Vector3 start = ArrowOrigin != null && ArrowOrigin.gameObject.activeInHierarchy
                ? ArrowOrigin.position + transform.forward * 0.25f
                : transform.position + Vector3.up * 1.3f + transform.forward * 0.5f;
            Vector3 aim = AimPoint(prey);
            float time = Vector3.Distance(start, aim) / ArrowSpeed;
            aim += Vector3.up * (0.5f * -Physics.gravity.y * time * time); // over the drop
            Vector3 velocity = (aim - start).normalized * ArrowSpeed;
            GameObject arrow = Instantiate(_trade.Ammo.Ammo.ProjectilePrefab, start, Quaternion.LookRotation(velocity));
            ArrowProjectile projectile = arrow.GetComponent<ArrowProjectile>();
            if (projectile == null)
            {
                projectile = arrow.AddComponent<ArrowProjectile>();
            }

            projectile.LaunchFromResident(transform, this, _trade.ShotDamage, velocity, Physics.DefaultRaycastLayers);
            Loosed?.Invoke();
        }

        private static Vector3 AimPoint(Creature prey)
        {
            Collider body = prey.GetComponent<Collider>();
            return body != null ? body.bounds.center : prey.transform.position + Vector3.up * 0.8f;
        }

        /// <summary>Nothing else (a tree, a person) between his eyes and the animal.</summary>
        private bool ClearShot(Creature prey)
        {
            Vector3 from = transform.position + Vector3.up * EyeHeight;
            Vector3 to = AimPoint(prey);
            Vector3 path = to - from;
            RaycastHit[] hits = Physics.RaycastAll(from, path.normalized, path.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            Collider first = null;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest)
                {
                    continue;
                }

                nearest = hit.distance;
                first = hit.collider;
            }

            return first == null || first.GetComponentInParent<Creature>() == prey;
        }

        /// <summary>The animal is dead or gone: his kill - to the carcass; anyone else's or fled - the next one.</summary>
        private void PreyGone()
        {
            if (_prey != null && !_prey.IsAlive && ReferenceEquals(_prey.KilledBy, this))
            {
                _carcass = _prey.transform.position;
                _carcassKind = _prey.Definition;
                _brain.Shout("Got it!");
                _legs.MoveTo(_carcass, false);
                Go(Step.ToCarcass, "Going to the kill.");
                _brain.SetJobState(NpcBrainState.Walking);
                _prey = null;
                return;
            }

            _prey = null;
            _step = Step.Seek;
        }

        // ---- the carcass ----

        private void ToCarcass()
        {
            bool there = _legs.IsAt(_carcass, CarcassReach) || (!_legs.IsMoving && _legs.IsAt(_carcass, CarcassReach + 2f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(_carcass, false)))
                {
                    KillDone(); // couldn't reach it - the meat is lost
                }

                return;
            }

            _legs.Stop();
            _legs.FaceTowards(_carcass, 360f);
            _nextAction = Time.time + ButcherSeconds;
            Go(Step.Butcher, "Butchering the kill.");
            _brain.SetJobState(NpcBrainState.Working);
        }

        private void Butcher()
        {
            if (Time.time < _nextAction)
            {
                return;
            }

            if (_carcassKind != null)
            {
                foreach (ResourceNodeDrop drop in _carcassKind.LootDrops)
                {
                    if (drop.Item != null && Random.value <= drop.Chance * _trade.LootChanceMultiplier * (1f + Settlement.WorkBonus))
                    {
                        _carried.TryGetValue(drop.Item, out int count);
                        _carried[drop.Item] = count + drop.Amount;
                    }
                }
            }

            KillDone();
        }

        private void KillDone()
        {
            _carcassKind = null;
            _tripKills++;
            if (_tripKills >= _tripTarget)
            {
                GoHome();
                return;
            }

            _step = Step.Seek;
        }

        // ---- home ----

        private void GoHome()
        {
            _chest = null;
            Go(Step.ToChest, "Carrying the game home.");
        }

        private void ToChest()
        {
            if (_chest == null || !_chest.IsPlaced)
            {
                _chest = NearestChest();
                if (_chest == null || !_legs.MoveTo(_chest.transform.position, false))
                {
                    Rest(_chest == null ? "Where do I put the meat? We need a community chest." : "I can't get to the chest.", _trade.RestSeconds);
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
            var brought = new System.Text.StringBuilder();
            foreach (KeyValuePair<ItemDefinition, int> pair in _carried)
            {
                int left = _chest.Contents.AddItem(pair.Key, pair.Value);
                if (left > 0)
                {
                    left = VillageStorage.Add(pair.Key, left);
                }

                full |= left > 0;
                brought.Append($" {pair.Value} {pair.Key.DisplayName};");
            }

            if (full)
            {
                _brain.Shout("The chests are full!");
            }

            Debug.Log($"[Hunter] {name} brought{(brought.Length > 0 ? brought.ToString() : " nothing")} after {_tripKills} kill(s).", this);
            _carried.Clear();
            _tripTarget = 0;
            _tripKills = 0;
            BeginCooking();
        }

        // ---- cooking at the rack (VILLAGE_PLAN V8) ----

        private const float CookSeconds = 8f;
        private TradeStation _rack;
        private int _cooked;

        /// <summary>After the meat is in the chests: to the drying rack while there is something to cook from them.</summary>
        private void BeginCooking()
        {
            _cooked = 0;
            if (NextDish() == null)
            {
                Rest("Back from the hunt.", HomeRestSeconds, false);
                return;
            }

            _rack = TradeStation.Nearest(NpcTradeKind.Hunter, _brain.HomePosition ?? transform.position);
            if (_rack == null)
            {
                Rest("I need a drying rack for the meat - build me one.", HomeRestSeconds);
                return;
            }

            if (!_legs.MoveTo(_rack.WorkSpot, false))
            {
                Rest("I can't get to my rack.", _trade.RestSeconds);
                return;
            }

            Go(Step.ToRack, "Going to the drying rack.");
            _brain.SetJobState(NpcBrainState.Walking);
        }

        /// <summary>Of the trade's dishes the chests can make, the one there is the least of.</summary>
        private NAV.Gameplay.Crafting.RecipeDefinition NextDish()
        {
            NAV.Gameplay.Crafting.RecipeDefinition best = null;
            int fewest = int.MaxValue;
            foreach (NAV.Gameplay.Crafting.RecipeDefinition recipe in _trade.Recipes)
            {
                if (recipe == null || recipe.OutputItem == null || !VillageStorage.Has(recipe.Ingredients))
                {
                    continue;
                }

                int have = VillageStorage.Count(recipe.OutputItem);
                if (have < fewest)
                {
                    fewest = have;
                    best = recipe;
                }
            }

            return best;
        }

        private void ToRack()
        {
            if (_rack == null || !_rack.IsPlaced)
            {
                BeginCooking();
                return;
            }

            Vector3 at = _rack.WorkSpot;
            bool there = _legs.IsAt(at, 0.8f) || (!_legs.IsMoving && _legs.IsAt(at, 2f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(at, false)))
                {
                    Rest("I can't get to my rack.", _trade.RestSeconds);
                }

                return;
            }

            _legs.Stop();
            _legs.FaceTowards(_rack.transform.position, 360f);
            _nextAction = Time.time + CookSeconds;
            Go(Step.Cook, "Cooking the meat.");
            _brain.SetJobState(NpcBrainState.Working);
        }

        private void Cook()
        {
            if (Time.time < _nextAction)
            {
                return;
            }

            NAV.Gameplay.Crafting.RecipeDefinition dish = NextDish();
            if (dish != null && VillageStorage.TryTake(dish.Ingredients))
            {
                VillageStorage.Add(dish.OutputItem, dish.OutputAmount);
                _cooked++;
                Debug.Log($"[Hunter] {name} cooked {dish.OutputAmount} {dish.OutputItem.DisplayName}.", this);
            }

            if (_cooked < _trade.CraftsPerTrip && NextDish() != null)
            {
                _nextAction = Time.time + CookSeconds;
                return;
            }

            _brain.Shout("Food's ready, in the chest.");
            Rest("Back from the hunt.", HomeRestSeconds, false);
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
                if (_step == Step.Seek)
                {
                    _blacklist.Clear(); // animals wander - try them again
                }
            }
        }

        private void Blacklist(Creature creature)
        {
            if (creature == null)
            {
                return;
            }

            _blacklist.Add(creature);
            if (_blacklist.Count > MaxBlacklist)
            {
                _blacklist.RemoveAt(0);
            }
        }
    }
}
