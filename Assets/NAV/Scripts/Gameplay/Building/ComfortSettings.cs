using System.Collections.Generic;
using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>The numbers of comfort and rest (Comfort, PlayerRest).</summary>
    [CreateAssetMenu(fileName = "ComfortSettings", menuName = "NAV/Building/Comfort Settings")]
    public class ComfortSettings : ScriptableObject
    {
        [Header("Room")]
        [Tooltip("Pieces this near (m) make the room cosier.")]
        [SerializeField, Min(1f)] private float _radius = 8f;
        [Tooltip("How far (m) away a wall still encloses the room.")]
        [SerializeField, Min(1f)] private float _wallDistance = 12f;
        [Tooltip("Share of the way round that building pieces must stand for it to be indoors - below 1, so an open door does no harm.")]
        [SerializeField, Range(0f, 1f)] private float _enclosedShare = 0.7f;

        [Header("Resting")]
        [Tooltip("Seconds indoors, undisturbed, until the player is rested.")]
        [SerializeField, Min(0f)] private float _restSeconds = 10f;
        [Tooltip("No resting for this long (s) after being hurt.")]
        [SerializeField, Min(0f)] private float _hurtSeconds = 10f;

        [Header("Rested")]
        [Tooltip("Seconds the bonus lasts from a bare room (comfort 1).")]
        [SerializeField, Min(0f)] private float _baseSeconds = 300f;
        [Tooltip("Seconds more for each level of comfort above 1.")]
        [SerializeField, Min(0f)] private float _secondsPerLevel = 60f;
        [Tooltip("What being rested gives. The same at any comfort - comfort makes it last.")]
        [SerializeField] private List<StatModifier> _bonus = new()
        {
            StatModifier.Percent(StatId.StaminaRegen, 0.25f),
            StatModifier.Percent(StatId.HealthRegen, 0.5f),
        };
        [Tooltip("Its picture beside the food on the HUD.")]
        [SerializeField] private Sprite _icon;

        public float Radius => _radius;
        public float WallDistance => _wallDistance;
        public float EnclosedShare => _enclosedShare;
        public float RestSeconds => _restSeconds;
        public float HurtSeconds => _hurtSeconds;
        public IReadOnlyList<StatModifier> Bonus => _bonus;
        public Sprite Icon => _icon;

        public float DurationAt(int comfort) => _baseSeconds + _secondsPerLevel * Mathf.Max(0, comfort - 1);
    }
}
