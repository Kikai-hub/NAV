using System.Collections.Generic;
using System.Text;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Stats;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Stats > Report Weapon Tags (MODIFIER_PIPELINE_PLAN step P2): one pass over every
    /// WeaponDefinition and the items that hold it - effective damage type and tags (as a weapon
    /// and, for tools, on a resource), grouped by class and swing, with anything odd flagged
    /// (no damage type, no swing tag, an override that differs from the class default).
    /// </summary>
    internal static class WeaponStatsReport
    {
        [MenuItem("NAV/Stats/Report Weapon Tags")]
        private static void ReportMenu()
        {
            Debug.Log(Report());
        }

        internal static string Report()
        {
            var itemTool = new Dictionary<WeaponDefinition, ToolType>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && item.Weapon != null)
                {
                    itemTool[item.Weapon] = item.ToolType;
                }
            }

            var groups = new SortedDictionary<string, List<string>>();
            var problems = new List<string>();
            int total = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition"))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (weapon == null)
                {
                    continue;
                }

                total++;
                itemTool.TryGetValue(weapon, out ToolType tool);
                StatQuery asWeapon = WeaponStats.QueryFor(weapon, tool);
                string line = $"{asWeapon.DamageType} [{asWeapon.Tags}]";
                if (tool != ToolType.None)
                {
                    StatQuery onResource = WeaponStats.QueryFor(weapon, tool, onResource: true);
                    line += $"; on a resource: tool {onResource.Tool} [{onResource.Tags}]";
                }

                string key = $"{weapon.WeaponClass} / {weapon.AttackStyle}" + (tool != ToolType.None ? $" / item tool {tool}" : "") + " -> " + line;
                if (!groups.TryGetValue(key, out List<string> names))
                {
                    names = new List<string>();
                    groups[key] = names;
                }

                names.Add(weapon.name);

                if (asWeapon.DamageType == DamageType.None)
                {
                    problems.Add($"{weapon.name}: no damage type");
                }

                if ((asWeapon.Tags & (WeaponTags.OneHanded | WeaponTags.TwoHanded | WeaponTags.Polearm | WeaponTags.Ranged | WeaponTags.Unarmed | WeaponTags.Shield)) == 0)
                {
                    problems.Add($"{weapon.name}: no swing tag");
                }

                if (weapon.DamageTypeOverride != DamageType.None && weapon.DamageTypeOverride != WeaponStats.DefaultDamageType(weapon.WeaponClass, tool))
                {
                    problems.Add($"{weapon.name}: damage type overridden to {weapon.DamageTypeOverride} (class default {WeaponStats.DefaultDamageType(weapon.WeaponClass, tool)})");
                }
            }

            var text = new StringBuilder();
            text.AppendLine($"[WeaponStatsReport] {total} weapons, {groups.Count} groups, {problems.Count} problem(s).");
            foreach (KeyValuePair<string, List<string>> group in groups)
            {
                text.Append("  ").Append(group.Key).Append("  x").Append(group.Value.Count)
                    .Append("  (e.g. ").Append(group.Value[0]).AppendLine(")");
            }

            foreach (string problem in problems)
            {
                text.Append("  ! ").AppendLine(problem);
            }

            return text.ToString();
        }
    }
}
