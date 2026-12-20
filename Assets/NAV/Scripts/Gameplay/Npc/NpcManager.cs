using System;
using System.Collections.Generic;
using UnityEngine;
using NAV.Core.Save;

namespace NAV.Gameplay.Npc
{
    /// <summary>
    /// The world's residents (VILLAGE_PLAN V4): spawns them, keeps the list, saves and restores
    /// them, and decides who is simulated. A scene service like SeasonSystem (Instance).
    /// Level of detail, "Active + Catch-up" (decided 2026-12-06): a resident within ActiveRadius of
    /// the player lives fully (NavMesh, animation, work); further away (beyond ActiveRadius +
    /// Hysteresis) they are switched off entirely - no NavMesh or loaded trees out there anyway -
    /// and when the player comes back they are put straight where their day says they should be
    /// (NpcBrain.SnapToSchedule). Nothing happens to them while away, so they can't be hurt or die
    /// without the player - but their trade goes on: every AwayRoundHours of working time (by the world clock, so
    /// sleeping or a long walk count) the job's WorkAway puts a round's result into the chests.
    /// </summary>
    public class NpcManager : MonoBehaviour
    {
        private const float LodCheckSeconds = 0.25f;

        [SerializeField] private List<NpcDefinition> _definitions = new();
        [Tooltip("Found in the scene when empty (the player's PlayerMotor).")]
        [SerializeField] private Transform _player;
        [Tooltip("Residents closer than this to the player are simulated.")]
        [SerializeField, Min(20f)] private float _activeRadius = 100f;
        [Tooltip("...and switched off only beyond Active Radius + this.")]
        [SerializeField, Min(0f)] private float _hysteresis = 15f;

        [Header("Debug (read only)")]
        [SerializeField] private int _debugResidents;
        [SerializeField] private int _debugActive;

        private readonly List<NpcActor> _residents = new();
        private Transform _root;
        private int _nextId = 1;
        private float _nextLodCheck;
        private NAV.World.TimeOfDay.WorldClock _clock;
        private float _lastClockHours = -1f;

        private const float ClockStep = 0.25f;
        // A bigger jump of the clock is a load, not time the village lived through.
        private const float MaxClockJump = 30f;

        public static NpcManager Instance { get; private set; }

        public IReadOnlyList<NpcActor> Residents => _residents;
        public IReadOnlyList<NpcDefinition> Definitions => _definitions;

        public event Action<NpcActor> ResidentAdded;
        public event Action<NpcActor> ResidentDied;

        private void Awake()
        {
            _root = new GameObject("Residents").transform;
            _root.SetParent(transform, false);
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            if (_player == null)
            {
                var motor = FindAnyObjectByType<NAV.Gameplay.Player.PlayerMotor>();
                _player = motor != null ? motor.transform : null;
            }

            _clock = FindAnyObjectByType<NAV.World.TimeOfDay.WorldClock>();
        }

        public NpcDefinition DefinitionById(string id)
        {
            foreach (NpcDefinition definition in _definitions)
            {
                if (definition != null && string.Equals(definition.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return definition;
                }
            }

            return null;
        }

        /// <summary>A new resident standing here; their camp (where they stay while homeless) is
        /// this spot.</summary>
        public NpcActor Spawn(NpcDefinition definition, Vector3 position, float yaw, int bodyIndex = -1)
        {
            if (bodyIndex < 0 && definition != null)
            {
                bodyIndex = definition.PickBody(UnityEngine.Random.Range(0, int.MaxValue));
            }

            NpcActor actor = Create(definition, _nextId++, position, yaw, Mathf.Max(0, bodyIndex));
            if (actor != null)
            {
                actor.GetComponent<NpcBrain>().CampPosition = position;
                Debug.Log($"[Npc] {definition.Id} #{actor.NpcId} appeared at {position:F1}.", actor);
            }

            return actor;
        }

        /// <summary>A meeting's NPC (V6): the same body, but not a resident - not counted, saved or
        /// LOD-managed here; it lives under the meeting's spot and goes with its chunk.</summary>
        public NpcActor CreateVisitor(NpcDefinition definition, Vector3 position, float yaw, Transform parent, int bodyIndex = 0)
        {
            GameObject prefab = definition != null ? definition.PrefabFor(bodyIndex) : null;
            if (prefab == null)
            {
                Debug.LogError($"[Npc] {(definition != null ? definition.name : "null")} has no prefab.", this);
                return null;
            }

            GameObject body = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), parent);
            body.name = $"{definition.Id} (met)";
            var actor = body.GetComponent<NpcActor>();
            if (actor == null || body.GetComponent<NpcBrain>() == null)
            {
                Debug.LogError($"[Npc] Prefab {definition.Prefab.name} has no NpcActor/NpcBrain.", body);
                Destroy(body);
                return null;
            }

