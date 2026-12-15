using System;
using UnityEngine;
using NAV.Gameplay.AI;
using NAV.Gameplay.Building;
using NAV.World.Seasons;
using NAV.World.TimeOfDay;
using NAV.World.Weather;

namespace NAV.Gameplay.Npc
{
    /// <summary>What the brain is doing right now.</summary>
    public enum NpcBrainState
    {
        Idle,
        Walking,
        Working,
        AtHome,
        Sleeping,
        Fleeing,
        Talking,
        Down,
    }

    /// <summary>
    /// A resident's day (VILLAGE_PLAN V4): what the clock, the season and the weather say they
    /// should do (NpcSchedule) - work at their work spot, be at home, sleep in their bed - and
    /// walking there; a hostile creature nearby sends them running home ("Fleeing"); E makes them
    /// stop and talk a moment. The real jobs (felling, hunting, building) replace "Working" later
    /// (V8); now it is a work loop on the spot. Home = their bed's house (a Bed near HomePosition);
    /// without one they are homeless and stay, and sleep on the ground, by the chief's house (or
    /// where they were met). SnapToSchedule puts them straight where they should be - used when the
    /// player comes back from afar (NpcManager: residents aren't simulated far away, "Catch-up").
    /// </summary>
    [RequireComponent(typeof(NpcActor), typeof(NpcLocomotion))]
    public class NpcBrain : MonoBehaviour
    {
        private const float ThinkSeconds = 0.5f;
        private const float ArriveTolerance = 1.2f;
        private const float CloseEnough = 3f;
        private const float CalmDownSeconds = 6f;
        private const float TalkSeconds = 5f;
        private const float BedSearchRadius = 2f;
        private const float FleeDistance = 18f;

        [Header("Debug (read only)")]
        [SerializeField] private NpcBrainState _debugState;
        [SerializeField] private NpcActivity _debugActivity;

        private NpcActor _actor;
        private NpcLocomotion _legs;
        private WorldClock _clock;
        private WeatherSystem _weather;
        private float _nextThink;
        private float _calmUntil;
        private float _talkUntil;
        private Transform _talkTo;
        private bool _hasActivity;

        public NpcBrainState State { get; private set; }
        public NpcActivity Activity { get; private set; }

        /// <summary>Where their home is (their bed stands here) - set when they move in.</summary>
        public Vector3? HomePosition { get; set; }

        /// <summary>Their work spot (the job's place later), null = none yet.</summary>
        public Vector3? WorkPosition { get; set; }

        /// <summary>Where a homeless resident stays (set at spawn: where they were met / invited to).</summary>
        public Vector3 CampPosition { get; set; }

        /// <summary>The bed they sleep in, if their home has one.</summary>
        public Bed HomeBed => HomePosition.HasValue ? Bed.FindNear(HomePosition.Value, BedSearchRadius) : null;

        public bool IsHomeless => HomeBed == null;

        /// <summary>Lying down (in bed, or on the ground when homeless) - NpcAnimator lays the body flat.</summary>
        public bool IsLying => State == NpcBrainState.Sleeping;

        /// <summary>The bed they lie in now (null on the ground).</summary>
        public Bed LyingInBed { get; private set; }

        /// <summary>A line to show over the head (English key - the bubble translates it).</summary>
        public event Action<NpcBrain, string> Said;

        private void Awake()
        {
            _actor = GetComponent<NpcActor>();
            _legs = GetComponent<NpcLocomotion>();
            _clock = FindAnyObjectByType<WorldClock>();
            _weather = FindAnyObjectByType<WeatherSystem>();
        }

        private void OnEnable()
        {
            _actor.WentDown += HandleWentDown;
            _actor.Recovered += HandleRecovered;
            _actor.Hurt += HandleHurt;
            _nextThink = 0f;
        }

        private void OnDisable()
        {
            _actor.WentDown -= HandleWentDown;
            _actor.Recovered -= HandleRecovered;
            _actor.Hurt -= HandleHurt;
        }

