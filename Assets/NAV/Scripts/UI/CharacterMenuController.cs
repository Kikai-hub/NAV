using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using NAV.Core.Characters;
using NAV.Core.Localization;
using NAV.Presentation.Camera;
using NAV.Presentation.Character;

namespace NAV.UI
{
    /// <summary>
    /// The character screen at the menu campfire, Valheim-style (2026-11-17): Play glides the
    /// camera to the campfire where the hero stands; the player picks one of their characters (or
    /// makes a new one - name, skin tone, and body / hair / beard / hair colour once those models
    /// exist in CharacterAppearanceCatalog) and Starts with it. The character is a profile shared
    /// by every world (CharacterProfileStore); the world choice comes after it (MainMenuUIController).
    /// Lives next to MainMenuUIController, which binds it to the menu's UI and its confirm dialog.
    /// </summary>
    public class CharacterMenuController : MonoBehaviour
    {
        [Tooltip("The menu camera - glides to the campfire for this screen.")]
        [SerializeField] private MenuCameraDrift _camera;
        [Tooltip("The hero standing at the campfire, showing the character picked or being made.")]
        [SerializeField] private CharacterAppearanceView _hero;
        [Tooltip("Degrees the hero turns per pixel dragged across the screen.")]
        [SerializeField, Min(0f)] private float _turnPerPixel = 0.4f;

        private CharacterAppearanceCatalog _catalog;
        private VisualElement _root;
        private VisualElement _selectPanel;
        private VisualElement _createPanel;
        private Label _nameLabel;
        private Label _countLabel;
        private Button _deleteButton;
        private TextField _nameField;
        private Label _createStatus;
        private VisualElement _bodyRow;
        private Label _bodyValue;
        private VisualElement _hairRow;
        private Label _hairValue;
        private VisualElement _beardRow;
        private Label _beardValue;
        private VisualElement _hairColorRow;
        private VisualElement _skinSwatches;
        private VisualElement _hairSwatches;

        private Action<string, Action> _confirm;
        private Action<CharacterProfile> _onChosen;
        private Action _onBack;
        private List<CharacterProfile> _profiles = new();
        private int _index;
        private CharacterAppearance _editing;
        private Quaternion _heroRotation;
        private bool _dragging;
        private float _lastPointerX;
        private bool _bound;

        /// <summary>True while one of this screen's panels is shown.</summary>
        public bool IsOpen => _bound && (_selectPanel.style.display == DisplayStyle.Flex || _createPanel.style.display == DisplayStyle.Flex);

        private void Awake()
        {
            if (_camera == null || _hero == null)
            {
                Debug.LogError($"{nameof(CharacterMenuController)} on '{name}' is missing its Camera or Hero reference - run NAV > Character > Build Menu Character Corner.", this);
                enabled = false;
                return;
            }

            _heroRotation = _hero.transform.rotation;
        }

