using System;
using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.Player;
using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Skills
{
    /// <summary>
    /// The player's skills (GDD §7, SKILLS_AND_PERKS_v0.1.md, ROADMAP Phase 7b): a level 0..100 and
    /// XP into the next level per skill, the perk chosen at each stage, and what they give - the
    /// skill's base bonus (x level/100) plus its chosen perks, set on PlayerStats as the source
    /// "skill:&lt;id&gt;" and rebuilt whenever the level or a choice changes.
    ///
    /// XP comes in through AddXp (SkillXpSources feeds it): x the skill's growth factor, limited to
    /// Per Target Cap XP from one creature (bosses exempt), and slowed above Soft Cap Per Minute
    /// (50 %, then 25 % above twice it). Levels stop at the cap (demo 20 - DemoMode.SkillLevelCap).
    /// A perk stage becomes choosable at its level (one of two, permanent - §7.3); a perk that
    /// needs a missing mechanic can't be chosen. Death takes Death Penalty of each skill's level,
    /// never below the level of its last chosen perk. State saves with the character profile.
    /// No UI here: the HUD and the Skills tab observe the events.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerSkills : MonoBehaviour
    {
        private const string SourcePrefix = "skill:";

        [SerializeField] private SkillDatabase _database;
        [SerializeField] private SkillSettings _settings;

        private sealed class SkillState
        {
            public SkillDefinition Skill;
            public int Level;
            public float Xp;
            public int[] Perks;
            public float WindowStart;
            public float WindowXp;
        }

        private readonly Dictionary<SkillDefinition, SkillState> _states = new();
        // XP already given per (creature, skill) - the anti-farm cap. Keyed by the creature object.
        private readonly Dictionary<(UnityEngine.Object, SkillDefinition), float> _fromTarget = new();
        // Saved skills this build doesn't know - written back unchanged.
        private readonly List<SkillSaveData> _unknown = new();
        private PlayerStats _stats;
        private PlayerHealth _health;

        /// <summary>A skill reached a new level (up, or down after a death).</summary>
        public event Action<SkillDefinition, int> LevelChanged;

        /// <summary>A perk stage became choosable (skill, stage index).</summary>
        public event Action<SkillDefinition, int> PerkChoiceAvailable;

        /// <summary>A perk was chosen (skill, stage index, option 0/1).</summary>
        public event Action<SkillDefinition, int, int> PerkChosen;

        /// <summary>Death took some levels (the skills that dropped).</summary>
        public event Action<IReadOnlyList<SkillDefinition>> SkillsLost;

        public SkillDatabase Database => _database;
        public SkillSettings Settings => _settings;

        /// <summary>Highest level a skill can reach in this build (demo 20, full game 100).</summary>
        public int LevelCap => Mathf.Min(SkillSettings.MaxLevel, NAV.Gameplay.Demo.DemoMode.SkillLevelCap);

        private void Awake()
        {
            if (_database == null || _settings == null)
            {
                Debug.LogError($"{nameof(PlayerSkills)} on '{name}' is missing its Database or Settings (NAV > Skills > Build Skills).", this);
                enabled = false;
                return;
            }

            _stats = GetComponent<PlayerStats>();
            if (_stats == null)
            {
                Debug.LogError($"{nameof(PlayerSkills)} on '{name}': no PlayerStats - skills will grow but give no bonuses.", this);
            }

            _health = GetComponent<PlayerHealth>();
            if (_health != null)
            {
                _health.Died += ApplyDeathPenalty;
            }

            foreach (SkillDefinition skill in _database.Skills)
            {
                if (skill != null)
                {
                    State(skill);
                }
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Died -= ApplyDeathPenalty;
            }
        }

        // ------------------------------------------------------------------ queries

        public int GetLevel(SkillDefinition skill) => skill != null ? State(skill).Level : 0;

        /// <summary>XP gathered toward the next level.</summary>
        public float GetXp(SkillDefinition skill) => skill != null ? State(skill).Xp : 0f;

        /// <summary>XP the next level needs (0 at the cap).</summary>
        public float GetXpToNext(SkillDefinition skill)
        {
            int level = GetLevel(skill);
            return level >= LevelCap ? 0f : _settings.XpToNext(level);
        }

        /// <summary>The chosen option at a stage: -1 none, 0 A, 1 B.</summary>
        public int GetChoice(SkillDefinition skill, int stageIndex)
        {
            SkillState state = State(skill);
            return stageIndex >= 0 && stageIndex < state.Perks.Length ? state.Perks[stageIndex] : -1;
        }

        /// <summary>Reached, within the cap, not chosen yet, and at least one option can be taken.</summary>
        public bool CanChoose(SkillDefinition skill, int stageIndex)
        {
            if (skill == null || stageIndex < 0 || stageIndex >= skill.Stages.Count)
            {
                return false;
            }

            SkillPerkStage stage = skill.Stages[stageIndex];
            return GetChoice(skill, stageIndex) < 0 && stage.Level <= LevelCap && GetLevel(skill) >= stage.Level
                && (Choosable(stage.OptionA) || Choosable(stage.OptionB));
        }

        /// <summary>Stages waiting for a choice (the Skills tab's (!) mark).</summary>
        public int PendingChoices(SkillDefinition skill)
        {
            int count = 0;
            for (int i = 0; skill != null && i < skill.Stages.Count; i++)
            {
                if (CanChoose(skill, i))
                {
                    count++;
                }
            }

            return count;
        }

        // ------------------------------------------------------------------ growth

        /// <summary>
        /// Gives XP to a skill. target = the creature it came from (anti-farm cap), null for
        /// everything else; capTarget false for bosses. Returns the XP actually taken.
        /// </summary>
        public float AddXp(SkillDefinition skill, float amount, UnityEngine.Object target = null, bool capTarget = true)
        {
            if (!enabled || skill == null || amount <= 0f)
            {
                return 0f;
            }

            SkillState state = State(skill);
            if (state.Level >= LevelCap)
            {
                return 0f;
            }

            amount *= skill.GrowthFactor;
            if (target != null && capTarget)
            {
                _fromTarget.TryGetValue((target, skill), out float given);
                amount = Mathf.Min(amount, Mathf.Max(0f, _settings.PerTargetCap - given));
                if (amount <= 0f)
                {
                    return 0f;
                }

                _fromTarget[(target, skill)] = given + amount;
                if (_fromTarget.Count > 512)
                {
                    PruneTargets();
                }
            }

            amount = SoftCap(state, amount);
            state.Xp += amount;
            int before = state.Level;
            while (state.Level < LevelCap && state.Xp >= _settings.XpToNext(state.Level))
            {
                state.Xp -= _settings.XpToNext(state.Level);
                state.Level++;
                LevelChanged?.Invoke(skill, state.Level);
                AnnounceStages(skill, state.Level);
            }

            if (state.Level >= LevelCap)
            {
                state.Xp = 0f;
            }

            if (state.Level != before)
            {
                Rebuild(state);
            }

            return amount;
        }

        // Full rate up to the soft cap per minute, half above it, a quarter above twice it.
        private float SoftCap(SkillState state, float amount)
        {
            if (Time.time - state.WindowStart > 60f)
            {
                state.WindowStart = Time.time;
                state.WindowXp = 0f;
            }

            float cap = _settings.SoftCapPerMinute;
            float taken = 0f;
            float left = amount;
            float[] limits = { cap, cap * 2f, float.MaxValue };
            float[] rates = { 1f, 0.5f, 0.25f };
            for (int band = 0; band < limits.Length && left > 0f; band++)
            {
                float room = limits[band] - state.WindowXp;
                if (room <= 0f)
                {
                    continue;
                }

                float part = Mathf.Min(left, room / rates[band]);
                taken += part * rates[band];
                state.WindowXp += part * rates[band];
                left -= part;
            }

            return taken;
        }

        private void PruneTargets()
        {
            var dead = new List<(UnityEngine.Object, SkillDefinition)>();
            foreach (var key in _fromTarget.Keys)
            {
                if (key.Item1 == null)
                {
                    dead.Add(key);
                }
            }

            foreach (var key in dead)
            {
                _fromTarget.Remove(key);
            }
        }

        private void AnnounceStages(SkillDefinition skill, int level)
        {
            for (int i = 0; i < skill.Stages.Count; i++)
            {
                if (skill.Stages[i].Level == level && CanChoose(skill, i))
                {
                    PerkChoiceAvailable?.Invoke(skill, i);
                }
            }
        }

        // ------------------------------------------------------------------ perks

        /// <summary>Takes option 0 (A) or 1 (B) at a stage - permanent (§7.3). False when not allowed.</summary>
        public bool ChoosePerk(SkillDefinition skill, int stageIndex, int option)
        {
            if (!CanChoose(skill, stageIndex) || !Choosable(skill.Stages[stageIndex].Option(option)))
            {
                return false;
            }

            SkillState state = State(skill);
            state.Perks[stageIndex] = option;
            Rebuild(state);
            PerkChosen?.Invoke(skill, stageIndex, option);
            return true;
        }

        private static bool Choosable(SkillPerk perk) => perk != null && !perk.NeedsMechanic;

        // ------------------------------------------------------------------ death

        /// <summary>Each skill loses Death Penalty of its level (with the XP into it), but never
        /// below the level of its last chosen perk (§7 decision 3).</summary>
        public void ApplyDeathPenalty()
        {
            var lost = new List<SkillDefinition>();
            foreach (SkillState state in _states.Values)
            {
                float need = _settings.XpToNext(state.Level);
                float progress = state.Level + (need > 0f ? state.Xp / need : 0f);
                if (progress <= 0f)
                {
                    continue;
                }

                float floor = LastChosenPerkLevel(state);
                float after = Mathf.Max(floor, progress * (1f - _settings.DeathPenalty));
                if (after >= progress - 0.0001f)
                {
                    continue;
                }

                int before = state.Level;
                state.Level = Mathf.FloorToInt(after);
                state.Xp = (after - state.Level) * _settings.XpToNext(state.Level);
                lost.Add(state.Skill);
                if (state.Level != before)
                {
                    Rebuild(state);
                    LevelChanged?.Invoke(state.Skill, state.Level);
                }
            }

            if (lost.Count > 0)
            {
                SkillsLost?.Invoke(lost);
            }
        }

        private static int LastChosenPerkLevel(SkillState state)
        {
            int floor = 0;
            for (int i = 0; i < state.Perks.Length && i < state.Skill.Stages.Count; i++)
            {
                if (state.Perks[i] >= 0)
                {
                    floor = Mathf.Max(floor, state.Skill.Stages[i].Level);
                }
            }

            return floor;
        }

        // ------------------------------------------------------------------ dev / save

        /// <summary>Developer console: sets a level directly (XP into it cleared), within the cap.</summary>
        public void SetLevel(SkillDefinition skill, int level)
        {
            SkillState state = State(skill);
            int before = state.Level;
            state.Level = Mathf.Clamp(level, 0, LevelCap);
            state.Xp = 0f;
            Rebuild(state);
            if (state.Level != before)
            {
                LevelChanged?.Invoke(skill, state.Level);
                for (int l = before + 1; l <= state.Level; l++)
                {
                    AnnounceStages(skill, l);
                }
            }
        }

        public List<SkillSaveData> BuildSaveData()
        {
            var list = new List<SkillSaveData>();
            foreach (SkillState state in _states.Values)
            {
                if (state.Level == 0 && state.Xp <= 0f && Array.TrueForAll(state.Perks, p => p < 0))
                {
                    continue;
                }

                list.Add(new SkillSaveData { Id = state.Skill.Id, Level = state.Level, Xp = state.Xp, Perks = new List<int>(state.Perks) });
            }

            list.AddRange(_unknown);
            return list;
        }

        /// <summary>A character's saved skills (null/empty = all at 0). Levels above this build's
        /// cap are kept in the save but count as the cap.</summary>
        public void Restore(List<SkillSaveData> saved)
        {
            _unknown.Clear();
            foreach (SkillState state in _states.Values)
            {
                state.Level = 0;
                state.Xp = 0f;
                Array.Fill(state.Perks, -1);
            }

            if (saved != null)
            {
                foreach (SkillSaveData data in saved)
                {
                    SkillDefinition skill = data != null ? _database.Get(data.Id) : null;
                    if (skill == null)
                    {
                        if (data != null)
                        {
                            _unknown.Add(data);
                        }

                        continue;
                    }

                    SkillState state = State(skill);
                    state.Level = Mathf.Clamp(data.Level, 0, SkillSettings.MaxLevel);
                    state.Xp = Mathf.Max(0f, data.Xp);
                    for (int i = 0; i < state.Perks.Length; i++)
                    {
                        state.Perks[i] = data.Perks != null && i < data.Perks.Count && data.Perks[i] >= 0 && data.Perks[i] <= 1 ? data.Perks[i] : -1;
                    }
                }
            }

            foreach (SkillState state in _states.Values)
            {
                Rebuild(state);
            }
        }

        // ------------------------------------------------------------------ internals

        private SkillState State(SkillDefinition skill)
        {
            if (!_states.TryGetValue(skill, out SkillState state))
            {
                state = new SkillState { Skill = skill, Perks = new int[skill.Stages.Count], WindowStart = -100f };
                Array.Fill(state.Perks, -1);
                _states[skill] = state;
            }

            return state;
        }

        /// <summary>The skill's modifiers on PlayerStats: base bonus x level/100 (level counted up
        /// to the cap) + every chosen perk.</summary>
        private void Rebuild(SkillState state)
        {
            if (_stats == null)
            {
                return;
            }

            var modifiers = new List<StatModifier>();
            float share = Mathf.Min(state.Level, LevelCap) / (float)SkillSettings.MaxLevel;
            if (share > 0f)
            {
                foreach (StatModifier bonus in state.Skill.BaseBonusAt100)
                {
                    modifiers.Add(new StatModifier(bonus.Stat, bonus.Operation, bonus.Value * share, bonus.Scope));
                }
            }

            for (int i = 0; i < state.Perks.Length && i < state.Skill.Stages.Count; i++)
            {
                SkillPerk perk = state.Perks[i] >= 0 ? state.Skill.Stages[i].Option(state.Perks[i]) : null;
                if (perk != null)
                {
                    modifiers.AddRange(perk.Modifiers);
                }
            }

            _stats.SetSource(SourcePrefix + state.Skill.Id, modifiers);
        }
    }
}
