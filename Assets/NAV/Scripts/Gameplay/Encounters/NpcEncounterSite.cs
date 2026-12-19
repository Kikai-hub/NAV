using System.Collections.Generic;
using NAV.Gameplay.AI;
using NAV.Gameplay.Items;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Story;
using NAV.World.Generation;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Gameplay.Encounters
{
    /// <summary>
    /// The spot of a meeting (VILLAGE_PLAN V6) on its point-of-interest prefab - stateless: it asks
    /// EncounterRegistry what happened here and sets the scene up to match (12.6).
    /// <list type="bullet">
    /// <item>Waiting: when the player comes within Wake Distance the meeting is "found" (map) and set up
    /// by its trouble - Beasts: the NPC hurt (health floor - the beasts can't kill them) with the beasts
    /// around, all dead -> Rescued; Pinned Under Log: the NPC lying under a choppable trunk, chopped away
    /// -> Rescued; Needs Items: the NPC by their broken thing, their quest completed -> Rescued. They call
    /// for help. Farther than Sleep Distance the scene is put away and set up again on return.</item>
    /// <item>Rescued: the NPC waits here to be talked to and invited (their dialogue).</item>
    /// <item>Invited: the NPC walks off toward the village; later the spot is empty.</item>
    /// <item>Joined, or this NPC is saved/invited at another spot: only the camp remains.</item>
    /// </list>
    /// The NPC and the beasts are children of the spot, so they go with its chunk.
    /// </summary>
    [RequireComponent(typeof(PoiInstance))]
    public class NpcEncounterSite : MonoBehaviour
    {
        private const float CheckSeconds = 0.5f;
        private const float HelpCallSeconds = 6f;
        private const float VanishDistance = 40f;

        [SerializeField] private NpcEncounterDefinition _definition;
        [Tooltip("Where the NPC stands (the spot's own position when empty).")]
        [SerializeField] private Transform _npcSpot;

        private PoiInstance _poi;
        private Transform _player;
        private NpcActor _npc;
        private readonly List<Creature> _threats = new();
        private ResourceNode _log;
        // The lying pose is applied by the animator a frame later - then the trunk is moved onto the shins.
        private bool _logFitted;
        private bool _awake;
        private float _nextCheck;
        private float _nextHelpCall;
        private string _debugKey;

        public NpcEncounterDefinition Definition => _definition;

        /// <summary>The key in EncounterRegistry: the POI's, or one made from the position for a spot placed by hand/console.</summary>
        public string Key
        {
            get
            {
                string key = _poi != null ? _poi.Key : null;
                if (key != null)
                {
                    return key;
                }

                _debugKey ??= $"{(_definition != null ? _definition.Id : "Encounter")}@{Mathf.RoundToInt(transform.position.x)},{Mathf.RoundToInt(transform.position.z)}";
                return _debugKey;
            }
        }

        /// <summary>Man or woman at this spot: random per spot, but the same every time for the same
        /// world (from the spot's key) - and kept in the save once rescued. One slot per trade: a woodcutter
        /// taken in anywhere empties every other woodcutter spot, whichever body they had.</summary>
        public int BodyIndex
        {
            get
            {
                EncounterRegistry registry = EncounterRegistry.Instance;
                if (registry != null && registry.TryGetBody(Key, out int saved))
                {
                    return saved;
                }

                int seed = NAV.World.Generation.Hybrid.PoiPlacer.StableHash(Key) ^ NAV.Core.Save.SaveSystem.CurrentSeed;
                return _definition.Npc.PickBody(seed);
            }
        }

        /// <summary>The NPC standing here now (null while asleep or empty).</summary>
        public NpcActor Npc => _npc;

        private EncounterStage Stage => EncounterRegistry.Instance != null ? EncounterRegistry.Instance.StageOf(Key) : EncounterStage.Waiting;

        private void Awake()
        {
            _poi = GetComponent<PoiInstance>();
            if (_definition == null || _definition.Npc == null)
            {
                Debug.LogError($"{nameof(NpcEncounterSite)} on '{name}' has no encounter definition (or it has no NPC).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (EncounterRegistry.Instance != null)
            {
                EncounterRegistry.Instance.StageChanged += HandleStageChanged;
            }
        }

        private void OnDisable()
        {
            if (EncounterRegistry.Instance != null)
            {
                EncounterRegistry.Instance.StageChanged -= HandleStageChanged;
            }
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + CheckSeconds;
            EncounterRegistry registry = EncounterRegistry.Instance;
            if (registry == null || NpcManager.Instance == null)
            {
                return;
            }

            if (_player == null)
            {
                PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
                _player = motor != null ? motor.transform : null;
                if (_player == null)
                {
                    return;
                }
            }

            Vector3 d = _player.position - transform.position;
            d.y = 0f;
            float distance = d.magnitude;
            EncounterStage stage = Stage;

            if (!_awake)
            {
                bool someoneHere = stage <= EncounterStage.Rescued && !registry.TakenElsewhere(_definition.Npc.Id, Key);
                if (someoneHere && distance < _definition.WakeDistance)
                {
                    WakeUp(stage);
                }

                return;
            }

            if (stage == EncounterStage.Waiting)
            {
                TickTrouble(registry, distance);
            }

            // Arrived in the village: the one who walked off from here goes once out of the player's sight (no twin).
            if (stage == EncounterStage.Joined && _npc != null
                && (_npc.transform.position - _player.position).sqrMagnitude > VanishDistance * VanishDistance)
            {
                Destroy(_npc.gameObject);
                _npc = null;
            }

            if (distance > _definition.SleepDistance && stage != EncounterStage.Invited)
            {
                PutAway();
            }
        }

        private void WakeUp(EncounterStage stage)
        {
            Vector3 spot = _npcSpot != null ? _npcSpot.position : transform.position;
            if (!NavMesh.SamplePosition(spot, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                return; // no NavMesh here yet - try again next check
            }

            _npc = NpcManager.Instance.CreateVisitor(_definition.Npc, hit.position, transform.eulerAngles.y, transform, BodyIndex);
            if (_npc == null)
            {
                enabled = false;
                return;
            }

            var brain = _npc.GetComponent<NpcBrain>();
            brain.BeginWild(hit.position, _player);
            _npc.SetHealth(_npc.MaxHealth * _definition.StartHealth);
            _awake = true;
            EncounterRegistry.Instance.MarkFound(Key, _definition.Npc.Id, transform.position, BodyIndex);

            if (stage == EncounterStage.Waiting)
            {
                _npc.HealthFloor = _npc.MaxHealth * _definition.HealthFloor;
                switch (_definition.Trouble)
                {
                    case EncounterTrouble.Beasts:
                        SpawnThreats(hit.position);
                        break;
                    case EncounterTrouble.PinnedUnderLog:
                        brain.SetPinned(true);
                        SpawnLog(hit.position);
                        break;
                }

                _nextHelpCall = 0f;
            }

            Debug.Log($"[Encounters] {Key}: {_definition.Npc.Id} here ({stage}), {_threats.Count} beasts.", this);
        }

        private void SpawnThreats(Vector3 centre)
        {
            _threats.Clear();
            if (_definition.ThreatPrefab == null)
            {
                return;
            }

            for (int i = 0; i < _definition.ThreatCount; i++)
            {
                float angle = (i + 0.5f) / _definition.ThreatCount * Mathf.PI * 2f + transform.eulerAngles.y * Mathf.Deg2Rad;
                Vector3 around = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _definition.ThreatRadius;
                if (!NavMesh.SamplePosition(around, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                {
                    continue;
                }

                Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(centre - hit.position, Vector3.up).normalized + Vector3.forward * 0.0001f);
                GameObject beast = Instantiate(_definition.ThreatPrefab, hit.position, facing, transform);
                if (beast.TryGetComponent(out Creature creature))
                {
                    if (_definition.ProvokeThreats)
                    {
                        creature.Provoke();
                    }

                    _threats.Add(creature);
                }
            }
        }

        /// <summary>The trunk across the pinned NPC: its long side across their body, over their legs.</summary>
        private void SpawnLog(Vector3 at)
        {
            if (_definition.LogPrefab == null)
            {
                Debug.LogError($"[Encounters] {Key}: Pinned Under Log without a Log Prefab - nothing pins them.", this);
                return;
            }

            Quaternion across = _npc.transform.rotation;
            GameObject log = Instantiate(_definition.LogPrefab, at + _npc.transform.forward * 0.55f + Vector3.up * 0.15f, across, transform);
            // Turn it so its long side lies across the body (along the NPC's right), whatever axis the
            // prefab's mesh is long on (the renderer may sit on a rotated child).
            Renderer renderer = log.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                Vector3 size = renderer.localBounds.size;
                Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
                Vector3 along = Vector3.ProjectOnPlane(renderer.transform.TransformDirection(axis), Vector3.up);
                if (along.sqrMagnitude > 0.0001f)
                {
                    float turn = Vector3.SignedAngle(along, _npc.transform.right, Vector3.up);
                    log.transform.Rotate(Vector3.up, turn, Space.World);
                }
            }

            _logFitted = false;
            _log = log.GetComponentInChildren<ResourceNode>();
            if (_log == null)
            {
                Debug.LogError($"[Encounters] {Key}: the Log Prefab has no ResourceNode - it can't be chopped away.", this);
            }
        }

        private bool TroubleOver()
        {
            switch (_definition.Trouble)
            {
                case EncounterTrouble.PinnedUnderLog:
                    return _log == null || _log.RemainingHits <= 0;
                case EncounterTrouble.NeedsItems:
                    NAV.Gameplay.Story.StoryState story = NAV.Gameplay.Story.StoryState.Instance;
                    return story != null && story.Quests != null && story.Quests.GetState(_definition.QuestId) == QuestState.Completed;
                default:
                    _threats.RemoveAll(t => t == null || !t.IsAlive);
                    return _threats.Count == 0;
            }
        }

        /// <summary>Puts the trunk over the lying NPC's shins (between the hips and the feet), keeping its height.</summary>
        private void FitLog()
        {
            if (_logFitted || _log == null || _npc == null)
            {
                return;
            }

            Animator animator = _npc.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
            {
                _logFitted = true;
                return;
            }

            Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            if (hips.y - _npc.transform.position.y > 0.5f)
            {
                return; // still standing - the lying pose comes with the animator's next frames
            }

            Vector3 feet = (animator.GetBoneTransform(HumanBodyBones.LeftFoot).position + animator.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f;
            Vector3 shins = Vector3.Lerp(hips, feet, 0.6f);
            Transform root = _log.transform;
            while (root.parent != null && root.parent != transform)
            {
                root = root.parent;
            }

            // By the mesh's middle - the prefab's pivot is not at the centre of the trunk.
            Renderer renderer = _log.GetComponentInChildren<Renderer>();
            Vector3 middle = renderer != null ? renderer.bounds.center : root.position;
            root.position += new Vector3(shins.x - middle.x, 0f, shins.z - middle.z);
            _logFitted = true;
        }

        private void TickTrouble(EncounterRegistry registry, float distance)
        {
            if (_definition.Trouble == EncounterTrouble.PinnedUnderLog)
            {
                FitLog();
            }

            if (TroubleOver())
            {
                if (_npc != null)
                {
                    _npc.HealthFloor = 0f;
                }

                registry.MarkRescued(Key, _definition.Npc.Id, transform.position, BodyIndex);
                return;
            }

            if (_npc != null && !string.IsNullOrEmpty(_definition.HelpLine) && distance < _definition.WakeDistance && Time.time >= _nextHelpCall)
            {
                _nextHelpCall = Time.time + HelpCallSeconds;
                _npc.GetComponent<NpcBrain>().Shout(_definition.HelpLine);
            }
        }

        private void HandleStageChanged(string key, EncounterStage stage)
        {
            if (key != Key || _npc == null)
            {
                return;
            }

            if (stage == EncounterStage.Rescued)
            {
                var brain = _npc.GetComponent<NpcBrain>();
                brain.SetPinned(false);
                if (!string.IsNullOrEmpty(_definition.ThanksLine))
                {
                    brain.Shout(_definition.ThanksLine);
                }
            }
            else if (stage == EncounterStage.Invited)
            {
                Vector3 village = NAV.Gameplay.Settlements.Settlement.Instance != null ? NAV.Gameplay.Settlements.Settlement.Instance.Centre : transform.position + transform.forward * 100f;
                _npc.GetComponent<NpcBrain>().LeaveTowards(village);
            }
        }

        /// <summary>Console: the trouble here ends at once - beasts drop dead, the trunk goes, the quest's
        /// wait is skipped (the rescue then goes the usual way). Returns how many things were removed.</summary>
        public int KillThreats()
        {
            int killed = 0;
            if (_log != null)
            {
                Destroy(_log.gameObject);
                _log = null;
                killed++;
            }

            if (_definition.Trouble == EncounterTrouble.NeedsItems && EncounterRegistry.Instance != null)
            {
                EncounterRegistry.Instance.MarkRescued(Key, _definition.Npc.Id, transform.position, BodyIndex);
                killed++;
            }

            foreach (Creature threat in _threats)
            {
                if (threat != null && threat.IsAlive)
                {
                    threat.TakeDamage(threat.MaxHealth * 10f);
                    killed++;
                }
            }

            _nextCheck = 0f;
            return killed;
        }

        /// <summary>The player went far: the scene goes away (beasts too) and is set up again on return.</summary>
        private void PutAway()
        {
            foreach (Creature threat in _threats)
            {
                if (threat != null)
                {
                    Destroy(threat.gameObject);
                }
            }

            _threats.Clear();
            if (_log != null)
            {
                Destroy(_log.gameObject);
                _log = null;
            }

            if (_npc != null)
            {
                Destroy(_npc.gameObject);
                _npc = null;
            }

            _awake = false;
        }
    }
}
