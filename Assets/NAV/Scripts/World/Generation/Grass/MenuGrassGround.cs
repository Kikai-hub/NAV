using System.Collections.Generic;
using UnityEngine;

namespace NAV.World.Generation.Grass
{
    /// <summary>
    /// The game's grass in the main menu (developer, 2026-12-20: "меню уже старое"): grows the GPU grass over the
    /// menu's terrain, leaving the listed round spots bare (the fire, the house, the path). Set up by
    /// NAV > UI > Build Main Menu Diorama.
    /// </summary>
    public class MenuGrassGround : MonoBehaviour, IGrassGround
    {
        [SerializeField] private Terrain _terrain;
        [SerializeField] private GpuGrassProfile _profile;
        [SerializeField, Range(0f, 1f)] private float _density = 0.75f;
        [Tooltip("x, y = the spot (world x, z); z = radius without grass.")]
        [SerializeField] private Vector3[] _bare = new Vector3[0];

        private float[,,] _alpha;

        private void OnEnable()
        {
            if (_terrain == null || _profile == null || !_profile.IsValid(out _))
            {
                return;
            }

            TerrainData data = _terrain.terrainData;
            _alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            if (!TryGetComponent(out GpuGrassRenderer renderer))
            {
                renderer = gameObject.AddComponent<GpuGrassRenderer>();
            }

            renderer.Begin(this, _profile, 1112);
        }

        public float GpuGrassAt(float x, float z)
        {
            Vector3 origin = _terrain.transform.position;
            Vector3 size = _terrain.terrainData.size;
            if (x < origin.x || z < origin.z || x > origin.x + size.x || z > origin.z + size.z)
            {
                return 0f;
            }

            float density = _density;
            foreach (Vector3 spot in _bare)
            {
                float distance = Vector2.Distance(new Vector2(x, z), new Vector2(spot.x, spot.y));
                density *= Mathf.Clamp01((distance - spot.z) / 1.2f);
            }

            return density;
        }

        public float GroundHeight(float x, float z) => _terrain.SampleHeight(new Vector3(x, 0f, z)) + _terrain.transform.position.y;

        public bool GroundLayersAt(float x, float z, List<TerrainLayer> layers, List<float> weights)
        {
            if (_alpha == null)
            {
                return false;
            }

            Vector3 origin = _terrain.transform.position;
            Vector3 size = _terrain.terrainData.size;
            int ix = Mathf.Clamp(Mathf.RoundToInt((x - origin.x) / size.x * (_alpha.GetLength(1) - 1)), 0, _alpha.GetLength(1) - 1);
            int iz = Mathf.Clamp(Mathf.RoundToInt((z - origin.z) / size.z * (_alpha.GetLength(0) - 1)), 0, _alpha.GetLength(0) - 1);
            TerrainLayer[] all = _terrain.terrainData.terrainLayers;
            for (int l = 0; l < all.Length; l++)
            {
                if (_alpha[iz, ix, l] > 0.001f)
                {
                    layers.Add(all[l]);
                    weights.Add(_alpha[iz, ix, l]);
                }
            }

            return layers.Count > 0;
        }

        private readonly List<TerrainLayer> _layers = new();
        private readonly List<float> _weights = new();

        public bool GroundColorAt(float x, float z, System.Func<TerrainLayer, Color> colourOf, out Color colour)
        {
            _layers.Clear();
            _weights.Clear();
            colour = Color.black;
            if (!GroundLayersAt(x, z, _layers, _weights))
            {
                return false;
            }

            for (int i = 0; i < _layers.Count; i++)
            {
                colour += colourOf(_layers[i]) * _weights[i];
            }

            return true;
        }
    }
}
