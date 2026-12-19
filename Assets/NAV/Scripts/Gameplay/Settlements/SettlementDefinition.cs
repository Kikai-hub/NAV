using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Settlements
{
    /// <summary>
    /// The village's data (VILLAGE_PLAN_v0.2 2.2, V3): one row per settlement level - the fence
    /// radius and how many residents may live there - plus the rules for founding (what counts as
    /// the chief's house) and the fence's look. Level 0 = a freshly founded village (tier 1); each
    /// boss killed raises it by one (V10), and the fence moves out to the new radius.
    /// </summary>
    [CreateAssetMenu(fileName = "SettlementDefinition", menuName = "NAV/Settlement/Settlement Definition")]
    public class SettlementDefinition : ScriptableObject
    {
        [Serializable]
        public class Level
        {
            [Min(5f)] public float Radius = 25f;
            [Min(0)] public int MaxResidents = 4;
            [Tooltip("How much more the residents bring and how much faster they make things at this level (0.25 = +25 %).")]
            [Range(0f, 1f)] public float WorkBonus;
        }

        [Header("Levels (0 = just founded)")]
        [SerializeField] private List<Level> _levels = new() { new Level(), new Level { Radius = 35f, MaxResidents = 6 } };

        [Header("Chief's house (checked once, when the seat is placed or used)")]
        [Tooltip("Horizontal rays from the seat, evenly around it.")]
        [SerializeField, Range(4, 16)] private int _wallRays = 8;
        [Tooltip("How many of them must hit a placed building piece - the walls of the house.")]
        [SerializeField, Range(1, 16)] private int _wallRaysNeeded = 6;
        [Tooltip("Metres a wall may be from the seat.")]
        [SerializeField, Min(1f)] private float _wallDistance = 6f;
        [Tooltip("Height of the wall rays above the seat's floor.")]
        [SerializeField, Min(0.1f)] private float _wallRayHeight = 1f;
        [Tooltip("A placed door must be within this many metres of the seat.")]
        [SerializeField, Min(1f)] private float _doorDistance = 8f;

        [Header("Fence")]
        [Tooltip("Metres between fence posts along the circle.")]
        [SerializeField, Min(1f)] private float _postSpacing = 2.5f;
        [Tooltip("Height of the fence above the ground.")]
        [SerializeField, Min(0.5f)] private float _fenceHeight = 1.7f;
        [Tooltip("Gap in the circle for each gate, metres (the gate model is ~5 m wide).")]
        [SerializeField, Min(2f)] private float _gateWidth = 5f;
        [Tooltip("Seconds the posts take to rise out of the ground, one after another, when the village is founded.")]
        [SerializeField, Min(0f)] private float _fenceGrowSeconds = 4f;

        public int LevelCount => _levels.Count;
        public int WallRays => _wallRays;
        public int WallRaysNeeded => Mathf.Min(_wallRaysNeeded, _wallRays);
        public float WallDistance => _wallDistance;
        public float WallRayHeight => _wallRayHeight;
        public float DoorDistance => _doorDistance;
        public float PostSpacing => _postSpacing;
        public float FenceHeight => _fenceHeight;
        public float GateWidth => _gateWidth;
        public float FenceGrowSeconds => _fenceGrowSeconds;

        /// <summary>The row for a level; levels past the table keep the last row.</summary>
        public Level Get(int level)
        {
            if (_levels.Count == 0)
            {
                return new Level();
            }

            return _levels[Mathf.Clamp(level, 0, _levels.Count - 1)];
        }

        private void OnValidate()
        {
            // Radius only grows with the level (VILLAGE_PLAN 15: houses never end up outside the fence).
            for (int i = 1; i < _levels.Count; i++)
            {
                if (_levels[i] != null && _levels[i - 1] != null && _levels[i].Radius < _levels[i - 1].Radius)
                {
                    Debug.LogWarning($"{name}: level {i} radius {_levels[i].Radius} is smaller than level {i - 1}'s - the fence must only move out.", this);
                }
            }
        }
    }
}