        /// <summary>Wires the screen's elements (MainMenuUIController calls this from its Start).
        /// False if they are missing from the menu's UXML.</summary>
        public bool Bind(VisualElement documentRoot, Action<string, Action> confirm)
        {
            if (!enabled || documentRoot == null)
            {
                return false;
            }

            _catalog = CharacterAppearanceCatalog.Load();
            _confirm = confirm;
            _root = documentRoot.Q<VisualElement>("main-menu-root");
            _selectPanel = documentRoot.Q<VisualElement>("character-select-panel");
            _createPanel = documentRoot.Q<VisualElement>("character-create-panel");
            _nameLabel = documentRoot.Q<Label>("character-name-label");
            _countLabel = documentRoot.Q<Label>("character-count-label");
            _deleteButton = documentRoot.Q<Button>("character-delete-button");
            _nameField = documentRoot.Q<TextField>("character-name-field");
            _createStatus = documentRoot.Q<Label>("character-create-status");
            _bodyRow = documentRoot.Q<VisualElement>("character-body-row");
            _bodyValue = documentRoot.Q<Label>("character-body-value");
            _hairRow = documentRoot.Q<VisualElement>("character-hair-row");
            _hairValue = documentRoot.Q<Label>("character-hair-value");
            _beardRow = documentRoot.Q<VisualElement>("character-beard-row");
            _beardValue = documentRoot.Q<Label>("character-beard-value");
            _hairColorRow = documentRoot.Q<VisualElement>("character-hair-color-row");
            _skinSwatches = documentRoot.Q<VisualElement>("character-skin-swatches");
            _hairSwatches = documentRoot.Q<VisualElement>("character-hair-swatches");

            var buttons = new Dictionary<string, Action>
            {
                { "character-prev-button", () => Cycle(-1) },
                { "character-next-button", () => Cycle(1) },
                { "character-start-button", HandleStart },
                { "character-new-button", () => ShowCreate() },
                { "character-delete-button", HandleDelete },
                { "character-select-back-button", HandleBack },
                { "character-body-prev-button", () => StepBody(-1) },
                { "character-body-next-button", () => StepBody(1) },
                { "character-hair-prev-button", () => StepHair(-1) },
                { "character-hair-next-button", () => StepHair(1) },
                { "character-beard-prev-button", () => StepBeard(-1) },
                { "character-beard-next-button", () => StepBeard(1) },
                { "character-create-button", HandleCreate },
                { "character-create-cancel-button", HandleCreateCancel }
            };

            if (_catalog == null || _root == null || _selectPanel == null || _createPanel == null || _nameLabel == null
                || _countLabel == null || _deleteButton == null || _nameField == null || _createStatus == null
                || _bodyRow == null || _bodyValue == null || _hairRow == null || _hairValue == null || _beardRow == null
                || _beardValue == null || _hairColorRow == null || _skinSwatches == null || _hairSwatches == null)
            {
                Debug.LogError($"{nameof(CharacterMenuController)} on '{name}' could not find its catalog or its elements in the menu's UXML.", this);
                return false;
            }

            foreach (KeyValuePair<string, Action> pair in buttons)
            {
                var button = documentRoot.Q<Button>(pair.Key);
                if (button == null)
                {
                    Debug.LogError($"{nameof(CharacterMenuController)}: no '{pair.Key}' in the menu's UXML.", this);
                    return false;
                }

                button.clicked += pair.Value;
            }

            _nameField.maxLength = CharacterProfileStore.MaxNameLength;
            _nameLabel.AddToClassList(Loc.NoLocClass);

            // Dragging anywhere on the free screen turns the hero.
            _root.RegisterCallback<PointerDownEvent>(HandlePointerDown);
            _root.RegisterCallback<PointerMoveEvent>(HandlePointerMove);
            _root.RegisterCallback<PointerUpEvent>(HandlePointerUp);
            _root.RegisterCallback<PointerLeaveEvent>(_ => _dragging = false);

            _bound = true;
            HideAll();
            return true;
        }

        /// <summary>Play: the camera glides to the campfire and the character screen opens on the
        /// last picked character (straight into creation when there is none).</summary>
        public void Open(Action<CharacterProfile> onChosen, Action onBack)
        {
            if (!_bound)
            {
                return;
            }

            _onChosen = onChosen;
            _onBack = onBack;
            _camera.MoveToCampfire();
            _hero.transform.rotation = _heroRotation;
            _root.AddToClassList("main-menu-root--campfire");
            ShowSelect(CharacterProfileStore.SelectedId);
        }

        /// <summary>Back from the world choice to this screen (the camera is still at the fire).</summary>
        public void Reopen()
        {
            if (_bound)
            {
                _root.AddToClassList("main-menu-root--campfire");
                ShowSelect(CharacterProfileStore.Current != null ? CharacterProfileStore.Current.Id : CharacterProfileStore.SelectedId);
            }
        }

