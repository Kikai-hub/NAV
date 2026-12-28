using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using NAV.Gameplay.AI;
using NAV.Gameplay.Building;
using NAV.Gameplay.Player;
using NAV.World.Weather;

namespace NAV.Presentation.Weather
{
    /// <summary>
    /// What the screen-space snow (SnowCoverFeature) needs from the scene, kept up to date only while
    /// snow lies (stage 1b N4, 2026-12-04):
    ///  - characters - the player and every creature, ragdolls included - get the NoSnow rendering
    ///    layer bit on their renderers (re-checked every second: new creatures, armour put on), so the
    ///    snow pass leaves them as they are; rendering layers don't touch physics or the camera;
    ///  - the roof height map: building pieces near the camera drawn from straight above, keeping the
    ///    highest built height per texel (Hidden/NAV/SnowRoofHeight); the snow pass leaves bare
    ///    whatever lies clearly below a roof - floors and the ground inside a house. Redrawn when the
    ///    camera moved far enough or the number of pieces changed.
    /// </summary>
    public class SnowSurfaces : MonoBehaviour
    {
        /// <summary>Rendering layer bit of renderers the snow never covers.</summary>
        public const uint NoSnowRenderingLayer = 1u << 7;

        private static readonly int RoofMapId = Shader.PropertyToID("_NAV_SnowRoofMap");
        private static readonly int RoofViewProjectionId = Shader.PropertyToID("_NAV_SnowRoofVP");
        private static readonly int RoofOnId = Shader.PropertyToID("_NAV_SnowRoofOn");

        [SerializeField] private Shader _roofShader;
        [Tooltip("Side of the square around the camera the roof map covers (m).")]
        [SerializeField, Min(16f)] private float _roofArea = 128f;
        [SerializeField, Range(64, 1024)] private int _roofResolution = 512;
        [Tooltip("Redraw the roof map once the camera moved this far (m).")]
        [SerializeField, Min(1f)] private float _redrawDistance = 12f;

        private const float MarkInterval = 1f;

        private readonly List<Renderer> _renderers = new();
        private readonly List<MeshFilter> _filters = new();
        private Material _roofMaterial;
        private RenderTexture _roofMap;
        private CommandBuffer _commands;
        private float _nextMark;
        private Vector3 _roofCentre = new(float.MaxValue, 0f, 0f);
        private int _roofPieces = -1;
        private float _nextRoofCheck;
        private readonly Dictionary<Terrain, float> _hiddenDetails = new();

        [Tooltip("Snow cover from which terrain detail plants (tufts, ferns, flowers) are hidden under it.")]
        [SerializeField, Range(0f, 1f)] private float _hideDetailsAt = 0.45f;

        private void OnEnable()
        {
            if (_roofShader == null)
            {
                _roofShader = Shader.Find("Hidden/NAV/SnowRoofHeight");
            }

            if (_roofShader != null)
            {
                _roofMaterial = new Material(_roofShader) { name = "Snow Roof Height (runtime)", hideFlags = HideFlags.DontSave };
            }

            _commands = new CommandBuffer { name = "NAV Snow Roof Map" };
            Shader.SetGlobalFloat(RoofOnId, 0f);
        }

        private void OnDisable()
        {
            UpdateTerrainDetails(false);
            Shader.SetGlobalFloat(RoofOnId, 0f);
            _commands?.Release();
            _commands = null;
            if (_roofMap != null)
            {
                _roofMap.Release();
                Destroy(_roofMap);
                _roofMap = null;
            }

            if (_roofMaterial != null)
            {
                Destroy(_roofMaterial);
            }

            _roofPieces = -1;
        }

        private void LateUpdate()
        {
            SnowCover snow = SnowCover.Instance;
            UpdateTerrainDetails((snow != null && snow.Cover >= _hideDetailsAt) || !NAV.World.Seasons.SeasonSystem.PlantsGrow);
            if (snow == null || snow.Cover <= 0.001f)
            {
                return;
            }

            if (Time.unscaledTime >= _nextMark)
            {
                _nextMark = Time.unscaledTime + MarkInterval;
                MarkCharacters();
            }

            if (Time.unscaledTime >= _nextRoofCheck)
            {
                _nextRoofCheck = Time.unscaledTime + 0.25f;
                UpdateRoofMap();
            }
        }

