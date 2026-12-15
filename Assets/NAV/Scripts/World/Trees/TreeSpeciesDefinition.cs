using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Items;

namespace NAV.World.Trees
{
    /// <summary>
    /// A tree species that can be planted and grows (TREE_PRODUCTION_PLAN 5, VILLAGE_PLAN V2):
    /// its sapling item, the mature world trees it grows into (the same *_WoodNode prefabs the
    /// world spawns, with the whole felling chain), how long it grows and where it may be planted.
    /// Stages: sapling -> young -> mature, counted in growing days (winter doesn't count, see
    /// SeasonSystem.GrowingDaysAt). Until the developer's sapling models exist the sapling and the
    /// young tree are the mature model scaled down (SaplingScale / YoungScale).
    /// </summary>
    [CreateAssetMenu(fileName = "TreeSpecies", menuName = "NAV/World/Tree Species")]
    public class TreeSpeciesDefinition : ScriptableObject
    {
        public enum Stage
        {
            Sapling = 0,
            Young = 1,
            Mature = 2,
        }

        [Header("Identity")]
        [Tooltip("Stable id written into saves.")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;

        [Header("Items and models")]
        [Tooltip("The sapling item (Plantable) - planted from the hand, dropped by felled trees of this species.")]
        [SerializeField] private ItemDefinition _saplingItem;
        [Tooltip("The mature trees it grows into (one picked per planted tree). Felling one of these in the world may drop a sapling.")]
        [SerializeField] private List<GameObject> _maturePrefabs = new();
        [Tooltip("Optional own sapling model (pivot at the base). Empty = the mature model scaled by Sapling Scale.")]
        [SerializeField] private GameObject _saplingPrefab;
        [SerializeField, Range(0.02f, 0.5f)] private float _saplingScale = 0.12f;
        [SerializeField, Range(0.1f, 0.9f)] private float _youngScale = 0.45f;

        [Header("Growth (growing days - winter doesn't count)")]
        [SerializeField, Min(0.01f)] private float _daysToYoung = 5f;
        [Tooltip("Days from young to mature.")]
        [SerializeField, Min(0.01f)] private float _daysToMature = 10f;

        [Header("Saplings from felled trees")]
        [Tooltip("Chance that felling one of the mature trees (world or planted) drops a sapling.")]
        [SerializeField, Range(0f, 1f)] private float _saplingDropChance = 0.5f;

        [Header("Where it may be planted")]
        [Tooltip("No other tree (world or planted) closer than this, metres.")]
        [SerializeField, Min(0.5f)] private float _minTreeSpacing = 2.5f;
        [Tooltip("Steepest ground it takes, degrees.")]
        [SerializeField, Range(5f, 60f)] private float _maxSlopeDegrees = 30f;

        public string Id => _id;
        public string DisplayName => NAV.Core.Localization.Loc.T(_displayName);
        public ItemDefinition SaplingItem => _saplingItem;
        public IReadOnlyList<GameObject> MaturePrefabs => _maturePrefabs;
        public GameObject SaplingPrefab => _saplingPrefab;
        public float SaplingScale => _saplingScale;
        public float YoungScale => _youngScale;
        public float DaysToYoung => _daysToYoung;
        public float DaysToMature => _daysToMature;
        public float SaplingDropChance => _saplingDropChance;
        public float MinTreeSpacing => _minTreeSpacing;
        public float MaxSlopeDegrees => _maxSlopeDegrees;

        /// <summary>Total growing days from planting to a mature tree.</summary>
        public float DaysToFullGrowth => _daysToYoung + _daysToMature;

        public Stage StageAt(float growingDays)
        {
            if (growingDays >= DaysToFullGrowth)
            {
                return Stage.Mature;
            }

            return growingDays >= _daysToYoung ? Stage.Young : Stage.Sapling;
        }

        /// <summary>The mature prefab for a planted tree (stable per tree id).</summary>
        public GameObject MaturePrefabFor(int treeId)
        {
            if (_maturePrefabs.Count == 0)
            {
                return null;
            }

            int index = (int)((uint)(treeId * 2654435761u) % (uint)_maturePrefabs.Count);
            return _maturePrefabs[index];
        }

        /// <summary>True if a world object (an instance, "(Clone)" or not) is one of the mature trees.</summary>
        public bool IsMatureTree(GameObject instance)
        {
            if (instance == null)
            {
                return false;
            }

            string name = instance.name;
            int clone = name.IndexOf("(Clone)", System.StringComparison.Ordinal);
            if (clone >= 0)
            {
                name = name.Substring(0, clone).TrimEnd();
            }

            foreach (GameObject prefab in _maturePrefabs)
            {
                if (prefab != null && prefab.name == name)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                _id = name;
            }
        }
    }
}
