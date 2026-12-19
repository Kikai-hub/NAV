using System;
using System.Collections.Generic;
using UnityEngine;
using NAV.Core.Save;
using NAV.Gameplay.Items;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;

namespace NAV.World.Trees
{
    /// <summary>
    /// Planted trees and their growth (VILLAGE_PLAN V2, TREE_PRODUCTION_PLAN 5). A scene service
    /// like SeasonSystem. Each planted tree is only (species, place, clock time of planting); its
    /// stage is worked out from the growing days since then (SeasonSystem.GrowingDaysAt - winter
    /// doesn't count), so nothing ticks per tree and a tree keeps growing while the player is
    /// away. The shown object is swapped when the stage changes: sapling (dig it up again with E)
    /// -> young (can't be felled yet) -> mature (the species' normal world tree with the whole
    /// felling chain; felled, it leaves the list). Felling a mature tree of a species - from the
    /// world or planted - may drop that species' sapling. CanPlant holds the rules for the player
    /// (PlayerTreePlanting) and, later, the lumberjack. Saved by SaveManager (PlantedTrees).
    /// Natural world trees still never come back by themselves (GDD 10): only what is planted grows.
    /// </summary>
    public class TreeGrowthSystem : MonoBehaviour
    {
        private const float StageCheckSeconds = 1f;
        private const float WaterMargin = 0.2f;
        private const string ResourceLayerName = "WorldResource";

        private class PlantedTree
        {
            public int Id;
            public TreeSpeciesDefinition Species;
            public Vector3 Position;
            public float Yaw;
            public int PlantedDay;
            public float PlantedHour;
            public float BonusDays;
            public TreeSpeciesDefinition.Stage Stage;
            public GameObject Instance;
        }

        [SerializeField] private List<TreeSpeciesDefinition> _species = new();
        [Tooltip("Found in the scene when empty.")]
        [SerializeField] private WorldClock _clock;
        [Tooltip("Found in the scene when empty (sea level for the water rule).")]
        [SerializeField] private NAV.World.Generation.WorldGenerator _world;

        [Header("Debug (read only)")]
        [SerializeField] private int _debugPlanted;

        private readonly List<PlantedTree> _trees = new();
        private readonly Dictionary<GameObject, PlantedTree> _byInstance = new();
        private readonly Collider[] _overlaps = new Collider[64];
        private Transform _root;
        private int _nextId = 1;
        private float _nextStageCheck;
        private int _resourceLayer = -1;

        /// <summary>The world's tree growth while a world is open (null in the menu).</summary>
        public static TreeGrowthSystem Instance { get; private set; }

        public IReadOnlyList<TreeSpeciesDefinition> Species => _species;
        public int PlantedCount => _trees.Count;

        /// <summary>A tree was planted (by anyone) - quests and the lumberjack listen later.</summary>
        public event Action<TreeSpeciesDefinition, Vector3> Planted;

        private void Awake()
        {
            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }

            if (_world == null)
            {
                _world = FindAnyObjectByType<NAV.World.Generation.WorldGenerator>();
            }

            if (_clock == null || _species.Count == 0)
            {
                Debug.LogError($"{nameof(TreeGrowthSystem)} on '{name}' needs a WorldClock and at least one TreeSpeciesDefinition (NAV > World > Set Up Tree Growth).", this);
                enabled = false;
                return;
            }

            _resourceLayer = LayerMask.NameToLayer(ResourceLayerName);
            _root = new GameObject("PlantedTrees").transform;
            _root.SetParent(transform, false);
        }

        private void OnEnable()
        {
            Instance = this;
            ResourceNode.Depleted += HandleNodeDepleted;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            ResourceNode.Depleted -= HandleNodeDepleted;
        }

        private void Update()
        {
            if (Time.time < _nextStageCheck)
            {
                return;
            }

            _nextStageCheck = Time.time + StageCheckSeconds;
            foreach (PlantedTree tree in _trees)
            {
                TreeSpeciesDefinition.Stage stage = tree.Species.StageAt(GrowingDays(tree));
                if (stage != tree.Stage || tree.Instance == null)
                {
                    tree.Stage = stage;
                    Show(tree);
                }
            }
        }

        // --- Species ---

        /// <summary>The species of a grown tree in the world - planted or generated - or null.</summary>
        public TreeSpeciesDefinition SpeciesOfTree(GameObject tree)
        {
            if (tree == null)
            {
                return null;
            }

            if (_byInstance.TryGetValue(tree, out PlantedTree planted))
            {
                return planted.Stage == TreeSpeciesDefinition.Stage.Mature ? planted.Species : null;
            }

            foreach (TreeSpeciesDefinition candidate in _species)
            {
                if (candidate != null && candidate.IsMatureTree(tree))
                {
                    return candidate;
                }
            }

            return null;
        }

