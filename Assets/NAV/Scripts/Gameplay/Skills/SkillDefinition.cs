using System;
using System.Collections.Generic;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Skills
{
    /// <summary>What a skill grows from - SkillXpSources gives XP to every skill whose flags match.</summary>
    [Flags]
    public enum SkillActivity
    {
        None = 0,
        /// <summary>A weapon hit (melee or arrow) on a living target with one of Weapon Classes.</summary>
        WeaponHit = 1 << 0,
        /// <summary>A blocked or parried hit.</summary>
        Block = 1 << 1,
        /// <summary>A tool hit on a resource needing Gather Tool, and felling/mining it out.</summary>
        Gather = 1 << 2,
        Sprint = 1 << 3,
        Jump = 1 << 4,
        Sneak = 1 << 5,
        Swim = 1 << 6,
    }

    /// <summary>The Skills tab's sections (SKILLS_AND_PERKS §6.3).</summary>
    public enum SkillGroup
    {
        Weapons = 0,
        DefenseAndGathering = 1,
        Movement = 2,
    }

    /// <summary>
    /// One skill (GDD §7, SKILLS_AND_PERKS_v0.1.md): grows by use from 0 to 100, gives a base bonus
    /// that grows evenly with the level (Base Bonus At Level 100 x level / 100, through the
    /// modifier pipeline), and a ladder of perk stages (15, 30 ... 100) with a choice of two.
    /// The XP curve is shared (SkillSettings); Growth Factor speeds or slows this one skill.
    /// </summary>
    [CreateAssetMenu(fileName = "Skill", menuName = "NAV/Skills/Skill Definition")]
    public class SkillDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [Tooltip("English name - the localisation key.")]
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private Sprite _icon;
        [SerializeField] private SkillGroup _group;

        [Header("Growth")]
        [SerializeField] private SkillActivity _activities;
        [Tooltip("WeaponHit: hits with these weapon classes count.")]
        [SerializeField] private WeaponClass[] _weaponClasses = new WeaponClass[0];
        [Tooltip("Gather: hits on resources needing this tool count.")]
        [SerializeField] private ToolType _gatherTool;
        [Tooltip("Multiplies every XP gain of this skill (1 = the plan's numbers).")]
        [SerializeField, Min(0.01f)] private float _growthFactor = 1f;

        [Header("Bonuses")]
        [Tooltip("The base bonus at level 100; at level L it is L/100 of each value.")]
        [SerializeField] private List<StatModifier> _baseBonusAt100 = new();
        [SerializeField] private List<SkillPerkStage> _stages = new();

        public string Id => _id;
        public string DisplayName => NAV.Core.Localization.Loc.T(_displayName);
        public string Description => NAV.Core.Localization.Loc.T(_description);
        public Sprite Icon => _icon;
        public SkillGroup Group => _group;
        public SkillActivity Activities => _activities;
        public ToolType GatherTool => _gatherTool;
        public float GrowthFactor => _growthFactor;
        public IReadOnlyList<StatModifier> BaseBonusAt100 => _baseBonusAt100;
        public IReadOnlyList<SkillPerkStage> Stages => _stages;

        public bool GrowsFrom(SkillActivity activity) => (_activities & activity) != 0;

        public bool UsesWeaponClass(WeaponClass weaponClass) => Array.IndexOf(_weaponClasses, weaponClass) >= 0;

#if UNITY_EDITOR
        /// <summary>Editor setup only (SkillSetup).</summary>
        public void EditorFill(string id, string displayName, string description, SkillGroup group, SkillActivity activities,
            WeaponClass[] weaponClasses, ToolType gatherTool, List<StatModifier> baseBonusAt100, List<SkillPerkStage> stages)
        {
            _id = id;
            _displayName = displayName;
            _description = description;
            _group = group;
            _activities = activities;
            _weaponClasses = weaponClasses ?? new WeaponClass[0];
            _gatherTool = gatherTool;
            _baseBonusAt100 = baseBonusAt100;
            _stages = stages;
        }

        public void EditorSetIcon(Sprite icon) => _icon = icon;
#endif
    }
}
