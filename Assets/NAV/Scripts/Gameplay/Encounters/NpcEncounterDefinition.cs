using NAV.Gameplay.Npc;
using UnityEngine;

namespace NAV.Gameplay.Encounters
{
    /// <summary>What trouble the NPC is in - what rescues them.</summary>
    public enum EncounterTrouble
    {
        /// <summary>Beasts around them (Threat Prefab x Threat Count) - kill them all.</summary>
        Beasts,
        /// <summary>Pinned under a trunk (Log Prefab, a choppable ResourceNode) - chop it away.</summary>
        PinnedUnderLog,
        /// <summary>Stuck for want of things - their quest (Quest Id, Deliver) completed rescues them.</summary>
        NeedsItems,
    }

    /// <summary>
    /// A meeting in the world (VILLAGE_PLAN V6): who is met (NpcDefinition - their dialogue does the
    /// talking, branching on the meeting's stage) and the trouble they are in. Trouble: beasts around them
    /// (wolves on the herbalist, an angry boar on the hunter - kill them all), a trunk across them (the
    /// woodcutter - chop it) or things they lack (the carpenter's cart - their quest). The spot itself is a point of interest whose prefab
    /// carries NpcEncounterSite.
    /// </summary>
    [CreateAssetMenu(fileName = "Encounter", menuName = "NAV/Settlement/Npc Encounter")]
    public class NpcEncounterDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [Tooltip("Who is met. One of each per world joins the village - other spots of the same NPC stay empty meanwhile.")]
        [SerializeField] private NpcDefinition _npc;

        [Header("Trouble")]
        [SerializeField] private EncounterTrouble _trouble = EncounterTrouble.Beasts;
        [Tooltip("Beasts: make peaceful-until-provoked ones (the boar) angry from the start.")]
        [SerializeField] private bool _provokeThreats;
        [Tooltip("Pinned Under Log: the trunk lying across the NPC (a choppable ResourceNode prefab).")]
        [SerializeField] private GameObject _logPrefab;
        [Tooltip("Needs Items: the quest whose completion rescues them (their dialogue gives and takes it).")]
        [SerializeField] private string _questId;
        [Tooltip("What they call out while in trouble (English key). Empty = they stay quiet.")]
        [SerializeField] private string _helpLine = "Help! Somebody, help!";
        [Tooltip("What they say when the trouble is over (English key).")]
        [SerializeField] private string _thanksLine = "They're gone... Thank you, stranger!";
        [Tooltip("Spawned around the NPC while they wait for help (a hostile creature prefab).")]
        [SerializeField] private GameObject _threatPrefab;
        [SerializeField, Min(0)] private int _threatCount = 3;
        [Tooltip("How far from the NPC the beasts start (m).")]
        [SerializeField, Min(1f)] private float _threatRadius = 6f;

        [Header("The NPC")]
        [Tooltip("Health when met, a fraction of the maximum (they are already hurt).")]
        [SerializeField, Range(0.05f, 1f)] private float _startHealth = 0.6f;
        [Tooltip("While waiting for help their health never drops below this fraction - beasts can't kill them before the player comes.")]
        [SerializeField, Range(0f, 1f)] private float _healthFloor = 0.3f;
        [Tooltip("The trouble starts (beasts, the NPC) when the player comes this close (m) - the NavMesh is surely there.")]
        [SerializeField, Min(20f)] private float _wakeDistance = 90f;
        [Tooltip("Farther than this, a meeting still waiting for help is put away (and set up again on return).")]
        [SerializeField, Min(30f)] private float _sleepDistance = 140f;

        public string Id => string.IsNullOrEmpty(_id) ? name : _id;
        public NpcDefinition Npc => _npc;
        public EncounterTrouble Trouble => _trouble;
        public bool ProvokeThreats => _provokeThreats;
        public GameObject LogPrefab => _logPrefab;
        public string QuestId => _questId;
        public string HelpLine => _helpLine;
        public string ThanksLine => _thanksLine;
        public GameObject ThreatPrefab => _threatPrefab;
        public int ThreatCount => _threatCount;
        public float ThreatRadius => _threatRadius;
        public float StartHealth => _startHealth;
        public float HealthFloor => _healthFloor;
        public float WakeDistance => _wakeDistance;
        public float SleepDistance => Mathf.Max(_sleepDistance, _wakeDistance + 20f);

#if UNITY_EDITOR
        public void EditorConfigure(string id, NpcDefinition npc, GameObject threatPrefab, int threatCount)
        {
            _id = id;
            _npc = npc;
            _threatPrefab = threatPrefab;
            _threatCount = threatCount;
        }

        public void EditorConfigureTrouble(EncounterTrouble trouble, bool provoke, GameObject log, string questId, string helpLine, string thanksLine,
            float startHealth, float threatRadius)
        {
            _trouble = trouble;
            _provokeThreats = provoke;
            _logPrefab = log;
            _questId = questId;
            _helpLine = helpLine;
            _thanksLine = thanksLine;
            _startHealth = startHealth;
            _threatRadius = threatRadius;
        }
#endif
    }
}
