using UnityEngine;

namespace NAV.Gameplay.Npc
{
    /// <summary>
    /// A village resident's data (VILLAGE_PLAN 2.2 / V4): who they are, how tough and quick, and
    /// their day - when they get up, work and go to bed (shorter work in winter, home in the rain).
    /// The trade (lumberjack, hunter...) comes with the jobs (V8); the meetings in the world (V6)
    /// pick a definition. Model: the NPC base prefab's body (placeholder red dummy for now).
    /// </summary>
    [CreateAssetMenu(fileName = "Npc", menuName = "NAV/Npc/Npc Definition")]
    public class NpcDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id written into saves.")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [Tooltip("The prefab spawned for this resident (NpcBase or a variant).")]
        [SerializeField] private GameObject _prefab;

        [Header("Body")]
        [SerializeField, Min(1f)] private float _maxHealth = 80f;
        [SerializeField, Min(0.1f)] private float _walkSpeed = 1.6f;
        [SerializeField, Min(0.1f)] private float _runSpeed = 4.2f;
        [Tooltip("Game hours a downed resident can be saved before they die (section 13 of the village plan; 1 game hour = 1 real minute).")]
        [SerializeField, Min(0.1f)] private float _bleedOutGameHours = 3f;

        [Header("Day (clock hours)")]
        [SerializeField, Range(0f, 24f)] private float _wakeHour = 6f;
        [SerializeField, Range(0f, 24f)] private float _workStartHour = 7f;
        [SerializeField, Range(0f, 24f)] private float _workEndHour = 18f;
        [Tooltip("Winter's shorter working day.")]
        [SerializeField, Range(0f, 24f)] private float _winterWorkStartHour = 8.5f;
        [SerializeField, Range(0f, 24f)] private float _winterWorkEndHour = 16f;
        [SerializeField, Range(0f, 24f)] private float _sleepHour = 21.5f;
        [Tooltip("Rain or a storm keeps them at home instead of working.")]
        [SerializeField] private bool _staysHomeInRain = true;

        [Header("Fear")]
        [Tooltip("A hostile creature this close sends them running home.")]
        [SerializeField, Min(1f)] private float _fleeRadius = 14f;

        public string Id => _id;
        public string DisplayName => NAV.Core.Localization.Loc.T(_displayName);
        public GameObject Prefab => _prefab;
        public float MaxHealth => _maxHealth;
        public float WalkSpeed => _walkSpeed;
        public float RunSpeed => _runSpeed;
        public float BleedOutGameHours => _bleedOutGameHours;
        public float WakeHour => _wakeHour;
        public float SleepHour => _sleepHour;
        public bool StaysHomeInRain => _staysHomeInRain;
        public float FleeRadius => _fleeRadius;

        public float WorkStartHour(bool winter) => winter ? _winterWorkStartHour : _workStartHour;
        public float WorkEndHour(bool winter) => winter ? _winterWorkEndHour : _workEndHour;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                _id = name;
            }
        }
    }
}
