using System;
using System.Collections.Generic;
using NAV.Gameplay.Items;
using NAV.World.Generation;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;
using UnityEngine;

namespace NAV.World.Plants
{
    /// <summary>One wild plant waiting to grow back (saved).</summary>
    [Serializable]
    public class RegrowingPlantSaveData
    {
        public int NodeId;
        public string ItemId;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public int ReadyDay;
    }

    /// <summary>
    /// Wild herbs grow back (VILLAGE_PLAN V8, developer 2026-12-19: "травы не отрастают заново"): a world herb (one of
    /// RegrowingItems - the world generator's pickups) picked by the player or the herbalist is noted with the day; after
    /// RegrowDays game days - not in autumn or winter - WorldGenerator.RegrowNode puts it back on the same spot (and takes
    /// it off the gathered list). The waiting ones are saved (SaveGameData.RegrowingPlants).
    /// </summary>
    public class PlantRegrowth : MonoBehaviour
    {
        private const float CheckSeconds = 5f;

        [Tooltip("The items that grow back where they were picked (the herbs).")]
        [SerializeField] private List<ItemDefinition> _regrowingItems = new();
        [Tooltip("Game days until a picked herb is back (nothing grows in autumn and winter - it waits for spring).")]
        [SerializeField, Min(1)] private int _regrowDays = 3;

        private readonly List<RegrowingPlantSaveData> _waiting = new();
        private WorldGenerator _world;
        private WorldClock _clock;
        private float _nextCheck;

        public static PlantRegrowth Instance { get; private set; }

        public int WaitingCount => _waiting.Count;

        private void Awake()
        {
            Instance = this;
            _world = FindAnyObjectByType<WorldGenerator>();
            _clock = FindAnyObjectByType<WorldClock>();
        }

        private void OnEnable() => ItemPickup.PickedUp += HandlePickedUp;

        private void OnDisable()
        {
            ItemPickup.PickedUp -= HandlePickedUp;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandlePickedUp(ItemPickup pickup, GameObject by, int amount, bool emptied)
        {
            if (emptied)
            {
                NotePicked(pickup);
            }
        }

        /// <summary>A world herb is being taken (the player's pickup, the herbalist's hands) - call before it is destroyed.</summary>
        public void NotePicked(ItemPickup pickup)
        {
            if (pickup == null || pickup.Definition == null || !_regrowingItems.Contains(pickup.Definition)
                || _world == null || !_world.TryGetNodeId(pickup.gameObject, out int id))
            {
                return; // not a regrowing kind, or not one the world laid out (a dropped item)
            }

            foreach (RegrowingPlantSaveData waiting in _waiting)
            {
                if (waiting.NodeId == id)
                {
                    return;
                }
            }

            Transform t = pickup.transform;
            _waiting.Add(new RegrowingPlantSaveData
            {
                NodeId = id,
                ItemId = pickup.Definition.Id,
                Position = t.position,
                Rotation = t.rotation,
                Scale = t.localScale,
                ReadyDay = (_clock != null ? _clock.Day : 0) + _regrowDays,
            });
        }

        private void Update()
        {
            if (Time.time < _nextCheck || _waiting.Count == 0 || _world == null || _clock == null)
            {
                return;
            }

            _nextCheck = Time.time + CheckSeconds;
            if (!SeasonSystem.PlantsGrow)
            {
                return; // dead till spring
            }

            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                RegrowingPlantSaveData plant = _waiting[i];
                if (_clock.Day < plant.ReadyDay)
                {
                    continue;
                }

                ItemDefinition item = Find(plant.ItemId);
                if (item == null || item.WorldPrefab == null || _world.RegrowNode(plant.NodeId, item.WorldPrefab, plant.Position, plant.Rotation, plant.Scale))
                {
                    _waiting.RemoveAt(i);
                }
            }
        }

        /// <summary>Grows every waiting herb back now (console - checking).</summary>
        public int RegrowAllNow()
        {
            int count = _waiting.Count;
            foreach (RegrowingPlantSaveData plant in _waiting)
            {
                plant.ReadyDay = int.MinValue;
            }

            _nextCheck = 0f;
            return count;
        }

        private ItemDefinition Find(string id)
        {
            foreach (ItemDefinition item in _regrowingItems)
            {
                if (item != null && item.Id == id)
                {
                    return item;
                }
            }

            return null;
        }

        public List<RegrowingPlantSaveData> Save() => new(_waiting);

        public void Restore(List<RegrowingPlantSaveData> saved)
        {
            _waiting.Clear();
            if (saved != null)
            {
                _waiting.AddRange(saved);
            }
        }

        /// <summary>Adds kinds to those that grow back (each setup tool brings its own - none drops another's).</summary>
        public void EditorAddItems(IEnumerable<ItemDefinition> items, int days)
        {
            _regrowingItems.RemoveAll(item => item == null);
            foreach (ItemDefinition item in items)
            {
                if (!_regrowingItems.Contains(item))
                {
                    _regrowingItems.Add(item);
                }
            }

            _regrowDays = days;
        }
    }
}
