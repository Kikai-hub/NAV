using UnityEngine;
using UnityEngine.UIElements;
using NAV.Core.Settings;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// The sounds of menu buttons: a wooden tap on a click, a lower one on buttons that lead back, a very quiet one when the
    /// pointer comes over a button. A menu calls Attach with its root once; buttons made later are heard too. Recordings:
    /// Resources/Audio/ui_click, ui_back, ui_hover - an empty folder is silent.
    /// </summary>
    public static class UiSounds
    {
        // Names of buttons that close or go back (UXML); everything else is a plain click.
        private static readonly string[] BackWords = { "back", "close", "cancel", "resume" };

        private static AudioSource _source;
        private static AudioClip[] _click, _back, _hover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _source = null;
            _click = _back = _hover = null;
        }

        public static void Attach(VisualElement root)
        {
            if (root == null)
            {
                return;
            }

            // On the way down: the button's own handler may close the menu before the event comes back up.
            root.RegisterCallback<ClickEvent>(evt => Clicked(evt.target as VisualElement), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(evt => Clicked(evt.target as VisualElement), TrickleDown.TrickleDown);
            Button over = null;
            root.RegisterCallback<PointerOverEvent>(evt =>
            {
                Button now = ButtonOf(evt.target as VisualElement);
                if (now != null && now != over)
                {
                    Play(_hover);
                }

                over = now;
            });
        }

        private static void Clicked(VisualElement target)
        {
            Button button = ButtonOf(target);
            if (button == null)
            {
                return;
            }

            bool back = false;
            foreach (string word in BackWords)
            {
                back |= button.name != null && button.name.Contains(word);
            }

            Play(back && _back != null && _back.Length > 0 ? _back : _click);
        }

        private static Button ButtonOf(VisualElement element)
        {
            Button button = element as Button ?? element?.GetFirstAncestorOfType<Button>();
            return button != null && button.enabledInHierarchy ? button : null;
        }

        private static void Play(AudioClip[] clips)
        {
            Prepare();
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            _source.pitch = Random.Range(0.97f, 1.03f);
            _source.PlayOneShot(SoundFiles.Pick(clips), GameSettings.GetVolume(AudioCategory.Effects));
        }

        private static void Prepare()
        {
            if (_source != null)
            {
                return;
            }

            // Its own object: a click that changes the scene is heard to its end.
            var holder = new GameObject("UI Sounds");
            Object.DontDestroyOnLoad(holder);
            _source = holder.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
        }

        private static AudioClip[] Load(string name) => SoundFiles.Or(name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadClips()
        {
            _click = Load("ui_click");
            _back = Load("ui_back");
            _hover = Load("ui_hover");
        }
    }
}
