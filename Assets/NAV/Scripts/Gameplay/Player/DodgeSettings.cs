using System;
using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>Which of the three rolls (the animator's RollStyle).</summary>
    public enum RollStyle
    {
        /// <summary>From standing or crouching.</summary>
        Stand = 0,
        /// <summary>From an ordinary walk.</summary>
        Run = 1,
        /// <summary>At a sprint.</summary>
        Sprint = 2,
    }

    /// <summary>The numbers of the dodge roll (PlayerDodge). Clip Seconds are filled in by NAV > Animation >
    /// Set Up Dodge Rolls from the clips; the rest is the Inspector's.</summary>
    [CreateAssetMenu(fileName = "DodgeSettings", menuName = "NAV/Player/Dodge Settings")]
    public class DodgeSettings : ScriptableObject
    {
        [Serializable]
        public class Roll
        {
            [Tooltip("Seconds the roll takes - the clip is played faster to fit.")]
            [Min(0.2f)] public float Seconds = 0.8f;
            [Tooltip("How far (m) it carries.")]
            [Min(0f)] public float Distance = 3f;
            [Tooltip("Length (s) of the clip.")]
            [Min(0.01f)] public float ClipSeconds = 1f;
        }

        [SerializeField] private Roll _stand = new() { Seconds = 0.8f, Distance = 2.8f };
        [SerializeField] private Roll _run = new() { Seconds = 0.85f, Distance = 3.8f };
        [SerializeField] private Roll _sprint = new() { Seconds = 0.8f, Distance = 6f };
        [SerializeField, Min(0f)] private float _staminaCost = 12f;
        [Tooltip("Share of the roll, from its start, during which blows that can be dodged pass by.")]
        [SerializeField, Range(0f, 1f)] private float _untouchableShare = 0.55f;
        [Tooltip("Seconds after a roll before the next.")]
        [SerializeField, Min(0f)] private float _pauseSeconds = 0.2f;
        [Tooltip("The key pressed this long (s) before a roll is possible still counts.")]
        [SerializeField, Min(0f)] private float _bufferSeconds = 0.35f;

        public Roll Get(RollStyle style) => style == RollStyle.Sprint ? _sprint : style == RollStyle.Run ? _run : _stand;
        public float StaminaCost => _staminaCost;
        public float UntouchableShare => _untouchableShare;
        public float PauseSeconds => _pauseSeconds;
        public float BufferSeconds => _bufferSeconds;
    }
}
