using System.Collections.Generic;
using NAV.Core.Localization;
using NAV.Gameplay.Player;
using NAV.Gameplay.Skills;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace NAV.UI
{
    /// <summary>
    /// Skill notifications on the right, under the minimap (developer, 2026-12-11): a small card
    /// with the skill's icon, its name and "Level N" when it grows, and a gold card "New perk
    /// choice - open Skills (J)" when a perk stage opens. Up to Max Cards at once, newest on top;
    /// a skill that grows again while its card is up updates that card instead of adding another
    /// (running and early levels would flood the column). Cards fade out after Show Seconds.
    /// A pure view over PlayerSkills' events; builds its own UIDocument like MapUI.
    /// </summary>
    public class SkillToastUI : MonoBehaviour
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _style;
        [SerializeField, Min(1f)] private float _showSeconds = 4f;
        [SerializeField, Min(1)] private int _maxCards = 4;
        [Tooltip("Optional - the Skills key's name in the perk card comes from its binding.")]
        [SerializeField] private PlayerInputHandler _input;

        private sealed class Card
        {
            public VisualElement Element;
            public Label Title;
            public Label Line;
            public SkillDefinition Skill;
            public bool Perk;
            public float Until;
        }

        private const float FadeSeconds = 0.6f;

        private VisualElement _column;
        private readonly List<Card> _cards = new();
        private PlayerSkills _skills;

        private void Awake()
        {
            if (_panelSettings == null)
            {
                Debug.LogError($"{nameof(SkillToastUI)} on '{name}' is missing its Panel Settings.", this);
                enabled = false;
                return;
            }

            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.sortingOrder = 41;
            VisualElement root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            if (_style != null)
            {
                root.styleSheets.Add(_style);
            }

            _column = new VisualElement { pickingMode = PickingMode.Ignore };
            _column.AddToClassList("skill-toasts");
            root.Add(_column);
        }

        private void OnDestroy()
        {
            Unwatch();
        }

        private void Update()
        {
            if (_skills == null)
            {
                Watch();
            }

            float now = Time.unscaledTime;
            for (int i = _cards.Count - 1; i >= 0; i--)
            {
                Card card = _cards[i];
                float left = card.Until - now;
                if (left <= 0f)
                {
                    card.Element.RemoveFromHierarchy();
                    _cards.RemoveAt(i);
                }
                else
                {
                    card.Element.style.opacity = Mathf.Clamp01(left / FadeSeconds);
                }
            }
        }

        // The player lives in the world scene and may appear after this HUD wakes.
        private void Watch()
        {
            PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
            _skills = motor != null ? motor.GetComponent<PlayerSkills>() : null;
            if (_skills == null)
            {
                return;
            }

            _skills.LevelChanged += HandleLevel;
            _skills.PerkChoiceAvailable += HandlePerk;
            if (_input == null)
            {
                _input = motor.GetComponent<PlayerInputHandler>();
            }
        }

        private void Unwatch()
        {
            if (_skills != null)
            {
                _skills.LevelChanged -= HandleLevel;
                _skills.PerkChoiceAvailable -= HandlePerk;
                _skills = null;
            }
        }

        private void HandleLevel(SkillDefinition skill, int level)
        {
            Card card = _cards.Find(c => c.Skill == skill && !c.Perk) ?? AddCard(skill, false);
            card.Title.text = skill.DisplayName;
            card.Line.text = Loc.F("Level {0}", level);
            card.Until = Time.unscaledTime + _showSeconds;
            card.Element.style.opacity = 1f;
            card.Element.RemoveFromClassList("skill-toast--pulse");
            card.Element.AddToClassList("skill-toast--pulse");
            card.Element.schedule.Execute(() => card.Element.RemoveFromClassList("skill-toast--pulse")).StartingIn(150);
        }

        private void HandlePerk(SkillDefinition skill, int stage)
        {
            Card card = AddCard(skill, true);
            card.Title.text = Loc.T("New perk choice");
            card.Line.text = Loc.F("{0} - open Skills ({1})", skill.DisplayName, SkillsKey());
            card.Until = Time.unscaledTime + _showSeconds * 2f;
        }

        private Card AddCard(SkillDefinition skill, bool perk)
        {
            while (_cards.Count >= _maxCards)
            {
                // Drop the oldest (the last in the column).
                Card oldest = _cards[_cards.Count - 1];
                oldest.Element.RemoveFromHierarchy();
                _cards.RemoveAt(_cards.Count - 1);
            }

            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList("skill-toast");
            element.EnableInClassList("skill-toast--perk", perk);
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("skill-toast__icon");
            if (skill.Icon != null)
            {
                icon.style.backgroundImage = new StyleBackground(skill.Icon);
            }

            element.Add(icon);
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("skill-toast__text");
            var title = new Label { pickingMode = PickingMode.Ignore };
            title.AddToClassList("skill-toast__title");
            var line = new Label { pickingMode = PickingMode.Ignore };
            line.AddToClassList("skill-toast__line");
            text.Add(title);
            text.Add(line);
            element.Add(text);

            _column.Insert(0, element);
            var card = new Card { Element = element, Title = title, Line = line, Skill = skill, Perk = perk };
            _cards.Insert(0, card);
            return card;
        }

        private string SkillsKey()
        {
            var action = _input != null && _input.Actions != null ? _input.Actions.FindAction("Player/ToggleSkills") : null;
            // The key's own name from the binding path - not GetBindingDisplayString, which follows the
            // OS keyboard layout (on a Russian layout J showed as "О"), same as SettingsUIController.
            if (action != null)
            {
                foreach (InputBinding binding in action.bindings)
                {
                    if (!binding.isComposite && !string.IsNullOrEmpty(binding.effectivePath) && binding.effectivePath.StartsWith("<Keyboard>"))
                    {
                        string text = InputControlPath.ToHumanReadableString(binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
                        if (!string.IsNullOrEmpty(text))
                        {
                            return text;
                        }
                    }
                }
            }

            return "J";
        }
    }
}
