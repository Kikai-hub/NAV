using System;
using System.Text;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using UnityEngine;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// Where a modifier applies (MODIFIER_PIPELINE_PLAN §2). Every filter left empty matches
    /// anything; a set filter must match. Inside one filter the entries are alternatives
    /// ("Sword or Greatsword", "two-handed or axe"); different filters must all match
    /// ("Slash damage against нечисть"). An empty scope applies always.
    /// </summary>
    [Serializable]
    public struct StatScope
    {
        [Tooltip("Weapon classes (any of them). Empty = any weapon or none.")]
        [SerializeField] private WeaponClass[] _weaponClasses;
        [Tooltip("Weapon tags (any of them). None = any.")]
        [SerializeField] private WeaponTags _tags;
        [Tooltip("Damage type of the hit. None = any.")]
        [SerializeField] private DamageType _damageType;
        [Tooltip("Gathering tools (any of them). Empty = any.")]
        [SerializeField] private ToolType[] _tools;
        [Tooltip("Only against нечисть (IUncleanTarget).")]
        [SerializeField] private bool _uncleanTargetOnly;

        public StatScope(WeaponClass[] weaponClasses = null, WeaponTags tags = WeaponTags.None, DamageType damageType = DamageType.None,
            ToolType[] tools = null, bool uncleanTargetOnly = false)
        {
            _weaponClasses = weaponClasses;
            _tags = tags;
            _damageType = damageType;
            _tools = tools;
            _uncleanTargetOnly = uncleanTargetOnly;
        }

        public static StatScope Always => default;

        // Read-only views for text (the Skills tab's bonus lines).
        public System.Collections.Generic.IReadOnlyList<WeaponClass> WeaponClasses => _weaponClasses ?? Array.Empty<WeaponClass>();
        public WeaponTags Tags => _tags;
        public DamageType DamageType => _damageType;
        public System.Collections.Generic.IReadOnlyList<ToolType> Tools => _tools ?? Array.Empty<ToolType>();
        public bool UncleanTargetOnly => _uncleanTargetOnly;

        public bool IsEmpty =>
            (_weaponClasses == null || _weaponClasses.Length == 0) && _tags == WeaponTags.None && _damageType == DamageType.None
            && (_tools == null || _tools.Length == 0) && !_uncleanTargetOnly;

        public bool Matches(in StatQuery query)
        {
            if (_weaponClasses != null && _weaponClasses.Length > 0)
            {
                if (!query.HasWeapon || Array.IndexOf(_weaponClasses, query.WeaponClass) < 0)
                {
                    return false;
                }
            }

            if (_tags != WeaponTags.None && (query.Tags & _tags) == 0)
            {
                return false;
            }

            if (_damageType != DamageType.None && query.DamageType != _damageType)
            {
                return false;
            }

            if (_tools != null && _tools.Length > 0)
            {
                if (query.Tool == ToolType.None || Array.IndexOf(_tools, query.Tool) < 0)
                {
                    return false;
                }
            }

            return !_uncleanTargetOnly || query.TargetIsUnclean;
        }

        public override string ToString()
        {
            if (IsEmpty)
            {
                return "always";
            }

            var text = new StringBuilder();
            if (_weaponClasses != null && _weaponClasses.Length > 0)
            {
                text.Append(string.Join(",", _weaponClasses)).Append(' ');
            }

            if (_tags != WeaponTags.None)
            {
                text.Append('[').Append(_tags).Append("] ");
            }

            if (_damageType != DamageType.None)
            {
                text.Append(_damageType).Append(' ');
            }

            if (_tools != null && _tools.Length > 0)
            {
                text.Append("tool ").Append(string.Join(",", _tools)).Append(' ');
            }

            if (_uncleanTargetOnly)
            {
                text.Append("vs unclean");
            }

            return text.ToString().Trim();
        }
    }
}
