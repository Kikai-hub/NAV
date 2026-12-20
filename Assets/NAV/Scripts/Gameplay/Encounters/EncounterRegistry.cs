using System;
using System.Collections.Generic;
using NAV.Core;
using NAV.Core.Localization;
using NAV.Core.Save;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Settlements;
using NAV.Story;
using NAV.World.TimeOfDay;
using UnityEngine;

namespace NAV.Gameplay.Encounters
{
    /// <summary>
    /// What became of each meeting in this world (VILLAGE_PLAN V6) - the spots themselves are
    /// stateless prefabs that ask here when they load (12.6). A meeting is keyed by its point of
    /// interest ("HerbalistCamp:1"): Waiting -> Rescued (the trouble is over) -> Invited (on the way;
    /// arrives at the village gate after the trip's game time - no walking across the world, VILLAGE
    /// _PLAN 2.5) -> Joined (a resident now, NpcManager). The village's resident limit counts those on
    /// the way. World-level (not per character): the village and its people are the world's.
    /// Saved in SaveGameData.Encounters.
    /// </summary>
    public class EncounterRegistry : MonoBehaviour
    {
        private const float CheckSeconds = 1f;
        // 1 game hour = 1 real minute; a walker covers WalkSpeed m/s.
        private const float MinTripHours = 0.2f;
        private const float MaxTripHours = 4f;
        private const float GateInset = 3f;

        [Tooltip("Optional - found in the scene when empty.")]
        [SerializeField] private WorldClock _clock;

        private readonly Dictionary<string, EncounterSaveData> _records = new(StringComparer.Ordinal);
        private float _nextCheck;
        private bool _pinsDirty = true;
        private const string PinPrefix = "encounter:";
        private const string VillagePin = "village";
        private static readonly Color MeetingPinColor = new(0.95f, 0.75f, 0.3f);
        private static readonly Color VillagePinColor = new(0.55f, 0.9f, 0.45f);

        public static EncounterRegistry Instance { get; private set; }

        /// <summary>A meeting moved on (key, its new stage) - the spot reacts (the NPC walks off).</summary>
        public event Action<string, EncounterStage> StageChanged;

        /// <summary>A line for the HUD, already translated.</summary>
        public event Action<string> Message;

        public IEnumerable<EncounterSaveData> Records => _records.Values;

