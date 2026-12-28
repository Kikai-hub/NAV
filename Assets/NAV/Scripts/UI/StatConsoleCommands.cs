using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using NAV.Gameplay.Stats;

namespace NAV.UI
{
    /// <summary>
    /// The modifier pipeline's console commands (MODIFIER_PIPELINE_PLAN step P6):
    ///   stat                       - stats that have modifiers, and the sources
    ///   stat &lt;id&gt;                  - breakdown for the weapon in hand: base, every modifier (and
    ///                                whether it applies here), limits, result
    ///   stat add &lt;id&gt; &lt;value&gt;[%] [scope...] - a test modifier (source "console"); value with %
    ///                                is a percent (8% = +8 %), without - flat; scope words: weapon
    ///                                classes (Sword), tags (TwoHanded), damage types (Slash),
    ///                                tool:Axe / tool:Pickaxe, unclean
    ///   stat remove [n|all]        - drops console modifier n (from `stat list`) or all of them
    ///   stat list                  - every source and its modifiers
    /// Bases come from the player's own data (the weapon in hand, the stamina/health assets, the
    /// motor), so `stat` shows exactly what the game computes.
    /// </summary>
    public static class StatConsoleCommands
    {
        private const string ConsoleSource = "console";

        private static readonly List<StatModifier> ConsoleModifiers = new();

        public static void Register(Func<PlayerMotor> player)
        {
            DevConsole.Register("stat", "stat [<id> | add <id> <value>[%] [scope...] | remove [n|all] | list]",
                "Modifier pipeline: breakdown of a stat, test modifiers. Ids: " + string.Join(", ", Enum.GetNames(typeof(StatId))) + ".",
                args => Run(player(), args));
        }

        private static string Run(PlayerMotor motor, string[] args)
        {
            PlayerStats stats = motor != null ? motor.GetComponent<PlayerStats>() : null;
            if (stats == null)
            {
                return "The player has no PlayerStats (NAV > Stats > Build Stat Definitions).";
            }

            // A new player (another world, Play Mode again) starts without the console source.
            if (!stats.Container.HasSource(ConsoleSource))
            {
                ConsoleModifiers.Clear();
            }

            if (args.Length == 0)
            {
                return Summary(stats);
            }

            switch (args[0].ToLowerInvariant())
            {
                case "add":
                    return Add(stats, args);
                case "remove":
                    return Remove(stats, args);
                case "list":
                    return List(stats);
                default:
                    StatId stat = ParseStat(args[0]);
                    StatQuery query = QueryFor(motor, stat);
                    return stats.Container.Explain(stat, BaseOf(motor, stat), query);
            }
        }

        private static string Summary(PlayerStats stats)
        {
            var modified = Enum.GetValues(typeof(StatId)).Cast<StatId>().Where(s => stats.Container.HasModifiers(s)).ToList();
            string sources = string.Join(", ", stats.Container.SourceKeys);
            return modified.Count == 0
                ? "No modifiers - every stat is the game's own value."
                : $"Modified: {string.Join(", ", modified)}. Sources: {sources}. Try: stat {modified[0]}";
        }

        private static string Add(PlayerStats stats, string[] args)
        {
            if (args.Length < 3)
            {
                throw new ArgumentException("Which stat and how much?");
            }

            StatId stat = ParseStat(args[1]);
            string text = args[2].Trim();
            bool percent = text.EndsWith("%", StringComparison.Ordinal);
            string number = (percent ? text.Substring(0, text.Length - 1) : text).Replace(',', '.');
            if (!float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                throw new ArgumentException($"'{text}' is not a number.");
            }

            StatModifier modifier = percent
                ? StatModifier.Percent(stat, value / 100f, ParseScope(args.Skip(3)))
                : StatModifier.Flat(stat, value, ParseScope(args.Skip(3)));
            ConsoleModifiers.Add(modifier);
            stats.SetSource(ConsoleSource, ConsoleModifiers);
            return $"Added #{ConsoleModifiers.Count}: {modifier}.";
        }

        private static string Remove(PlayerStats stats, string[] args)
        {
            if (args.Length < 2 || args[1].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                int count = ConsoleModifiers.Count;
                ConsoleModifiers.Clear();
                stats.RemoveSource(ConsoleSource);
                return $"Removed {count} console modifier(s).";
            }

            int index = DevConsole.Int(args, 1, 0) - 1;
            if (index < 0 || index >= ConsoleModifiers.Count)
            {
                throw new ArgumentException($"No console modifier #{args[1]} (there are {ConsoleModifiers.Count}).");
            }

            StatModifier removed = ConsoleModifiers[index];
            ConsoleModifiers.RemoveAt(index);
            stats.SetSource(ConsoleSource, ConsoleModifiers);
            return $"Removed: {removed}.";
        }

        private static string List(PlayerStats stats)
        {
            var text = new StringBuilder();
            foreach (string key in stats.Container.SourceKeys)
            {
                text.Append(key).AppendLine(":");
                if (key == ConsoleSource)
                {
                    for (int i = 0; i < ConsoleModifiers.Count; i++)
                    {
                        text.Append("  #").Append(i + 1).Append(' ').AppendLine(ConsoleModifiers[i].ToString());
                    }
                }
            }

            foreach (ToolType tool in new[] { ToolType.Axe, ToolType.Pickaxe })
            {
                float carry = stats.GatherCarry.Carried(tool);
                if (carry > 0f)
                {
                    text.Append("gather carry ").Append(tool).Append(": ").AppendLine(carry.ToString("0.##", CultureInfo.InvariantCulture));
                }
            }

            return text.Length == 0 ? "No sources." : text.ToString().TrimEnd();
        }

