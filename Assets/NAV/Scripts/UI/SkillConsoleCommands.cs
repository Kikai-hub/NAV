using System;
using System.Globalization;
using System.Text;
using NAV.Gameplay.Player;
using NAV.Gameplay.Skills;

namespace NAV.UI
{
    /// <summary>
    /// Skill commands for the developer console (ROADMAP Phase 7b - until the Skills tab exists,
    /// also the way to choose a perk):
    ///   skills                      - every skill: level, XP, choices waiting
    ///   skill &lt;id&gt;                  - one skill with its perk ladder
    ///   skill &lt;id&gt; &lt;level&gt;          - sets the level (within the cap)
    ///   skill xp &lt;id&gt; &lt;amount&gt;      - gives XP as the game would (growth factor, soft cap)
    ///   perk &lt;id&gt; &lt;stage level&gt; &lt;A|B&gt; - chooses a perk (permanent)
    ///   skill die                   - applies the death penalty now
    /// </summary>
    public static class SkillConsoleCommands
    {
        public static void Register(Func<PlayerMotor> player)
        {
            DevConsole.Register("skills", "skills", "Lists the skills: level, XP, perk choices waiting.", _ => Skills(player) is PlayerSkills s ? List(s) : NoSkills);
            DevConsole.Register("skill", "skill <id> [level] | skill xp <id> <amount> | skill die",
                "Shows a skill and its perks, sets its level, gives XP, or applies the death penalty.", args => Skills(player) is PlayerSkills s ? Skill(s, args) : NoSkills);
            DevConsole.Register("perk", "perk <skill id> <stage level> <A|B>", "Chooses a perk (permanent).", args => Skills(player) is PlayerSkills s ? Perk(s, args) : NoSkills);
        }

        private const string NoSkills = "The player has no PlayerSkills (NAV > Skills > Build Skills).";

        private static PlayerSkills Skills(Func<PlayerMotor> player)
        {
            PlayerMotor motor = player();
            PlayerSkills skills = motor != null ? motor.GetComponent<PlayerSkills>() : null;
            return skills != null && skills.enabled ? skills : null;
        }

        private static string List(PlayerSkills skills)
        {
            var text = new StringBuilder($"Level cap {skills.LevelCap}.");
            foreach (SkillDefinition skill in skills.Database.Skills)
            {
                int pending = skills.PendingChoices(skill);
                text.AppendLine().Append($"{skill.Id} ({skill.DisplayName}): {skills.GetLevel(skill)}  XP {skills.GetXp(skill):0.#}/{skills.GetXpToNext(skill):0.#}")
                    .Append(pending > 0 ? $"  (!) {pending} perk choice(s) - skill {skill.Id}" : string.Empty);
            }

            return text.ToString();
        }

        private static string Skill(PlayerSkills skills, string[] args)
        {
            if (args.Length == 0)
            {
                return List(skills);
            }

            if (args[0].Equals("die", StringComparison.OrdinalIgnoreCase))
            {
                skills.ApplyDeathPenalty();
                return List(skills);
            }

            if (args[0].Equals("xp", StringComparison.OrdinalIgnoreCase))
            {
                SkillDefinition target = Find(skills, args.Length > 1 ? args[1] : null);
                float taken = skills.AddXp(target, DevConsole.Float(args, 2, "the XP"));
                return $"{target.Id}: +{taken:0.##} XP taken -> level {skills.GetLevel(target)}, {skills.GetXp(target):0.#}/{skills.GetXpToNext(target):0.#}.";
            }

            SkillDefinition skill = Find(skills, args[0]);
            if (args.Length > 1)
            {
                skills.SetLevel(skill, DevConsole.Int(args, 1, 0));
            }

            var text = new StringBuilder($"{skill.Id} ({skill.DisplayName}): level {skills.GetLevel(skill)} (cap {skills.LevelCap}), XP {skills.GetXp(skill):0.#}/{skills.GetXpToNext(skill):0.#}");
            for (int i = 0; i < skill.Stages.Count; i++)
            {
                SkillPerkStage stage = skill.Stages[i];
                int choice = skills.GetChoice(skill, i);
                string state = choice >= 0 ? "chosen " + (choice == 0 ? "A" : "B")
                    : skills.CanChoose(skill, i) ? "CHOOSE: perk " + skill.Id + " " + stage.Level + " A|B"
                    : stage.Level > skills.LevelCap ? "full game" : "locked";
                text.AppendLine().Append($"  {stage.Level}: A {Describe(stage.OptionA)} | B {Describe(stage.OptionB)}  [{state}]");
            }

            return text.ToString();
        }

        private static string Perk(PlayerSkills skills, string[] args)
        {
            if (args.Length < 3)
            {
                throw new ArgumentException("Which skill, stage and option?");
            }

            SkillDefinition skill = Find(skills, args[0]);
            int level = DevConsole.Int(args, 1, -1);
            int stage = -1;
            for (int i = 0; i < skill.Stages.Count; i++)
            {
                if (skill.Stages[i].Level == level)
                {
                    stage = i;
                }
            }

            if (stage < 0)
            {
                throw new ArgumentException($"{skill.Id} has no perk stage at level {args[1]}.");
            }

            string letter = args[2].ToUpper(CultureInfo.InvariantCulture);
            int option = letter == "A" ? 0 : letter == "B" ? 1 : throw new ArgumentException("Option A or B.");
            return skills.ChoosePerk(skill, stage, option)
                ? $"{skill.Id} {level}: chose {skill.Stages[stage].Option(option).Name}."
                : $"Can't choose that now (level {skills.GetLevel(skill)}, choice {skills.GetChoice(skill, stage)}, cap {skills.LevelCap}, or the perk needs a mechanic not in the game).";
        }

        private static string Describe(SkillPerk perk) => perk == null ? "-" : perk.Name + (perk.NeedsMechanic ? " (†)" : string.Empty);

        private static SkillDefinition Find(PlayerSkills skills, string id)
        {
            SkillDefinition skill = id != null ? skills.Database.Get(id) : null;
            if (skill == null)
            {
                var ids = new StringBuilder();
                foreach (SkillDefinition known in skills.Database.Skills)
                {
                    ids.Append(known.Id).Append(' ');
                }

                throw new ArgumentException($"No skill '{id}'. Skills: {ids.ToString().Trim()}.");
            }

            return skill;
        }
    }
}
