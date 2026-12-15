using System.Collections.Generic;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Skills;
using NAV.Gameplay.Stats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Skills > Build Skills (ROADMAP Phase 7b, first vertical cut, 2026-12-11): writes
    /// ScriptableObjects/Skills - SkillSettings (curve, XP, anti-farm, death), all 14 skills with
    /// their 7 perk stages from SKILLS_AND_PERKS_v0.1.md §5.1-5.14 (perks marked † get no modifiers
    /// and Needs Mechanic) and the SkillDatabase - and puts PlayerSkills + SkillXpSources on the
    /// scene's player. Re-run to rewrite the data (assets keep their GUIDs). Numbers are the plan's
    /// starting values, tuned in play. Base bonuses at level 100 (the plan gives only the idea):
    /// weapon skills +50 % damage and -15 % attack stamina with their weapons (Bows: -25 % draw time
    /// instead of stamina); Blocking +25 % block, -30 % block stamina; Woodcutting / Mining +50 %
    /// gather damage with their tool; Run -33 % sprint stamina, +10 % speed; Jump -30 % jump stamina,
    /// +15 % height; Sneak noticed 30 % closer, +15 % crouched speed; Swim -40 % stamina, +15 % speed.
    /// </summary>
    internal static class SkillSetup
    {
        private const string Folder = "Assets/NAV/ScriptableObjects/Skills";

        private static readonly WeaponClass[] SwordClasses = { WeaponClass.Sword, WeaponClass.Greatsword };

        [MenuItem("NAV/Skills/Build Skills")]
        internal static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/ScriptableObjects", "Skills");
            }

            SkillSettings settings = LoadOrCreate<SkillSettings>(Folder + "/SkillSettings.asset");
            // Order = the Skills tab's order inside each group (SKILLS_AND_PERKS §2).
            var skills = new List<SkillDefinition>
            {
                BuildSwords(), BuildKnives(), BuildClubs(), BuildSpears(), BuildAxes(), BuildBows(), BuildUnarmed(),
                BuildBlocking(), BuildWoodcutting(), BuildMining(),
                BuildRun(), BuildJump(), BuildSneak(), BuildSwim(),
            };

            SkillDatabase database = LoadOrCreate<SkillDatabase>(Folder + "/SkillDatabase.asset");
            database.EditorAssign(skills);
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();

            Debug.Log($"SkillSetup: {skills.Count} skills in {Folder}; {AddToPlayer(database, settings)}");
        }

        // ---- the cut's skills ----

        private static SkillDefinition BuildSwords()
        {
            var swords = new StatScope(SwordClasses);
            return Skill("Swords", "Swords", "Grows with every sword hit on a living foe. More damage and less stamina with swords.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, SwordClasses, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.Damage, 0.5f, swords), StatModifier.Percent(StatId.AttackStamina, -0.15f, swords) },
                Stage(15, Perk("swords15a", "Sharp Steel", "+8% damage with swords.", StatModifier.Percent(StatId.Damage, 0.08f, swords)),
                    Perk("swords15b", "Light Hand", "-15% stamina per sword swing.", StatModifier.Percent(StatId.AttackStamina, -0.15f, swords))),
                Stage(30, Perk("swords30a", "Long Lunge", "+0.2 m sword reach.", StatModifier.Flat(StatId.Range, 0.2f, swords)),
                    Perk("swords30b", "Keen Blade", "+0.08 s parry window.", StatModifier.Flat(StatId.ParryWindow, 0.08f))),
                Stage(45, Perk("swords45a", "Quick Blade", "+8% attack speed with swords.", StatModifier.Percent(StatId.AttackSpeed, 0.08f, swords)),
                    Perk("swords45b", "Bane of the Unclean", "+10% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.1f, new StatScope(uncleanTargetOnly: true)))),
                Stage(60, Perk("swords60a", "Cleaving Blow", "+10% slashing damage.", StatModifier.Percent(StatId.Damage, 0.1f, new StatScope(damageType: DamageType.Slash))),
                    Perk("swords60b", "Fighter's Stamina", "+10 max stamina.", StatModifier.Flat(StatId.MaxStamina, 10f))),
                Stage(75, Mechanic("swords75a", "Flurry", "The third blow of a combo deals +30% damage."),
                    Perk("swords75b", "Steel Stance", "+8% block strength.", StatModifier.Percent(StatId.BlockReduction, 0.08f))),
                Stage(90, Perk("swords90a", "Whirlwind", "+12% attack speed with swords.", StatModifier.Percent(StatId.AttackSpeed, 0.12f, swords)),
                    Mechanic("swords90b", "Riposte", "The blow after a parry deals +40% damage.")),
                Stage(100, Perk("swords100a", "Master of the Blade", "+15% damage with swords.", StatModifier.Percent(StatId.Damage, 0.15f, swords)),
                    Perk("swords100b", "Master of Defence", "+3 armour, +0.1 s parry window.", StatModifier.Flat(StatId.Armor, 3f), StatModifier.Flat(StatId.ParryWindow, 0.1f))));
        }

        private static SkillDefinition BuildWoodcutting()
        {
            var axeTool = new StatScope(tools: new[] { ToolType.Axe });
            var heavy = new StatScope(tags: WeaponTags.TwoHanded | WeaponTags.Axe);
            var slash = new StatScope(damageType: DamageType.Slash);
            var twoHanded = new StatScope(tags: WeaponTags.TwoHanded);
            return Skill("Woodcutting", "Woodcutting", "Grows with every axe blow on a tree, and more for a felled one. Trees fall faster.",
                SkillGroup.DefenseAndGathering, SkillActivity.Gather, null, ToolType.Axe,
                new List<StatModifier> { StatModifier.Percent(StatId.GatherDamage, 0.5f, axeTool) },
                Stage(15, Perk("wood15a", "Woodcutter's Might", "+8% damage with heavy weapons (two-handers and axes).", StatModifier.Percent(StatId.Damage, 0.08f, heavy)),
                    Perk("wood15b", "Cleaver", "+8% slashing damage.", StatModifier.Percent(StatId.Damage, 0.08f, slash))),
                Stage(30, Perk("wood30a", "True Axe", "+10% axe damage to trees.", StatModifier.Percent(StatId.GatherDamage, 0.1f, axeTool)),
                    Perk("wood30b", "Forest Stamina", "+10 max stamina.", StatModifier.Flat(StatId.MaxStamina, 10f))),
                // Open (MODIFIER_PIPELINE_PLAN P5): swing stamina is paid before the swing lands on a tree.
                Stage(45, Perk("wood45a", "Easy Hand", "-10% stamina for chopping.", StatModifier.Percent(StatId.AttackStamina, -0.1f, axeTool)),
                    Perk("wood45b", "Strong Back", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(60, Perk("wood60a", "Splitter", "+8% two-handed damage.", StatModifier.Percent(StatId.Damage, 0.08f, twoHanded)),
                    Perk("wood60b", "Running Woodsman", "-8% sprint stamina.", StatModifier.Percent(StatId.SprintStamina, -0.08f))),
                Stage(75, Perk("wood75a", "Mighty Swing", "+15% axe damage to trees.", StatModifier.Percent(StatId.GatherDamage, 0.15f, axeTool)),
                    Perk("wood75b", "Cleaving Might", "+10% slashing damage.", StatModifier.Percent(StatId.Damage, 0.1f, slash))),
                Stage(90, Perk("wood90a", "Forest Giant", "+15 max health.", StatModifier.Flat(StatId.MaxHealth, 15f)),
                    Mechanic("wood90b", "Generous Felling", "15% chance of extra wood from a trunk.")),
                Stage(100, Perk("wood100a", "Master Woodcutter", "+20% axe damage to trees, +10% two-handed damage.",
                        StatModifier.Percent(StatId.GatherDamage, 0.2f, axeTool), StatModifier.Percent(StatId.Damage, 0.1f, twoHanded)),
                    Perk("wood100b", "Master of the Forest", "+20 max stamina, +10% slashing damage.",
                        StatModifier.Flat(StatId.MaxStamina, 20f), StatModifier.Percent(StatId.Damage, 0.1f, slash))));
        }

        private static SkillDefinition BuildRun()
        {
            return Skill("Run", "Run", "Grows while sprinting. Sprinting costs less stamina and gets faster.",
                SkillGroup.Movement, SkillActivity.Sprint, null, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.SprintStamina, -0.33f), StatModifier.Percent(StatId.SprintSpeed, 0.1f) },
                Stage(15, Perk("run15a", "Easy Stride", "-12% sprint stamina.", StatModifier.Percent(StatId.SprintStamina, -0.12f)),
                    Perk("run15b", "Light Feet", "-12% jump stamina.", StatModifier.Percent(StatId.JumpStamina, -0.12f))),
                Stage(30, Perk("run30a", "Quick Step", "+4% sprint speed.", StatModifier.Percent(StatId.SprintSpeed, 0.04f)),
                    Perk("run30b", "Second Wind", "+8% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.08f))),
                Stage(45, Perk("run45a", "Long Road", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f)),
                    Perk("run45b", "Hunter's Step", "+10% crouched speed.", StatModifier.Percent(StatId.CrouchSpeed, 0.1f))),
                Stage(60, Perk("run60a", "Swifter than Wind", "+6% sprint speed.", StatModifier.Percent(StatId.SprintSpeed, 0.06f)),
                    Perk("run60b", "Enduring Runner", "-12% sprint stamina.", StatModifier.Percent(StatId.SprintStamina, -0.12f))),
                Stage(75, Perk("run75a", "Hunted", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f)),
                    Perk("run75b", "Tireless", "+12% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.12f))),
                Stage(90, Perk("run90a", "Dash", "+8% sprint speed.", StatModifier.Percent(StatId.SprintSpeed, 0.08f)),
                    Perk("run90b", "Light Strike", "-8% stamina for every attack.", StatModifier.Percent(StatId.AttackStamina, -0.08f))),
                Stage(100, Perk("run100a", "Master Runner", "+10% sprint speed, -15% sprint stamina.",
                        StatModifier.Percent(StatId.SprintSpeed, 0.1f), StatModifier.Percent(StatId.SprintStamina, -0.15f)),
                    Perk("run100b", "Untiring", "+25 max stamina, +15% stamina regeneration.",
                        StatModifier.Flat(StatId.MaxStamina, 25f), StatModifier.Percent(StatId.StaminaRegen, 0.15f))));
        }

        // ---- the other weapon skills (§5.2-5.7): base bonus at 100 = +50 % damage and -15 % attack
        // stamina with their own weapons, like Swords ----

        private static List<StatModifier> WeaponBase(StatScope scope) => new()
        {
            StatModifier.Percent(StatId.Damage, 0.5f, scope),
            StatModifier.Percent(StatId.AttackStamina, -0.15f, scope),
        };

        private static StatScope Unclean => new(uncleanTargetOnly: true);

        private static SkillDefinition BuildKnives()
        {
            WeaponClass[] classes = { WeaponClass.Dagger };
            var knives = new StatScope(classes);
            return Skill("Knives", "Knives", "Grows with every knife hit on a living foe. More damage and less stamina with knives.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, classes, ToolType.None, WeaponBase(knives),
                Stage(15, Perk("knives15a", "Sharp Sting", "+8% damage with knives.", StatModifier.Percent(StatId.Damage, 0.08f, knives)),
                    Perk("knives15b", "Soft Tread", "+10% crouched speed.", StatModifier.Percent(StatId.CrouchSpeed, 0.1f))),
                Stage(30, Mechanic("knives30a", "Strike from the Shadow", "+30% damage to a target that hasn't noticed you."),
                    Perk("knives30b", "Thrifty Stab", "-10% stamina per knife strike.", StatModifier.Percent(StatId.AttackStamina, -0.1f, knives))),
                Stage(45, Perk("knives45a", "Piercer", "+10% piercing damage.", StatModifier.Percent(StatId.Damage, 0.1f, new StatScope(damageType: DamageType.Pierce))),
                    Perk("knives45b", "Quick Hands", "+8% attack speed with knives.", StatModifier.Percent(StatId.AttackSpeed, 0.08f, knives))),
                Stage(60, Perk("knives60a", "Steady Hand", "+0.15 m knife reach.", StatModifier.Flat(StatId.Range, 0.15f, knives)),
                    Perk("knives60b", "Bane of the Unclean", "+10% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.1f, Unclean))),
                Stage(75, Mechanic("knives75a", "Finishing Blow", "+15% damage to targets that haven't noticed you."),
                    Perk("knives75b", "Shadow", "Creatures notice you 10% closer.", StatModifier.Percent(StatId.Stealth, -0.1f))),
                Stage(90, Perk("knives90a", "Whirl of Blades", "+12% attack speed with knives.", StatModifier.Percent(StatId.AttackSpeed, 0.12f, knives)),
                    Perk("knives90b", "Hardy", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(100, Perk("knives100a", "Master of the Knife", "+15% damage with knives.", StatModifier.Percent(StatId.Damage, 0.15f, knives)),
                    Perk("knives100b", "Ghost", "Creatures notice you 15% closer, -10% sprint stamina.",
                        StatModifier.Percent(StatId.Stealth, -0.15f), StatModifier.Percent(StatId.SprintStamina, -0.1f))));
        }

        private static SkillDefinition BuildClubs()
        {
            WeaponClass[] classes = { WeaponClass.Mace, WeaponClass.Warhammer };
            var clubs = new StatScope(classes);
            var blunt = new StatScope(damageType: DamageType.Blunt);
            return Skill("Clubs", "Clubs", "Grows with every hit of a mace or a hammer on a living foe. More damage and less stamina with them.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, classes, ToolType.None, WeaponBase(clubs),
                Stage(15, Perk("clubs15a", "Heavy Hand", "+8% damage with maces and hammers.", StatModifier.Percent(StatId.Damage, 0.08f, clubs)),
                    Perk("clubs15b", "Hard Head", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(30, Perk("clubs30a", "Crusher", "+8% crushing damage.", StatModifier.Percent(StatId.Damage, 0.08f, blunt)),
                    Perk("clubs30b", "Less Weary", "-10% stamina per mace or hammer swing.", StatModifier.Percent(StatId.AttackStamina, -0.1f, clubs))),
                Stage(45, Mechanic("clubs45a", "Stunning Blow", "+15% chance to stun."),
                    Perk("clubs45b", "Bane of the Unclean", "+10% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.1f, Unclean))),
                Stage(60, Perk("clubs60a", "Wide Swing", "+0.2 m mace and hammer reach.", StatModifier.Flat(StatId.Range, 0.2f, clubs)),
                    Perk("clubs60b", "Thick Hide", "+2 armour.", StatModifier.Flat(StatId.Armor, 2f))),
                Stage(75, Perk("clubs75a", "Heavy Tread", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f)),
                    Perk("clubs75b", "Stone Brow", "+8% block strength.", StatModifier.Percent(StatId.BlockReduction, 0.08f))),
                Stage(90, Perk("clubs90a", "Quick Swing", "+10% attack speed with maces and hammers.", StatModifier.Percent(StatId.AttackSpeed, 0.1f, clubs)),
                    Perk("clubs90b", "Breaker", "+12% crushing damage.", StatModifier.Percent(StatId.Damage, 0.12f, blunt))),
                Stage(100, Perk("clubs100a", "Master of the Club", "+15% damage with maces and hammers.", StatModifier.Percent(StatId.Damage, 0.15f, clubs)),
                    Perk("clubs100b", "Unbreakable", "+20 max health, +3 armour.", StatModifier.Flat(StatId.MaxHealth, 20f), StatModifier.Flat(StatId.Armor, 3f))));
        }

        private static SkillDefinition BuildSpears()
        {
            WeaponClass[] classes = { WeaponClass.Spear };
            var spears = new StatScope(classes);
            return Skill("Spears", "Spears", "Grows with every spear thrust into a living foe. More damage and less stamina with spears.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, classes, ToolType.None, WeaponBase(spears),
                Stage(15, Perk("spears15a", "Sharp Point", "+8% damage with spears.", StatModifier.Percent(StatId.Damage, 0.08f, spears)),
                    Perk("spears15b", "Long Shaft", "+0.3 m spear reach.", StatModifier.Flat(StatId.Range, 0.3f, spears))),
                Stage(30, Perk("spears30a", "Piercer", "+8% piercing damage.", StatModifier.Percent(StatId.Damage, 0.08f, new StatScope(damageType: DamageType.Pierce))),
                    Perk("spears30b", "Light Thrust", "-10% stamina per spear thrust.", StatModifier.Percent(StatId.AttackStamina, -0.1f, spears))),
                Stage(45, Perk("spears45a", "Quick Lunge", "+8% attack speed with spears.", StatModifier.Percent(StatId.AttackSpeed, 0.08f, spears)),
                    Perk("spears45b", "Bane of the Unclean", "+10% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.1f, Unclean))),
                Stage(60, Perk("spears60a", "Braced", "+6% block strength with a spear.", StatModifier.Percent(StatId.BlockReduction, 0.06f, spears)),
                    Perk("spears60b", "Hunter's Stride", "+5% sprint speed.", StatModifier.Percent(StatId.SprintSpeed, 0.05f))),
                Stage(75, Mechanic("spears75a", "Armour Piercer", "A thrust ignores 10% of the target's armour."),
                    Perk("spears75b", "Spear Guard", "+0.1 s parry window.", StatModifier.Flat(StatId.ParryWindow, 0.1f))),
                Stage(90, Perk("spears90a", "Flurry of Thrusts", "+12% attack speed with spears.", StatModifier.Percent(StatId.AttackSpeed, 0.12f, spears)),
                    Perk("spears90b", "Hunter's Stamina", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f))),
                Stage(100, Perk("spears100a", "Master of the Spear", "+15% damage with spears.", StatModifier.Percent(StatId.Damage, 0.15f, spears)),
                    Perk("spears100b", "Warden", "+3 armour, +0.2 m spear reach.", StatModifier.Flat(StatId.Armor, 3f), StatModifier.Flat(StatId.Range, 0.2f, spears))));
        }

        private static SkillDefinition BuildAxes()
        {
            WeaponClass[] classes = { WeaponClass.HandAxe, WeaponClass.BattleAxe };
            var axes = new StatScope(classes);
            var axeTool = new StatScope(tools: new[] { ToolType.Axe });
            return Skill("Axes", "Axes", "Grows with every axe blow on a living foe (trees count for Woodcutting). More damage and less stamina with axes.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, classes, ToolType.None, WeaponBase(axes),
                Stage(15, Perk("axes15a", "Heavy Axe", "+8% damage with axes.", StatModifier.Percent(StatId.Damage, 0.08f, axes)),
                    Perk("axes15b", "Forest Blow", "+12% axe damage to trees.", StatModifier.Percent(StatId.GatherDamage, 0.12f, axeTool))),
                Stage(30, Perk("axes30a", "Cleaver", "+8% slashing damage.", StatModifier.Percent(StatId.Damage, 0.08f, new StatScope(damageType: DamageType.Slash))),
                    Perk("axes30b", "True Swing", "-10% stamina per axe swing.", StatModifier.Percent(StatId.AttackStamina, -0.1f, axes))),
                Stage(45, Perk("axes45a", "Splitter", "+8% two-handed damage.", StatModifier.Percent(StatId.Damage, 0.08f, new StatScope(tags: WeaponTags.TwoHanded))),
                    Perk("axes45b", "Bane of the Unclean", "+10% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.1f, Unclean))),
                Stage(60, Perk("axes60a", "Quick Swing", "+8% attack speed with axes.", StatModifier.Percent(StatId.AttackSpeed, 0.08f, axes)),
                    Perk("axes60b", "Strong Shoulders", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(75, Perk("axes75a", "Sweeping Cut", "+0.2 m axe reach.", StatModifier.Flat(StatId.Range, 0.2f, axes)),
                    Perk("axes75b", "Axe and Shield", "+6% block strength with an axe.", StatModifier.Percent(StatId.BlockReduction, 0.06f, axes))),
                Stage(90, Perk("axes90a", "Woodsman Warrior", "+12% attack speed with axes.", StatModifier.Percent(StatId.AttackSpeed, 0.12f, axes)),
                    Perk("axes90b", "Hewer's Stamina", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f))),
                Stage(100, Perk("axes100a", "Master of the Axe", "+15% damage with axes.", StatModifier.Percent(StatId.Damage, 0.15f, axes)),
                    Perk("axes100b", "Terror of the Unclean", "+20% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.2f, Unclean))));
        }

        private static SkillDefinition BuildBows()
        {
            WeaponClass[] classes = { WeaponClass.Bow };
            var bows = new StatScope(classes);
            return Skill("Bows", "Bows", "Grows with every arrow that hits a living foe. Arrows hit harder and the bow draws faster.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, classes, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.Damage, 0.5f, bows), StatModifier.Percent(StatId.DrawTime, -0.25f, bows) },
                Stage(15, Perk("bows15a", "Stiff Bow", "+8% damage with bows.", StatModifier.Percent(StatId.Damage, 0.08f, bows)),
                    Perk("bows15b", "Quick String", "-12% bow draw time.", StatModifier.Percent(StatId.DrawTime, -0.12f, bows))),
                Stage(30, Perk("bows30a", "Swift Arrow", "+8% arrow speed.", StatModifier.Percent(StatId.ProjectileSpeed, 0.08f, bows)),
                    Perk("bows30b", "Thrifty Shot", "-10% stamina per shot.", StatModifier.Percent(StatId.AttackStamina, -0.1f, bows))),
                Stage(45, Perk("bows45a", "Piercer", "+8% piercing damage.", StatModifier.Percent(StatId.Damage, 0.08f, new StatScope(damageType: DamageType.Pierce))),
                    Perk("bows45b", "Soft Tread", "+10% crouched speed.", StatModifier.Percent(StatId.CrouchSpeed, 0.1f))),
                Stage(60, Mechanic("bows60a", "Thrifty Hunter", "10% chance not to use up an arrow."),
                    Perk("bows60b", "Bane of the Unclean", "+10% damage against the unclean.", StatModifier.Percent(StatId.Damage, 0.1f, Unclean))),
                Stage(75, Perk("bows75a", "Keen Eye", "+12% arrow speed.", StatModifier.Percent(StatId.ProjectileSpeed, 0.12f, bows)),
                    Perk("bows75b", "Hunter's Stamina", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f))),
                Stage(90, Perk("bows90a", "Rapid Archer", "-15% bow draw time.", StatModifier.Percent(StatId.DrawTime, -0.15f, bows)),
                    Perk("bows90b", "Stalking Archer", "Creatures notice you 10% closer.", StatModifier.Percent(StatId.Stealth, -0.1f))),
                Stage(100, Perk("bows100a", "Master of the Bow", "+15% damage with bows.", StatModifier.Percent(StatId.Damage, 0.15f, bows)),
                    Mechanic("bows100b", "Hunter", "20% chance not to use up an arrow.")));
        }

        private static SkillDefinition BuildUnarmed()
        {
            WeaponClass[] classes = { WeaponClass.Unarmed };
            var fists = new StatScope(classes);
            return Skill("Unarmed", "Unarmed", "Grows with every punch that lands on a living foe. Harder fists for less stamina.",
                SkillGroup.Weapons, SkillActivity.WeaponHit, classes, ToolType.None, WeaponBase(fists),
                Stage(15, Perk("unarmed15a", "Hard Fist", "+10% damage with fists.", StatModifier.Percent(StatId.Damage, 0.1f, fists)),
                    Perk("unarmed15b", "Fighter's Breath", "-15% stamina per punch.", StatModifier.Percent(StatId.AttackStamina, -0.15f, fists))),
                Stage(30, Perk("unarmed30a", "Crusher", "+8% crushing damage.", StatModifier.Percent(StatId.Damage, 0.08f, new StatScope(damageType: DamageType.Blunt))),
                    Perk("unarmed30b", "Quick Hands", "+8% attack speed with fists.", StatModifier.Percent(StatId.AttackSpeed, 0.08f, fists))),
                Stage(45, Perk("unarmed45a", "Stone Fists", "+2 armour while fighting bare-handed.", StatModifier.Flat(StatId.Armor, 2f, fists)),
                    Perk("unarmed45b", "Sturdy", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(60, Mechanic("unarmed60a", "Gut Punch", "+15% chance to stun."),
                    Perk("unarmed60b", "Second Wind", "+8% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.08f))),
                Stage(75, Perk("unarmed75a", "Flurry", "+12% attack speed with fists.", StatModifier.Percent(StatId.AttackSpeed, 0.12f, fists)),
                    Perk("unarmed75b", "Bare-handed Guard", "+6% block strength without a weapon.", StatModifier.Percent(StatId.BlockReduction, 0.06f, fists))),
                Stage(90, Perk("unarmed90a", "Iron Will", "+15 max health.", StatModifier.Flat(StatId.MaxHealth, 15f)),
                    Perk("unarmed90b", "Heavy Fist", "+12% damage with fists.", StatModifier.Percent(StatId.Damage, 0.12f, fists))),
                Stage(100, Perk("unarmed100a", "Master of the Fist", "+20% damage with fists.", StatModifier.Percent(StatId.Damage, 0.2f, fists)),
                    Perk("unarmed100b", "Bogatyr", "+20 max health, +15 max stamina.", StatModifier.Flat(StatId.MaxHealth, 20f), StatModifier.Flat(StatId.MaxStamina, 15f))));
        }

        // ---- defence, gathering, movement (§5.8, §5.10, §5.12-5.14) ----

        private static SkillDefinition BuildBlocking()
        {
            return Skill("Blocking", "Blocking", "Grows with every blow you block or parry. A stronger block for less stamina.",
                SkillGroup.DefenseAndGathering, SkillActivity.Block, null, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.BlockReduction, 0.25f), StatModifier.Percent(StatId.BlockStamina, -0.3f) },
                Stage(15, Perk("block15a", "Firm Block", "+8% block strength.", StatModifier.Percent(StatId.BlockReduction, 0.08f)),
                    Perk("block15b", "Thrifty Block", "-15% stamina per blocked blow.", StatModifier.Percent(StatId.BlockStamina, -0.15f))),
                Stage(30, Perk("block30a", "Keen Shield", "+0.08 s parry window.", StatModifier.Flat(StatId.ParryWindow, 0.08f)),
                    Perk("block30b", "Steadfast", "+2 armour.", StatModifier.Flat(StatId.Armor, 2f))),
                Stage(45, Perk("block45a", "Iron Shield", "+8% block strength.", StatModifier.Percent(StatId.BlockReduction, 0.08f)),
                    Perk("block45b", "Spare Your Strength", "-15% stamina per blocked blow.", StatModifier.Percent(StatId.BlockStamina, -0.15f))),
                Stage(60, Perk("block60a", "Second Wind", "+8% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.08f)),
                    Perk("block60b", "Tempered", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(75, Perk("block75a", "Master of the Parry", "+0.12 s parry window.", StatModifier.Flat(StatId.ParryWindow, 0.12f)),
                    Mechanic("block75b", "Shield Riposte", "The blow after a parry deals +30% damage.")),
                Stage(90, Perk("block90a", "Unbreakable Shield", "+10% block strength.", StatModifier.Percent(StatId.BlockReduction, 0.1f)),
                    Perk("block90b", "Heavy Armour", "+4 armour.", StatModifier.Flat(StatId.Armor, 4f))),
                Stage(100, Perk("block100a", "Master of the Block", "+12% block strength, -20% stamina per blocked blow.",
                        StatModifier.Percent(StatId.BlockReduction, 0.12f), StatModifier.Percent(StatId.BlockStamina, -0.2f)),
                    Perk("block100b", "Bastion", "+5 armour, +15 max health.", StatModifier.Flat(StatId.Armor, 5f), StatModifier.Flat(StatId.MaxHealth, 15f))));
        }

        private static SkillDefinition BuildMining()
        {
            var pickTool = new StatScope(tools: new[] { ToolType.Pickaxe });
            return Skill("Mining", "Mining", "Grows with every pickaxe blow on rock and ore, and more for a node mined out. Rock breaks faster.",
                SkillGroup.DefenseAndGathering, SkillActivity.Gather, null, ToolType.Pickaxe,
                new List<StatModifier> { StatModifier.Percent(StatId.GatherDamage, 0.5f, pickTool) },
                Stage(15, Perk("mining15a", "Strong Pickaxe", "+12% pickaxe damage to rock.", StatModifier.Percent(StatId.GatherDamage, 0.12f, pickTool)),
                    Perk("mining15b", "Piercer", "+6% piercing damage.", StatModifier.Percent(StatId.Damage, 0.06f, new StatScope(damageType: DamageType.Pierce)))),
                // Open (MODIFIER_PIPELINE_PLAN P5): swing stamina is paid before the swing lands on rock.
                Stage(30, Perk("mining30a", "Thrifty Swing", "-10% stamina for mining.", StatModifier.Percent(StatId.AttackStamina, -0.1f, pickTool)),
                    Perk("mining30b", "Miner's Stamina", "+10 max stamina.", StatModifier.Flat(StatId.MaxStamina, 10f))),
                Stage(45, Perk("mining45a", "Heavy Hammer", "+6% crushing damage.", StatModifier.Percent(StatId.Damage, 0.06f, new StatScope(damageType: DamageType.Blunt))),
                    Perk("mining45b", "Tough Skin", "+2 armour.", StatModifier.Flat(StatId.Armor, 2f))),
                Stage(60, Mechanic("mining60a", "Rich Vein", "10% chance of a double yield."),
                    Perk("mining60b", "Strong Arms", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f))),
                Stage(75, Perk("mining75a", "Precise Blow", "+15% pickaxe damage to rock.", StatModifier.Percent(StatId.GatherDamage, 0.15f, pickTool)),
                    Perk("mining75b", "Miner's Grip", "+6% block strength.", StatModifier.Percent(StatId.BlockReduction, 0.06f))),
                Stage(90, Perk("mining90a", "Enduring Miner", "+8% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.08f)),
                    Perk("mining90b", "Solid", "+3 armour.", StatModifier.Flat(StatId.Armor, 3f))),
                Stage(100, Perk("mining100a", "Master Miner", "+20% pickaxe damage to rock.", StatModifier.Percent(StatId.GatherDamage, 0.2f, pickTool)),
                    Mechanic("mining100b", "Veins of the Earth", "20% chance of a double yield.")));
        }

        private static SkillDefinition BuildJump()
        {
            return Skill("Jump", "Jump", "Grows with jumps (not on the spot). Higher jumps for less stamina.",
                SkillGroup.Movement, SkillActivity.Jump, null, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.JumpStamina, -0.3f), StatModifier.Percent(StatId.JumpHeight, 0.15f) },
                Stage(15, Perk("jump15a", "Light Jump", "-15% jump stamina.", StatModifier.Percent(StatId.JumpStamina, -0.15f)),
                    Perk("jump15b", "High Jump", "+12% jump height.", StatModifier.Percent(StatId.JumpHeight, 0.12f))),
                Stage(30, Mechanic("jump30a", "Soft Landing", "-15% fall damage."),
                    Perk("jump30b", "Second Wind", "+6% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.06f))),
                Stage(45, Perk("jump45a", "Light Feet", "-8% sprint stamina.", StatModifier.Percent(StatId.SprintStamina, -0.08f)),
                    Perk("jump45b", "Nimble", "+4% attack speed with every weapon.", StatModifier.Percent(StatId.AttackSpeed, 0.04f))),
                Stage(60, Perk("jump60a", "Higher Jump", "+12% jump height.", StatModifier.Percent(StatId.JumpHeight, 0.12f)),
                    Perk("jump60b", "Strong Legs", "+10 max stamina.", StatModifier.Flat(StatId.MaxStamina, 10f))),
                Stage(75, Mechanic("jump75a", "Landing", "-30% fall damage."),
                    Perk("jump75b", "Springy Legs","-15% jump stamina.", StatModifier.Percent(StatId.JumpStamina, -0.15f))),
                Stage(90, Perk("jump90a", "Supple", "+10% crouched speed.", StatModifier.Percent(StatId.CrouchSpeed, 0.1f)),
                    Perk("jump90b", "Brisk", "+4% sprint speed.", StatModifier.Percent(StatId.SprintSpeed, 0.04f))),
                Stage(100, Perk("jump100a", "Master of the Jump", "+20% jump height, -20% jump stamina.",
                        StatModifier.Percent(StatId.JumpHeight, 0.2f), StatModifier.Percent(StatId.JumpStamina, -0.2f)),
                    Perk("jump100b", "Master of Nimbleness", "+6% attack speed, +15 max stamina.",
                        StatModifier.Percent(StatId.AttackSpeed, 0.06f), StatModifier.Flat(StatId.MaxStamina, 15f))));
        }

        private static SkillDefinition BuildSneak()
        {
            var daggerBow = new StatScope(new[] { WeaponClass.Dagger, WeaponClass.Bow });
            return Skill("Sneak", "Sneak", "Grows while you move crouched. Creatures notice you closer, and you creep faster.",
                SkillGroup.Movement, SkillActivity.Sneak, null, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.Stealth, -0.3f), StatModifier.Percent(StatId.CrouchSpeed, 0.15f) },
                Stage(15, Perk("sneak15a", "Quiet Step", "Creatures notice you 10% closer.", StatModifier.Percent(StatId.Stealth, -0.1f)),
                    Perk("sneak15b", "Quick Crouch", "+15% crouched speed.", StatModifier.Percent(StatId.CrouchSpeed, 0.15f))),
                Stage(30, Mechanic("sneak30a", "From the Shadow", "+20% damage to targets that haven't noticed you."),
                    Perk("sneak30b", "Soft Tread", "-6% sprint stamina.", StatModifier.Percent(StatId.SprintStamina, -0.06f))),
                Stage(45, Perk("sneak45a", "Unseen", "Creatures notice you 12% closer.", StatModifier.Percent(StatId.Stealth, -0.12f)),
                    Perk("sneak45b", "Hunter's Breath", "+8% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.08f))),
                Stage(60, Perk("sneak60a", "Hunter's Cunning", "+8% damage with knives and bows.", StatModifier.Percent(StatId.Damage, 0.08f, daggerBow)),
                    Perk("sneak60b", "Careful", "+15% crouched speed.", StatModifier.Percent(StatId.CrouchSpeed, 0.15f))),
                Stage(75, Perk("sneak75a", "Invisible", "Creatures notice you 15% closer.", StatModifier.Percent(StatId.Stealth, -0.15f)),
                    Perk("sneak75b", "Deep Breath", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f))),
                Stage(90, Mechanic("sneak90a", "Deadly Thrust", "+40% damage to targets that haven't noticed you."),
                    Perk("sneak90b", "Slip Away", "+6% sprint speed.", StatModifier.Percent(StatId.SprintSpeed, 0.06f))),
                Stage(100, Perk("sneak100a", "Master of Stealth", "Creatures notice you 20% closer, +20% crouched speed.",
                        StatModifier.Percent(StatId.Stealth, -0.2f), StatModifier.Percent(StatId.CrouchSpeed, 0.2f)),
                    Perk("sneak100b", "Shadow of the Forest", "Creatures notice you 15% closer, +10% damage with knives and bows.",
                        StatModifier.Percent(StatId.Stealth, -0.15f), StatModifier.Percent(StatId.Damage, 0.1f, daggerBow))));
        }

        private static SkillDefinition BuildSwim()
        {
            return Skill("Swim", "Swim", "Grows while you swim in deep water. Swimming costs less stamina and gets faster.",
                SkillGroup.Movement, SkillActivity.Swim, null, ToolType.None,
                new List<StatModifier> { StatModifier.Percent(StatId.SwimStamina, -0.4f), StatModifier.Percent(StatId.SwimSpeed, 0.15f) },
                Stage(15, Perk("swim15a", "Easy Stroke", "-15% swim stamina.", StatModifier.Percent(StatId.SwimStamina, -0.15f)),
                    Perk("swim15b", "Faster in Water", "+12% swim speed.", StatModifier.Percent(StatId.SwimSpeed, 0.12f))),
                Stage(30, Mechanic("swim30a", "Long Breath", "+15% time without air."),
                    Perk("swim30b", "Second Wind", "+6% stamina regeneration.", StatModifier.Percent(StatId.StaminaRegen, 0.06f))),
                Stage(45, Perk("swim45a", "Strong Arms", "+10 max health.", StatModifier.Flat(StatId.MaxHealth, 10f)),
                    Mechanic("swim45b", "Hardened", "Cold water chills you 15% slower.")),
                Stage(60, Perk("swim60a", "Fast Swimmer", "+12% swim speed.", StatModifier.Percent(StatId.SwimSpeed, 0.12f)),
                    Perk("swim60b", "Light Load", "+15 max stamina.", StatModifier.Flat(StatId.MaxStamina, 15f))),
                Stage(75, Mechanic("swim75a", "Deep Breath", "+30% time without air."),
                    Perk("swim75b", "Fish", "-15% swim stamina.", StatModifier.Percent(StatId.SwimStamina, -0.15f))),
                Stage(90, Perk("swim90a", "Swimmer Warrior", "-8% stamina for every attack.", StatModifier.Percent(StatId.AttackStamina, -0.08f)),
                    Perk("swim90b", "Shore Runner", "-8% sprint stamina.", StatModifier.Percent(StatId.SprintStamina, -0.08f))),
                Stage(100, Perk("swim100a", "Master of Swimming", "+20% swim speed, -20% swim stamina.",
                        StatModifier.Percent(StatId.SwimSpeed, 0.2f), StatModifier.Percent(StatId.SwimStamina, -0.2f)),
                    Mechanic("swim100b", "Master of the Water", "+50% time without air, +15 max health.")));
        }

        // ---- helpers ----

        // ---- icons (Art/Icons/Skills, gold glyphs - ProjectTitle/IconScripts) ----

        private const string IconFolder = "Assets/NAV/Art/Icons/Skills/";

        private static readonly Dictionary<string, string> SkillIcons = new()
        {
            { "Swords", "Sword" }, { "Knives", "Dagger" }, { "Clubs", "Mace" }, { "Spears", "Spear" }, { "Axes", "Axe" },
            { "Bows", "Bow" }, { "Unarmed", "Fist" }, { "Blocking", "Shield" }, { "Woodcutting", "Logs" }, { "Mining", "Pickaxe" },
            { "Run", "Boot" }, { "Jump", "JumpUp" }, { "Sneak", "Eye" }, { "Swim", "Waves" },
        };

        private static readonly Dictionary<StatId, string> StatIcons = new()
        {
            { StatId.Damage, "Sword" }, { StatId.AttackSpeed, "Chevrons" }, { StatId.AttackStamina, "Bolt" }, { StatId.Range, "Reach" },
            { StatId.BlockReduction, "Shield" }, { StatId.BlockStamina, "Shield" }, { StatId.ParryWindow, "Hourglass" }, { StatId.Armor, "Armor" },
            { StatId.MaxHealth, "Heart" }, { StatId.MaxStamina, "Bolt" }, { StatId.StaminaRegen, "Regen" }, { StatId.SprintSpeed, "Boot" },
            { StatId.SprintStamina, "Boot" }, { StatId.JumpHeight, "JumpUp" }, { StatId.JumpStamina, "JumpUp" }, { StatId.CrouchSpeed, "Footprints" },
            { StatId.Stealth, "Eye" }, { StatId.SwimSpeed, "Waves" }, { StatId.SwimStamina, "Waves" }, { StatId.GatherDamage, "Pickaxe" },
            { StatId.DrawTime, "Arrow" }, { StatId.ProjectileSpeed, "Arrow" },
        };

        private static Sprite Glyph(string name)
        {
            string path = IconFolder + "Glyph_" + name + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogError($"SkillSetup: icon '{path}' is missing - see ProjectTitle/IconScripts.");
            }

            return sprite;
        }

        // The perk's icon: its first modifier's stat; "against the unclean" gets the ward star.
        private static Sprite PerkIcon(IReadOnlyList<StatModifier> modifiers)
        {
            if (modifiers.Count == 0)
            {
                // † perks (no mechanic yet): the hourglass - "later".
                return Glyph("Hourglass");
            }

            StatModifier first = modifiers[0];
            return Glyph(first.Scope.UncleanTargetOnly ? "Ward" : StatIcons.TryGetValue(first.Stat, out string glyph) ? glyph : "Sword");
        }

        private static SkillDefinition Skill(string id, string name, string description, SkillGroup group, SkillActivity activities,
            WeaponClass[] weaponClasses, ToolType tool, List<StatModifier> baseBonus, params SkillPerkStage[] stages)
        {
            SkillDefinition skill = LoadOrCreate<SkillDefinition>($"{Folder}/Skill_{id}.asset");
            skill.EditorFill(id, name, description, group, activities, weaponClasses, tool, baseBonus, new List<SkillPerkStage>(stages));
            skill.EditorSetIcon(SkillIcons.TryGetValue(id, out string glyph) ? Glyph(glyph) : null);
            EditorUtility.SetDirty(skill);
            return skill;
        }

        private static SkillPerkStage Stage(int level, SkillPerk a, SkillPerk b) => new(level, a, b);

        private static SkillPerk Perk(string id, string name, string description, params StatModifier[] modifiers) =>
            new SkillPerk(id, name, description, false, modifiers).WithIcon(PerkIcon(modifiers));

        private static SkillPerk Mechanic(string id, string name, string description) =>
            new SkillPerk(id, name, description + " (Not in the game yet.)", true).WithIcon(PerkIcon(new StatModifier[0]));

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static string AddToPlayer(SkillDatabase database, SkillSettings settings)
        {
            PlayerCombat combat = Object.FindAnyObjectByType<PlayerCombat>(FindObjectsInactive.Include);
            if (combat == null)
            {
                return "no player in the open scene - PlayerSkills NOT added.";
            }

            GameObject player = combat.gameObject;
            if (PrefabUtility.IsPartOfPrefabInstance(player))
            {
                return "the player is a prefab instance - add PlayerSkills to its prefab by hand.";
            }

            PlayerSkills skills = player.GetComponent<PlayerSkills>();
            if (skills == null)
            {
                skills = player.AddComponent<PlayerSkills>();
            }

            var serialized = new SerializedObject(skills);
            serialized.FindProperty("_database").objectReferenceValue = database;
            serialized.FindProperty("_settings").objectReferenceValue = settings;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (player.GetComponent<SkillXpSources>() == null)
            {
                player.AddComponent<SkillXpSources>();
            }

            EditorSceneManager.MarkSceneDirty(player.scene);
            return $"PlayerSkills + SkillXpSources on '{player.name}' - save the scene.";
        }
    }
}