        // ---- Requests from outside ----

        /// <summary>E on the resident: stop, turn to them, say something.</summary>
        public void TalkTo(Transform speaker)
        {
            if (!_actor.IsAlive || State == NpcBrainState.Fleeing)
            {
                return;
            }

            if (State == NpcBrainState.Sleeping)
            {
                Say("Mm... let me sleep.");
                return;
            }

            _legs.Stop();
            _talkTo = speaker;
            _talkUntil = Time.time + TalkSeconds;
            SetState(NpcBrainState.Talking);
            Say(PickTalkLine());
        }

        /// <summary>Puts the resident where the schedule wants them now, at once (back from afar,
        /// a load). No walking, no lines.</summary>
        public void SnapToSchedule()
        {
            if (!_actor.IsAlive)
            {
                return;
            }

            StandUp();
            Activity = CurrentActivity();
            _hasActivity = true;
            Vector3 target = TargetFor(Activity, out Quaternion facing);
            _legs.SetAgentActive(true);
            _legs.Warp(target, facing);
            Arrive();
        }

        // ---- Thinking ----

        private void Update()
        {
            if (!_actor.IsAlive)
            {
                return;
            }

            if (State == NpcBrainState.Talking)
            {
                if (_talkTo != null)
                {
                    _legs.FaceTowards(_talkTo.position, 360f);
                }

                if (Time.time < _talkUntil)
                {
                    return;
                }

                _talkTo = null;
                SetState(NpcBrainState.Idle);
                _nextThink = 0f;
            }

            if (Time.time < _nextThink)
            {
                return;
            }

            _nextThink = Time.time + ThinkSeconds;
            Think();
        }

        private void Think()
        {
            Creature threat = NearestThreat();
            if (threat != null)
            {
                _calmUntil = Time.time + CalmDownSeconds;
                if (State != NpcBrainState.Fleeing)
                {
                    StandUp();
                    SetState(NpcBrainState.Fleeing);
                    Say("A beast! Run!");
                }

                Flee(threat.transform.position);
                return;
            }

            if (State == NpcBrainState.Fleeing && Time.time < _calmUntil)
            {
                return;
            }

            NpcActivity activity = CurrentActivity();
            if (!_hasActivity || activity != Activity)
            {
                bool first = !_hasActivity;
                Activity = activity;
                _hasActivity = true;
                if (!first)
                {
                    Say(activity == NpcActivity.Work ? "Time to work." : activity == NpcActivity.Sleep ? "Time to sleep." : "Home, then.");
                }

                StandUp();
                SetState(NpcBrainState.Idle);
            }

            Vector3 target = TargetFor(Activity, out Quaternion _);
            if (State == NpcBrainState.Working || State == NpcBrainState.AtHome || State == NpcBrainState.Sleeping)
            {
                return; // already there
            }

            if (_legs.IsAt(target, ArriveTolerance))
            {
                Arrive();
            }
            else if (State == NpcBrainState.Walking && !_legs.IsMoving && _legs.IsAt(target, CloseEnough))
            {
                // As near as the NavMesh lets them (the spot is off the mesh, by a wall) - there.
                Arrive();
            }
            else if (State != NpcBrainState.Walking || !_legs.IsMoving)
            {
                if (_legs.MoveTo(target, false))
                {
                    SetState(NpcBrainState.Walking);
                }
            }
        }

        private void Arrive()
        {
            _legs.Stop();
            switch (Activity)
            {
                case NpcActivity.Work:
                    SetState(NpcBrainState.Working);
                    break;
                case NpcActivity.Sleep:
                    LieDown();
                    break;
                default:
                    SetState(NpcBrainState.AtHome);
                    break;
            }
        }

        private NpcActivity CurrentActivity()
        {
            float hour = _clock != null ? _clock.Hour : 12f;
            SeasonSystem seasons = SeasonSystem.Instance;
            bool winter = seasons != null && seasons.IsReady && seasons.CurrentSeason == Season.Winter;
            bool raining = _weather != null && _weather.Current != null && _weather.Current.RainRate > 0f;
            return NpcSchedule.ActivityAt(_actor.Definition, hour, winter, raining, WorkPosition.HasValue);
        }