        /// <summary>Back to the title: the camera glides back.</summary>
        public void Close()
        {
            if (!_bound)
            {
                return;
            }

            HideAll();
            _root.RemoveFromClassList("main-menu-root--campfire");
            _camera.MoveToTitle();
        }

        public void HideAll()
        {
            if (_bound)
            {
                _selectPanel.style.display = DisplayStyle.None;
                _createPanel.style.display = DisplayStyle.None;
            }
        }

        // ---- Picking a character ----

        private void ShowSelect(string focusId)
        {
            _profiles = CharacterProfileStore.List();
            if (_profiles.Count == 0)
            {
                ShowCreate();
                return;
            }

            _index = Mathf.Max(0, _profiles.FindIndex(p => p.Id == focusId));
            _createPanel.style.display = DisplayStyle.None;
            _selectPanel.style.display = DisplayStyle.Flex;
            RefreshSelect();
        }

        private void RefreshSelect()
        {
            CharacterProfile profile = _profiles[_index];
            _nameLabel.text = profile.Name;
            _countLabel.text = Loc.F("Character {0} of {1}", _index + 1, _profiles.Count);
            _hero.Apply(profile.Appearance);
        }

        private void Cycle(int step)
        {
            if (_profiles.Count > 0)
            {
                _index = (_index + step + _profiles.Count) % _profiles.Count;
                RefreshSelect();
            }
        }

        private void HandleStart()
        {
            if (_profiles.Count == 0)
            {
                return;
            }

            CharacterProfile profile = _profiles[_index];
            CharacterProfileStore.Current = profile;
            CharacterProfileStore.SelectedId = profile.Id;
            HideAll();
            _onChosen?.Invoke(profile);
        }

        private void HandleDelete()
        {
            if (_profiles.Count == 0)
            {
                return;
            }

            CharacterProfile profile = _profiles[_index];
            _confirm?.Invoke(Loc.F("Delete the character '{0}'? Everything they carry is lost. Their worlds stay.", profile.Name), () =>
            {
                CharacterProfileStore.Delete(profile.Id);
                ShowSelect(null);
            });
        }

        private void HandleBack()
        {
            Close();
            _onBack?.Invoke();
        }

        // ---- Making a character ----

        private void ShowCreate()
        {
            _editing = _catalog.CreateDefault();
            _nameField.value = string.Empty;
            _createStatus.text = string.Empty;
            _selectPanel.style.display = DisplayStyle.None;
            _createPanel.style.display = DisplayStyle.Flex;
            BuildSwatches(_skinSwatches, _catalog.SkinTones.Count, i => _catalog.SkinColor(i), i =>
            {
                _editing.SkinToneIndex = i;
                RefreshCreate();
            });
            BuildSwatches(_hairSwatches, _catalog.HairColors.Count, i => _catalog.HairColorAt(i), i =>
            {
                _editing.HairColorIndex = i;
                RefreshCreate();
            });
            RefreshCreate();
            _nameField.Focus();
        }

        private void RefreshCreate()
        {
            List<CharacterAppearanceCatalog.Part> hairs = _catalog.Choices(_catalog.HairStyles, _editing.Sex);
            List<CharacterAppearanceCatalog.Part> beards = _catalog.Choices(_catalog.Beards, _editing.Sex);
            if (_catalog.Find(_catalog.Beards, _editing.BeardId, _editing.Sex) == null)
            {
                _editing.BeardId = string.Empty;
            }

            if (_catalog.Find(_catalog.HairStyles, _editing.HairStyleId, _editing.Sex) == null)
            {
                _editing.HairStyleId = string.Empty;
            }

            // A choice with a single option (no female body yet, no hair or beard models) is hidden.
            _bodyRow.style.display = _catalog.HasFemaleBody ? DisplayStyle.Flex : DisplayStyle.None;
            _hairRow.style.display = hairs.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _beardRow.style.display = beards.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _hairColorRow.style.display = (hairs.Count > 1 || beards.Count > 1) && _catalog.HairColors.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;

            _bodyValue.text = _editing.Sex == CharacterSex.Female ? Loc.T("Female") : Loc.T("Male");
            CharacterAppearanceCatalog.Part hair = _catalog.Find(_catalog.HairStyles, _editing.HairStyleId, _editing.Sex);
            _hairValue.text = hair != null ? Loc.T(hair.DisplayName) : Loc.T("Bald");
            CharacterAppearanceCatalog.Part beard = _catalog.Find(_catalog.Beards, _editing.BeardId, _editing.Sex);
            _beardValue.text = beard != null ? Loc.T(beard.DisplayName) : Loc.T("No beard");
            MarkSelected(_skinSwatches, _editing.SkinToneIndex);
            MarkSelected(_hairSwatches, _editing.HairColorIndex);
            _hero.Apply(_editing);
        }

