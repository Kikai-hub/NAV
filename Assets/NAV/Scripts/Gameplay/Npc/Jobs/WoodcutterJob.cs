using System.Collections.Generic;
using NAV.Gameplay.Building;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Items;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using NAV.World.Seasons;
using NAV.World.Trees;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>
    /// The woodcutter's day (VILLAGE_PLAN V8; developer 2026-12-19: "лесоруб сам ходил вне участка в лес и возвращался
    /// после добычи 2-3 деревьев", "убирал пни"). He goes out past the fence into the forest - never fells inside the
    /// village - and on each trip:
    /// <list type="number">
    /// <item>picks the nearest grown tree outside the fence (up to RangeOutsideVillage past it, off the fence line, away
    /// from buildings, reachable on the NavMesh); the next tree of the trip is the nearest to where he stands;</item>
    /// <item>fells it blow by blow - the trunk falls as for the player but leaves no logs and gives the player nothing
    /// (FelledByNpc); after it lands he "splits" it into 1-2 wood he carries;</item>
    /// <item>uproots the stump and plants a sapling in its place - the tree's own (always one for him), or, for a kind
    /// without saplings, one of the spares he took from the community chests (no spare = he leaves such trees be);</item>
    /// <item>after 2-3 trees he walks home and puts the wood (and any sapling he couldn't plant - frozen ground in winter,
    /// no room) into the nearest community chest, rests a little and sets out again.</item>
    /// </list>
    /// No chest, no trees: he says so and rests. Nothing of it is saved - a load starts him afresh.
    /// </summary>
    [RequireComponent(typeof(NpcBrain), typeof(NpcLocomotion))]
    public class WoodcutterJob : MonoBehaviour, INpcJob
    {
        private enum Step
        {
            Seek,
            ToTree,
            Chop,
            WatchFall,
            Uproot,
            ToPlant,
            ToChest,
            Rest,
        }

        private const float StandOff = 1.3f;
        private const float WalkTimeout = 60f;
        private const float FallSeconds = 5f;
        private const float ChestReach = 2.2f;
        private const float PlantReach = 1.6f;
        private const float FenceMargin = 4f;
        private const float HomeRestSeconds = 12f;
        private const int PlantTries = 16;
        private const int MaxBlacklist = 32;

        private static readonly Collider[] Overlaps = new Collider[2048];
        private static readonly Collider[] Nearby = new Collider[64];

        private NpcBrain _brain;
        private NpcLocomotion _legs;
        private NpcTradeDefinition _trade;
        private Step _step = Step.Seek;
        private float _stepStarted;
        private float _nextHit;
        private string _status = "Waiting for work.";
        private float _restUntil;
        private readonly List<ResourceNode> _blacklist = new();

        // The trip out.
        private int _tripTarget;
        private int _tripFelled;
        private int _carriedWood;
        private readonly List<ItemDefinition> _spares = new();          // saplings taken from the chests for trees without their own
        private readonly List<ItemDefinition> _carriedSaplings = new(); // saplings he couldn't plant - back to the chests

        // The tree under the axe.
        private ResourceNode _tree;
        private Vector3 _treeSpot;
        private Vector3 _stand;
        private TreeSpeciesDefinition _species;
        private bool _usesSpare;
        private List<GameObject> _fallen;
        private GameObject _stumpObject;
        private int _stumpHitsLeft;
        private ItemDefinition _sapling;
        private TreeSpeciesDefinition _plantSpecies;
        private Vector3 _plantAt;
        private CommunityChest _chest;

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

        public NpcWorkStyle? StyleNow => null;

        /// <summary>A blow of the axe landed here (tree or stump) - sound and chips (VillageAudio).</summary>
        public event System.Action<Vector3> Struck;

        public void Configure(NpcTradeDefinition trade) => _trade = trade;

        private void Awake()
        {
            _brain = GetComponent<NpcBrain>();
            _legs = GetComponent<NpcLocomotion>();
        }

        private void OnEnable() => ResourceNode.StagesSpawned += HandleStagesSpawned;

        private void OnDisable()
        {
            ResourceNode.StagesSpawned -= HandleStagesSpawned;
            ClearFallen();
        }

        public void Stop()
        {
            // What he carries stays with him for the next working day; a tree half felled waits.
            ClearFallen();
            _tree = null;
            _step = HasLoad ? Step.ToChest : Step.Seek;
            _chest = null;
            _legs.Stop();
        }

        /// <summary>A trip's wood. The trees themselves stay (nobody sees the forest; no stumps, no saplings).</summary>
        public void WorkAway()
        {
            if (_trade == null || _trade.YieldItem == null || NearestChest() == null)
            {
                return;
            }

            int trees = _trade.RollTargetsPerTrip();
            int wood = 0;
            for (int i = 0; i < trees; i++)
            {
                wood += Settlement.Boosted(_trade.RollYield());
            }

            VillageStorage.Add(_trade.YieldItem, wood);
            Debug.Log($"[Woodcutter] {name} (away) brought {wood} {_trade.YieldItem.DisplayName}.", this);
        }

        public void Think()
        {
            if (_trade == null)
            {
                Rest("I have no trade to follow.", 60f);
                return;
            }

            switch (_step)
            {
                case Step.Seek: Seek(); break;
                case Step.ToTree: WalkToTree(); break;
                case Step.Chop: Chop(); break;
                case Step.WatchFall: WatchFall(); break;
                case Step.Uproot: Uproot(); break;
                case Step.ToPlant: ToPlant(); break;
                case Step.ToChest: ToChest(); break;
                case Step.Rest: WaitOut(); break;
            }
        }

        private bool HasLoad => _carriedWood > 0 || _carriedSaplings.Count > 0 || _spares.Count > 0;

        // ---- finding a tree ----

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
                Rest("Where do I put the wood? We need a community chest.", _trade.RestSeconds);
                return;
            }

            if (_tripTarget == 0)
            {
                BeginTrip();
            }

            ResourceNode tree = FindTree(village, out TreeSpeciesDefinition species, out Vector3 stand);
            if (tree == null)
            {
                if (_tripFelled > 0 || _carriedWood > 0 || _carriedSaplings.Count > 0)
                {
                    GoHome(); // what he has, he brings in
                }
                else
                {
                    Rest("No grown trees in the forest near the village.", _trade.RestSeconds * 2f);
                }

                return;
            }

            _tree = tree;
            _species = species;
            _usesSpare = species == null || species.SaplingItem == null;
            _treeSpot = tree.transform.position;
            _stand = stand;
            if (_legs.MoveTo(stand, false))
            {
                Go(Step.ToTree, _tripFelled == 0 ? "Going to the forest." : "Going to the next tree.");
                _brain.SetJobState(NpcBrainState.Walking);
            }
            else
            {
                Blacklist(tree);
            }
        }

        /// <summary>A new trip: how many trees, and spare saplings for kinds without their own.</summary>
        private void BeginTrip()
        {
            _tripTarget = _trade.RollTargetsPerTrip();
            _tripFelled = 0;
            TreeGrowthSystem trees = TreeGrowthSystem.Instance;
            while (trees != null && _spares.Count < _tripTarget)
            {
                TreeSpeciesDefinition kind = SaplingInStock(trees);
                if (kind == null || !VillageStorage.Take(kind.SaplingItem, 1))
                {
                    break;
                }

                _spares.Add(kind.SaplingItem);
            }
        }

        private ResourceNode FindTree(Settlement village, out TreeSpeciesDefinition species, out Vector3 stand)
        {
            species = null;
            stand = Vector3.zero;
            TreeGrowthSystem trees = TreeGrowthSystem.Instance;
            if (trees == null)
            {
                return null;
            }

            float reach = village.Radius + _trade.RangeOutsideVillage;
            int count = Physics.OverlapSphereNonAlloc(village.Centre, reach, Overlaps, ~0, QueryTriggerInteraction.Ignore);
            ResourceNode best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                ResourceNode node = Overlaps[i].GetComponentInParent<ResourceNode>();
                if (node == null || node == best || _blacklist.Contains(node) || !IsStandingTree(node))
                {
                    continue;
                }

                Vector3 position = node.transform.position;
                float sqr = (position - transform.position).sqrMagnitude;
                if (sqr >= bestSqr || !InForest(village, position) || NearBuilding(position))
                {
                    continue;
                }

                TreeSpeciesDefinition kind = trees.SpeciesOfTree(node.gameObject);
                bool ownSapling = kind != null && kind.SaplingItem != null;
                if ((!ownSapling && _spares.Count == 0) || !StandPoint(position, out Vector3 point))
                {
                    continue;
                }

                best = node;
                bestSqr = sqr;
                species = kind;
                stand = point;
            }

            return best;
        }

        private static bool IsStandingTree(ResourceNode node) =>
            node.isActiveAndEnabled && node.RemainingHits > 0 && node.Definition != null
            && node.Definition.RequiredTool == ToolType.Axe && node.Definition.BecomesPrefab != null
            && node.GetComponent<Rigidbody>() == null;

        /// <summary>Outside the fence (past its line by FenceMargin, so nothing falls on it) and within the reach.</summary>
        private bool InForest(Settlement village, Vector3 position)
        {
            Vector3 flat = position - village.Centre;
            flat.y = 0f;
            float distance = flat.magnitude;
            return distance > village.Radius + FenceMargin && distance <= village.Radius + _trade.RangeOutsideVillage;
        }

        private bool NearBuilding(Vector3 position)
        {
            int count = Physics.OverlapSphereNonAlloc(position, _trade.KeepAwayFromBuildings, Nearby, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Nearby[i].GetComponentInParent<BuildingPiece>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A NavMesh point beside the trunk, on his side of it.</summary>
        private bool StandPoint(Vector3 tree, out Vector3 point)
        {
            Vector3 side = transform.position - tree;
            side.y = 0f;
            side = side.sqrMagnitude > 0.01f ? side.normalized : Vector3.forward;
            for (int i = 0; i < 4; i++)
            {
                Vector3 probe = tree + Quaternion.Euler(0f, i * 90f, 0f) * side * StandOff;
                if (NavMesh.SamplePosition(probe, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                {
                    point = hit.position;
                    return true;
                }
            }

            point = tree;
            return false;
        }

        // ---- felling ----

        private void WalkToTree()
        {
            if (_tree == null || !_tree.isActiveAndEnabled)
            {
                _step = Step.Seek; // somebody else felled it
                return;
            }

            if (_legs.IsAt(_stand, 0.8f) || (!_legs.IsMoving && _legs.IsAt(_treeSpot, StandOff + 1.8f)))
            {
                _legs.Stop();
                _tree.FelledByNpc = true;
                _nextHit = Time.time + _trade.SecondsPerHit;
                Go(Step.Chop, "Felling a tree.");
                _brain.SetJobState(NpcBrainState.Working);
                return;
            }

            if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(_stand, false)))
            {
                Blacklist(_tree);
                _tree = null;
                _step = Step.Seek;
            }
        }

        private void Chop()
        {
            if (_tree == null || !_tree.isActiveAndEnabled)
            {
                // Felled - by him (its trunk is falling now) or by someone else.
                if (_fallen != null)
                {
                    Go(Step.WatchFall, "Timber!");
                    _brain.SetJobState(NpcBrainState.Idle);
                    _brain.Shout("Timber!");
                }
                else
                {
                    _step = Step.Seek;
                }

                return;
            }

            _legs.FaceTowards(_treeSpot, 360f);
            if (Time.time < _nextHit)
            {
                return;
            }

            _nextHit = Time.time + _trade.SecondsPerHit;
            Struck?.Invoke(_treeSpot + Vector3.up);
            _tree.ApplyGatherHits(1, transform.position);
        }

        private void HandleStagesSpawned(ResourceNode node, List<GameObject> spawned)
        {
            if (node == _tree && _step == Step.Chop)
            {
                _fallen = new List<GameObject>(spawned);
                _stumpObject = node.Leftover;
            }
        }

        private void WatchFall()
        {
            if (Time.time - _stepStarted < FallSeconds)
            {
                return;
            }

            // The trunk has come down; it is "split" into what he carries - no logs left lying about.
            ClearFallen();
            _carriedWood += Settlement.Boosted(_trade.RollYield());
            _sapling = null;
            if (!_usesSpare && _species != null)
            {
                _sapling = _species.SaplingItem;
            }
            else if (_spares.Count > 0)
            {
                _sapling = _spares[_spares.Count - 1];
                _spares.RemoveAt(_spares.Count - 1);
            }

            _stumpHitsLeft = _stumpObject != null ? _trade.StumpHits : 0;
            _nextHit = Time.time + _trade.SecondsPerHit;
            Go(Step.Uproot, "Uprooting the stump.");
            _brain.SetJobState(_stumpHitsLeft > 0 ? NpcBrainState.Working : NpcBrainState.Idle);
        }

        private void ClearFallen()
        {
            if (_fallen == null)
            {
                return;
            }

            foreach (GameObject piece in _fallen)
            {
                if (piece != null)
                {
                    Destroy(piece);
                }
            }

            _fallen = null;
        }

        // ---- the stump and the sapling ----

        private void Uproot()
        {
            if (_stumpObject != null && _stumpHitsLeft > 0)
            {
                _legs.FaceTowards(_treeSpot, 360f);
                if (Time.time < _nextHit)
                {
                    return;
                }

                _nextHit = Time.time + _trade.SecondsPerHit;
                Struck?.Invoke(_treeSpot + Vector3.up * 0.4f);
                if (--_stumpHitsLeft > 0)
                {
                    return;
                }

                Destroy(_stumpObject);
            }

            _stumpObject = null;
            BeginPlanting();
        }

        private void BeginPlanting()
        {
            if (_sapling == null)
            {
                TreeDone();
                return;
            }

            SeasonSystem seasons = SeasonSystem.Instance;
            TreeGrowthSystem trees = TreeGrowthSystem.Instance;
            _plantSpecies = trees != null ? trees.SpeciesForSapling(_sapling) : null;
            bool frozen = seasons != null && seasons.IsReady && seasons.CurrentSeason == Season.Winter;
            if (frozen || _plantSpecies == null || !PlantingSpot(trees, _plantSpecies, _treeSpot, out _plantAt))
            {
                if (frozen && _carriedSaplings.Count == 0)
                {
                    _brain.Shout("The ground is frozen - the saplings wait for spring.");
                }

                _carriedSaplings.Add(_sapling); // into the chests, for later
                _sapling = null;
                TreeDone();
                return;
            }

            if (!_legs.IsAt(_plantAt, PlantReach))
            {
                _legs.MoveTo(_plantAt, false);
                _brain.SetJobState(NpcBrainState.Walking);
            }

            Go(Step.ToPlant, "Planting a sapling.");
        }

        /// <summary>The stump's own spot first (it is free now), then round it.</summary>
        private bool PlantingSpot(TreeGrowthSystem trees, TreeSpeciesDefinition species, Vector3 near, out Vector3 spot)
        {
            Settlement village = Settlement.Instance;
            for (int i = 0; i < PlantTries; i++)
            {
                Vector3 probe = near;
                if (i > 0)
                {
                    Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(0.8f, 4f);
                    probe += new Vector3(offset.x, 0f, offset.y);
                }

                if (!Physics.Raycast(probe + Vector3.up * 6f, Vector3.down, out RaycastHit ground, 14f, ~0, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                if ((village != null && !InForest(village, ground.point)) || NearBuilding(ground.point)
                    || trees.FindPlantingProblem(species, ground.point, ground.normal, ground.collider) != null
                    || !NavMesh.SamplePosition(ground.point, out NavMeshHit _, 2.5f, NavMesh.AllAreas))
                {
                    continue;
                }

                spot = ground.point;
                return true;
            }

            spot = near;
            return false;
        }

        private void ToPlant()
        {
            bool there = _legs.IsAt(_plantAt, PlantReach) || (!_legs.IsMoving && _legs.IsAt(_plantAt, PlantReach + 1.5f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout || (!_legs.IsMoving && !_legs.MoveTo(_plantAt, false)))
                {
                    _carriedSaplings.Add(_sapling);
                    _sapling = null;
                    TreeDone();
                }

                return;
            }

            _legs.Stop();
            TreeGrowthSystem trees = TreeGrowthSystem.Instance;
            if (trees != null)
            {
                trees.Plant(_plantSpecies, _plantAt, Random.Range(0f, 360f), true);
            }
            else
            {
                _carriedSaplings.Add(_sapling);
            }

            _sapling = null;
            TreeDone();
        }

        /// <summary>One tree of the trip done: the next one, or home with the load.</summary>
        private void TreeDone()
        {
            _tripFelled++;
            if (_tripFelled >= _tripTarget)
            {
                GoHome();
                return;
            }

            _step = Step.Seek;
        }

        // ---- home: the chest ----

        private void GoHome()
        {
            _chest = null;
            Go(Step.ToChest, "Carrying wood home.");
        }

        private void ToChest()
        {
            if (_chest == null || !_chest.IsPlaced)
            {
                _chest = NearestChest();
                if (_chest == null)
                {
                    Rest("Where do I put the wood? We need a community chest.", _trade.RestSeconds);
                    return;
                }

                if (!_legs.MoveTo(_chest.transform.position, false))
                {
                    Rest("I can't get to the chest.", _trade.RestSeconds);
                    return;
                }

                _stepStarted = Time.time;
                _status = "Carrying wood home.";
                _brain.SetJobState(NpcBrainState.Walking);
                return;
            }

            bool there = _legs.IsAt(_chest.transform.position, ChestReach) || (!_legs.IsMoving && _legs.IsAt(_chest.transform.position, ChestReach + 1.5f));
            if (!there)
            {
                if (Time.time - _stepStarted > WalkTimeout * 2f || (!_legs.IsMoving && !_legs.MoveTo(_chest.transform.position, false)))
                {
                    Rest("I can't get to the chest.", _trade.RestSeconds);
                }

                return;
            }

            _legs.Stop();
            _legs.FaceTowards(_chest.transform.position, 360f);
            Deposit(_chest);
            _tripTarget = 0;
            _tripFelled = 0;
            Rest("Back from the forest.", HomeRestSeconds, false);
        }

        private void Deposit(CommunityChest chest)
        {
            int wood = _carriedWood;
            bool full = false;
            if (_carriedWood > 0 && _trade.YieldItem != null)
            {
                full |= Put(chest, _trade.YieldItem, _carriedWood) > 0;
            }

            _carriedSaplings.AddRange(_spares);
            _spares.Clear();
            int saplings = _carriedSaplings.Count;
            foreach (ItemDefinition sapling in _carriedSaplings)
            {
                full |= Put(chest, sapling, 1) > 0;
            }

            _carriedSaplings.Clear();
            _carriedWood = 0;
            if (full)
            {
                _brain.Shout("The chests are full!");
            }

            Debug.Log($"[Woodcutter] {name} brought {wood} {(_trade.YieldItem != null ? _trade.YieldItem.DisplayName : "?")}"
                + $" and {saplings} sapling(s) to the community chest after {_tripFelled} tree(s).", this);
        }

        /// <summary>Into this chest, the rest into the others. Returns what didn't fit anywhere.</summary>
        private static int Put(CommunityChest chest, ItemDefinition item, int amount)
        {
            int left = chest.Contents.AddItem(item, amount);
            return left > 0 ? VillageStorage.Add(item, left) : 0;
        }

        // ---- helpers ----

        /// <summary>Any tree kind whose sapling is in the chests.</summary>
        private static TreeSpeciesDefinition SaplingInStock(TreeGrowthSystem trees)
        {
            foreach (TreeSpeciesDefinition species in trees.Species)
            {
                if (species != null && species.SaplingItem != null && VillageStorage.Count(species.SaplingItem) > 0)
                {
                    return species;
                }
            }

            return null;
        }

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

            // Spares not used on a trip that never got going go back to the chests.
            if (_tripFelled == 0 && _spares.Count > 0 && NearestChest() != null)
            {
                foreach (ItemDefinition sapling in _spares)
                {
                    VillageStorage.Add(sapling, 1);
                }

                _spares.Clear();
                _tripTarget = 0;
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
                _step = HasLoad ? Step.ToChest : Step.Seek;
                _chest = null;
            }
        }

        private void Blacklist(ResourceNode tree)
        {
            if (tree == null)
            {
                return;
            }

            _blacklist.Add(tree);
            if (_blacklist.Count > MaxBlacklist)
            {
                _blacklist.RemoveAt(0);
            }
        }
    }
}
