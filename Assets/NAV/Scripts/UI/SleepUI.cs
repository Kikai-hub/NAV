using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using NAV.Core.Localization;
using NAV.Gameplay.Player;

namespace NAV.UI
{
    /// <summary>
    /// What sleeping in a bed looks like (PlayerSleep, 2026-11-30): a black screen that fades
    /// with PlayerSleep.Fade, a sleepy line in the middle while it's dark, and PlayerSleep's
    /// messages ("You can only sleep at night." ...) as a short line in the lower third. Built in
    /// code over the game's panel settings, like HintsUI, so no scene or UXML needs changing;
    /// it adds itself to any scene with a PlayerSleep.
    /// </summary>
    public class SleepUI : MonoBehaviour
    {
        private const float MessageSeconds = 4f;

        private PlayerSleep _sleep;
        private VisualElement _black;
        private Label _dream;
        private Label _message;
        private float _messageUntil = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (FindAnyObjectByType<SleepUI>() != null)
            {
                return;
            }

            var sleep = FindAnyObjectByType<PlayerSleep>();
            UIDocument any = FindObjectsByType<UIDocument>(FindObjectsInactive.Include).FirstOrDefault(d => d.panelSettings != null);
            if (sleep == null || any == null)
            {
                return;
            }

            var host = new GameObject(nameof(SleepUI));
            SceneManager.MoveGameObjectToScene(host, sleep.gameObject.scene);
            host.AddComponent<SleepUI>().Init(sleep, any.panelSettings);
        }

        private void Init(PlayerSleep sleep, PanelSettings panelSettings)
        {
            _sleep = sleep;
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.sortingOrder = 50; // over the HUD, hints and windows
            VisualElement root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;

            _black = new VisualElement { pickingMode = PickingMode.Ignore };
            _black.style.position = Position.Absolute;
            _black.style.left = 0;
            _black.style.right = 0;
            _black.style.top = 0;
            _black.style.bottom = 0;
            _black.style.backgroundColor = Color.black;
            _black.style.opacity = 0f;
            _black.style.justifyContent = Justify.Center;
            _black.style.alignItems = Align.Center;
            root.Add(_black);

            _dream = new Label { pickingMode = PickingMode.Ignore };
            _dream.AddToClassList(Loc.NoLocClass);
            _dream.style.fontSize = 30;
            _dream.style.color = new Color(0.85f, 0.8f, 0.68f);
            _black.Add(_dream);

            _message = new Label { pickingMode = PickingMode.Ignore };
            _message.AddToClassList(Loc.NoLocClass);
            _message.style.position = Position.Absolute;
            _message.style.left = 0;
            _message.style.right = 0;
            _message.style.bottom = Length.Percent(24);
            _message.style.unityTextAlign = TextAnchor.MiddleCenter;
            _message.style.fontSize = 24;
            _message.style.color = new Color(0.96f, 0.92f, 0.8f);
            _message.style.textShadow = new TextShadow { offset = new Vector2(1.5f, 1.5f), blurRadius = 3f, color = new Color(0f, 0f, 0f, 0.85f) };
            _message.style.display = DisplayStyle.None;
            root.Add(_message);

            _sleep.Message += ShowMessage;
        }

        private void OnDestroy()
        {
            if (_sleep != null)
            {
                _sleep.Message -= ShowMessage;
            }
        }

        private void ShowMessage(string text)
        {
            _message.text = Loc.T(text);
            _message.style.display = DisplayStyle.Flex;
            _messageUntil = Time.unscaledTime + MessageSeconds;
        }

        private void Update()
        {
            if (_sleep == null)
            {
                return;
            }

            float fade = _sleep.Fade;
            _black.style.opacity = fade;
            _dream.text = _sleep.IsSleeping ? Loc.T("You sleep...") : string.Empty;
            _dream.style.opacity = Mathf.InverseLerp(0.6f, 1f, fade);

            if (_messageUntil >= 0f && Time.unscaledTime >= _messageUntil)
            {
                _message.style.display = DisplayStyle.None;
                _messageUntil = -1f;
            }
        }
    }
}