        private void StepBody(int step)
        {
            if (_catalog.HasFemaleBody)
            {
                _editing.Sex = _editing.Sex == CharacterSex.Male ? CharacterSex.Female : CharacterSex.Male;
                RefreshCreate();
            }
        }

        private void StepHair(int step)
        {
            _editing.HairStyleId = Step(_catalog.Choices(_catalog.HairStyles, _editing.Sex), _editing.HairStyleId, step);
            RefreshCreate();
        }

        private void StepBeard(int step)
        {
            _editing.BeardId = Step(_catalog.Choices(_catalog.Beards, _editing.Sex), _editing.BeardId, step);
            RefreshCreate();
        }

        private static string Step(List<CharacterAppearanceCatalog.Part> choices, string currentId, int step)
        {
            int index = Mathf.Max(0, choices.FindIndex(p => p != null && p.Id == currentId));
            index = (index + step + choices.Count) % choices.Count;
            return choices[index] != null ? choices[index].Id : string.Empty;
        }

        private void HandleCreate()
        {
            if (string.IsNullOrWhiteSpace(_nameField.value))
            {
                _createStatus.text = Loc.T("Give your character a name.");
                _nameField.Focus();
                return;
            }

            CharacterProfile profile = CharacterProfileStore.Create(_nameField.value, _editing);
            CharacterProfileStore.SelectedId = profile.Id;
            ShowSelect(profile.Id);
        }

        private void HandleCreateCancel()
        {
            if (CharacterProfileStore.List().Count == 0)
            {
                // Nothing to pick from - back to the title.
                HandleBack();
                return;
            }

            ShowSelect(CharacterProfileStore.SelectedId);
        }

        private static void BuildSwatches(VisualElement container, int count, Func<int, Color> colorAt, Action<int> pick)
        {
            container.Clear();
            for (int i = 0; i < count; i++)
            {
                int captured = i;
                var swatch = new Button(() => pick(captured)) { text = string.Empty };
                swatch.AddToClassList("character-swatch");
                swatch.style.backgroundColor = colorAt(i);
                container.Add(swatch);
            }
        }

        private static void MarkSelected(VisualElement container, int index)
        {
            for (int i = 0; i < container.childCount; i++)
            {
                container[i].EnableInClassList("character-swatch--selected", i == Mathf.Clamp(index, 0, container.childCount - 1));
            }
        }

        // ---- Turning the hero ----

        private void HandlePointerDown(PointerDownEvent evt)
        {
            // Only presses on the free screen (not on a panel or button) and only on this screen.
            if (IsOpen && evt.target == _root && evt.button == 0)
            {
                _dragging = true;
                _lastPointerX = evt.position.x;
            }
        }

        private void HandlePointerMove(PointerMoveEvent evt)
        {
            if (!_dragging)
            {
                return;
            }

            float delta = evt.position.x - _lastPointerX;
            _lastPointerX = evt.position.x;
            _hero.transform.Rotate(0f, -delta * _turnPerPixel, 0f, Space.World);
        }

        private void HandlePointerUp(PointerUpEvent evt)
        {
            _dragging = false;
        }
    }
}