        // Detail plants (the field flowers) off under deep snow and from autumn to spring: their draw distance to 0 (no rebuild), the old one kept per tile;
        // tiles streamed in meanwhile are hidden too.
        private void UpdateTerrainDetails(bool hide)
        {
            if (hide)
            {
                foreach (Terrain terrain in Terrain.activeTerrains)
                {
                    if (terrain != null && !_hiddenDetails.ContainsKey(terrain))
                    {
                        _hiddenDetails[terrain] = terrain.detailObjectDistance;
                        terrain.detailObjectDistance = 0f;
                    }
                }

                return;
            }

            if (_hiddenDetails.Count == 0)
            {
                return;
            }

            foreach (KeyValuePair<Terrain, float> hidden in _hiddenDetails)
            {
                if (hidden.Key != null)
                {
                    hidden.Key.detailObjectDistance = hidden.Value;
                }
            }

            _hiddenDetails.Clear();
        }

        private void MarkCharacters()
        {
            foreach (Creature creature in Creature.All)
            {
                if (creature != null)
                {
                    Mark(creature.gameObject);
                }
            }

            PlayerMotor player = FindAnyObjectByType<PlayerMotor>();
            if (player != null)
            {
                Mark(player.gameObject);
            }
        }

        private void Mark(GameObject root)
        {
            root.GetComponentsInChildren(true, _renderers);
            foreach (Renderer renderer in _renderers)
            {
                if ((renderer.renderingLayerMask & NoSnowRenderingLayer) == 0)
                {
                    renderer.renderingLayerMask |= NoSnowRenderingLayer;
                }
            }
        }

        private void UpdateRoofMap()
        {
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (camera == null || _roofMaterial == null)
            {
                return;
            }

            Vector3 at = camera.transform.position;
            Vector3 moved = at - _roofCentre;
            moved.y = 0f;
            int pieces = BuildingPiece.AllPieces.Count;
            if (moved.magnitude < _redrawDistance && pieces == _roofPieces)
            {
                return;
            }

            _roofPieces = pieces;
            // Snapped to the texel grid, so a redraw never shifts what is under a roof by a fraction.
            float texel = _roofArea / _roofResolution;
            _roofCentre = new Vector3(Mathf.Round(at.x / texel) * texel, 0f, Mathf.Round(at.z / texel) * texel);
            DrawRoofMap();
        }

        private void DrawRoofMap()
        {
            if (_roofMap == null)
            {
                GraphicsFormat format = SystemInfo.IsFormatSupported(GraphicsFormat.R32_SFloat, GraphicsFormatUsage.Blend)
                    ? GraphicsFormat.R32_SFloat : GraphicsFormat.R16_SFloat;
                _roofMap = new RenderTexture(_roofResolution, _roofResolution, format, GraphicsFormat.None)
                {
                    name = "NAV Snow Roof Map",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                _roofMap.Create();
            }

            // Straight down onto the square round the camera; up on the map = +Z in the world.
            float half = _roofArea * 0.5f;
            const float Top = 4000f;
            Matrix4x4 view = Matrix4x4.TRS(new Vector3(_roofCentre.x, Top, _roofCentre.z), Quaternion.Euler(90f, 0f, 0f), new Vector3(1f, 1f, -1f)).inverse;
            Matrix4x4 projection = Matrix4x4.Ortho(-half, half, -half, half, 0.1f, Top * 2f);

            _commands.Clear();
            _commands.SetRenderTarget(_roofMap);
            _commands.ClearRenderTarget(false, true, new Color(-100000f, 0f, 0f, 0f));
            _commands.SetViewProjectionMatrices(view, projection);

            int drawn = 0;
            float reach = half + 20f;
            foreach (BuildingPiece piece in BuildingPiece.AllPieces)
            {
                if (piece == null)
                {
                    continue;
                }

                Vector3 offset = piece.transform.position - _roofCentre;
                if (Mathf.Abs(offset.x) > reach || Mathf.Abs(offset.z) > reach)
                {
                    continue;
                }

                piece.GetComponentsInChildren(false, _filters);
                foreach (MeshFilter filter in _filters)
                {
                    Mesh mesh = filter.sharedMesh;
                    if (mesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled)
                    {
                        continue;
                    }

                    for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    {
                        _commands.DrawMesh(mesh, filter.transform.localToWorldMatrix, _roofMaterial, submesh, 0);
                    }

                    drawn++;
                }
            }

            Graphics.ExecuteCommandBuffer(_commands);

            // The snow shader maps world positions with the plain (not GPU-flipped) matrices: a texture
            // rendered this way is read with uv = clip * 0.5 + 0.5 on every platform.
            Shader.SetGlobalTexture(RoofMapId, _roofMap);
            Shader.SetGlobalMatrix(RoofViewProjectionId, projection * view);
            Shader.SetGlobalFloat(RoofOnId, drawn > 0 ? 1f : 0f);
        }
    }
}