        public TreeSpeciesDefinition SpeciesForSapling(ItemDefinition item)
        {
            if (item == null)
            {
                return null;
            }

            foreach (TreeSpeciesDefinition species in _species)
            {
                if (species != null && species.SaplingItem == item)
                {
                    return species;
                }
            }

            return null;
        }

        public TreeSpeciesDefinition SpeciesById(string id)
        {
            foreach (TreeSpeciesDefinition species in _species)
            {
                if (species != null && species.Id == id)
                {
                    return species;
                }
            }

            return null;
        }

        // --- Planting ---

        /// <summary>Why a tree of this species can't be planted at this ground point now, or null
        /// if it can. ground = the collider the point is on (null = unknown, taken as terrain);
        /// normal = that ground's normal there.</summary>
        public string FindPlantingProblem(TreeSpeciesDefinition species, Vector3 point, Vector3 normal, Collider ground)
        {
            if (species == null)
            {
                return "This can't be planted.";
            }

            SeasonSystem seasons = SeasonSystem.Instance;
            if (seasons != null && seasons.IsReady && seasons.CurrentSeason == Season.Winter)
            {
                return "The ground is frozen. Plant it in spring.";
            }

            if (ground != null && !IsGround(ground))
            {
                return "Plant it in the ground.";
            }

            if (_world != null && point.y < _world.SeaHeight + WaterMargin)
            {
                return "Not in the water.";
            }

            if (Vector3.Angle(normal, Vector3.up) > species.MaxSlopeDegrees)
            {
                return "Too steep here.";
            }

            if (IsNearTree(point, species.MinTreeSpacing))
            {
                return "Too close to another tree.";
            }

            if (IsBlocked(point))
            {
                return "Something is in the way.";
            }

            return null;
        }

        /// <summary>Plants a tree (the rules are the caller's - FindPlantingProblem). Returns its id.</summary>
        public int Plant(TreeSpeciesDefinition species, Vector3 position, float yaw) => Plant(species, position, yaw, false);

        /// <summary>byResident: a village woodcutter planted it - the Planted event (the player's quests) isn't raised.</summary>
        public int Plant(TreeSpeciesDefinition species, Vector3 position, float yaw, bool byResident)
        {
            var tree = new PlantedTree
            {
                Id = _nextId++,
                Species = species,
                Position = position,
                Yaw = yaw,
                PlantedDay = _clock.Day,
                PlantedHour = _clock.Hour,
            };

            tree.Stage = species.StageAt(GrowingDays(tree));
            _trees.Add(tree);
            Show(tree);
            UpdateDebug();
            Debug.Log($"[Trees] Planted {species.Id} #{tree.Id} at {position:F1} (day {tree.PlantedDay}).", this);
            if (!byResident)
            {
                Planted?.Invoke(species, position);
            }

            return tree.Id;
        }

        /// <summary>Removes a still-young sapling and gives its item back (E on it). Returns the
        /// item, or null if instance is not a planted sapling.</summary>
        public ItemDefinition DigUp(GameObject instance)
        {
            if (instance == null || !_byInstance.TryGetValue(instance, out PlantedTree tree) || tree.Stage != TreeSpeciesDefinition.Stage.Sapling)
            {
                return null;
            }

            Remove(tree);
            return tree.Species.SaplingItem;
        }

        /// <summary>Debug (console "tree grow"): every planted tree grows this many days more.</summary>
        public void GrowAll(float days)
        {
            foreach (PlantedTree tree in _trees)
            {
                tree.BonusDays += days;
            }

            _nextStageCheck = 0f;
        }

        /// <summary>Growing days of the tree with this instance (shown object), or -1.</summary>
        public float GrowingDaysOf(GameObject instance) =>
            instance != null && _byInstance.TryGetValue(instance, out PlantedTree tree) ? GrowingDays(tree) : -1f;

        public string Describe()
        {
            var counts = new int[3];
            foreach (PlantedTree tree in _trees)
            {
                counts[(int)tree.Stage]++;
            }

            return $"{_trees.Count} planted: {counts[0]} saplings, {counts[1]} young, {counts[2]} mature.";
        }

        // --- Save ---

        public List<PlantedTreeSaveData> Save()
        {
            var list = new List<PlantedTreeSaveData>(_trees.Count);
            foreach (PlantedTree tree in _trees)
            {
                list.Add(new PlantedTreeSaveData
                {
                    Id = tree.Id,
                    SpeciesId = tree.Species.Id,
                    Position = tree.Position,
                    Yaw = tree.Yaw,
                    PlantedDay = tree.PlantedDay,
                    PlantedHour = tree.PlantedHour,
                    BonusDays = tree.BonusDays,
                });
            }

            return list;
        }

