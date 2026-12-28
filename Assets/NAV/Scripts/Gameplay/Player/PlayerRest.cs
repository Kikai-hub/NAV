using System;
using NAV.Gameplay.Building;
using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// Rest (B3, 2026-12-28): a while indoors without being hurt makes the player rested - faster stamina
    /// and health regeneration (ComfortSettings.Bonus, a PlayerStats source) that lasts longer the cosier
    /// the room is (Comfort). It is kept full while they stay in, runs down outside, and waking up in a
    /// bed gives it at once. Gone on death; the seconds left travel with the character (SaveManager).
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerRest : MonoBehaviour
    {
        private const string Source = "rested";
        private const float CheckInterval = 1f;

        [SerializeField] private ComfortSettings _settings;

        private PlayerHealth _health;
        private PlayerStats _stats;
        private PlayerMotor _motor;
        private PlayerSleep _sleep;
        private float _nextCheck;
        private float _lastHealth;
        private float _lastHurt = float.NegativeInfinity;
        private float _restingSince = -1f;

        /// <summary>Comfort of where the player is; 0 = not indoors.</summary>
        public int ComfortLevel { get; private set; }

        /// <summary>Time.time ComfortLevel last changed - the HUD shows it for a moment.</summary>
        public float ComfortChangedAt { get; private set; } = float.NegativeInfinity;

        /// <summary>Indoors and on the way to being rested, but not there yet.</summary>
        public bool IsSettling => _restingSince >= 0f && !IsRested;
        public bool IsRested => RemainingSeconds > 0f;
        public float RemainingSeconds { get; private set; }

        /// <summary>1 = just rested, falling to 0.</summary>
        public float RemainingFraction => _fullSeconds > 0f ? Mathf.Clamp01(RemainingSeconds / _fullSeconds) : 0f;
        public ComfortSettings Settings => _settings;

        private float _fullSeconds;

        /// <summary>Rested began or ended.</summary>
        public event Action Changed;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _stats = GetComponent<PlayerStats>();
            _motor = GetComponent<PlayerMotor>();
            _sleep = GetComponent<PlayerSleep>();
            if (_settings == null)
            {
                Debug.LogError($"{nameof(PlayerRest)} on '{name}' has no Comfort Settings (NAV > Building > Set Up Comfort).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _lastHealth = _health.CurrentHealth;
            _health.Changed += HandleHealthChanged;
            if (_sleep != null)
            {
                _sleep.Slept += HandleSlept;
            }
        }

        private void OnDisable()
        {
            _health.Changed -= HandleHealthChanged;
            if (_sleep != null)
            {
                _sleep.Slept -= HandleSlept;
            }
        }

        private void HandleHealthChanged()
        {
            if (_health.CurrentHealth < _lastHealth - 0.01f)
            {
                _lastHurt = Time.time;
            }

            _lastHealth = _health.CurrentHealth;
        }

        private void HandleSlept()
        {
            Measure();
            SetRemaining(_settings.DurationAt(Mathf.Max(1, ComfortLevel)));
        }

        private void Update()
        {
            if (!_health.IsAlive)
            {
                _restingSince = -1f;
                SetRemaining(0f);
                return;
            }

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + CheckInterval;
                Measure();
                bool canRest = ComfortLevel > 0 && Time.time - _lastHurt >= _settings.HurtSeconds && (_motor == null || !_motor.IsSwimming);
                _restingSince = !canRest ? -1f : _restingSince >= 0f ? _restingSince : Time.time;
                if (canRest && Time.time - _restingSince >= _settings.RestSeconds)
                {
                    // Never shortens what a cosier room gave.
                    float full = _settings.DurationAt(ComfortLevel);
                    if (full >= RemainingSeconds)
                    {
                        SetRemaining(full);
                        return;
                    }
                }
            }

            if (IsRested)
            {
                Set(Mathf.Max(0f, RemainingSeconds - Time.deltaTime));
            }
        }

        private void Measure()
        {
            int level = Comfort.Measure(transform.position, _settings);
            if (level != ComfortLevel)
            {
                ComfortLevel = level;
                ComfortChangedAt = Time.time;
            }
        }

        /// <summary>Rested for this long from now (a save, the console); 0 ends it.</summary>
        public void SetRemaining(float seconds)
        {
            if (_settings == null)
            {
                return;
            }

            _fullSeconds = Mathf.Max(seconds, _settings.DurationAt(1));
            Set(Mathf.Max(0f, seconds));
        }

        private void Set(float seconds)
        {
            bool was = IsRested;
            RemainingSeconds = seconds;
            if (was == IsRested)
            {
                return;
            }

            _stats.SetSource(Source, IsRested ? _settings.Bonus : null);
            Changed?.Invoke();
        }
    }
}
