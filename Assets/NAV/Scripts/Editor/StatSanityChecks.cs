using System;
using System.Collections.Generic;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Stats;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The modifier pipeline's checks (MODIFIER_PIPELINE_PLAN_v0.1.md step P1), run on every
    /// recompile like the other *SanityChecks - the project has no assembly definitions, so no
    /// Test Runner yet. Covers: no modifiers = base, the order (base + flat) x (1 + percent),
    /// scopes (alternatives inside a filter, all filters together, нечисть), replacing and
    /// removing a source, limits and rounding, the Changed event, the cache after changes, and
    /// that Get allocates nothing.
    /// </summary>
    [InitializeOnLoad]
    internal static class StatSanityChecks
    {
        private const float Epsilon = 0.0001f;

        static StatSanityChecks()
        {
            RunChecks();
        }

        private static void RunChecks()
        {
            int failures = 0;
            var sword = new StatQuery(WeaponClass.Sword, WeaponTags.OneHanded, DamageType.Slash);
            var greatsword = new StatQuery(WeaponClass.Greatsword, WeaponTags.TwoHanded, DamageType.Slash);
            var battleAxe = new StatQuery(WeaponClass.BattleAxe, WeaponTags.TwoHanded | WeaponTags.Axe, DamageType.Slash);
            var spear = new StatQuery(WeaponClass.Spear, WeaponTags.Polearm, DamageType.Pierce);
            var axeOnTree = new StatQuery(WeaponClass.Tool, WeaponTags.Axe | WeaponTags.Tool, DamageType.Slash, ToolType.Axe);

            // 1. Nothing set: every stat is its base, whatever the query.
            var container = new StatContainer();
            failures += Near(container.Get(StatId.Damage, 12f, sword), 12f, "no modifiers -> base");
            failures += Near(container.Get(StatId.MaxHealth, 25f), 25f, "no modifiers, no query -> base");
            failures += Check(!container.HasModifiers(StatId.Damage), "no modifiers -> HasModifiers false");

            // 2. Order: (base + flat) x (1 + percent), percents add up.
            container.SetSource("a", new List<StatModifier> { StatModifier.Flat(StatId.Armor, 2f), StatModifier.Percent(StatId.Armor, 0.1f) });
            container.SetSource("b", new List<StatModifier> { StatModifier.Percent(StatId.Armor, 0.1f) });
            failures += Near(container.Get(StatId.Armor, 8f), 12f, "(8 + 2) x (1 + 0.2) = 12");
            failures += Near(container.Get(StatId.Damage, 10f), 10f, "another stat stays base");

            // 3. Scopes.
            container.Clear();
            var swords = new StatScope(new[] { WeaponClass.Sword, WeaponClass.Greatsword });
            container.SetSource("swords", new List<StatModifier> { StatModifier.Percent(StatId.Damage, 0.08f, swords) });
            failures += Near(container.Get(StatId.Damage, 10f, sword), 10.8f, "Sword in [Sword,Greatsword]");
            failures += Near(container.Get(StatId.Damage, 10f, greatsword), 10.8f, "Greatsword in [Sword,Greatsword]");
            failures += Near(container.Get(StatId.Damage, 10f, spear), 10f, "Spear not in [Sword,Greatsword]");
            failures += Near(container.Get(StatId.Damage, 10f), 10f, "class scope never matches 'no weapon'");

            container.SetSource("heavy", new List<StatModifier> { StatModifier.Percent(StatId.Damage, 0.1f, new StatScope(tags: WeaponTags.TwoHanded | WeaponTags.Axe)) });
            failures += Near(container.Get(StatId.Damage, 10f, greatsword), 11.8f, "tags are alternatives: two-handed counts");
            failures += Near(container.Get(StatId.Damage, 10f, axeOnTree), 11f, "tags are alternatives: axe counts");
            failures += Near(container.Get(StatId.Damage, 10f, sword), 10.8f, "one-handed sword: only the class bonus");

            container.Clear();
            container.SetSource("slashUnclean", new List<StatModifier> { StatModifier.Percent(StatId.Damage, 0.2f, new StatScope(damageType: DamageType.Slash, uncleanTargetOnly: true)) });
            failures += Near(container.Get(StatId.Damage, 10f, sword), 10f, "filters combine: slash but not unclean");
            failures += Near(container.Get(StatId.Damage, 10f, sword.AgainstUnclean(true)), 12f, "filters combine: slash and unclean");
            failures += Near(container.Get(StatId.Damage, 10f, spear.AgainstUnclean(true)), 10f, "filters combine: unclean but pierce");

            container.SetSource("pick", new List<StatModifier> { StatModifier.Percent(StatId.GatherDamage, 0.12f, new StatScope(tools: new[] { ToolType.Pickaxe })) });
            failures += Near(container.Get(StatId.GatherDamage, 1f, axeOnTree), 1f, "pickaxe bonus not on an axe");
            failures += Near(container.Get(StatId.GatherDamage, 1f, new StatQuery(WeaponClass.Tool, WeaponTags.Tool, DamageType.Pierce, ToolType.Pickaxe)), 1.12f, "pickaxe bonus on a pickaxe");

            // 4. Replace and remove a source; Changed fires; the cache follows.
            int changed = 0;
            container.Clear();
            container.Changed += () => changed++;
            container.SetSource("food", new List<StatModifier> { StatModifier.Flat(StatId.MaxHealth, 15f) });
            failures += Near(container.Get(StatId.MaxHealth, 25f), 40f, "food +15");
            container.SetSource("food", new List<StatModifier> { StatModifier.Flat(StatId.MaxHealth, 5f) });
            failures += Near(container.Get(StatId.MaxHealth, 25f), 30f, "replacing the source drops the old +15");
            container.RemoveSource("food");
            failures += Near(container.Get(StatId.MaxHealth, 25f), 25f, "removed source -> base again");
            failures += Check(!container.HasSource("food"), "removed source is gone");
            failures += Check(changed == 3, $"Changed fired on set/set/remove (got {changed})");
            container.RemoveSource("food");
            failures += Check(changed == 3, "removing a missing source changes nothing");
            container.SetSource("empty", new List<StatModifier>());
            failures += Check(!container.HasSource("empty"), "an empty list removes the source");

            // 5. Limits and rounding: only applied when the stat is modified.
            var limited = new StatContainer(new[]
            {
                new StatDefinition(StatId.BlockReduction, 0f, 0.9f),
                new StatDefinition(StatId.Armor, 0f, 1000f, roundToWhole: true),
            });
            failures += Near(limited.Get(StatId.BlockReduction, 0.95f), 0.95f, "unmodified stat ignores limits (game value untouched)");
            limited.SetSource("perks", new List<StatModifier>
            {
                StatModifier.Percent(StatId.BlockReduction, 0.5f),
                StatModifier.Flat(StatId.Armor, 2.4f),
                StatModifier.Percent(StatId.AttackStamina, -1.5f),
            });
            failures += Near(limited.Get(StatId.BlockReduction, 0.8f), 0.9f, "block reduction capped at 0.9");
            failures += Near(limited.Get(StatId.Armor, 5f), 7f, "armour rounded to whole (7.4 -> 7)");
            failures += Near(limited.Get(StatId.AttackStamina, 10f), 0f, "-150 % never goes negative");

            // 6. Get allocates nothing (scoped and unscoped paths).
            container.Clear();
            container.SetSource("mix", new List<StatModifier>
            {
                StatModifier.Percent(StatId.Damage, 0.08f, swords),
                StatModifier.Flat(StatId.Damage, 1f),
            });
            container.Get(StatId.Damage, 10f, sword);
            long before = GC.GetAllocatedBytesForCurrentThread();
            float sum = 0f;
            for (int i = 0; i < 1000; i++)
            {
                sum += container.Get(StatId.Damage, 10f, sword) + container.Get(StatId.MaxStamina, 50f);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            failures += Check(allocated == 0, $"Get allocates nothing (got {allocated} bytes)");
            failures += Near(sum, 1000f * (11.88f + 50f), "sum of 1000 reads");
            failures += Near(container.Get(StatId.Damage, 10f, battleAxe), 11f, "flat applies to every weapon, class bonus not to the axe");

            failures += CheckWeaponDerivation();

            // P5: fractional gather hits - +12 % over 25 swings is exactly 3 extra, per tool.
            var carry = new FractionalHits();
            int total = 0;
            for (int i = 0; i < 25; i++)
            {
                total += carry.Take(ToolType.Axe, 1.12f);
            }

            failures += Check(total == 28, $"25 swings at 1.12 = 28 hits (got {total})");
            failures += Check(carry.Take(ToolType.Pickaxe, 2f) == 2 && carry.Carried(ToolType.Pickaxe) == 0f, "a whole value passes through, nothing carried");
            failures += Check(carry.Take(ToolType.Pickaxe, 1.5f) == 1 && carry.Take(ToolType.Pickaxe, 1.5f) == 2, "1.5 + 1.5 = 1 then 2");
            failures += Check(carry.Carried(ToolType.Axe) < 0.001f, "the axe's carry is separate and empty after 25 x 0.12");

            if (failures == 0)
            {
                Debug.Log("[StatSanityChecks] All checks passed.");
            }
            else
            {
                Debug.LogError($"[StatSanityChecks] {failures} check(s) failed - see the errors above.");
            }
        }

        // P2: damage type and tags derived from the weapon's existing data.
        private static int CheckWeaponDerivation()
        {
            int failures = 0;
            WeaponDefinition axe = TestWeapon(WeaponClass.HandAxe, WeaponAttackStyle.TwoHanded, DamageType.None);
            WeaponDefinition pickaxe = TestWeapon(WeaponClass.Tool, WeaponAttackStyle.TwoHanded, DamageType.None);
            WeaponDefinition spear = TestWeapon(WeaponClass.Spear, WeaponAttackStyle.Polearm, DamageType.None);
            WeaponDefinition bow = TestWeapon(WeaponClass.Bow, WeaponAttackStyle.Bow, DamageType.None);
            WeaponDefinition bluntSword = TestWeapon(WeaponClass.Sword, WeaponAttackStyle.OneHanded, DamageType.Blunt);
            try
            {
                StatQuery axeFight = WeaponStats.QueryFor(axe, ToolType.Axe);
                StatQuery axeTree = WeaponStats.QueryFor(axe, ToolType.Axe, onResource: true);
                failures += Check(axeFight.DamageType == DamageType.Slash, "axe slashes");
                failures += Check(axeFight.Tags == (WeaponTags.TwoHanded | WeaponTags.Axe), $"axe in a fight: two-handed + axe (got {axeFight.Tags})");
                failures += Check(axeFight.Tool == ToolType.None, "axe in a fight: no tool in use");
                failures += Check(axeTree.Tags == (WeaponTags.TwoHanded | WeaponTags.Axe | WeaponTags.Tool) && axeTree.Tool == ToolType.Axe, $"axe on a tree: + tool, tool Axe (got {axeTree.Tags})");

                StatQuery pickRock = WeaponStats.QueryFor(pickaxe, ToolType.Pickaxe, onResource: true);
                failures += Check(pickRock.DamageType == DamageType.Pierce && pickRock.Tool == ToolType.Pickaxe, "pickaxe pierces, tool Pickaxe on rock");
                failures += Check((pickRock.Tags & WeaponTags.Axe) == 0, "a pickaxe is not an axe");

                failures += Check(WeaponStats.QueryFor(spear).DamageType == DamageType.Pierce && WeaponStats.QueryFor(spear).Tags == WeaponTags.Polearm, "spear: pierce, polearm");
                failures += Check(WeaponStats.QueryFor(bow).DamageType == DamageType.Pierce && WeaponStats.QueryFor(bow).Tags == WeaponTags.Ranged, "bow: pierce, ranged");
                failures += Check(WeaponStats.QueryFor(bluntSword).DamageType == DamageType.Blunt, "an override beats the class default");
                StatQuery fists = WeaponStats.QueryFor(null);
                failures += Check(fists.WeaponClass == WeaponClass.Unarmed && fists.DamageType == DamageType.Blunt && fists.Tags == WeaponTags.Unarmed, "no weapon = fists, blunt");
                failures += Check(WeaponStats.QueryFor(spear, targetIsUnclean: true).TargetIsUnclean, "unclean target carried");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(axe);
                UnityEngine.Object.DestroyImmediate(pickaxe);
                UnityEngine.Object.DestroyImmediate(spear);
                UnityEngine.Object.DestroyImmediate(bow);
                UnityEngine.Object.DestroyImmediate(bluntSword);
            }

            return failures;
        }

        private static WeaponDefinition TestWeapon(WeaponClass weaponClass, WeaponAttackStyle style, DamageType damageType)
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            weapon.hideFlags = HideFlags.HideAndDontSave;
            var serialized = new SerializedObject(weapon);
            serialized.FindProperty("_weaponClass").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(WeaponClass)), weaponClass);
            serialized.FindProperty("_attackStyle").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(WeaponAttackStyle)), style);
            serialized.FindProperty("_damageType").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(typeof(DamageType)), damageType);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return weapon;
        }

        private static int Near(float actual, float expected, string message)
        {
            return Check(Mathf.Abs(actual - expected) < Epsilon * Mathf.Max(1f, Mathf.Abs(expected)), $"{message}: expected {expected}, got {actual}");
        }

        private static int Check(bool condition, string message)
        {
            if (condition)
            {
                return 0;
            }

            Debug.LogError("[StatSanityChecks] FAILED: " + message);
            return 1;
        }
    }
}
