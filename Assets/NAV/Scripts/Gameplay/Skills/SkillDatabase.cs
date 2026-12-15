using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Skills
{
    /// <summary>Every skill in the game (ScriptableObjects/Skills/SkillDatabase) - the player's
    /// skills, saves and the console look skills up here by id.</summary>
    [CreateAssetMenu(fileName = "SkillDatabase", menuName = "NAV/Skills/Skill Database")]
    public class SkillDatabase : ScriptableObject
    {
        [SerializeField] private List<SkillDefinition> _skills = new();

        public IReadOnlyList<SkillDefinition> Skills => _skills;

        public SkillDefinition Get(string id)
        {
            foreach (SkillDefinition skill in _skills)
            {
                if (skill != null && string.Equals(skill.Id, id, System.StringComparison.OrdinalIgnoreCase))
                {
                    return skill;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        public void EditorAssign(List<SkillDefinition> skills) => _skills = skills;
#endif
    }
}
