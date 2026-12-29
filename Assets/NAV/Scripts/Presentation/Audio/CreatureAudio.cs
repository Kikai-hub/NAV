using NAV.Core.Settings;
using NAV.Gameplay.AI;
using UnityEngine;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// An animal's voice: a growl the moment it winds up an attack (Creature.AttackWindupStarted), so
    /// the attack is heard as well as seen. The recordings are the files in
    /// Assets/NAV/Resources/Audio/creature_windup/&lt;Voice&gt;/, picked at random; their sources and
    /// licences are in ProjectTitle/SOUNDS_v0.1.md. A wind-up that is cut short (killed, thrown off by a
    /// parry) cuts the growl too.
    /// </summary>
    [RequireComponent(typeof(Creature))]
    public class CreatureAudio : MonoBehaviour
    {
        private const float CutSeconds = 0.12f;

        [Tooltip("Folder under Resources/Audio/creature_windup with this animal's recordings.")]
        [SerializeField] private string _voice;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;
        [Tooltip("How far away (m) it can still be heard.")]
        [SerializeField, Min(1f)] private float _hearingDistance = 25f;
        [Tooltip("Lower = a bigger, deeper voice out of the same recordings.")]
        [SerializeField, Range(0.4f, 1.6f)] private float _pitch = 1f;
        [SerializeField, Range(0f, 0.3f)] private float _pitchJitter = 0.06f;
        [Tooltip("Where the voice comes from: height (m) above its feet and distance ahead.")]
        [SerializeField] private Vector2 _mouth = new(0.7f, 0.5f);

        private Creature _creature;
        private AudioSource _source;
        private AudioClip[] _windupClips;
        private bool _growling;
        private bool _landed;
        private float _fade = 1f;

        private void Awake()
        {
            _creature = GetComponent<Creature>();
            _windupClips = SoundFiles.Or("creature_windup/" + _voice);
            if (_windupClips.Length == 0)
            {
                Debug.LogError($"{nameof(CreatureAudio)} on '{name}': no recordings in Resources/Audio/creature_windup/{_voice}.", this);
                enabled = false;
                return;
            }

            var mouth = new GameObject("Voice");
            mouth.transform.SetParent(transform, false);
            mouth.transform.localPosition = new Vector3(0f, _mouth.x, _mouth.y);
            _source = mouth.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = 2f;
            _source.maxDistance = _hearingDistance;
            _source.dopplerLevel = 0f;
        }

        private void OnEnable()
        {
            _creature.AttackWindupStarted += HandleWindup;
            _creature.AttackPerformed += HandleLanded;
        }

        private void OnDisable()
        {
            _creature.AttackWindupStarted -= HandleWindup;
            _creature.AttackPerformed -= HandleLanded;
        }

        private void HandleWindup(CreatureAttack attack)
        {
            _growling = true;
            _landed = false;
            _fade = 1f;
            _source.clip = SoundFiles.Pick(_windupClips);
            _source.pitch = _pitch + Random.Range(-_pitchJitter, _pitchJitter);
            _source.volume = _volume * GameSettings.GetVolume(AudioCategory.Effects);
            _source.Play();
        }

        private void HandleLanded()
        {
            _landed = true;
        }

        private void Update()
        {
            // It landed: the growl ends by itself. Still winding up: nothing to do yet.
            if (!_growling || _creature.IsWindingUp || (_landed && !_creature.IsReeling))
            {
                return;
            }

            _fade -= Time.deltaTime / CutSeconds;
            _source.volume = Mathf.Max(0f, _fade) * _volume * GameSettings.GetVolume(AudioCategory.Effects);
            if (_fade <= 0f)
            {
                _source.Stop();
                _growling = false;
            }
        }
    }
}
