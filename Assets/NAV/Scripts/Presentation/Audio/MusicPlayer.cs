using System.Collections.Generic;
using NAV.Core.Settings;
using NAV.Gameplay.Settlements;
using NAV.World.Encounters;
using NAV.World.TimeOfDay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// The background music (developer, 2026-12-20). In the main menu its tracks follow each other. In the world
    /// music only visits: a track, then about two minutes of the world's own silence, then the next - chosen by
    /// where the player is then (inside the village fence, else day or night), never the same twice in a row. A
    /// track that is playing is not cut when the place changes; walking into the village brings its music sooner.
    /// The angry Leshy fades it out. Creates itself once and lives through scene loads.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public enum Place { Menu, Day, Night, Village }

        private const string MenuScene = "MainMenu";
        private const float FadeSeconds = 4f;
        private const float PauseSeconds = 120f;
        private const float PauseSpread = 40f;          // +-
        private const float MenuPauseSeconds = 3f;
        private static readonly Vector2 FirstWorldDelay = new(20f, 40f);
        private const float VillageComesAfter = 45f;    // silence already heard before the village may shorten it
        private const float VillageDelay = 8f;

        private MusicLibrary _library;
        private AudioSource _source;
        private WorldClock _clock;
        private ForestWrath _wrath;
        private Transform _player;
        private float _gain;
        private float _fade;
        private float _silentSince;
        private float _nextTrackAt;
        private bool _inMenu;
        private bool _wasInVillage;
        private readonly Dictionary<Place, int> _last = new();

        public static MusicPlayer Instance { get; private set; }

        /// <summary>What plays now (null in a pause) - for tests.</summary>
        public AudioClip Current => _source.isPlaying ? _source.clip : null;

        /// <summary>Seconds of silence left (0 while playing) - for tests.</summary>
        public float PauseLeft => _source.isPlaying ? 0f : Mathf.Max(0f, _nextTrackAt - Time.unscaledTime);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var library = Resources.Load<MusicLibrary>("MusicLibrary");
            if (library == null || Instance != null)
            {
                return;
            }

            var host = new GameObject("Music");
            DontDestroyOnLoad(host);
            host.AddComponent<MusicPlayer>()._library = library;
        }

        private void Awake()
        {
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.priority = 0;
            _source.ignoreListenerPause = true;
        }

        private void Start()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Enter(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                Enter(scene);
            }
        }

        private void Enter(Scene scene)
        {
            _inMenu = scene.name == MenuScene;
            _clock = null;
            _wrath = null;
            _player = null;
            _wasInVillage = false;
            _silentSince = Time.unscaledTime;
            _nextTrackAt = Time.unscaledTime + (_inMenu ? 0.5f : Random.Range(FirstWorldDelay.x, FirstWorldDelay.y));
            _fade = 0f; // a track of the scene left behind fades out quickly (Update)
            _leaving = _source.isPlaying;
        }

        private bool _leaving;

        private void Update()
        {
            float step = Time.unscaledDeltaTime / FadeSeconds;
            if (_leaving)
            {
                _source.volume = Mathf.MoveTowards(_source.volume, 0f, Time.unscaledDeltaTime);
                if (_source.volume <= 0.001f)
                {
                    _source.Stop();
                    _leaving = false;
                }

                return;
            }

            if (!_inMenu)
            {
                FindWorld();
            }

            bool hushed = !_inMenu && _wrath != null && _wrath.Silence >= 1f;
            if (_source.isPlaying)
            {
                float left = _source.clip.length - _source.time;
                float target = hushed ? 0f : Mathf.Clamp01(left / FadeSeconds);
                _fade = Mathf.MoveTowards(_fade, target, step);
                _source.volume = _fade * _gain * GameSettings.GetVolume(AudioCategory.Music);
                if (hushed && _fade <= 0.001f)
                {
                    _source.Stop();
                    BeginPause();
                }

                _playing = _source.isPlaying;
                return;
            }

            if (_playing)
            {
                _playing = false;
                BeginPause();
            }

            bool inVillage = InVillage();
            if (inVillage && !_wasInVillage && Time.unscaledTime - _silentSince > VillageComesAfter)
            {
                _nextTrackAt = Mathf.Min(_nextTrackAt, Time.unscaledTime + VillageDelay);
            }

            _wasInVillage = inVillage;
            if (!hushed && Time.unscaledTime >= _nextTrackAt && (_inMenu || _player != null))
            {
                Play(PlaceNow());
            }
        }

        private bool _playing;

        private void BeginPause()
        {
            _playing = false;
            _silentSince = Time.unscaledTime;
            _nextTrackAt = Time.unscaledTime + (_inMenu ? MenuPauseSeconds : PauseSeconds + Random.Range(-PauseSpread, PauseSpread));
        }

        private void FindWorld()
        {
            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }

            if (_wrath == null)
            {
                _wrath = FindAnyObjectByType<ForestWrath>();
            }

            if (_player == null)
            {
                var motor = FindAnyObjectByType<NAV.Gameplay.Player.PlayerMotor>();
                _player = motor != null ? motor.transform : null;
            }
        }

        private bool InVillage()
        {
            Settlement village = Settlement.Instance;
            return !_inMenu && _player != null && village != null && village.IsFounded && village.Contains(_player.position);
        }

        private Place PlaceNow() => _inMenu ? Place.Menu : InVillage() ? Place.Village
            : _clock != null && _clock.IsNight ? Place.Night : Place.Day;

        private void Play(Place place)
        {
            List<MusicLibrary.Track> tracks = place == Place.Menu ? _library.Menu : place == Place.Night ? _library.Night
                : place == Place.Village ? _library.Village : _library.Day;
            if (tracks.Count == 0)
            {
                BeginPause();
                return;
            }

            int index = Random.Range(0, tracks.Count);
            if (tracks.Count > 1 && _last.TryGetValue(place, out int last) && index == last)
            {
                index = (index + 1 + Random.Range(0, tracks.Count - 1)) % tracks.Count;
            }

            _last[place] = index;
            MusicLibrary.Track track = tracks[index];
            if (track.Clip == null)
            {
                BeginPause();
                return;
            }

            _gain = track.Gain;
            _fade = 0f;
            _source.clip = track.Clip;
            _source.volume = 0f;
            _source.Play();
            _playing = true;
            Debug.Log($"[Music] {place}: {track.Clip.name}", this);
        }
    }
}
