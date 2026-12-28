using System.Collections.Generic;
using System.Globalization;
using NAV.Core.Localization;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Stats;

namespace NAV.UI
{
    /// <summary>
    /// A stat modifier as the player reads it: "+37.5% damage (swords)", "+3 armour",
    /// "-6.6% sprint stamina". Used by the Skills tab for the base bonus of a level (perks carry
    /// their own written description). English keys, translated through Loc.
    /// </summary>
    public static class StatText
    {
        private static readonly Dictionary<StatId, string> Names = new()
        {
            { StatId.Damage, "damage" },
            { StatId.AttackSpeed, "attack speed" },
            { StatId.AttackStamina, "attack stamina" },
            { StatId.Range, "reach" },
            { StatId.BlockReduction, "block strength" },
            { StatId.BlockStamina, "block stamina" },
            { StatId.ParryWindow, "parry window" },
            { StatId.Armor, "armour" },
            { StatId.MaxHealth, "max health" },
            { StatId.MaxStamina, "max stamina" },
            { StatId.StaminaRegen, "stamina regeneration" },
            { StatId.HealthRegen, "health regeneration" },
            { StatId.SprintSpeed, "sprint speed" },
            { StatId.SprintStamina, "sprint stamina" },
            { StatId.JumpHeight, "jump height" },
            { StatId.JumpStamina, "jump stamina" },
            { StatId.CrouchSpeed, "crouched speed" },
            { StatId.Stealth, "how far creatures notice you" },
            { StatId.SwimSpeed, "swim speed" },
            { StatId.SwimStamina, "swim stamina" },
            { StatId.GatherDamage, "gathering power" },
            { StatId.DrawTime, "bow draw time" },
            { StatId.ProjectileSpeed, "arrow speed" },
        };

        private static readonly Dictionary<WeaponClass, string> Classes = new()
        {
            { WeaponClass.Unarmed, "fists" }, { WeaponClass.Tool, "tools" }, { WeaponClass.Dagger, "knives" },
            { WeaponClass.Sword, "swords" }, { WeaponClass.Greatsword, "greatswords" }, { WeaponClass.HandAxe, "axes" },
            { WeaponClass.BattleAxe, "battle axes" }, { WeaponClass.Mace, "maces" }, { WeaponClass.Warhammer, "warhammers" },
            { WeaponClass.Spear, "spears" }, { WeaponClass.Shield, "shields" }, { WeaponClass.Bow, "bows" },
        };

        /// <summary>One modifier as a short line.</summary>
        public static string Describe(StatModifier modifier)
        {
            string amount = modifier.Operation == ModifierOperation.Percent
                ? (modifier.Value * 100f).ToString("+0.#;-0.#", CultureInfo.CurrentCulture) + "%"
                : modifier.Value.ToString("+0.##;-0.##", CultureInfo.CurrentCulture);
            string stat = Loc.T(Names.TryGetValue(modifier.Stat, out string name) ? name : modifier.Stat.ToString());
            string scope = Scope(modifier.Scope);
            return string.IsNullOrEmpty(scope) ? $"{amount} {stat}" : $"{amount} {stat} ({scope})";
        }

        /// <summary>What a food gives, for the tooltip: "+42 health, +18 stamina", "+3 health per second", "Lasts 20 min".</summary>
        public static string Describe(NAV.Gameplay.Survival.FoodDefinition food)
        {
            var bonuses = new List<string>();
            if (food.HealthBonus > 0f)
            {
                bonuses.Add(Loc.F("+{0:0.#} health", food.HealthBonus));
            }

            if (food.StaminaBonus > 0f)
            {
                bonuses.Add(Loc.F("+{0:0.#} stamina", food.StaminaBonus));
            }

            var lines = new List<string>();
            if (bonuses.Count > 0)
            {
                lines.Add(string.Join(", ", bonuses));
            }

            if (food.HealthRegenPerSecond > 0f)
            {
                lines.Add(Loc.F("+{0:0.#} health per second", food.HealthRegenPerSecond));
            }

            if (food.Modifiers.Count > 0)
            {
                lines.Add(Describe(food.Modifiers));
            }

            lines.Add(Loc.F("Lasts {0:0.#} min", food.DurationSeconds / 60f));
            return string.Join("\n", lines);
        }

        /// <summary>Every modifier, one per line.</summary>
        public static string Describe(IEnumerable<StatModifier> modifiers)
        {
            var lines = new List<string>();
            foreach (StatModifier modifier in modifiers)
            {
                lines.Add(Describe(modifier));
            }

            return string.Join("\n", lines);
        }

        // "swords, greatswords" / "axe on trees" / "two-handed, axes" / "slashing" / "against the unclean".
        private static string Scope(StatScope scope)
        {
            if (scope.IsEmpty)
            {
                return null;
            }

            var parts = new List<string>();
            foreach (WeaponClass weaponClass in scope.WeaponClasses)
            {
                parts.Add(Loc.T(Classes.TryGetValue(weaponClass, out string className) ? className : weaponClass.ToString()));
            }

            var tagParts = new List<string>();
            if ((scope.Tags & WeaponTags.TwoHanded) != 0) tagParts.Add("two-handed");
            if ((scope.Tags & WeaponTags.OneHanded) != 0) tagParts.Add("one-handed");
            if ((scope.Tags & WeaponTags.Polearm) != 0) tagParts.Add("polearms");
            if ((scope.Tags & WeaponTags.Ranged) != 0) tagParts.Add("ranged");
            if ((scope.Tags & WeaponTags.Axe) != 0) tagParts.Add("axes");
            if ((scope.Tags & WeaponTags.Unarmed) != 0) tagParts.Add("fists");
            if ((scope.Tags & WeaponTags.Shield) != 0) tagParts.Add("shields");
            if ((scope.Tags & WeaponTags.Tool) != 0) tagParts.Add("tools");
            foreach (string tag in tagParts)
            {
                parts.Add(Loc.T(tag));
            }

            foreach (ToolType tool in scope.Tools)
            {
                parts.Add(Loc.T(tool == ToolType.Axe ? "axe on trees" : tool == ToolType.Pickaxe ? "pickaxe on rock" : tool.ToString()));
            }

            if (scope.DamageType != DamageType.None)
            {
                parts.Add(Loc.T(scope.DamageType == DamageType.Slash ? "slashing" : scope.DamageType == DamageType.Pierce ? "piercing" : "crushing"));
            }

            if (scope.UncleanTargetOnly)
            {
                parts.Add(Loc.T("against the unclean"));
            }

            return string.Join(", ", parts);
        }
    }
}
