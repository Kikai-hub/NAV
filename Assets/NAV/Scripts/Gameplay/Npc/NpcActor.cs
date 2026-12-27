using System;
using UnityEngine;
using NAV.Gameplay.Combat;
using NAV.World.TimeOfDay;

namespace NAV.Gameplay.Npc
{
    /// <summary>Alive -> Downed (fell, bleeding out, can be saved) -> Dead (VILLAGE_PLAN 13).</summary>
    public enum NpcLifeState
    {
        Alive = 0,
        Downed = 1,
        Dead = 2,
    }

    /// <summary>
    /// A village resident's body in the game (VILLAGE_PLAN V4): identity, health, being hit. It is
    /// an ordinary IDamageable - the player's swings and arrows and the wolves' bites all reach it,
    /// with no penalty for the player (decided 2026-12-06). At 0 health the resident is Downed:
    /// the body falls as a ragdoll (NpcRagdoll does it - Death Rule) and lies there for the
    /// definition's BleedOutGameHours of game time; Recover in that window stands them up again
    /// (a bandage or the herbalist later, the console now), otherwise they die for good (Died).
    /// The brain (NpcBrain) stops while they are down. Timer in game time (WorldClock), so the
    /// pause menu or a sleep skip is counted as the world's time, not real seconds.
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcActor : MonoBehaviour, IDamageable, IHitReactive, IHitSurface
    {
        [SerializeField] private NpcDefinition _definition;
        [Tooltip("Found in the scene when empty.")]
        [SerializeField] private WorldClock _clock;

        [Header("Debug (read only)")]
        [SerializeField] private NpcLifeState _debugState;
        [SerializeField] private float _debugHealth;

        private bool _pendingDown;
        private double _downedAtHours;

        public NpcDefinition Definition => _definition;

        /// <summary>Stable id of this resident (NpcManager hands them out, saves keep them).</summary>
        public int NpcId { get; set; }

        /// <summary>Working hours done while switched off far from the player, not yet a full round (NpcManager).</summary>
        public float AwayWorkHours { get; set; }

        public NpcLifeState State { get; private set; }
        public float CurrentHealth { get; private set; }
        public float MaxHealth => _definition != null ? _definition.MaxHealth : 1f;
        public bool IsAlive => State == NpcLifeState.Alive;
        public HitSurface Surface => HitSurface.Flesh;

        /// <summary>Which way the last blow pushed (for the fall), zero if none.</summary>
        public Vector3 LastHitDirection { get; private set; }

        /// <summary>Game hours left to save a downed resident (0 when not downed).</summary>
        public float BleedOutHoursLeft => State == NpcLifeState.Downed
            ? Mathf.Max(0f, (float)(_downedAtHours + _definition.BleedOutGameHours - ClockHours))
            : 0f;

        public event Action<NpcActor, float> Hurt;
        /// <summary>Health never drops below this (a meeting's NPC in trouble holds on until helped - V6). 0 = can go down.</summary>
        public float HealthFloor { get; set; }

        public event Action<NpcActor> WentDown;
        public event Action<NpcActor> Recovered;
        public event Action<NpcActor> Died;

        private double ClockHours => _clock != null ? _clock.Day * 24.0 + _clock.Hour : Time.time / 60.0;

        /// <summary>Sets the health directly (a meeting's NPC starts hurt).</summary>
        public void SetHealth(float health)
        {
            CurrentHealth = Mathf.Clamp(health, 1f, MaxHealth);
            UpdateDebug();
        }

        /// <summary>Which of the definition's bodies this one is (NpcDefinition.Bodies).</summary>
        public int BodyIndex { get; private set; }

        /// <summary>The name in their body ("Herbalist", "Woodcutter (woman)"), translated.</summary>
        public string DisplayName => _definition != null ? _definition.DisplayNameFor(BodyIndex) : name;

        /// <summary>Set by NpcManager right after spawning (before the first frame).</summary>
        public void Initialise(NpcDefinition definition, int npcId, int bodyIndex = 0)
        {
            _definition = definition;
            NpcId = npcId;
            BodyIndex = bodyIndex;
            CurrentHealth = definition.MaxHealth;
            State = NpcLifeState.Alive;
            UpdateDebug();
        }

        private void Awake()
        {
            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }

            if (_definition != null && CurrentHealth <= 0f && State == NpcLifeState.Alive)
            {
                CurrentHealth = _definition.MaxHealth;
            }
        }