            actor.Initialise(definition, 0, bodyIndex);
            return actor;
        }

        public NpcActor FindById(int npcId)
        {
            foreach (NpcActor actor in _residents)
            {
                if (actor != null && actor.NpcId == npcId)
                {
                    return actor;
                }
            }

            return null;
        }

        /// <summary>The resident nearest to a point (any state), or null.</summary>
        public NpcActor Nearest(Vector3 position)
        {
            NpcActor best = null;
            float bestSqr = float.MaxValue;
            foreach (NpcActor actor in _residents)
            {
                if (actor == null)
                {
                    continue;
                }

                float sqr = (actor.transform.position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = actor;
                }
            }

            return best;
        }

        // ---- Level of detail ----

        private void Update()
        {
            if (Time.time < _nextLodCheck || _player == null)
            {
                return;
            }

            _nextLodCheck = Time.time + LodCheckSeconds;
            float now = _clock != null ? (_clock.Day - 1) * 24f + _clock.Hour : 0f;
            float since = _lastClockHours;
            _lastClockHours = _clock != null ? now : -1f;
            int active = 0;
            foreach (NpcActor actor in _residents)
            {
                if (actor == null)
                {
                    continue;
                }

                Vector3 d = actor.transform.position - _player.position;
                d.y = 0f;
                float distance = d.magnitude;
                GameObject body = actor.gameObject;
                if (body.activeSelf && distance > _activeRadius + _hysteresis)
                {
                    body.SetActive(false);
                }
                else if (!body.activeSelf && distance < _activeRadius)
                {
                    body.SetActive(true);
                    actor.GetComponent<NpcBrain>().SnapToSchedule();
                }

                if (body.activeSelf)
                {
                    active++;
                }
                else if (since >= 0f && now > since && now - since <= MaxClockJump)
                {
                    WorkAway(actor, since, now);
                }
            }

#if UNITY_EDITOR
            _debugResidents = _residents.Count;
            _debugActive = active;
#endif
        }

        private static void WorkAway(NpcActor actor, float from, float to)
        {
            Jobs.NpcTradeDefinition trade = actor.Definition != null ? actor.Definition.Trade : null;
            if (trade == null || !actor.IsAlive || actor.State == NpcLifeState.Downed
                || actor.GetComponent<NpcBrain>().Order == NpcOrder.Rest
                || !actor.TryGetComponent(out Jobs.INpcJob job))
            {
                return;
            }

            var seasons = NAV.World.Seasons.SeasonSystem.Instance;
            bool winter = seasons != null && seasons.IsReady && seasons.CurrentSeason == NAV.World.Seasons.Season.Winter;
            float start = actor.Definition.WorkStartHour(winter);
            float end = actor.Definition.WorkEndHour(winter);
            float worked = actor.AwayWorkHours;
            for (float t = from; t < to; t += ClockStep)
            {
                if (NpcSchedule.IsBetween(Mathf.Repeat(t, 24f), start, end))
                {
                    worked += Mathf.Min(ClockStep, to - t);
                }
            }

            while (worked >= trade.AwayRoundHours)
            {
                worked -= trade.AwayRoundHours;
                job.WorkAway();
            }

            actor.AwayWorkHours = worked;
        }

        // ---- Save ----

        public int NextId => _nextId;

        public List<ResidentSaveData> Save()
        {
            var list = new List<ResidentSaveData>(_residents.Count);
            foreach (NpcActor actor in _residents)
            {
                if (actor == null || actor.State == NpcLifeState.Dead)
                {
                    continue;
                }

                var brain = actor.GetComponent<NpcBrain>();
                list.Add(new ResidentSaveData
                {
                    NpcId = actor.NpcId,
                    DefinitionId = actor.Definition.Id,
                    BodyIndex = actor.BodyIndex,
                    Position = actor.transform.position,
                    Yaw = actor.transform.eulerAngles.y,
                    Health = actor.CurrentHealth,
                    LifeState = (int)actor.State,
                    BleedOutHoursLeft = actor.BleedOutHoursLeft,
                    HasHome = brain.HomePosition.HasValue,
                    HomePosition = brain.HomePosition ?? Vector3.zero,
                    HasWork = brain.WorkPosition.HasValue,
                    WorkPosition = brain.WorkPosition ?? Vector3.zero,
                    CampPosition = brain.CampPosition,
                    AwayWorkHours = actor.AwayWorkHours,
                    Resting = brain.Order == NpcOrder.Rest,
                });
            }

            return list;
        }

