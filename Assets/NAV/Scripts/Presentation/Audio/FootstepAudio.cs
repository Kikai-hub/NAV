using UnityEngine;
using NAV.Core.Settings;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// The player's footsteps, in step with the animation: a step sounds when a foot that
    /// swung forward stops over the ground, so walking, sprinting, crouching and slopes all match what
    /// the legs do (2026-12-29: it went by the foot's height, and a walk's low steps never counted). None while swimming; a heavier one on landing. Without a humanoid
    /// rig it falls back to a step every StrideSeconds of moving. The sound
    /// follows what is underfoot (FootstepProfile): a building piece -> wood, a rock node ->
    /// stone, shallow water -> wading, the terrain -> the clips for its strongest ground texture
    /// there (grass on the plains, forest floor, sand on the shore). Two layers: the surface (grass,
    /// sand, wood) and under it the soft thud of a bare foot. None of the last few clips again, a little
    /// pitch and volume variation, clips evened out in loudness (FootstepProfile.GainOf), Effects volume setting.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private FootstepProfile _profile;

        // A foot is in its swing when it moves faster than SwingShare of the player's speed, and down once it is slower
        // than PlantShare of it: a standing foot stays where it is, whatever the gait, the slope or the rig.
        private const float SwingShare = 1.3f;
        private const float PlantShare = 0.8f;
        // No two steps closer together than this (s) - a foot bouncing on contact isn't a second step.
        private const float MinStepGap = 0.12f;
        [Tooltip("No humanoid rig: seconds between steps while moving.")]
        [SerializeField, Min(0.1f)] private float _strideSeconds = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.36f;
        [SerializeField, Range(0f, 1f)] private float _sprintVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _landingVolume = 0.6f;
        [Tooltip("Share of the volume while crouching (sneaking is quiet).")]
        [SerializeField, Range(0f, 1f)] private float _crouchShare = 0.45f;
        [Tooltip("Loudness of the foot's own thud under the surface's sound.")]
        [SerializeField, Range(0f, 1f)] private float _bodyShare = 0.6f;
        [Tooltip("Highs above this (Hz) are softened: the pack's grass hisses.")]
        [SerializeField, Range(1000f, 22000f)] private float _surfaceCutoff = 5200f;
        [SerializeField, Range(200f, 22000f)] private float _bodyCutoff = 1400f;
        [Tooltip("Water deeper than this (m) at the feet counts as wading.")]
        [SerializeField, Min(0f)] private float _wadeDepth = 0.08f;

        private class Foot
        {
            public Transform Bone;
            public bool Started;
            public Vector3 Last;
            public bool Swinging;
        }

        private float _lastStepTime = -1f;

        private PlayerMotor _motor;
        private AudioSource _source;
        private Foot[] _feet;
        private float _sinceStep;
        private bool _wasGrounded = true;
        private float _airTime;
        private AudioSource _body;
        // The last clips played: not again until RecentClips others were.
        private const int RecentClips = 4;
        private readonly System.Collections.Generic.Queue<AudioClip> _recent = new();

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            if (_profile == null)
            {
                Debug.LogError($"{nameof(FootstepAudio)} on '{name}' has no Footstep Profile.", this);
                enabled = false;
                return;
            }

            _source = CreateSource("FootstepSurface", _surfaceCutoff);
            _body = CreateSource("FootstepBody", _bodyCutoff);

            Animator animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                _feet = new[]
                {
                    new Foot { Bone = animator.GetBoneTransform(HumanBodyBones.LeftFoot) },
                    new Foot { Bone = animator.GetBoneTransform(HumanBodyBones.RightFoot) },
                };
            }
        }

        // After the Animator has posed the legs this frame.
        private void LateUpdate()
        {
            bool grounded = _motor.IsGrounded && !_motor.IsSwimming;
            if (!grounded)
            {
                _airTime += Time.deltaTime;
                _wasGrounded = false;
                return;
            }

            if (!_wasGrounded)
            {
                // Landing after a real fall or jump, not stepping off a pebble.
                if (_airTime > 0.25f)
                {
                    Play(_landingVolume);
                }

                _wasGrounded = true;
            }

            _airTime = 0f;
            bool moving = _motor.CurrentSpeed >= 0.3f;
            float volume = (_motor.IsSprinting ? _sprintVolume : _volume) * (_motor.IsCrouching ? _crouchShare : 1f);

            if (_feet == null || _feet[0].Bone == null || _feet[1].Bone == null)
            {
                _sinceStep += Time.deltaTime;
                if (moving && _sinceStep >= _strideSeconds * (_motor.IsSprinting ? 0.7f : 1f))
                {
                    _sinceStep = 0f;
                    Play(volume);
                }

                return;
            }

            float speed = _motor.CurrentSpeed;
            foreach (Foot foot in _feet)
            {
                Vector3 position = foot.Bone.position;
                Vector3 moved = position - foot.Last;
                foot.Last = position;
                if (!foot.Started || Time.deltaTime <= 0f)
                {
                    foot.Started = true;
                    continue;
                }

                moved.y = 0f;
                float footSpeed = moved.magnitude / Time.deltaTime;
                if (!moving)
                {
                    foot.Swinging = false;
                }
                else if (footSpeed > speed * SwingShare)
                {
                    foot.Swinging = true;
                }
                else if (foot.Swinging && footSpeed < speed * PlantShare)
                {
                    foot.Swinging = false;
                    if (Time.time - _lastStepTime >= MinStepGap)
                    {
                        _lastStepTime = Time.time;
                        Play(volume);
                    }
                }
            }
        }

        // On its own object: a low-pass filter works on every source beside it.
        private AudioSource CreateSource(string id, float cutoff)
        {
            var host = new GameObject(id);
            host.transform.SetParent(transform, false);
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.5f;
            source.priority = 64;
            host.AddComponent<AudioLowPassFilter>().cutoffFrequency = cutoff;
            return source;
        }

        private void Play(float volume)
        {
            AudioClip[] clips = SurfaceClips();
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            float loud = volume * Random.Range(0.75f, 1f) * GameSettings.GetVolume(AudioCategory.Effects);
            PlayLayer(_source, Pick(clips), loud, 0.9f, 1.1f);
            if (_profile.HasBody(clips))
            {
                PlayLayer(_body, Pick(_profile.Body), loud * _bodyShare, 0.85f, 1.05f);
            }
        }

        private void PlayLayer(AudioSource source, AudioClip clip, float volume, float lowPitch, float highPitch)
        {
            if (clip != null)
            {
                source.pitch = Random.Range(lowPitch, highPitch);
                source.PlayOneShot(clip, volume * _profile.GainOf(clip));
            }
        }

        private AudioClip Pick(AudioClip[] clips)
        {
            if (clips.Length == 0)
            {
                return null;
            }

            int start = Random.Range(0, clips.Length);
            AudioClip clip = clips[start];
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip next = clips[(start + i) % clips.Length];
                if (!_recent.Contains(next))
                {
                    clip = next;
                    break;
                }
            }

            _recent.Enqueue(clip);
            while (_recent.Count > RecentClips * 2) // both layers
            {
                _recent.Dequeue();
            }

            return clip;
        }

        private AudioClip[] SurfaceClips()
        {
            if (_motor.WaterDepth > _wadeDepth)
            {
                return _profile.Water;
            }

            Vector3 origin = transform.position + Vector3.up * 0.5f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                return _profile.Default;
            }

            if (hit.collider.GetComponentInParent<BuildingPiece>() != null)
            {
                return _profile.Wood;
            }

            ResourceNode node = hit.collider.GetComponentInParent<ResourceNode>();
            if (node != null && node.Definition != null && node.Definition.RequiredTool == ToolType.Pickaxe)
            {
                return _profile.Stone;
            }

            if (hit.collider is TerrainCollider terrainCollider && terrainCollider.TryGetComponent(out Terrain terrain))
            {
                return _profile.ForTerrainLayer(DominantLayer(terrain, hit.point));
            }

            return _profile.Default;
        }

        private static TerrainLayer DominantLayer(Terrain terrain, Vector3 point)
        {
            TerrainData data = terrain.terrainData;
            Vector3 local = point - terrain.transform.position;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int best = 0;
            for (int i = 1; i < weights.GetLength(2); i++)
            {
                if (weights[0, 0, i] > weights[0, 0, best])
                {
                    best = i;
                }
            }

            TerrainLayer[] layers = data.terrainLayers;
            return best < layers.Length ? layers[best] : null;
        }
    }
}
