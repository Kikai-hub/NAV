using UnityEngine;
using NAV.Core.Settings;
using NAV.Gameplay.Building;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// The player's footsteps, in step with the animation: a step sounds at each heel strike - a
    /// foot bone that came down suddenly stops falling (not a fixed ground height: the rig's feet
    /// rest at different heights, and differently when sprinting), so walking, sprinting and
    /// turning all match what the legs do. None while swimming; a heavier one on landing. Without a humanoid
    /// rig it falls back to a step every StrideSeconds of moving. The sound
    /// follows what is underfoot (FootstepProfile): a building piece -> wood, a rock node ->
    /// stone, shallow water -> wading, the terrain -> the clips for its strongest ground texture
    /// there (grass on the plains, forest floor, sand on the shore). Never the same clip twice in
    /// a row, a little pitch and volume variation, Effects volume setting.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private FootstepProfile _profile;
        [Tooltip("A foot's stride must lift it at least this far (m) above its lowest point for steps to count - a shuffle isn't a step.")]
        [SerializeField, Min(0.01f)] private float _liftHeight = 0.06f;

        // Contact detection (2026-11-14, steps were out of time when running): each foot's
        // height is tracked against its own recent lowest and highest point; the foot is "up"
        // once it rises above ArmShare of that range and steps when it comes back down below
        // StrikeShare of it. Works the same at any speed, on slopes and with any rig height.
        private const float ArmShare = 0.5f;
        private const float StrikeShare = 0.2f;
        // How fast (m/s) the remembered lowest/highest points drift back towards the current height.
        private const float EnvelopeDrift = 0.35f;
        // No two steps closer together than this (s) - a foot bouncing on contact isn't a second step.
        private const float MinStepGap = 0.12f;
        [Tooltip("No humanoid rig: seconds between steps while moving.")]
        [SerializeField, Min(0.1f)] private float _strideSeconds = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.22f;
        [SerializeField, Range(0f, 1f)] private float _sprintVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _landingVolume = 0.4f;
        [Tooltip("Share of the volume while crouching (sneaking is quiet).")]
        [SerializeField, Range(0f, 1f)] private float _crouchShare = 0.45f;
        [Tooltip("Water deeper than this (m) at the feet counts as wading.")]
        [SerializeField, Min(0f)] private float _wadeDepth = 0.08f;

        private class Foot
        {
            public Transform Bone;
            public bool Started;
            public float Low;
            public float High;
            public bool Up;
        }

        private float _lastStepTime = -1f;

        private PlayerMotor _motor;
        private AudioSource _source;
        private Foot[] _feet;
        private float _sinceStep;
        private bool _wasGrounded = true;
        private float _airTime;
        private AudioClip _lastClip;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            if (_profile == null)
            {
                Debug.LogError($"{nameof(FootstepAudio)} on '{name}' has no Footstep Profile.", this);
                enabled = false;
                return;
            }

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0.5f;
            _source.priority = 64;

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

            float root = transform.position.y;
            float drift = EnvelopeDrift * Time.deltaTime;
            foreach (Foot foot in _feet)
            {
                float height = foot.Bone.position.y - root;
                if (!foot.Started)
                {
                    foot.Started = true;
                    foot.Low = height;
                    foot.High = height;
                    continue;
                }

                // The remembered lowest/highest points follow the stride and slowly let go.
                foot.Low = Mathf.Min(foot.Low + drift, height);
                foot.High = Mathf.Max(foot.High - drift, height);
                float range = foot.High - foot.Low;
                if (range < _liftHeight)
                {
                    foot.Up = false;
                    continue;
                }

                if (!foot.Up)
                {
                    foot.Up = height > foot.Low + range * ArmShare;
                    continue;
                }

                // Heel strike: a lifted foot is back down near its lowest point.
                if (height < foot.Low + range * StrikeShare)
                {
                    foot.Up = false;
                    if (moving && Time.time - _lastStepTime >= MinStepGap)
                    {
                        _lastStepTime = Time.time;
                        Play(volume);
                    }
                }
            }
        }

        private void Play(float volume)
        {
            AudioClip[] clips = SurfaceClips();
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == _lastClip && clips.Length > 1)
            {
                clip = clips[(System.Array.IndexOf(clips, clip) + 1) % clips.Length];
            }

            _lastClip = clip;
            _source.pitch = Random.Range(0.92f, 1.08f);
            _source.PlayOneShot(clip, volume * Random.Range(0.85f, 1f) * GameSettings.GetVolume(AudioCategory.Effects));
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
