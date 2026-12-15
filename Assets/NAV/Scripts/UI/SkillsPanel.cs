using System;
using System.Collections.Generic;
using NAV.Core.Localization;
using NAV.Gameplay.Skills;
using UnityEngine;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// The "Skills" tab of the inventory window (SKILLS_AND_PERKS_v0.1.md §6, ROADMAP Phase 7b) -
    /// a pure view over PlayerSkills. Screen 1: the skills by group (Weapons / Defence and
    /// gathering / Movement) - badge, name, level, XP bar, (!) for a perk choice waiting; hover
    /// tells the description, the current base bonus and the XP. Click opens screen 2: the skill's
    /// header and the perk stages it has reached ("Perk 1, 2 ..."), two cards each - available
    /// (click -> confirm, permanent) or chosen (the other dimmed); perks needing a missing mechanic
    /// are shown but not choosable. Stages not reached yet are hidden, and no level is shown for
    /// any stage (developer, 2026-12-11: when the next perk comes is a surprise) - only "more
    /// perks lie ahead".
    /// Built in code inside the window's skills-content element; SkillsPanel.uss styles it.
    /// </summary>
    public sealed class SkillsPanel
    {
        private const float BarRefreshSeconds = 0.25f;

        private readonly VisualElement _content;
        private readonly ItemTooltip _tooltip;
        private readonly Func<PlayerSkills> _skillsSource;
        private readonly ScrollView _scroll;
        private readonly List<(SkillDefinition Skill, Label Level, VisualElement Fill)> _rows = new();
        private PlayerSkills _skills;
        private SkillDefinition _detail;
        private VisualElement _confirm;
        private float _nextBarRefresh;
        private bool _dirty = true;

        /// <summary>Something waits for a choice (the tab's (!) mark) - changes only on PlayerSkills events.</summary>
        public event Action PendingChanged;

        public SkillsPanel(VisualElement content, ItemTooltip tooltip, Func<PlayerSkills> skills)
        {
            _content = content;
            _tooltip = tooltip;
            _skillsSource = skills;
            _content.AddToClassList("skills-content");
            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.AddToClassList("skills-scroll");
            _content.Add(_scroll);
        }

        public bool IsShown { get; private set; }

        /// <summary>Total perk choices waiting over every skill.</summary>
        public int PendingChoices
        {
            get
            {
                PlayerSkills skills = Skills;
                if (skills == null)
                {
                    return 0;
                }

                int count = 0;
                foreach (SkillDefinition skill in skills.Database.Skills)
                {
                    count += skills.PendingChoices(skill);
                }

                return count;
            }
        }

        private PlayerSkills Skills
        {
            get
            {
                if (_skills == null)
                {
                    _skills = _skillsSource();
                    if (_skills != null)
                    {
                        _skills.LevelChanged += (_, _) => MarkDirty();
                        _skills.PerkChosen += (_, _, _) => MarkDirty();
                        _skills.PerkChoiceAvailable += (_, _) => MarkDirty();
                    }
                }

                return _skills != null && _skills.enabled ? _skills : null;
            }
        }

        public void Show()
        {
            IsShown = true;
            _content.style.display = DisplayStyle.Flex;
            _detail = null;
            HideConfirm();
            Rebuild();
        }

        public void Hide()
        {
            IsShown = false;
            _content.style.display = DisplayStyle.None;
            HideConfirm();
            _tooltip.Hide();
        }

        /// <summary>Called every frame by the window: rebuilds after a skill event, keeps XP bars live.</summary>
        public void Tick()
        {
            if (Skills == null)
            {
                return;
            }

            if (!IsShown)
            {
                if (_dirty)
                {
                    _dirty = false;
                    PendingChanged?.Invoke();
                }

                return;
            }

            if (_dirty)
            {
                Rebuild();
                return;
            }

            if (Time.unscaledTime >= _nextBarRefresh)
            {
                _nextBarRefresh = Time.unscaledTime + BarRefreshSeconds;
                foreach (var row in _rows)
                {
                    UpdateBar(row.Skill, row.Level, row.Fill);
                }
            }
        }

        private void MarkDirty() => _dirty = true;

        private void Rebuild()
        {
            _dirty = false;
            _rows.Clear();
            _scroll.Clear();
            _tooltip.Hide();
            PlayerSkills skills = Skills;
            if (skills == null)
            {
                _scroll.Add(Text(Loc.T("Skills are not available."), "skill-detail__line"));
                return;
            }

            if (_detail != null)
            {
                BuildDetail(skills, _detail);
            }
            else
            {
                BuildList(skills);
            }

            PendingChanged?.Invoke();
        }

        // ------------------------------------------------------------------ screen 1

        private void BuildList(PlayerSkills skills)
        {
            foreach (SkillGroup group in Enum.GetValues(typeof(SkillGroup)))
            {
                bool header = false;
                foreach (SkillDefinition skill in skills.Database.Skills)
                {
                    if (skill == null || skill.Group != group)
                    {
                        continue;
                    }

                    if (!header)
                    {
                        header = true;
                        _scroll.Add(Text(Loc.T(GroupName(group)), "skills-group"));
                    }

                    _scroll.Add(BuildRow(skills, skill));
                }
            }
        }

        private VisualElement BuildRow(PlayerSkills skills, SkillDefinition skill)
        {
            var row = new VisualElement();
            row.AddToClassList("skill-row");
            row.EnableInClassList("skill-row--pending", skills.PendingChoices(skill) > 0);
            row.Add(Badge(skill));

            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("skill-row__text");
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("skill-row__line");
            line.Add(Text(skill.DisplayName, "skill-row__name", "nav-text"));
            Label level = Text(string.Empty, "skill-row__level", "nav-text");
            line.Add(level);
            text.Add(line);
            VisualElement fill = Bar(text);
            row.Add(text);
            row.Add(Text(skills.PendingChoices(skill) > 0 ? "!" : string.Empty, "skill-row__mark"));

            UpdateBar(skill, level, fill);
            _rows.Add((skill, level, fill));

            row.RegisterCallback<PointerEnterEvent>(_ => ShowSkillTooltip(skill, row));
            row.RegisterCallback<PointerLeaveEvent>(_ => _tooltip.Hide());
            row.RegisterCallback<ClickEvent>(_ =>
            {
                _detail = skill;
                Rebuild();
            });
            return row;
        }

        private void UpdateBar(SkillDefinition skill, Label level, VisualElement fill)
        {
            PlayerSkills skills = Skills;
            if (skills == null)
            {
                return;
            }

            int value = skills.GetLevel(skill);
            float need = skills.GetXpToNext(skill);
            bool capped = need <= 0f;
            level.text = capped && value < SkillSettings.MaxLevel
                ? Loc.F("Lv {0} (demo max)", value)
                : Loc.F("Lv {0}", value);
            fill.style.width = Length.Percent(capped ? 100f : Mathf.Clamp01(skills.GetXp(skill) / need) * 100f);
        }

        private void ShowSkillTooltip(SkillDefinition skill, VisualElement anchor)
        {
            PlayerSkills skills = Skills;
            if (skills == null)
            {
                return;
            }

            _tooltip.ShowText(skill.Icon, skill.DisplayName, skill.Description, BonusText(skills, skill),
                XpText(skills, skill), anchor);
        }

        // ------------------------------------------------------------------ screen 2

        private void BuildDetail(PlayerSkills skills, SkillDefinition skill)
        {
            var header = new VisualElement();
            header.AddToClassList("skill-detail__header");
            var back = new Button(() =>
            {
                _detail = null;
                Rebuild();
            }) { text = Loc.T("Back") };
            back.AddToClassList("nav-button");
            back.AddToClassList("skill-back");
            header.Add(back);
            header.Add(Text($"{skill.DisplayName} - {Loc.F("Lv {0}", skills.GetLevel(skill))}", "skill-detail__title", "nav-text"));
            _scroll.Add(header);

            VisualElement fill = Bar(_scroll);
            Label hidden = Text(string.Empty, "skill-detail__line");
            UpdateBar(skill, hidden, fill);
            _rows.Add((skill, hidden, fill));
            _scroll.Add(Text(XpText(skills, skill), "skill-detail__line", "nav-text"));
            _scroll.Add(Text(Loc.T("Bonus now:") + "\n" + BonusText(skills, skill), "skill-detail__line", "nav-text"));

            // Only the perk stages the skill has reached (developer, 2026-12-11): when the next one
            // comes is a surprise - no levels, no locked cards, just a word that more is ahead.
            int shown = 0;
            bool moreAhead = false;
            for (int i = 0; i < skill.Stages.Count; i++)
            {
                if (skills.GetChoice(skill, i) < 0 && !skills.CanChoose(skill, i))
                {
                    moreAhead = true;
                    continue;
                }

                shown++;
                _scroll.Add(BuildStage(skills, skill, i, shown));
            }

            if (moreAhead)
            {
                _scroll.Add(Text(Loc.T(shown == 0
                    ? "Keep using the skill - it will open perks to choose from."
                    : "More perks lie ahead - keep using the skill."), "skill-detail__line", "skill-detail__ahead", "nav-text"));
            }
        }

        private VisualElement BuildStage(PlayerSkills skills, SkillDefinition skill, int index, int number)
        {
            int choice = skills.GetChoice(skill, index);
            bool canChoose = skills.CanChoose(skill, index);
            bool reached = true;

            var box = new VisualElement();
            box.AddToClassList("perk-stage");
            string state = choice >= 0 ? Loc.T("chosen") : Loc.T("choose one");
            Label title = Text($"{Loc.F("Perk {0}", number)} - {state}", "perk-stage__header", "nav-text");
            title.EnableInClassList("perk-stage__header--available", canChoose);
            box.Add(title);

            var cards = new VisualElement();
            cards.AddToClassList("perk-stage__cards");
            for (int option = 0; option < 2; option++)
            {
                cards.Add(BuildCard(skill, index, option, skill.Stages[index].Option(option), choice, canChoose, reached || choice >= 0));
            }

            box.Add(cards);
            return box;
        }

        private VisualElement BuildCard(SkillDefinition skill, int stageIndex, int option, SkillPerk perk, int choice, bool canChoose, bool revealed)
        {
            var card = new VisualElement();
            card.AddToClassList("perk-card");
            if (perk == null)
            {
                card.AddToClassList("perk-card--locked");
                return card;
            }

            bool needsMechanic = perk.NeedsMechanic;
            if (!revealed)
            {
                card.AddToClassList("perk-card--locked");
                card.Add(Text("???", "perk-card__name", "nav-text"));
                return card;
            }

            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("perk-card__head");
            if (perk.Icon != null)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("perk-card__icon");
                icon.style.backgroundImage = new StyleBackground(perk.Icon);
                head.Add(icon);
            }

            head.Add(Text(perk.Name + (needsMechanic ? " †" : string.Empty), "perk-card__name", "nav-text"));
            card.Add(head);
            card.Add(Text(perk.Description, "perk-card__text"));

            if (choice >= 0)
            {
                card.AddToClassList(choice == option ? "perk-card--chosen" : "perk-card--dimmed");
            }
            else if (canChoose && !needsMechanic)
            {
                card.AddToClassList("perk-card--available");
                card.RegisterCallback<ClickEvent>(_ => AskConfirm(skill, stageIndex, option, perk));
            }
            else
            {
                card.AddToClassList("perk-card--locked");
            }

            card.RegisterCallback<PointerEnterEvent>(_ => _tooltip.ShowText(perk.Icon, perk.Name, perk.Description,
                StatText.Describe(perk.Modifiers), needsMechanic ? Loc.T("This perk needs something not in the game yet.") : null, card));
            card.RegisterCallback<PointerLeaveEvent>(_ => _tooltip.Hide());
            return card;
        }

        // ------------------------------------------------------------------ confirmation

        private void AskConfirm(SkillDefinition skill, int stageIndex, int option, SkillPerk perk)
        {
            HideConfirm();
            _tooltip.Hide();
            _confirm = new VisualElement();
            _confirm.AddToClassList("perk-confirm");
            var box = new VisualElement();
            box.AddToClassList("perk-confirm__box");
            box.AddToClassList("nav-window");
            box.Add(Text(Loc.F("Choose \"{0}\"?\nThe choice can't be changed.", perk.Name), "perk-confirm__text", "nav-text"));
            var buttons = new VisualElement();
            buttons.AddToClassList("perk-confirm__buttons");
            var yes = new Button(() =>
            {
                HideConfirm();
                Skills?.ChoosePerk(skill, stageIndex, option);
            }) { text = Loc.T("Choose") };
            yes.AddToClassList("nav-button");
            var no = new Button(HideConfirm) { text = Loc.T("Cancel") };
            no.AddToClassList("nav-button");
            buttons.Add(yes);
            buttons.Add(no);
            box.Add(buttons);
            _confirm.Add(box);
            _content.Add(_confirm);
        }

        private void HideConfirm()
        {
            _confirm?.RemoveFromHierarchy();
            _confirm = null;
        }

        // ------------------------------------------------------------------ text helpers

        private static string BonusText(PlayerSkills skills, SkillDefinition skill)
        {
            float share = Mathf.Min(skills.GetLevel(skill), skills.LevelCap) / (float)SkillSettings.MaxLevel;
            if (share <= 0f || skill.BaseBonusAt100.Count == 0)
            {
                return Loc.T("No bonus yet - use the skill to grow it.");
            }

            var scaled = new List<NAV.Gameplay.Stats.StatModifier>();
            foreach (NAV.Gameplay.Stats.StatModifier bonus in skill.BaseBonusAt100)
            {
                scaled.Add(new NAV.Gameplay.Stats.StatModifier(bonus.Stat, bonus.Operation, bonus.Value * share, bonus.Scope));
            }

            return StatText.Describe(scaled);
        }

        private static string XpText(PlayerSkills skills, SkillDefinition skill)
        {
            float need = skills.GetXpToNext(skill);
            if (need <= 0f)
            {
                return skills.GetLevel(skill) >= SkillSettings.MaxLevel ? Loc.T("Mastered.") : Loc.T("The most the demo allows.");
            }

            return Loc.F("Experience {0:0} / {1:0}", skills.GetXp(skill), need);
        }

        private static string GroupName(SkillGroup group) => group switch
        {
            SkillGroup.Weapons => "Weapons",
            SkillGroup.DefenseAndGathering => "Defence and gathering",
            _ => "Movement",
        };

        // A dark slot frame with the skill's gold glyph (the first letter while it has no icon).
        private static VisualElement Badge(SkillDefinition skill)
        {
            var badge = new Label { pickingMode = PickingMode.Ignore };
            badge.AddToClassList("skill-badge");
            if (skill.Icon != null)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("skill-badge__icon");
                icon.style.backgroundImage = new StyleBackground(skill.Icon);
                badge.Add(icon);
            }
            else
            {
                string name = skill.DisplayName;
                badge.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
            }

            return badge;
        }

        private static VisualElement Bar(VisualElement parent)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("nav-bar-small");
            var groove = new VisualElement { pickingMode = PickingMode.Ignore };
            groove.AddToClassList("nav-bar-small__groove");
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("nav-bar-small__fill");
            groove.Add(fill);
            bar.Add(groove);
            parent.Add(bar);
            return fill;
        }

        private static Label Text(string text, params string[] classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (string name in classes)
            {
                label.AddToClassList(name);
            }

            return label;
        }
    }
}
