using System;
using System.Collections.Generic;
using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Skills
{
    /// <summary>
    /// One perk card (SKILLS_AND_PERKS_v0.1.md §5): a name, a description and the stat modifiers
    /// it adds while chosen. A perk that needs a mechanic the game doesn't have yet (marked † in
    /// the plan) has no modifiers and NeedsMechanic set - it can't be chosen until it is built.
    /// </summary>
    [Serializable]
    public class SkillPerk
    {
        [SerializeField] private string _id;
        [Tooltip("English name - the localisation key (RU in Resources/Localization/Strings.json).")]
        [SerializeField] private string _name;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private Sprite _icon;
        [SerializeField] private List<StatModifier> _modifiers = new();
        [Tooltip("Needs a mechanic the game doesn't have yet († in the plan) - shown, not choosable.")]
        [SerializeField] private bool _needsMechanic;

        public SkillPerk(string id, string name, string description, bool needsMechanic, params StatModifier[] modifiers)
        {
            _id = id;
            _name = name;
            _description = description;
            _needsMechanic = needsMechanic;
            _modifiers = new List<StatModifier>(modifiers);
        }

        /// <summary>Editor setup: the card's icon (a shared one by stat, SKILLS_AND_PERKS §6.8).</summary>
        public SkillPerk WithIcon(Sprite icon)
        {
            _icon = icon;
            return this;
        }

        public string Id => _id;
        public string Name => NAV.Core.Localization.Loc.T(_name);
        public string Description => NAV.Core.Localization.Loc.T(_description);
        public Sprite Icon => _icon;
        public IReadOnlyList<StatModifier> Modifiers => _modifiers;
        public bool NeedsMechanic => _needsMechanic;
    }

    /// <summary>One rung of a skill's perk ladder: at Level the player picks A or B (§7.2).</summary>
    [Serializable]
    public class SkillPerkStage
    {
        [SerializeField, Range(1, 100)] private int _level = 15;
        [SerializeField] private SkillPerk _optionA;
        [SerializeField] private SkillPerk _optionB;

        public SkillPerkStage(int level, SkillPerk optionA, SkillPerk optionB)
        {
            _level = level;
            _optionA = optionA;
            _optionB = optionB;
        }

        public int Level => _level;
        public SkillPerk OptionA => _optionA;
        public SkillPerk OptionB => _optionB;

        /// <summary>0 = A, 1 = B; anything else null.</summary>
        public SkillPerk Option(int index) => index == 0 ? _optionA : index == 1 ? _optionB : null;
    }
}