        private static StatId ParseStat(string text)
        {
            if (Enum.TryParse(text, true, out StatId stat) && Enum.IsDefined(typeof(StatId), stat))
            {
                return stat;
            }

            throw new ArgumentException($"No stat '{text}'. Ids: {string.Join(", ", Enum.GetNames(typeof(StatId)))}.");
        }

        private static StatScope ParseScope(IEnumerable<string> words)
        {
            var classes = new List<WeaponClass>();
            var tools = new List<ToolType>();
            WeaponTags tags = WeaponTags.None;
            DamageType damageType = DamageType.None;
            bool unclean = false;
            foreach (string word in words)
            {
                if (word.Equals("unclean", StringComparison.OrdinalIgnoreCase))
                {
                    unclean = true;
                }
                else if (word.StartsWith("tool:", StringComparison.OrdinalIgnoreCase) && Enum.TryParse(word.Substring(5), true, out ToolType tool))
                {
                    tools.Add(tool);
                }
                else if (Enum.TryParse(word, true, out WeaponClass weaponClass) && Enum.IsDefined(typeof(WeaponClass), weaponClass))
                {
                    classes.Add(weaponClass);
                }
                else if (Enum.TryParse(word, true, out WeaponTags tag) && tag != WeaponTags.None)
                {
                    tags |= tag;
                }
                else if (Enum.TryParse(word, true, out DamageType type) && type != DamageType.None)
                {
                    damageType = type;
                }
                else
                {
                    throw new ArgumentException($"Unknown scope word '{word}' (weapon class, tag, damage type, tool:Axe, unclean).");
                }
            }

            return new StatScope(classes.Count > 0 ? classes.ToArray() : null, tags, damageType, tools.Count > 0 ? tools.ToArray() : null, unclean);
        }

        // The context the game itself uses for this stat: the weapon in hand (with the held
        // item's tool; on a resource for gathering).
        private static StatQuery QueryFor(PlayerMotor motor, StatId stat)
        {
            var combat = motor.GetComponent<PlayerCombat>();
            var equipment = motor.GetComponent<PlayerEquipment>();
            ToolType tool = equipment != null && equipment.MainHand != null ? equipment.MainHand.ToolType : ToolType.None;
            WeaponDefinition weapon = combat != null ? combat.EquippedWeapon : null;
            switch (stat)
            {
                case StatId.MaxHealth:
                case StatId.MaxStamina:
                case StatId.StaminaRegen:
                case StatId.HealthRegen:
                case StatId.SprintSpeed:
                case StatId.SprintStamina:
                case StatId.JumpHeight:
                case StatId.JumpStamina:
                case StatId.CrouchSpeed:
                case StatId.Stealth:
                case StatId.SwimSpeed:
                case StatId.SwimStamina:
                    return StatQuery.None;
                case StatId.GatherDamage:
                    return WeaponStats.QueryFor(weapon, tool, onResource: tool != ToolType.None);
                default:
                    return WeaponStats.QueryFor(weapon, tool);
            }
        }

        // The game's own value of the stat right now (what the hook passes as the base).
        private static float BaseOf(PlayerMotor motor, StatId stat)
        {
            var combat = motor.GetComponent<PlayerCombat>();
            WeaponDefinition weapon = combat != null ? combat.EquippedWeapon : null;
            var stamina = motor.GetComponent<PlayerStamina>();
            var health = motor.GetComponent<PlayerHealth>();
            var equipment = motor.GetComponent<PlayerEquipment>();
            switch (stat)
            {
                case StatId.Damage: return weapon != null ? weapon.Damage : 0f;
                case StatId.AttackSpeed: return 1f;
                case StatId.AttackStamina: return weapon != null ? weapon.AttackStaminaCost : 0f;
                case StatId.Range: return weapon != null ? weapon.Range : 0f;
                case StatId.BlockReduction: return weapon != null ? weapon.BlockDamageReduction : 0f;
                case StatId.BlockStamina: return weapon != null ? weapon.BlockStaminaCostPerHit : 0f;
                case StatId.ParryWindow: return weapon != null ? weapon.ParryWindowSeconds : 0f;
                case StatId.Armor: return equipment != null ? equipment.TotalArmor : 0f;
                case StatId.MaxHealth: return health != null ? health.BaseMaxHealth : 0f;
                case StatId.MaxStamina: return stamina != null ? stamina.BaseStats.MaxStamina : 0f;
                case StatId.StaminaRegen: return stamina != null ? stamina.BaseStats.RegenPerSecond : 0f;
                case StatId.HealthRegen: return health != null ? health.BaseRegenPerSecond : 0f;
                case StatId.SprintSpeed: return motor.BaseSprintSpeed;
                case StatId.SprintStamina: return stamina != null ? stamina.BaseStats.SprintDrainPerSecond : 0f;
                case StatId.JumpHeight: return motor.BaseJumpHeight;
                case StatId.JumpStamina: return stamina != null ? stamina.BaseStats.JumpStaminaCost : 0f;
                case StatId.CrouchSpeed: return motor.BaseCrouchSpeed;
                case StatId.Stealth: return motor.BaseCrouchVisibility;
                case StatId.SwimSpeed: return motor.BaseSwimSpeed;
                case StatId.SwimStamina: return stamina != null ? stamina.BaseStats.SwimDrainPerSecond : 0f;
                case StatId.GatherDamage: return 1f;
                case StatId.DrawTime: return weapon != null && weapon.IsRanged ? weapon.DrawSeconds : 0f;
                case StatId.ProjectileSpeed: return weapon != null && weapon.IsRanged ? weapon.ProjectileSpeed : 0f;
                default: return 0f;
            }
        }
    }
}
