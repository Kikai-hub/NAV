using UnityEngine;

namespace NAV.Gameplay.Player
{
    /// <summary>How far (m) what the player does is heard (PlayerNoise). A beast's own Hearing multiplies it.</summary>
    [CreateAssetMenu(fileName = "NoiseSettings", menuName = "NAV/Player/Noise Settings")]
    public class NoiseSettings : ScriptableObject
    {
        [Header("Moving")]
        [SerializeField, Min(0f)] private float _walk = 4f;
        [SerializeField, Min(0f)] private float _sprint = 9f;
        [Tooltip("Crouched; the sneaking skill makes it quieter still.")]
        [SerializeField, Min(0f)] private float _crouch = 2f;
        [SerializeField, Min(0f)] private float _jump = 7f;
        [SerializeField, Min(0f)] private float _swim = 6f;

        [Header("Doing")]
        [Tooltip("A swing, hit or miss.")]
        [SerializeField, Min(0f)] private float _swing = 6f;
        [Tooltip("A blow that lands on a body.")]
        [SerializeField, Min(0f)] private float _hit = 12f;
        [Tooltip("An axe in a tree, a pick on a rock.")]
        [SerializeField, Min(0f)] private float _chop = 20f;
        [Tooltip("A bow's string. The arrow itself lands unheard.")]
        [SerializeField, Min(0f)] private float _shot = 5f;
        [Tooltip("The hammer: building, taking down, mending.")]
        [SerializeField, Min(0f)] private float _build = 18f;

        [Header("Fading")]
        [Tooltip("Metres per second a noise dies down.")]
        [SerializeField, Min(0.1f)] private float _fadePerSecond = 8f;

        public float Walk => _walk;
        public float Sprint => _sprint;
        public float Crouch => _crouch;
        public float Jump => _jump;
        public float Swim => _swim;
        public float Swing => _swing;
        public float Hit => _hit;
        public float Chop => _chop;
        public float Shot => _shot;
        public float Build => _build;
        public float FadePerSecond => _fadePerSecond;
    }
}