        /// <summary>Where an activity happens: the work spot; the bed (or the camp) for sleep; a
        /// free spot beside the bed (or the camp) for free time.</summary>
        private Vector3 TargetFor(NpcActivity activity, out Quaternion facing)
        {
            facing = transform.rotation;
            if (activity == NpcActivity.Work && WorkPosition.HasValue)
            {
                return WorkPosition.Value;
            }

            Bed bed = HomeBed;
            if (bed != null)
            {
                bed.GetWakePose(out Vector3 beside, out facing);
                return beside;
            }

            return CampPosition;
        }

        // ---- Sleep ----

        private void LieDown()
        {
            Bed bed = HomeBed;
            LyingInBed = bed;
            _legs.SetAgentActive(false);
            if (bed != null)
            {
                transform.SetPositionAndRotation(bed.transform.position, bed.transform.rotation);
            }

            SetState(NpcBrainState.Sleeping);
        }

        private void StandUp()
        {
            if (State != NpcBrainState.Sleeping)
            {
                return;
            }

            if (LyingInBed != null)
            {
                LyingInBed.GetWakePose(out Vector3 beside, out Quaternion facing);
                transform.SetPositionAndRotation(beside, facing);
            }

            LyingInBed = null;
            _legs.SetAgentActive(true);
            SetState(NpcBrainState.Idle);
        }

        // ---- Fear ----

        private Creature NearestThreat()
        {
            float radius = _actor.Definition.FleeRadius;
            float best = radius * radius;
            Creature nearest = null;
            foreach (Creature creature in Creature.All)
            {
                if (creature == null || !creature.IsAlive || creature.Definition == null || !creature.Definition.IsHostile || creature.IsPeaceful)
                {
                    continue;
                }

                float sqr = (creature.transform.position - transform.position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    nearest = creature;
                }
            }

            return nearest;
        }

        private void Flee(Vector3 from)
        {
            // Home if home is not past the beast, else straight away from it.
            Vector3 home = TargetFor(NpcActivity.Free, out Quaternion _);
            Vector3 away = transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
            Vector3 toHome = home - transform.position;
            toHome.y = 0f;
            bool homeIsAway = toHome.sqrMagnitude > 4f && Vector3.Dot(toHome.normalized, away) > -0.2f;
            Vector3 target = homeIsAway ? home : transform.position + away * FleeDistance;
            if (!_legs.MoveTo(target, true))
            {
                _legs.MoveTo(transform.position + away * FleeDistance * 0.5f, true);
            }
        }

        // ---- Life ----

        private void HandleHurt(NpcActor actor, float amount)
        {
            if (actor.IsAlive && actor.CurrentHealth > 0f)
            {
                Say("Ow! What was that for?");
            }
        }

        private void HandleWentDown(NpcActor actor)
        {
            LyingInBed = null;
            _legs.SetAgentActive(false);
            SetState(NpcBrainState.Down);
        }

        private void HandleRecovered(NpcActor actor)
        {
            _legs.SetAgentActive(true);
            SetState(NpcBrainState.Idle);
            _hasActivity = false;
            _nextThink = Time.time + 1f;
            Say("Thank you... I live.");
        }

        private string PickTalkLine()
        {
            if (IsHomeless)
            {
                return "A roof of my own would be good... and a bed.";
            }

            string[] lines =
            {
                "Good day to you.",
                "It's good in our village.",
                "Much work, few hands.",
                "Mind the wolves past the fence.",
            };
            return lines[UnityEngine.Random.Range(0, lines.Length)];
        }

        private void Say(string line)
        {
            Said?.Invoke(this, line);
        }

        private void SetState(NpcBrainState state)
        {
            State = state;
#if UNITY_EDITOR
            _debugState = state;
            _debugActivity = Activity;
#endif
        }
    }
}
