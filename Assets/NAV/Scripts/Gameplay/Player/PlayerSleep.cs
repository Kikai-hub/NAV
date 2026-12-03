using System;
using System.Collections;
using UnityEngine;
using NAV.Gameplay.AI;
using NAV.Gameplay.Building;
using NAV.World.TimeOfDay;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// Sleeping in a Bed (STEAM_DEMO_PLAN stage 1b, developer 2026-11-30): skips the night to
    /// the morning and makes that bed the player's respawn point.
    ///
    /// Rules: only at night (WorldClock.IsNight), the bed under a roof, no hostile or fighting
    /// creature within ThreatRadius, not hurt in the last RecentDamageSeconds, and - online -
    /// no other player awake (OtherPlayersAwake, set by the network layer; for now any other
    /// player in the room blocks it). Sleep: the screen fades to black (Fade, drawn by
    /// SleepUI), the clock runs forward to half an hour after sunrise through
    /// WorldClock.AdvanceHours (DayChanged/NightChanged fire as usual), the player stands up
    /// beside the bed, the screen fades back. Input is locked and the player can't be hurt
    /// meanwhile. Food, cooking and other real-time timers do not run during the skip - a night
    /// in bed doesn't eat the food buffs.
    ///
    /// Respawn: the player always respawns at their bed, but only once they have slept in it
    /// (developer, 2026-11-30); the last bed slept in counts. PlayerDeath asks
    /// TryGetRespawnPose. The binding is a bed position, saved per character in the world
    /// (SaveGameData.Beds); a bed that is gone clears it and the default respawn is used.
    /// </summary>
    public class PlayerSleep : MonoBehaviour
    {
        private const float ThreatRadius = 25f;
        private const float RecentDamageSeconds = 10f;
        private const float FadeSeconds = 1.2f;
        private const float SkipSeconds = 2.5f;
        private const float HoldSeconds = 0.4f;
        private const float WakeHoursAfterSunrise = 0.5f;
        private const float BedSearchRadius = 0.75f;

        /// <summary>True while another player in the online session is awake (they would
        /// keep their own time). Null offline.</summary>
        public static Func<bool> OtherPlayersAwake;

        private WorldClock _clock;
        private PlayerHealth _health;
        private PlayerMotor _motor;
        private PlayerInputHandler _input;
        private PlayerDeath _death;
        private float _lastHealth;
        private float _lastHurtTime = float.NegativeInfinity;
        private bool _wasInvulnerable;

        public bool IsSleeping { get; private set; }

        /// <summary>0 = awake and visible, 1 = fully black (SleepUI draws it).</summary>
        public float Fade { get; private set; }

        /// <summary>The player has slept in a bed and will respawn there.</summary>
        public bool HasBed { get; private set; }

        public Vector3 BedPosition { get; private set; }

        /// <summary>A line for the player (English key, translated by the UI).</summary>
        public event Action<string> Message;

        /// <summary>Raised after waking up (SaveManager saves the game then).</summary>
        public event Action Slept;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _motor = GetComponent<PlayerMotor>();
            _input = GetComponent<PlayerInputHandler>();
            _death = GetComponent<PlayerDeath>();
            _clock = FindAnyObjectByType<WorldClock>();
            if (_health == null || _motor == null || _input == null)
            {
                Debug.LogError($"{nameof(PlayerSleep)} on '{name}' needs PlayerHealth, PlayerMotor and PlayerInputHandler on the same object.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _lastHealth = _health.CurrentHealth;
                _health.Changed += HandleHealthChanged;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Changed -= HandleHealthChanged;
            }

            if (IsSleeping)
            {
                EndSleep();
            }
        }

        private void HandleHealthChanged()
        {
            if (_health.CurrentHealth < _lastHealth - 0.01f)
            {
                _lastHurtTime = Time.time;
            }

            _lastHealth = _health.CurrentHealth;
        }

        /// <summary>Lies down in bed if the rules allow it; otherwise says why (Message).</summary>
        public bool TrySleep(Bed bed)
        {
            if (!enabled || IsSleeping || bed == null || (_death != null && _death.IsDead))
            {
                return false;
            }

            string reason = WhyCannotSleep(bed);
            if (reason != null)
            {
                Message?.Invoke(reason);
                return false;
            }

            StartCoroutine(SleepRoutine(bed));
            return true;
        }

        private string WhyCannotSleep(Bed bed)
        {
            if (_clock == null)
            {
                return "You can't sleep here.";
            }

            if (!_clock.IsNight)
            {
                return "You can only sleep at night.";
            }

            if (!bed.IsSheltered)
            {
                return "The bed needs a roof over it.";
            }

            if (Time.time - _lastHurtTime < RecentDamageSeconds)
            {
                return "You can't sleep right after a fight.";
            }

            if (ThreatNearby())
            {
                return "You can't sleep with enemies nearby.";
            }

            if (OtherPlayersAwake != null && OtherPlayersAwake())
            {
                return "You can't sleep while other players are awake.";
            }

            return null;
        }

        private bool ThreatNearby()
        {
            float radiusSqr = ThreatRadius * ThreatRadius;
            Vector3 position = transform.position;
            foreach (Creature creature in Creature.All)
            {
                if (creature == null || !creature.IsAlive || (creature.transform.position - position).sqrMagnitude > radiusSqr)
                {
                    continue;
                }

                bool hostile = creature.Definition != null && creature.Definition.IsHostile && !creature.IsPeaceful;
                if (hostile || creature.IsEngaged)
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator SleepRoutine(Bed bed)
        {
            IsSleeping = true;
            _input.SetMenuOpen(true);
            _wasInvulnerable = _health.Invulnerable;
            _health.Invulnerable = true;

            yield return FadeTo(1f);

            float hours = Mathf.Repeat(_clock.Settings.SunriseHour + WakeHoursAfterSunrise - _clock.Hour, 24f);
            float skipped = 0f;
            for (float t = 0f; t < SkipSeconds;)
            {
                t += Time.deltaTime;
                float target = hours * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / SkipSeconds));
                _clock.AdvanceHours(target - skipped);
                skipped = target;
                yield return null;
            }

            bool firstTime = !HasBed || (BedPosition - bed.transform.position).sqrMagnitude > BedSearchRadius * BedSearchRadius;
            HasBed = true;
            BedPosition = bed.transform.position;
            bed.GetWakePose(out Vector3 wakePosition, out Quaternion wakeRotation);
            _motor.Teleport(wakePosition, wakeRotation);

            yield return new WaitForSeconds(HoldSeconds);
            yield return FadeTo(0f);

            EndSleep();
            Message?.Invoke(firstTime ? "You slept until morning. This bed is now your respawn point." : "You slept until morning.");
            Slept?.Invoke();
        }

        private IEnumerator FadeTo(float target)
        {
            while (!Mathf.Approximately(Fade, target))
            {
                Fade = Mathf.MoveTowards(Fade, target, Time.deltaTime / FadeSeconds);
                yield return null;
            }
        }

        private void EndSleep()
        {
            Fade = 0f;
            _health.Invulnerable = _wasInvulnerable;
            _input.SetMenuOpen(false);
            IsSleeping = false;
        }

        /// <summary>Where to respawn: beside the bound bed. False (default respawn) when the
        /// player has never slept or that bed is gone - then the binding is cleared.</summary>
        public bool TryGetRespawnPose(out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (!HasBed)
            {
                return false;
            }

            Bed bed = Bed.FindNear(BedPosition, BedSearchRadius);
            if (bed == null)
            {
                HasBed = false;
                Message?.Invoke("Your bed is gone. You wake at the world's spawn point.");
                return false;
            }

            bed.GetWakePose(out position, out rotation);
            return true;
        }

        /// <summary>Restores the saved binding (SaveManager, after the buildings are placed).</summary>
        public void RestoreBed(bool hasBed, Vector3 position)
        {
            HasBed = hasBed;
            BedPosition = position;
        }
    }
}
