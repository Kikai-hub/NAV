using System.Collections.Generic;
using NAV.Gameplay.Player;
using NAV.Gameplay.Skills;
using UnityEngine;

namespace NAV.Presentation.Effects
{
    /// <summary>
    /// "Enlightenment" on a skill level-up (2026-12-15, developer: like Valheim's level-up glow, but light coming
    /// down from the sky): a tapered column of warm light falls onto the player, motes drift down inside it, a soft
    /// ring glows on the ground and a point light really lights the hero and the ground for a moment. Everything is
    /// built in code from one shader (NAV/LightBeam) - no textures or prefabs. Follows the player while it plays;
    /// only level gains trigger it (PlayerSkills.LevelChanged also reports levels lost on death).
    /// </summary>
    public sealed class SkillLevelUpGlow : MonoBehaviour
    {
        [SerializeField] private Shader _shader;
        [Tooltip("Seconds the light stays (rises fast, holds, fades out).")]
        [SerializeField, Min(0.5f)] private float _duration = 2.4f;
        // Tuned in play: brighter whitened the column through bloom and hid the hero in it.
        [SerializeField, ColorUsage(false, true)] private Color _colour = new(0.9f, 0.7f, 0.42f, 1f);
        [Tooltip("The motes are small - this many times the column's colour.")]
        [SerializeField, Min(0f)] private float _moteBoost = 4f;
        [SerializeField, Min(1f)] private float _height = 14f;
        [SerializeField] private float _topRadius = 0.35f;
        [SerializeField] private float _bottomRadius = 1.1f;
        [SerializeField, Min(0f)] private float _lightIntensity = 4f;
        [SerializeField, Min(0f)] private int _motes = 45;

        private PlayerSkills _skills;
        private Transform _player;
        private readonly Dictionary<SkillDefinition, int> _known = new();
        private Mesh _beamMesh;
        private Mesh _discMesh;
        private Material _beamMaterial;
        private Material _groundMaterial;
        private Material _moteMaterial;

        private GameObject _root;
        private Light _light;
        private ParticleSystem _motesSystem;
        private Transform _ground;
        private float _started = -100f;

