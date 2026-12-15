using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// What is being computed right now - the context a scoped modifier is matched against:
    /// the weapon in use (class, tags, damage type), the tool on a resource, whether the target is
    /// нечисть. <see cref="None"/> for stats with no context (max health, sprint speed...).
    /// A plain struct - building one allocates nothing.
    /// </summary>
    public readonly struct StatQuery
    {
        public static readonly StatQuery None = default;

        public readonly bool HasWeapon;
        public readonly WeaponClass WeaponClass;
        public readonly WeaponTags Tags;
        public readonly DamageType DamageType;
        public readonly ToolType Tool;
        public readonly bool TargetIsUnclean;

        public StatQuery(WeaponClass weaponClass, WeaponTags tags, DamageType damageType, ToolType tool = ToolType.None, bool targetIsUnclean = false)
        {
            HasWeapon = true;
            WeaponClass = weaponClass;
            Tags = tags;
            DamageType = damageType;
            Tool = tool;
            TargetIsUnclean = targetIsUnclean;
        }

        /// <summary>The same query against a target that is (or isn't) нечисть.</summary>
        public StatQuery AgainstUnclean(bool unclean) =>
            HasWeapon ? new StatQuery(WeaponClass, Tags, DamageType, Tool, unclean) : this;

        public override string ToString() =>
            HasWeapon ? $"{WeaponClass} [{Tags}] {DamageType}" + (Tool != ToolType.None ? $" tool {Tool}" : "") + (TargetIsUnclean ? " vs unclean" : "") : "none";
    }
}