        private void Update()
        {
            if (_pendingDown)
            {
                GoDown();
            }

            if (State == NpcLifeState.Downed && BleedOutHoursLeft <= 0f)
            {
                Die();
            }
        }

        /// <summary>A bare amount (console, scripted damage) - see HitInfo.Untyped.</summary>
        public void TakeDamage(float amount) => TakeHit(HitInfo.Untyped(amount));

        public void TakeHit(in HitInfo hit)
        {
            float amount = hit.Amount;
            if (State != NpcLifeState.Alive || amount <= 0f || _definition == null)
            {
                return;
            }

            CurrentHealth = Mathf.Max(Mathf.Min(HealthFloor, CurrentHealth), CurrentHealth - amount);
            UpdateDebug();
            Hurt?.Invoke(this, amount);
            if (CurrentHealth <= 0f)
            {
                // ReactToHit comes right after TakeHit with the blow's direction - fall then
                // (or on the next frame if nothing reacts).
                _pendingDown = true;
            }
        }

        public void ReactToHit(Vector3 direction)
        {
            LastHitDirection = direction;
            if (_pendingDown)
            {
                GoDown();
            }
        }

        /// <summary>Stands a downed resident up again with this much health (bandage, herbalist,
        /// console). Returns false if they weren't down.</summary>
        public bool Recover(float health)
        {
            if (State != NpcLifeState.Downed)
            {
                return false;
            }

            State = NpcLifeState.Alive;
            CurrentHealth = Mathf.Clamp(health, 1f, MaxHealth);
            UpdateDebug();
            Debug.Log($"[Npc] {name} recovered ({CurrentHealth:0} hp).", this);
            Recovered?.Invoke(this);
            return true;
        }

        /// <summary>A loaded resident: their health and, if they were down, how long is left.</summary>
        public void Restore(float health, NpcLifeState state, float bleedOutHoursLeft)
        {
            CurrentHealth = Mathf.Clamp(health, 0f, MaxHealth);
            State = NpcLifeState.Alive;
            if (state == NpcLifeState.Downed)
            {
                _pendingDown = true;
                // Fall at once (next frame), with the time that was left when saved.
                _downedAtHours = ClockHours - (_definition.BleedOutGameHours - bleedOutHoursLeft);
                _restoreDownedAt = _downedAtHours;
            }
            else if (CurrentHealth <= 0f)
            {
                CurrentHealth = 1f;
            }

            UpdateDebug();
        }

        private double? _restoreDownedAt;

        private void GoDown()
        {
            _pendingDown = false;
            if (State != NpcLifeState.Alive)
            {
                return;
            }

            State = NpcLifeState.Downed;
            CurrentHealth = 0f;
            _downedAtHours = _restoreDownedAt ?? ClockHours;
            _restoreDownedAt = null;
            UpdateDebug();
            Debug.Log($"[Npc] {name} is down - {BleedOutHoursLeft:0.0} game hours to save them.", this);
            WentDown?.Invoke(this);
        }

        private void Die()
        {
            State = NpcLifeState.Dead;
            UpdateDebug();
            Debug.Log($"[Npc] {name} died.", this);
            Died?.Invoke(this);
        }

        private void UpdateDebug()
        {
#if UNITY_EDITOR
            _debugState = State;
            _debugHealth = CurrentHealth;
#endif
        }
    }
}