        public int NextId => _nextId;

        /// <summary>After the clock is set (a load) - null = none (a new world).</summary>
        public void Restore(List<PlantedTreeSaveData> saved, int nextId)
        {
            if (!enabled)
            {
                return;
            }

            for (int i = _trees.Count - 1; i >= 0; i--)
            {
                Remove(_trees[i]);
            }

            _nextId = Mathf.Max(1, nextId);
            if (saved == null)
            {
                UpdateDebug();
                return;
            }

            foreach (PlantedTreeSaveData data in saved)
            {
                TreeSpeciesDefinition species = SpeciesById(data.SpeciesId);
                if (species == null)
                {
                    Debug.LogWarning($"[Trees] Saved tree #{data.Id} has unknown species '{data.SpeciesId}' - skipped.", this);
                    continue;
                }

                var tree = new PlantedTree
                {
                    Id = data.Id,
                    Species = species,
                    Position = data.Position,
                    Yaw = data.Yaw,
                    PlantedDay = data.PlantedDay,
                    PlantedHour = data.PlantedHour,
                    BonusDays = data.BonusDays,
                };

                tree.Stage = species.StageAt(GrowingDays(tree));
                _trees.Add(tree);
                _nextId = Mathf.Max(_nextId, tree.Id + 1);
                Show(tree);
            }

            UpdateDebug();
        }

        // --- Felling ---

        private void HandleNodeDepleted(ResourceNode node)
        {
            GameObject felled = node.gameObject;
            TreeSpeciesDefinition species = null;
            if (_byInstance.TryGetValue(felled, out PlantedTree planted))
            {
                // A grown planted tree was felled: it leaves the list (its stump stays until a reload).
                species = planted.Species;
                _byInstance.Remove(felled);
                _trees.Remove(planted);
                UpdateDebug();
            }
            else
            {
                species = SpeciesOfTree(felled);
            }

            if (node.FelledByNpc)
            {
                return; // the woodcutter carries his sapling to the chests himself
            }

            if (species == null || species.SaplingItem == null || UnityEngine.Random.value > species.SaplingDropChance)
            {
                return;
            }

            // Next to the stump, so it isn't lost under the falling trunk.
            Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 0.8f;
            Vector3 position = felled.transform.position + new Vector3(offset.x, 0.6f, offset.y);
            ItemPickup.SpawnInWorld(species.SaplingItem, 1, position, Quaternion.identity, new Vector3(offset.x, 1.5f, offset.y));
        }

        // --- Internals ---

        private float GrowingDays(PlantedTree tree)
        {
            SeasonSystem seasons = SeasonSystem.Instance;
            float grown = seasons != null && seasons.IsReady
                ? seasons.GrowingDaysNow - seasons.GrowingDaysAt(tree.PlantedDay, tree.PlantedHour)
                : (_clock.Day - tree.PlantedDay) + (_clock.Hour - tree.PlantedHour) / 24f;
            return Mathf.Max(0f, grown) + tree.BonusDays;
        }

        private void Show(PlantedTree tree)
        {
            if (tree.Instance != null)
            {
                _byInstance.Remove(tree.Instance);
                tree.Instance.SetActive(false);
                Destroy(tree.Instance);
            }

            tree.Instance = BuildStage(tree);
            if (tree.Instance != null)
            {
                _byInstance[tree.Instance] = tree;
            }
        }

        private void Remove(PlantedTree tree)
        {
            if (tree.Instance != null)
            {
                _byInstance.Remove(tree.Instance);
                tree.Instance.SetActive(false);
                Destroy(tree.Instance);
            }

            _trees.Remove(tree);
            UpdateDebug();
        }

