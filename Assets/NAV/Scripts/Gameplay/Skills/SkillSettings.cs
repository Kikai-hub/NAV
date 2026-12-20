using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Skills
{
    /// <summary>
    /// Shared skill numbers (SKILLS_AND_PERKS_v0.1.md §7, §7.1) - all starting values, tuned in play.
    ///
    /// XP curve (§7): XP from level L to L+1 = Base(L) x Wave(L) x k. Base(L) = 0.5 (L+1)^1.5 + 0.5
    /// (Valheim). Wave is a "saw" inside each segment between perk levels (0-15, 15-30 ... 90-100):
    /// the first Cheap Levels of a segment x Cheap Multiplier, the last Plateau Levels x Plateau
    /// Multiplier, the rest x1. k keeps the total to level 100 equal to Valheim's (~20 300 XP).
    /// </summary>
    [CreateAssetMenu(fileName = "SkillSettings", menuName = "NAV/Skills/Skill Settings")]
    public class SkillSettings : ScriptableObject
    {
        public const int MaxLevel = 100;

        [Header("Curve")]
        [Tooltip("Perk levels - the segment borders of the saw (must match the skills' stages).")]
        [SerializeField] private int[] _perkLevels = { 15, 30, 45, 60, 75, 90, 100 };
        [Tooltip("XP for a level = Base Cost + Cost Growth x level^1.5 (then the cheap / plateau wave).")]
        [SerializeField, Min(0.1f)] private float _baseCost = 10f;
        [SerializeField, Min(0f)] private float _costGrowth = 1.2f;
        [SerializeField, Min(0)] private int _cheapLevels = 3;
        [SerializeField, Min(0.01f)] private float _cheapMultiplier = 0.55f;
        [SerializeField, Min(0)] private int _plateauLevels = 4;
        [SerializeField, Min(0.01f)] private float _plateauMultiplier = 1.7f;

        [Header("XP per action (1 = an ordinary hit)")]
        [SerializeField] private float _hitXp = 1f;
        [SerializeField] private float _killXp = 3f;
        [SerializeField] private float _bossKillXp = 25f;
        [SerializeField] private float _gatherHitXp = 1f;
        [Tooltip("A tree felled / a rock or ore node mined out.")]
        [SerializeField] private float _gatherDoneXp = 5f;
        [SerializeField] private float _blockXp = 1f;
        [SerializeField, Min(0f)] private float _blockMinInterval = 1f;
        [SerializeField] private float _parryXp = 3f;
        [SerializeField] private float _sprintXpPerSecond = 0.1f;
        [SerializeField] private float _jumpXp = 0.4f;
        [SerializeField, Min(0f)] private float _jumpMinInterval = 2f;
        [SerializeField, Min(0f)] private float _jumpMinDistance = 2f;
        [SerializeField] private float _sneakXpPerSecond = 0.05f;
        [SerializeField] private float _swimXpPerSecond = 0.1f;

        [Header("Anti-farm (§7.1)")]
        [Tooltip("XP one creature can ever give one skill (bosses: no limit).")]
        [SerializeField] private float _perTargetCap = 25f;
        [Tooltip("XP a skill takes per minute at the full rate; above it 50 %, above twice it 25 %.")]
        [SerializeField] private float _softCapPerMinute = 60f;
        [SerializeField] private float _dummyFactor = 0.3f;
        [SerializeField] private int _dummyMaxLevel = 15;

        [Header("Death (§1, §7)")]
        [Tooltip("Share of each skill's level lost on death (never below its last chosen perk's level).")]
        [SerializeField, Range(0f, 0.5f)] private float _deathPenalty = 0.05f;

        private float[] _costs;

        public IReadOnlyList<int> PerkLevels => _perkLevels;
        public float HitXp => _hitXp;
        public float KillXp => _killXp;
        public float BossKillXp => _bossKillXp;
        public float GatherHitXp => _gatherHitXp;
        public float GatherDoneXp => _gatherDoneXp;
        public float BlockXp => _blockXp;
        public float BlockMinInterval => _blockMinInterval;
        public float ParryXp => _parryXp;
        public float SprintXpPerSecond => _sprintXpPerSecond;
        public float JumpXp => _jumpXp;
        public float JumpMinInterval => _jumpMinInterval;
        public float JumpMinDistance => _jumpMinDistance;
        public float SneakXpPerSecond => _sneakXpPerSecond;
        public float SwimXpPerSecond => _swimXpPerSecond;
        public float PerTargetCap => _perTargetCap;
        public float SoftCapPerMinute => _softCapPerMinute;
        public float DummyFactor => _dummyFactor;
        public int DummyMaxLevel => _dummyMaxLevel;
        public float DeathPenalty => _deathPenalty;

        /// <summary>XP needed to go from level to level + 1 (0 at 100).</summary>
        public float XpToNext(int level)
        {
            if (level < 0 || level >= MaxLevel)
            {
                return 0f;
            }

            _costs ??= BuildCosts();
            return _costs[level];
        }

        /// <summary>XP from 0 to this level (for the checks and balancing).</summary>
        public float TotalXpTo(int level)
        {
            float total = 0f;
            for (int l = 0; l < Mathf.Min(level, MaxLevel); l++)
            {
                total += XpToNext(l);
            }

            return total;
        }

        private void OnValidate()
        {
            _costs = null;
        }

        private float[] BuildCosts()
        {
            var costs = new float[MaxLevel];
            float baseTotal = 0f, waved = 0f;
            for (int level = 0; level < MaxLevel; level++)
            {
                // 2026-12-20 (developer: level 6 after five punches): was 0.5 x (level+1)^1.5 + 0.5 - level 1 for half
                // a blow. Now ~8 blows to the first level, ~95 to the 6th, ~550 to the 15th.
                float baseCost = _baseCost + _costGrowth * Mathf.Pow(level, 1.5f);
                costs[level] = baseCost * Wave(level);
                baseTotal += baseCost;
                waved += costs[level];
            }

            float k = waved > 0f ? baseTotal / waved : 1f;
            for (int level = 0; level < MaxLevel; level++)
            {
                costs[level] *= k;
            }

            return costs;
        }

        private float Wave(int level)
        {
            int start = 0;
            foreach (int end in _perkLevels)
            {
                if (level < end)
                {
                    if (level - start < _cheapLevels)
                    {
                        return _cheapMultiplier;
                    }

                    return end - level <= _plateauLevels ? _plateauMultiplier : 1f;
                }

                start = end;
            }

            return 1f;
        }
    }
}
