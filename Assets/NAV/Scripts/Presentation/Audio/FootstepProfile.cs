using System.Collections.Generic;
using UnityEngine;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// Which footstep sounds go with which ground (FootstepAudio): per terrain layer (the biome
    /// ground textures), and for building pieces (wood), rock (gathered stone), shallow water and
    /// anything else.
    /// </summary>
    [CreateAssetMenu(fileName = "FootstepProfile", menuName = "NAV/Audio/Footstep Profile")]
    public class FootstepProfile : ScriptableObject
    {
        [System.Serializable]
        public class TerrainSurface
        {
            public TerrainLayer Layer;
            public AudioClip[] Clips = new AudioClip[0];
        }

        [SerializeField] private List<TerrainSurface> _terrain = new();
        [SerializeField] private AudioClip[] _wood = new AudioClip[0];
        [SerializeField] private AudioClip[] _stone = new AudioClip[0];
        [Tooltip("Wading in shallow water.")]
        [SerializeField] private AudioClip[] _water = new AudioClip[0];
        [Tooltip("Any other ground (and terrain layers not listed).")]
        [SerializeField] private AudioClip[] _default = new AudioClip[0];

        [Tooltip("The soft thud of the foot itself, under the surface's sound (not on stone or in water).")]
        [SerializeField] private AudioClip[] _body = new AudioClip[0];
        [Tooltip("Evens the clips out in loudness (NAV > Audio > Tune Footsteps measures them).")]
        [SerializeField] private List<ClipGain> _gains = new();

        [System.Serializable]
        public class ClipGain
        {
            public AudioClip Clip;
            [Range(0f, 1f)] public float Gain = 1f;
        }

        private Dictionary<AudioClip, float> _gainOf;

        public AudioClip[] Body => _body;

        public bool HasBody(AudioClip[] surface) => surface != _water && surface != _stone;

        public float GainOf(AudioClip clip)
        {
            if (_gainOf == null)
            {
                _gainOf = new Dictionary<AudioClip, float>();
                foreach (ClipGain one in _gains)
                {
                    if (one.Clip != null)
                    {
                        _gainOf[one.Clip] = one.Gain;
                    }
                }
            }

            return _gainOf.TryGetValue(clip, out float gain) ? gain : 1f;
        }

        private void OnEnable() => _gainOf = null;

        public AudioClip[] Wood => _wood;
        public AudioClip[] Stone => _stone;
        public AudioClip[] Water => _water;
        public AudioClip[] Default => _default;

        public AudioClip[] ForTerrainLayer(TerrainLayer layer)
        {
            foreach (TerrainSurface surface in _terrain)
            {
                if (surface.Layer == layer && surface.Clips.Length > 0)
                {
                    return surface.Clips;
                }
            }

            return _default;
        }
    }
}