        private GameObject BuildStage(PlantedTree tree)
        {
            TreeSpeciesDefinition species = tree.Species;
            GameObject mature = species.MaturePrefabFor(tree.Id);
            Quaternion rotation = Quaternion.Euler(0f, tree.Yaw, 0f);
            GameObject instance;
            switch (tree.Stage)
            {
                case TreeSpeciesDefinition.Stage.Mature:
                    if (mature == null)
                    {
                        return null;
                    }

                    instance = Instantiate(mature, tree.Position, rotation, _root);
                    break;

                case TreeSpeciesDefinition.Stage.Young:
                    if (mature == null)
                    {
                        return null;
                    }

                    // Not fellable yet: the felling chain only starts on a mature tree.
                    instance = SpawnStripped(mature, tree.Position, rotation, species.YoungScale, false);
                    break;

                default:
                    instance = species.SaplingPrefab != null
                        ? SpawnStripped(species.SaplingPrefab, tree.Position, rotation, 1f, true)
                        : mature != null ? SpawnStripped(mature, tree.Position, rotation, species.SaplingScale, true) : null;
                    break;
            }

            if (instance == null)
            {
                return null;
            }

            instance.name = $"Planted {species.Id} #{tree.Id} ({tree.Stage})";
            if (_resourceLayer >= 0)
            {
                SetLayerRecursively(instance.transform, _resourceLayer);
            }

            if (tree.Stage == TreeSpeciesDefinition.Stage.Sapling)
            {
                // Something for E to find (dig the sapling up again) - an unscaled child on the
                // Default layer, since the model's own colliders are gone.
                var handle = new GameObject("DigUp");
                handle.transform.SetParent(_root, false);
                handle.transform.position = tree.Position;
                handle.transform.SetParent(instance.transform, true);
                handle.transform.localScale = new Vector3(1f / instance.transform.lossyScale.x, 1f / instance.transform.lossyScale.y, 1f / instance.transform.lossyScale.z);
                var capsule = handle.AddComponent<CapsuleCollider>();
                capsule.height = 1.2f;
                capsule.radius = 0.3f;
                capsule.center = new Vector3(0f, 0.6f, 0f);
                capsule.isTrigger = true;
                handle.AddComponent<PlantedSapling>().Tree = instance;
            }

            return instance;
        }

        /// <summary>A see-through preview of a sapling of this species for the planting ghost:
        /// the sapling look without colliders or behaviours, not registered anywhere.</summary>
        public GameObject CreateSaplingGhost(TreeSpeciesDefinition species)
        {
            GameObject source = species.SaplingPrefab != null ? species.SaplingPrefab : species.MaturePrefabFor(0);
            if (source == null)
            {
                return null;
            }

            GameObject ghost = SpawnStripped(source, Vector3.zero, Quaternion.identity, species.SaplingPrefab != null ? 1f : species.SaplingScale, true);
            ghost.transform.SetParent(null, true);
            foreach (MonoBehaviour behaviour in ghost.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Destroy(behaviour);
            }

            ghost.name = $"Sapling ghost {species.Id}";
            return ghost;
        }

        /// <summary>A copy without its ResourceNode (and, for a sapling, without colliders),
        /// cleaned before its components wake.</summary>
        private GameObject SpawnStripped(GameObject prefab, Vector3 position, Quaternion rotation, float scale, bool removeColliders)
        {
            var holder = new GameObject("_spawn");
            holder.SetActive(false);
            GameObject copy = Instantiate(prefab, holder.transform);
            foreach (ResourceNode node in copy.GetComponentsInChildren<ResourceNode>(true))
            {
                DestroyImmediate(node);
            }

            if (removeColliders)
            {
                foreach (Collider collider in copy.GetComponentsInChildren<Collider>(true))
                {
                    DestroyImmediate(collider);
                }
            }

            copy.transform.SetParent(_root, false);
            copy.transform.SetPositionAndRotation(position, rotation);
            copy.transform.localScale = prefab.transform.localScale * scale;
            Destroy(holder);
            return copy;
        }

        private static bool IsGround(Collider collider)
        {
            if (collider is TerrainCollider)
            {
                return true;
            }

            return collider.attachedRigidbody == null
                && collider.GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>() == null
                && collider.GetComponentInParent<ResourceNode>() == null;
        }

        private bool IsNearTree(Vector3 point, float spacing)
        {
            foreach (PlantedTree tree in _trees)
            {
                if (FlatDistance(tree.Position, point) < spacing)
                {
                    return true;
                }
            }

            int count = Physics.OverlapSphereNonAlloc(point, spacing, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                ResourceNode node = _overlaps[i].GetComponentInParent<ResourceNode>();
                if (node != null && node.Definition != null && node.Definition.RequiredTool == ToolType.Axe)
                {
                    return true;
                }
            }

            return false;
        }

        // Anything solid but the ground where the trunk would stand: buildings, the village
        // fence, rocks, the player's own feet.
        private bool IsBlocked(Vector3 point)
        {
            Vector3 bottom = point + Vector3.up * 0.45f;
            Vector3 top = point + Vector3.up * 1.6f;
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, 0.35f, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _overlaps[i];
                if (collider is TerrainCollider || collider is CharacterController)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
            {
                SetLayerRecursively(child, layer);
            }
        }

        private void UpdateDebug()
        {
#if UNITY_EDITOR
            _debugPlanted = _trees.Count;
#endif
        }
    }
}
