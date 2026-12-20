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

    /// <summary>What the player told a resident to do (their menu, VILLAGE_PLAN V9).</summary>
    public enum NpcOrder
    {
        None,
        /// <summary>Walk with the player.</summary>
        Follow,
        /// <summary>Stand where told.</summary>
        Stay,
        /// <summary>No work until told otherwise - the day goes on as free time. Saved.</summary>
        Rest,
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
        private Jobs.INpcJob _job;
        private bool _jobRunning;

        public NpcBrainState State { get; private set; }

        /// <summary>Their trade's job (VILLAGE_PLAN V8), if any - it runs their working hours.</summary>
        public Jobs.INpcJob Job => _job ??= GetComponent<Jobs.INpcJob>();

        /// <summary>A job sets what the body shows: Working (the work loop), Walking or Idle.</summary>
        public void SetJobState(NpcBrainState state)
        {
            if (_jobRunning && (state == NpcBrainState.Working || state == NpcBrainState.Walking || state == NpcBrainState.Idle))
            {
                SetState(state);
            }
        }

        // A meeting's NPC (V6): not a resident yet - no day, no fleeing; stays at the spot (facing the
        // player near by) until sent away to the village (LeaveTowards), then walks off.
        private bool _wild;
        private Vector3 _wildSpot;
        private Vector3? _leaveTo;
        private Transform _watch;

        /// <summary>A meeting's NPC, not a resident (VILLAGE_PLAN V6).</summary>
        public bool IsWild => _wild;

        // Pinned under a trunk (the woodcutter's meeting): lying on the ground, not moving.
        private bool _pinned;

        /// <summary>A meeting's NPC lies pinned (true) or gets up (false).</summary>
        public void SetPinned(bool pinned)
        {
            _pinned = pinned;
            if (pinned)
            {
                _legs.Stop();
                SetState(NpcBrainState.Idle);
            }

            _nextThink = 0f;
        }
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
        public bool IsLying => State == NpcBrainState.Sleeping || _pinned;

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

            StopJob();
            _legs.Stop();
            _talkTo = speaker;
            _talkUntil = Time.time + TalkSeconds;
            SetState(NpcBrainState.Talking);
            Say(PickTalkLine());
        }

        /// <summary>Says a line over the head (an English key) - for the meeting spot and the like.</summary>
        public void Shout(string line) => Say(line);

        private const float AskShoutSeconds = 15f;
        private float _askUntil;
        private float _nextAskShout;
        private string _askLine;

        /// <summary>Standing without materials and asking for them (developer, 2026-12-19): gestures (NpcAnimator)
        /// and says the line now and then. Call again before holdSeconds pass to keep asking.</summary>
        public void Ask(string line, float holdSeconds = 1f)
        {
            _askUntil = Time.time + holdSeconds;
            if (line != _askLine || Time.time >= _nextAskShout)
            {
                _askLine = line;
                _nextAskShout = Time.time + AskShoutSeconds;
                Say(line);
            }
        }

        public bool IsAsking => Time.time < _askUntil && State != NpcBrainState.Fleeing && State != NpcBrainState.Down
            && State != NpcBrainState.Sleeping && !IsLying;

        public void StopAsking() => _askUntil = 0f;

        private const float FollowDistance = 3f;
        private const float FollowRunDistance = 8f;
        private Transform _leader;
        private Vector3 _staySpot;

        public NpcOrder Order { get; private set; }

        /// <summary>An order from the resident's menu; leader = whom to walk with (Follow). None = back to the day.
        /// A beast still sends them running; Follow and Stay end when the player leaves them far behind.</summary>
        public void SetOrder(NpcOrder order, Transform leader = null)
        {
            if (order == NpcOrder.Follow && leader == null)
            {
                return;
            }

            Order = order;
            _leader = leader;
            _staySpot = transform.position;
            StopJob();
            StopAsking();
            StandUp();
            _legs.Stop();
            _hasActivity = false; // the day is looked at again
            if (State != NpcBrainState.Talking)
            {
                SetState(NpcBrainState.Idle);
            }

            _nextThink = 0f;
        }

        private void FollowOrStay()
        {
            StopJob();
            StandUp();
            if (Order == NpcOrder.Stay)
            {
                if (!_legs.IsAt(_staySpot, ArriveTolerance) && !_legs.IsMoving && _legs.MoveTo(_staySpot, false))
                {
                    SetState(NpcBrainState.Walking);
                }
                else if (!_legs.IsMoving)
                {
                    SetState(NpcBrainState.Idle);
                }

                return;
            }

            if (_leader == null)
            {
                SetOrder(NpcOrder.None);
                return;
            }

            Vector3 to = _leader.position - transform.position;
            if (to.sqrMagnitude > FollowDistance * FollowDistance)
            {
                Vector3 beside = _leader.position - to.normalized * (FollowDistance * 0.6f);
                if (_legs.MoveTo(beside, to.sqrMagnitude > FollowRunDistance * FollowRunDistance))
                {
                    SetState(NpcBrainState.Walking);
                }
            }
            else
            {
                _legs.Stop();
                _legs.FaceTowards(_leader.position, 360f);
                SetState(NpcBrainState.Idle);
            }
        }

        /// <summary>Makes this a meeting's NPC waiting at the spot (V6). Watch = whom to face when near (the player).</summary>
        public void BeginWild(Vector3 spot, Transform watch)
        {
            _wild = true;
            _wildSpot = spot;
            _watch = watch;
            _leaveTo = null;
            SetState(NpcBrainState.Idle);
            _nextThink = 0f;
        }

        /// <summary>Invited: the meeting's NPC walks off toward the village (they appear at its gates later).</summary>
        public void LeaveTowards(Vector3 target)
        {
            _leaveTo = target;
            _nextThink = 0f;
        }

        /// <summary>A conversation (the dialogue window) holds the resident: they stop, face the
        /// speaker and stay in Talking until <see cref="EndConversation"/>. False when they can't talk now
        /// (down, fleeing, asleep - asleep they mumble instead).</summary>
        public bool BeginConversation(Transform speaker)
        {
            if (!_actor.IsAlive || State == NpcBrainState.Fleeing)
            {
                return false;
            }

            if (State == NpcBrainState.Sleeping)
            {
                Say("Mm... let me sleep.");
                return false;
            }

            StopJob();
            _legs.Stop();
            _talkTo = speaker;
            _talkUntil = float.PositiveInfinity;
            SetState(NpcBrainState.Talking);
            return true;
        }

        /// <summary>The conversation is over: back to the day's routine.</summary>
        public void EndConversation()
        {
            if (State != NpcBrainState.Talking)
            {
                return;
            }

            _talkUntil = 0f;
        }

        /// <summary>Puts the resident where the schedule wants them now, at once (back from afar,
        /// a load). No walking, no lines.</summary>
        public void SnapToSchedule()
        {
            if (!_actor.IsAlive)
            {
                return;
            }

            if (Order == NpcOrder.Follow || Order == NpcOrder.Stay)
            {
                Order = NpcOrder.None; // left behind - they went about their day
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

        private void ThinkWild()
        {
            if (_pinned)
            {
                return;
            }

            if (_leaveTo.HasValue)
            {
                // Walk a good way toward the village; NavMesh only reaches so far - the rest is the trip's timer.
                Vector3 away = transform.position + (_leaveTo.Value - transform.position).normalized * 60f;
                away.y = transform.position.y;
                if (!_legs.IsMoving && _legs.MoveTo(away, false))
                {
                    SetState(NpcBrainState.Walking);
                }

                return;
            }

            if (!_legs.IsAt(_wildSpot, CloseEnough) && !_legs.IsMoving)
            {
                if (_legs.MoveTo(_wildSpot, false))
                {
                    SetState(NpcBrainState.Walking);
                }

                return;
            }

            if (_legs.IsMoving)
            {
                return;
            }

            _legs.Stop();
            SetState(NpcBrainState.Idle);
            if (_watch != null && (_watch.position - transform.position).sqrMagnitude < 15f * 15f)
            {
                _legs.FaceTowards(_watch.position, 360f);
            }
        }

        private void Think()
        {
            if (_wild)
            {
                ThinkWild();
                return;
            }

            Creature threat = NearestThreat();
            if (threat != null)
            {
                StopJob();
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

            if (Order == NpcOrder.Follow || Order == NpcOrder.Stay)
            {
                FollowOrStay();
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

                StopJob();
                StandUp();
                SetState(NpcBrainState.Idle);
            }

            // Working hours with a job of their own (the carpenter's building site comes first - WorkPosition).
            if (WorkPosition.HasValue)
            {
                StopJob();
            }

            if (Activity == NpcActivity.Work && !WorkPosition.HasValue && Job != null)
            {
                _jobRunning = true;
                Job.Think();
                return;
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
            // The carpenter builds and works at the bench in any weather (developer, 2026-12-19).
            bool outInRain = WorkPosition.HasValue || Job is NAV.Gameplay.Npc.Jobs.CarpenterJob;
            NpcActivity activity = NpcSchedule.ActivityAt(_actor.Definition, hour, winter, raining && !outInRain, WorkPosition.HasValue || Job != null);
            return Order == NpcOrder.Rest && activity == NpcActivity.Work ? NpcActivity.Free : activity;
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

            if (activity == NpcActivity.Work && Job != null)
            {
                return Job.Anchor;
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
                Say(_wild ? "Help! Somebody, help!" : "Ow! What was that for?");
            }
        }

        private void HandleWentDown(NpcActor actor)
        {
            StopJob();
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

        private void StopJob()
        {
            if (_jobRunning)
            {
                _jobRunning = false;
                Job?.Stop();
            }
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