        /// <summary>After the buildings (beds) - null = none (a new world).</summary>
        public void Restore(List<ResidentSaveData> saved, int nextId)
        {
            foreach (NpcActor actor in _residents)
            {
                if (actor != null)
                {
                    actor.gameObject.SetActive(false);
                    Destroy(actor.gameObject);
                }
            }

            _residents.Clear();
            _lastClockHours = -1f;
            _nextId = Mathf.Max(1, nextId);
            if (saved == null)
            {
                return;
            }

            foreach (ResidentSaveData data in saved)
            {
                NpcDefinition definition = DefinitionById(data.DefinitionId);
                if (definition == null)
                {
                    Debug.LogWarning($"[Npc] Saved resident #{data.NpcId} has unknown definition '{data.DefinitionId}' - skipped.", this);
                    continue;
                }

                NpcActor actor = Create(definition, data.NpcId, data.Position, data.Yaw, data.BodyIndex);
                if (actor == null)
                {
                    continue;
                }

                var brain = actor.GetComponent<NpcBrain>();
                brain.HomePosition = data.HasHome ? data.HomePosition : (Vector3?)null;
                brain.WorkPosition = data.HasWork ? data.WorkPosition : (Vector3?)null;
                brain.CampPosition = data.CampPosition;
                actor.AwayWorkHours = data.AwayWorkHours;
                if (data.Resting)
                {
                    brain.SetOrder(NpcOrder.Rest);
                }

                actor.Restore(data.Health, (NpcLifeState)data.LifeState, data.BleedOutHoursLeft);
                _nextId = Mathf.Max(_nextId, data.NpcId + 1);
            }

            // Who is near the player is decided on the next LOD check (the player may not be placed yet).
            _nextLodCheck = 0f;
        }

        // ---- Internals ----

        private NpcActor Create(NpcDefinition definition, int npcId, Vector3 position, float yaw, int bodyIndex)
        {
            GameObject prefab = definition != null ? definition.PrefabFor(bodyIndex) : null;
            if (prefab == null)
            {
                Debug.LogError($"[Npc] {(definition != null ? definition.name : "null")} has no prefab.", this);
                return null;
            }

            GameObject body = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), _root);
            body.name = $"{definition.Id} #{npcId}";
            var actor = body.GetComponent<NpcActor>();
            if (actor == null || body.GetComponent<NpcBrain>() == null)
            {
                Debug.LogError($"[Npc] Prefab {definition.Prefab.name} has no NpcActor/NpcBrain.", body);
                Destroy(body);
                return null;
            }

            actor.Initialise(definition, npcId, bodyIndex);
            AddJob(actor, definition);
            actor.Died += HandleDied;
            _residents.Add(actor);
            ResidentAdded?.Invoke(actor);
            return actor;
        }

        /// <summary>A resident with a trade gets its job (VILLAGE_PLAN V8); the brain runs it in working hours.</summary>
        private static void AddJob(NpcActor actor, NpcDefinition definition)
        {
            Jobs.NpcTradeDefinition trade = definition.Trade;
            if (trade == null)
            {
                return;
            }

            switch (trade.Kind)
            {
                case Jobs.NpcTradeKind.Woodcutter:
                    actor.gameObject.AddComponent<Jobs.WoodcutterJob>().Configure(trade);
                    break;
                case Jobs.NpcTradeKind.Hunter:
                    actor.gameObject.AddComponent<Jobs.HunterJob>().Configure(trade);
                    break;
                case Jobs.NpcTradeKind.Herbalist:
                    actor.gameObject.AddComponent<Jobs.HerbalistJob>().Configure(trade);
                    break;
                case Jobs.NpcTradeKind.Carpenter:
                    actor.gameObject.AddComponent<Jobs.CarpenterJob>().Configure(trade);
                    break;
            }
        }

        private void HandleDied(NpcActor actor)
        {
            // The body stays where it fell (a ragdoll) until the world is reloaded; the resident is
            // gone from the village. Replacement and the gravestone come with VILLAGE_PLAN 13.
            ResidentDied?.Invoke(actor);
        }
    }
}