        private void Update()
        {
            if (_skills == null)
            {
                Watch();
            }

            if (_root == null || !_root.activeSelf)
            {
                return;
            }

            float t = (Time.time - _started) / _duration;
            if (t >= 1f || _player == null)
            {
                _root.SetActive(false);
                return;
            }

            // Fast in (first 12 %), holds, eases out over the last 55 %.
            float strength = Mathf.SmoothStep(0f, 1f, t / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f));
            _root.transform.position = _player.position;
            _beamMaterial.SetFloat(IntensityId, strength);
            _groundMaterial.SetFloat(IntensityId, strength);
            _moteMaterial.SetFloat(IntensityId, Mathf.Min(1f, strength * 1.5f));
            _ground.localScale = Vector3.one * Mathf.Lerp(1.2f, 3.2f, Mathf.Sqrt(t));
            _light.intensity = _lightIntensity * strength;
        }

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private void OnDisable()
        {
            if (_skills != null)
            {
                _skills.LevelChanged -= HandleLevel;
                _skills = null;
            }
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root);
            if (_beamMesh != null) Destroy(_beamMesh);
            if (_discMesh != null) Destroy(_discMesh);
            if (_beamMaterial != null) Destroy(_beamMaterial);
            if (_groundMaterial != null) Destroy(_groundMaterial);
            if (_moteMaterial != null) Destroy(_moteMaterial);
        }

        // The player lives in the world scene and may appear after this wakes.
        private void Watch()
        {
            PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
            _skills = motor != null ? motor.GetComponent<PlayerSkills>() : null;
            if (_skills == null)
            {
                return;
            }

            _player = motor.transform;
            _known.Clear();
            _skills.LevelChanged += HandleLevel;
        }

        private void HandleLevel(SkillDefinition skill, int level)
        {
            bool gain = !_known.TryGetValue(skill, out int before) ? level > 0 : level > before;
            _known[skill] = level;
            if (gain)
            {
                Play();
            }
        }

        /// <summary>Plays the light now (also for tests and videos).</summary>
        public void Play()
        {
            if (_player == null && _skills == null)
            {
                Watch();
            }

            if (_player == null || _shader == null)
            {
                return;
            }

            if (_root == null)
            {
                Build();
            }

            _started = Time.time;
            _root.transform.position = _player.position;
            _root.SetActive(true);
            _motesSystem.Clear();
            EmitMotes();
        }

        private void Build()
        {
            _root = new GameObject("Skill Level-Up Light");
            _root.SetActive(false);

            _beamMaterial = NewMaterial(0f);
            _groundMaterial = NewMaterial(1f);
            _moteMaterial = NewMaterial(2f);

            _beamMesh = BeamMesh(_height, _topRadius, _bottomRadius, 28);
            var beam = new GameObject("Beam", typeof(MeshFilter), typeof(MeshRenderer));
            beam.transform.SetParent(_root.transform, false);
            beam.GetComponent<MeshFilter>().sharedMesh = _beamMesh;
            Configure(beam.GetComponent<MeshRenderer>(), _beamMaterial);

            _discMesh = DiscMesh();
            var ground = new GameObject("Ground Glow", typeof(MeshFilter), typeof(MeshRenderer));
            ground.transform.SetParent(_root.transform, false);
            ground.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            ground.GetComponent<MeshFilter>().sharedMesh = _discMesh;
            Configure(ground.GetComponent<MeshRenderer>(), _groundMaterial);
            _ground = ground.transform;

            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(_root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            _light = lightObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = 7f;
            _light.color = new Color(1f, 0.86f, 0.62f);
            _light.shadows = LightShadows.None;
            _light.intensity = 0f;

            var motes = new GameObject("Motes");
            motes.transform.SetParent(_root.transform, false);
            _motesSystem = motes.AddComponent<ParticleSystem>();
            _motesSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _motesSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, _duration);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.7f, 1f), new Color(1f, 0.75f, 0.45f, 0.8f));
            main.maxParticles = Mathf.Max(1, _motes);
            ParticleSystem.EmissionModule emission = _motesSystem.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _motesSystem.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule fade = _motesSystem.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = motes.GetComponent<ParticleSystemRenderer>();
            Configure(renderer, _moteMaterial);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private void EmitMotes()
        {
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < _motes; i++)
            {
                float height = Random.Range(0.3f, 6f);
                float radius = Mathf.Lerp(_bottomRadius, _topRadius, height / _height) * Mathf.Sqrt(Random.value) * 0.85f;
                float angle = Random.value * Mathf.PI * 2f;
                emit.position = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                emit.velocity = new Vector3(Random.Range(-0.08f, 0.08f), -Random.Range(0.5f, 1.4f), Random.Range(-0.08f, 0.08f));
                _motesSystem.Emit(emit, 1);
            }
        }

        private Material NewMaterial(float mode)
        {
            var material = new Material(_shader) { name = "Skill Level-Up Light", hideFlags = HideFlags.DontSave };
            material.SetColor("_Color", mode > 1.5f ? _colour * _moteBoost : _colour);
            material.SetFloat("_Mode", mode);
            material.SetFloat(IntensityId, 0f);
            return material;
        }

        private static void Configure(Renderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        // An open cone frustum standing on the ground: uv.x around, uv.y 0 at the bottom .. 1 at the top.
        private static Mesh BeamMesh(float height, float topRadius, float bottomRadius, int sides)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            const int rings = 8;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float radius = Mathf.Lerp(bottomRadius, topRadius, v);
                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float angle = u * Mathf.PI * 2f;
                    var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    vertices.Add(direction * radius + Vector3.up * (v * height));
                    normals.Add(direction);
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s;
                    int b = a + sides + 1;
                    triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }

            var mesh = new Mesh { name = "Level-Up Beam", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // A flat 1 x 1 quad on the ground (uv 0..1) - scaled by Update.
        private static Mesh DiscMesh()
        {
            var mesh = new Mesh { name = "Level-Up Ground Glow", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new List<Vector3> { new(-0.5f, 0f, -0.5f), new(0.5f, 0f, -0.5f), new(-0.5f, 0f, 0.5f), new(0.5f, 0f, 0.5f) });
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.SetUVs(0, new List<Vector2> { new(0f, 0f), new(1f, 0f), new(0f, 1f), new(1f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