        private void Awake()
        {
            if (_clock == null)
            {
                _clock = FindAnyObjectByType<WorldClock>();
            }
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

        private double NowHours => _clock != null ? _clock.Day * 24.0 + _clock.Hour : Time.time / 60.0;

        public EncounterStage StageOf(string key) =>
            key != null && _records.TryGetValue(key, out EncounterSaveData record) ? (EncounterStage)record.Stage : EncounterStage.Waiting;

        /// <summary>The body saved for this spot (once rescued).</summary>
        public bool TryGetBody(string key, out int bodyIndex)
        {
            bodyIndex = 0;
            if (key != null && _records.TryGetValue(key, out EncounterSaveData record))
            {
                bodyIndex = record.BodyIndex;
                return true;
            }

            return false;
        }

        /// <summary>The furthest any meeting with this NPC (definition id) has got.</summary>
        public EncounterStage StageOfNpc(string npcId)
        {
            EncounterStage best = EncounterStage.Waiting;
            foreach (EncounterSaveData record in _records.Values)
            {
                if (string.Equals(record.NpcId, npcId, StringComparison.Ordinal) && record.Stage > (int)best)
                {
                    best = (EncounterStage)record.Stage;
                }
            }

            return best;
        }

        /// <summary>Another spot already has this NPC saved, invited or living in the village - this one stays empty.</summary>
        public bool TakenElsewhere(string npcId, string key)
        {
            foreach (EncounterSaveData record in _records.Values)
            {
                if (record.Key != key && string.Equals(record.NpcId, npcId, StringComparison.Ordinal) && record.Stage >= (int)EncounterStage.Rescued)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>People on the way to the village - they count toward its limit.</summary>
        public int OnTheWay
        {
            get
            {
                int count = 0;
                foreach (EncounterSaveData record in _records.Values)
                {
                    if (record.Stage == (int)EncounterStage.Invited)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>The village exists and has room for one more (residents alive + on the way).</summary>
        public bool VillageHasRoom
        {
            get
            {
                Settlement village = Settlement.Instance;
                if (village == null || !village.IsFounded)
                {
                    return false;
                }

                int living = 0;
                NpcManager npcs = NpcManager.Instance;
                if (npcs != null)
                {
                    foreach (NpcActor resident in npcs.Residents)
                    {
                        if (resident != null && resident.State != NpcLifeState.Dead)
                        {
                            living++;
                        }
                    }
                }

                return living + OnTheWay < village.MaxResidents;
            }
        }

        /// <summary>The player came to this spot (within its wake distance): it is on the map from now on.</summary>
        public void MarkFound(string key, string npcId, Vector3 position, int bodyIndex)
        {
            if (key == null || _records.ContainsKey(key))
            {
                return;
            }

            _records[key] = new EncounterSaveData { Key = key, NpcId = npcId, Stage = (int)EncounterStage.Waiting, Position = position, BodyIndex = bodyIndex };
            _pinsDirty = true;
        }

        /// <summary>The trouble at this spot is over.</summary>
        public void MarkRescued(string key, string npcId, Vector3 position, int bodyIndex = 0)
        {
            if (StageOf(key) >= EncounterStage.Rescued)
            {
                return;
            }

            _records[key] = new EncounterSaveData { Key = key, NpcId = npcId, Stage = (int)EncounterStage.Rescued, Position = position, BodyIndex = bodyIndex };
            _pinsDirty = true;
            Debug.Log($"[Encounters] {key} ({npcId}) rescued.", this);
            StageChanged?.Invoke(key, EncounterStage.Rescued);
        }

        /// <summary>Invites the rescued NPC (definition id) to the village. False when there is none
        /// waiting, no village or no room (the dialogue checks first; this guards the console).</summary>
        public bool Invite(string npcId)
        {
            EncounterSaveData record = null;
            foreach (EncounterSaveData candidate in _records.Values)
            {
                if (string.Equals(candidate.NpcId, npcId, StringComparison.Ordinal) && candidate.Stage == (int)EncounterStage.Rescued)
                {
                    record = candidate;
                    break;
                }
            }

            Settlement village = Settlement.Instance;
            if (record == null || village == null || !village.IsFounded || !VillageHasRoom)
            {
                Debug.LogWarning($"[Encounters] Can't invite '{npcId}' (rescued: {record != null}, village: {village != null && village.IsFounded}, room: {VillageHasRoom}).", this);
                return false;
            }

            NpcDefinition definition = NpcManager.Instance != null ? NpcManager.Instance.DefinitionById(npcId) : null;
            float speed = definition != null ? definition.WalkSpeed : 1.6f;
            float distance = Vector3.Distance(Flat(record.Position), Flat(village.Centre));
            float hours = Mathf.Clamp(distance / speed / 60f, MinTripHours, MaxTripHours);
            record.Stage = (int)EncounterStage.Invited;
            record.ArrivalHours = NowHours + hours;
            _pinsDirty = true;
            Debug.Log($"[Encounters] {record.Key} ({npcId}) invited - arrives in {hours:0.0} game h ({distance:0} m).", this);
            StageChanged?.Invoke(record.Key, EncounterStage.Invited);
            return true;
        }

        /// <summary>Everyone on the way arrives now (console).</summary>
        public int ArriveAll()
        {
            int count = 0;
            foreach (EncounterSaveData record in _records.Values)
            {
                if (record.Stage == (int)EncounterStage.Invited)
                {
                    record.ArrivalHours = 0;
                    count++;
                }
            }

            _nextCheck = 0f;
            return count;
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + CheckSeconds;
            Settlement village = Settlement.Instance;
            NpcManager npcs = NpcManager.Instance;
            UpdatePins(village, npcs);
            if (village == null || !village.IsFounded || npcs == null)
            {
                return; // they wait on the road until there is a village again
            }

            double now = NowHours;
            foreach (EncounterSaveData record in _records.Values)
            {
                if (record.Stage == (int)EncounterStage.Invited && now >= record.ArrivalHours)
                {
                    Arrive(record, village, npcs);
                    break; // the dictionary may change (one per check is plenty)
                }
            }
        }

        private void Arrive(EncounterSaveData record, Settlement village, NpcManager npcs)
        {
            NpcDefinition definition = npcs.DefinitionById(record.NpcId);
            if (definition == null)
            {
                Debug.LogError($"[Encounters] {record.Key}: no NPC definition '{record.NpcId}' in the NpcManager - can't arrive.", this);
                record.Stage = (int)EncounterStage.Joined;
                return;
            }

            Quaternion gate = Quaternion.Euler(0f, village.GateYaw, 0f);
            Vector3 position = village.Centre + gate * Vector3.forward * Mathf.Max(1f, village.Radius - GateInset);
            if (Physics.Raycast(position + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 150f, ~0, QueryTriggerInteraction.Ignore))
            {
                position = hit.point;
            }

            float yaw = village.GateYaw + 180f; // facing into the village
            NpcActor resident = npcs.Spawn(definition, position, yaw, record.BodyIndex);
            record.Stage = (int)EncounterStage.Joined;
            _pinsDirty = true;
            Debug.Log($"[Encounters] {record.Key} ({record.NpcId}) arrived at the gate {position:F1}.", this);
            StageChanged?.Invoke(record.Key, EncounterStage.Joined);
            // Russian says "пришёл" / "пришла" - a woman's line has its own key.
            bool female = definition.Body(record.BodyIndex)?.Female ?? false;
            string who = resident != null ? resident.DisplayName : definition.DisplayName;
            Message?.Invoke(female ? Loc.F("{0} has arrived in the village.", who) : Loc.F("{0} has come to the village.", who));
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        // ---- map ----

        private bool _villagePinned;

        /// <summary>The village (while founded) and every meeting found and not yet in the village, on the map.</summary>
        private void UpdatePins(Settlement village, NpcManager npcs)
        {
            bool founded = village != null && village.IsFounded;
            if (founded)
            {
                MapPins.Set(VillagePin, village.Centre, Loc.T("Village"), VillagePinColor, village.Radius);
            }
            else if (_villagePinned)
            {
                MapPins.Remove(VillagePin);
            }

            _villagePinned = founded;
            if (!_pinsDirty)
            {
                return;
            }

            _pinsDirty = false;
            MapPins.RemoveAll(PinPrefix);
            foreach (EncounterSaveData record in _records.Values)
            {
                if (record.Stage >= (int)EncounterStage.Invited)
                {
                    continue; // they live (or are on their way) in the village now
                }

                NpcDefinition definition = npcs != null ? npcs.DefinitionById(record.NpcId) : null;
                string name = definition != null ? definition.DisplayNameFor(record.BodyIndex) : record.NpcId;
                MapPins.Set(PinPrefix + record.Key, record.Position, name, MeetingPinColor);
            }
        }

        // ---- save ----

        public List<EncounterSaveData> Save() => new(_records.Values);

        /// <summary>A loaded world's meetings (null = a new world, nobody met).</summary>
        public void Restore(IEnumerable<EncounterSaveData> saved)
        {
            _records.Clear();
            _pinsDirty = true;
            if (saved == null)
            {
                return;
            }

            foreach (EncounterSaveData record in saved)
            {
                if (record != null && !string.IsNullOrEmpty(record.Key))
                {
                    _records[record.Key] = record;
                }
            }
        }

        /// <summary>Forgets every meeting (console).</summary>
        public void ResetAll()
        {
            _records.Clear();
            _pinsDirty = true;
        }
    }
}
