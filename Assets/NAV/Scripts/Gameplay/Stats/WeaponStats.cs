using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// Step P2 of MODIFIER_PIPELINE_PLAN: what the pipeline knows about a weapon, derived from
    /// the data the weapons already have - no new field to fill in on 169 assets.
    ///   Damage type: the asset's override, else by class - Sword, Greatsword, HandAxe,
    ///     BattleAxe slash; Dagger, Spear, Bow pierce; Mace, Warhammer, Unarmed, Shield crush;
    ///     Tool by the item's tool (axe slash, pickaxe pierce, hammer crush).
    ///   Tags: the swing (AttackStyle: one-handed, two-handed, polearm, ranged, unarmed, shield),
    ///     Axe for hand/battle axes and the axe tool, Tool only while hitting a resource (so a
    ///     "chopping costs less" perk never touches a fight).
    /// </summary>
    public static class WeaponStats
    {
        public static DamageType DamageTypeOf(WeaponDefinition weapon, ToolType itemTool = ToolType.None)
        {
            if (weapon == null)
            {
                return DamageType.Blunt;
            }

            return weapon.DamageTypeOverride != DamageType.None
                ? weapon.DamageTypeOverride
                : DefaultDamageType(weapon.WeaponClass, itemTool);
        }

        public static DamageType DefaultDamageType(WeaponClass weaponClass, ToolType itemTool = ToolType.None)
        {
            switch (weaponClass)
            {
                case WeaponClass.Sword:
                case WeaponClass.Greatsword:
                case WeaponClass.HandAxe:
                case WeaponClass.BattleAxe:
                    return DamageType.Slash;
                case WeaponClass.Dagger:
                case WeaponClass.Spear:
                case WeaponClass.Bow:
                    return DamageType.Pierce;
                case WeaponClass.Tool:
                    return itemTool == ToolType.Axe ? DamageType.Slash
                        : itemTool == ToolType.Pickaxe ? DamageType.Pierce
                        : DamageType.Blunt;
                default:
                    // Mace, Warhammer, Unarmed, Shield.
                    return DamageType.Blunt;
            }
        }

        /// <summary>How hard a weapon's hits shake a creature for their damage (HitInfo.StaggerPower):
        /// the asset's own value, else by class - blunt and heavy more, light and thrusting less. A
        /// shield bash does little damage, so it needs a lot to be worth using.</summary>
        public static float StaggerPowerOf(WeaponDefinition weapon)
        {
            if (weapon == null)
            {
                return 1f;
            }

            if (weapon.StaggerPowerOverride > 0f)
            {
                return weapon.StaggerPowerOverride;
            }

            switch (weapon.WeaponClass)
            {
                case WeaponClass.Dagger:
                case WeaponClass.Bow:
                    return 0.5f;
                case WeaponClass.Unarmed:
                case WeaponClass.Spear:
                    return 0.8f;
                case WeaponClass.Greatsword:
                    return 1.1f;
                case WeaponClass.BattleAxe:
                    return 1.2f;
                case WeaponClass.Mace:
                    return 1.5f;
                case WeaponClass.Warhammer:
                    return 1.6f;
                case WeaponClass.Shield:
                    return 2.5f;
                default:
                    // Sword, HandAxe, Tool.
                    return 1f;
            }
        }

        public static WeaponTags TagsOf(WeaponDefinition weapon, ToolType itemTool = ToolType.None, bool onResource = false)
        {
            if (weapon == null)
            {
                return WeaponTags.Unarmed;
            }

            WeaponTags tags = TagsOfStyle(weapon.AttackStyle);
            if (weapon.IsRanged)
            {
                tags |= WeaponTags.Ranged;
            }

            if (weapon.WeaponClass == WeaponClass.HandAxe || weapon.WeaponClass == WeaponClass.BattleAxe || itemTool == ToolType.Axe)
            {
                tags |= WeaponTags.Axe;
            }

            if (onResource && itemTool != ToolType.None)
            {
                tags |= WeaponTags.Tool;
            }

            return tags;
        }

        /// <summary>The query for a swing / shot with this weapon. itemTool = the held item's
        /// ToolType; onResource = the hit lands on a tree / rock (the tool is in use).</summary>
        public static StatQuery QueryFor(WeaponDefinition weapon, ToolType itemTool = ToolType.None, bool onResource = false, bool targetIsUnclean = false)
        {
            WeaponClass weaponClass = weapon != null ? weapon.WeaponClass : WeaponClass.Unarmed;
            return new StatQuery(weaponClass, TagsOf(weapon, itemTool, onResource), DamageTypeOf(weapon, itemTool),
                onResource ? itemTool : ToolType.None, targetIsUnclean);
        }

        private static WeaponTags TagsOfStyle(WeaponAttackStyle style)
        {
            switch (style)
            {
                case WeaponAttackStyle.OneHanded:
                    return WeaponTags.OneHanded;
                case WeaponAttackStyle.TwoHanded:
                    return WeaponTags.TwoHanded;
                case WeaponAttackStyle.Polearm:
                    return WeaponTags.Polearm;
                case WeaponAttackStyle.Shield:
                    return WeaponTags.Shield;
                case WeaponAttackStyle.Bow:
                    return WeaponTags.Ranged;
                default:
                    return WeaponTags.Unarmed;
            }
        }
    }
}
