using System;

namespace NAV.Gameplay.Stats
{
    /// <summary>How a modifier combines: result = (base + all Flat) x (1 + all Percent).</summary>
    public enum ModifierOperation
    {
        /// <summary>Added to the base (armour +2, parry window +0.08 s).</summary>
        Flat = 0,
        /// <summary>A fraction added to the multiplier: 0.08 = +8 %, -0.15 = -15 %.</summary>
        Percent = 1,
    }

    /// <summary>
    /// What a hit does - slashing, piercing or crushing (MODIFIER_PIPELINE_PLAN §2). Only the
    /// attacker uses it, to pick its damage bonuses; IDamageable.TakeDamage stays a plain float.
    /// Weapons get it in step P2 (WeaponDefinition, defaulted from WeaponClass).
    /// </summary>
    public enum DamageType
    {
        None = 0,
        Slash = 1,
        Pierce = 2,
        Blunt = 3,
    }

    /// <summary>
    /// Weapon tags a modifier can be scoped to. Derived from existing weapon data in P2
    /// (AttackStyle, WeaponClass, IsRanged, ToolType) - not a field to fill in by hand.
    /// Values are serialized in perk data - never renumber, only append.
    /// </summary>
    [Flags]
    public enum WeaponTags
    {
        None = 0,
        OneHanded = 1 << 0,
        TwoHanded = 1 << 1,
        Polearm = 1 << 2,
        Ranged = 1 << 3,
        /// <summary>An axe, as a weapon or as the tree-felling tool.</summary>
        Axe = 1 << 4,
        /// <summary>A gathering tool (axe or pickaxe used on a resource).</summary>
        Tool = 1 << 5,
        Unarmed = 1 << 6,
        Shield = 1 << 7,
    }
}
