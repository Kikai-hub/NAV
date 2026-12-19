using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Npc
{
    /// <summary>
    /// A village resident's data (VILLAGE_PLAN 2.2 / V4): who they are, how tough and quick, and
    /// their day - when they get up, work and go to bed (shorter work in winter, home in the rain).
    /// The trade (lumberjack, hunter...) comes with the jobs (V8); the meetings in the world (V6)
    /// pick a definition. Model: the NPC base prefab's body (placeholder red dummy for now).
    /// </summary>
    /// <summary>One look a resident of this kind may have: the body prefab, man or woman, and
    /// what they are called in it ("Woodcutter" / "Woodcutter (woman)").</summary>
    [System.Serializable]
    public class NpcBody
    {
        public GameObject Prefab;
        public bool Female;
        [Tooltip("English name (localization key). Empty = the definition's Display Name.")]
        public string DisplayName;
    }

    [CreateAssetMenu(fileName = "Npc", menuName = "NAV/Npc/Npc Definition")]
    public class NpcDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id written into saves.")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [Tooltip("The prefab spawned for this resident when Bodies is empty (NpcBase or a variant).")]
        [SerializeField] private GameObject _prefab;
        [Tooltip("The looks this kind may come in (2026-12-18: the developer's models - a man and/or a woman per trade). A meeting picks one at random; a resident keeps theirs in the save.")]
        [SerializeField] private List<NpcBody> _bodies = new();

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

        [Header("Trade")]
        [Tooltip("Their job in the village (VILLAGE_PLAN V8) - empty: no job of their own (the carpenter builds through ConstructionSystem).")]
        [SerializeField] private Jobs.NpcTradeDefinition _trade;

        [Header("Talk")]
        [Tooltip("The conversation E opens (VILLAGE_PLAN V5). Empty: they only say a short line.")]
        [SerializeField] private NAV.Story.DialogueGraph _dialogue;

        [Header("Fear")]
        [Tooltip("A hostile creature this close sends them running home.")]
        [SerializeField, Min(1f)] private float _fleeRadius = 14f;

        public string Id => _id;
        public string DisplayName => NAV.Core.Localization.Loc.T(_displayName);
        public GameObject Prefab => _prefab;
        public int BodyCount => _bodies.Count;

        /// <summary>The body at this index (clamped), or null when there are no bodies.</summary>
        public NpcBody Body(int index) => _bodies.Count == 0 ? null : _bodies[Mathf.Clamp(index, 0, _bodies.Count - 1)];

        /// <summary>The prefab for this body (the plain Prefab when there are no bodies).</summary>
        public GameObject PrefabFor(int bodyIndex)
        {
            NpcBody body = Body(bodyIndex);
            return body != null && body.Prefab != null ? body.Prefab : _prefab;
        }

        /// <summary>The name in this body ("Herbalist", "Woodcutter (woman)"), translated.</summary>
        public string DisplayNameFor(int bodyIndex)
        {
            NpcBody body = Body(bodyIndex);
            return body != null && !string.IsNullOrEmpty(body.DisplayName) ? NAV.Core.Localization.Loc.T(body.DisplayName) : DisplayName;
        }

        /// <summary>A body index picked from a seed (the same meeting spot always shows the same person).</summary>
        public int PickBody(int seed) => _bodies.Count <= 1 ? 0 : (int)((uint)seed % (uint)_bodies.Count);
        public float MaxHealth => _maxHealth;
        public float WalkSpeed => _walkSpeed;
        public float RunSpeed => _runSpeed;
        public float BleedOutGameHours => _bleedOutGameHours;
        public float WakeHour => _wakeHour;
        public float SleepHour => _sleepHour;
        public bool StaysHomeInRain => _staysHomeInRain;
        public float FleeRadius => _fleeRadius;
        public NAV.Story.DialogueGraph Dialogue => _dialogue;
        public Jobs.NpcTradeDefinition Trade => _trade;

        public void EditorSetTrade(Jobs.NpcTradeDefinition trade) => _trade = trade;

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
