using UnityEngine;
using NAV.Gameplay.Building;
using NAV.Gameplay.Player;
using NAV.Gameplay.Environment;
using NAV.Core.Settings;

namespace NAV.Presentation.Camera
{
    public class ThirdPersonCameraController : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private Transform _target;
        [SerializeField] private float _distance = 4.5f;
        [Tooltip("Nearest and farthest (m) the mouse wheel takes the camera.")]
        [SerializeField] private Vector2 _zoomLimits = new(1.8f, 7.5f);
        [Tooltip("Metres per notch of the wheel.")]
        [SerializeField, Min(0.05f)] private float _zoomStep = 0.6f;
        [SerializeField] private float _minPitch = -60f;
        [SerializeField] private float _maxPitch = 80f;
        [SerializeField] private float _sensitivity = 0.12f;
        [Tooltip("Layer of the world's trees/rocks/ore - culled at the player's Object Draw Distance setting.")]
        [SerializeField] private string _resourceLayerName = "WorldResource";

        [Header("Collision")]
        [Tooltip("What the camera can't pass through (terrain, trees, rocks, buildings). Characters, creatures, items and triggers are always ignored.")]
        [SerializeField] private LayerMask _collisionLayers = ~0;
        [Tooltip("Radius of the camera's collision sphere (m) - keeps the near plane out of walls.")]
        [SerializeField, Min(0.05f)] private float _collisionRadius = 0.2f;
        [Tooltip("Closest the camera comes to the target when pushed in (m).")]
        [SerializeField, Min(0f)] private float _minDistance = 0.05f;
        [Tooltip("How fast (m/s) the camera eases back out once nothing is in the way.")]
        [SerializeField, Min(0.1f)] private float _returnSpeed = 6f;
        [Tooltip("Height (m) the camera keeps above the ground under it.")]
        [SerializeField, Min(0f)] private float _groundClearance = 0.35f;

        private const float WaterClearance = 0.25f;
        private const float TouchGap = 0.12f;
        private const float CloseNearPlane = 0.08f;
        // Nearer to the head than this the body would fill the picture: only its shadow is drawn.
        private const float HideBodyDistance = 0.65f;
        private const float ShowBodyDistance = 0.8f;
        private readonly RaycastHit[] _hits = new RaycastHit[64];
        private UnityEngine.Camera _camera;
        private float _nearPlane = 0.3f;
        private bool _bodyHidden;
        private readonly System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> _bodyShadows = new();
        private float _currentDistance = -1f;

        public float Yaw => _yaw;
        public float Pitch => _pitch;

        private float _yaw;
        private float _pitch;

        // Where the view looks when the player is placed (spawn, load, respawn, waking up): behind them, a
        // little down from the horizon (2026-12-18: the first frame's camera looked at the sky).
        private const float PlacedPitch = 10f;
        private PlayerMotor _motor;

        /// <summary>Turns the view behind the player, looking at the horizon.</summary>
        public void ResetView()
        {
            Transform player = _motor != null ? _motor.transform : _target;
            _yaw = player.eulerAngles.y;
            _pitch = Mathf.Clamp(PlacedPitch, _minPitch, _maxPitch);
            _currentDistance = -1f;
            _viewDistance = -1f;
        }

        // A conversation's view (VILLAGE_PLAN V5): turned toward the one spoken to, closer in.
        private Transform _focus;
        private float _viewDistance = -1f;
        // A conversation's view is left as gently as it was entered; the wheel answers quickly.
        private bool _easingFocus;
        private const float ZoomPace = 9f;
        private PlayerBuilding _building;
        private const float FocusTurnSpeed = 4f;
        private const float FocusPitch = 8f;
        private const float FocusDistance = 2.6f;
        private const float FocusSideAngle = 28f;

        /// <summary>Turns the view toward someone (over the player's shoulder) until cleared with null.</summary>
        public void SetFocus(Transform focus)
        {
            _focus = focus;
        }

        // Camera shake (a boss's slam, a heavy fall): strongest shake wins, fading out.
        private float _shakeDegrees;
        private float _shakeEnd;
        private float _shakeLength = 1f;

        /// <summary>Shakes the view for a moment - degrees of wobble at the start, fading to
        /// nothing over seconds. A stronger shake replaces a weaker one still running.</summary>
        public void AddShake(float degrees, float seconds)
        {
            float remaining = CurrentShake();
            if (degrees < remaining)
            {
                return;
            }

            _shakeDegrees = degrees;
            _shakeLength = Mathf.Max(0.05f, seconds);
            _shakeEnd = Time.time + _shakeLength;
        }

        private float CurrentShake()
        {
            float left = _shakeEnd - Time.time;
            return left > 0f ? _shakeDegrees * (left / _shakeLength) : 0f;
        }

        private void Awake()
        {
            if (_inputHandler == null || _target == null)
            {
                Debug.LogError($"{nameof(ThirdPersonCameraController)} on '{name}' is missing a required reference (InputHandler/Target).", this);
                enabled = false;
                return;
            }

            Vector3 offset = transform.position - _target.position;
            if (offset.sqrMagnitude > 0.0001f)
            {
                Quaternion lookRotation = Quaternion.LookRotation(-offset.normalized);
                Vector3 initialEuler = lookRotation.eulerAngles;
                _yaw = initialEuler.y;
            }

            // Never from the scene camera's offset - the player is lifted onto the terrain after this and the
            // camera ended up below them, looking at the sky.
            _pitch = Mathf.Clamp(PlacedPitch, _minPitch, _maxPitch);
            _motor = _inputHandler.GetComponent<PlayerMotor>();
            _building = _inputHandler.GetComponent<PlayerBuilding>();
            if (GameSettings.Current.CameraDistance > 0f)
            {
                _distance = Mathf.Clamp(GameSettings.Current.CameraDistance, _zoomLimits.x, _zoomLimits.y);
            }

            _camera = GetComponent<UnityEngine.Camera>();
            if (_camera != null)
            {
                _nearPlane = _camera.nearClipPlane;
            }

            // Trees the camera ends up inside are drawn as shadow only (2026-11-18).
            var canopy = GetComponent<CanopyCameraFade>();
            if (canopy == null)
            {
                canopy = gameObject.AddComponent<CanopyCameraFade>();
            }

            canopy.Target = _target;
        }

        private void OnEnable()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (_motor != null)
            {
                _motor.Placed += ResetView;
            }

            if (_inputHandler != null)
            {
                _inputHandler.CyclePreviousPerformed += ZoomIn;
                _inputHandler.CycleNextPerformed += ZoomOut;
            }
        }

        private void OnDisable()
        {
            if (_motor != null)
            {
                _motor.Placed -= ResetView;
            }

            if (_inputHandler != null)
            {
                _inputHandler.CyclePreviousPerformed -= ZoomIn;
                _inputHandler.CycleNextPerformed -= ZoomOut;
            }

            if (_zoomed)
            {
                _zoomed = false;
                GameSettings.Current.CameraDistance = _distance;
                GameSettings.Save();
            }

            HideBody(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // ---- The wheel (the developer, 2026-12-28): nearer and farther between two limits. While building or placing a
        // house it goes through the pieces instead; the distance is kept in the player's settings. ----

        private bool _zoomed;

        private void ZoomIn() => Zoom(-_zoomStep);

        private void ZoomOut() => Zoom(_zoomStep);

        private void Zoom(float metres)
        {
            if (_inputHandler.MenuOpen || _focus != null || (_building != null && _building.IsBuildModeActive)
                || NAV.Gameplay.Settlements.Housing.BlueprintPlacer.IsPlacing)
            {
                return;
            }

            _distance = Mathf.Clamp(_distance + metres, _zoomLimits.x, _zoomLimits.y);
            _zoomed = true;
        }

        private void HideBody(bool hide)
        {
            if (hide == _bodyHidden || _motor == null)
            {
                return;
            }

            _bodyHidden = hide;
            if (!hide)
            {
                foreach (var entry in _bodyShadows)
                {
                    if (entry.Key != null)
                    {
                        entry.Key.shadowCastingMode = entry.Value;
                    }
                }

                _bodyShadows.Clear();
                return;
            }

            foreach (Renderer part in _motor.GetComponentsInChildren<Renderer>())
            {
                _bodyShadows[part] = part.shadowCastingMode;
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        private void Start()
        {
            ApplySettings();
            GameSettings.Changed += ApplySettings;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplySettings;
        }

        /// <summary>Field of view and object draw distance from the player's settings
        /// (sensitivity and invert are read every frame in LateUpdate).</summary>
        private void ApplySettings()
        {
            var camera = GetComponent<UnityEngine.Camera>();
            if (camera == null)
            {
                return;
            }

            camera.fieldOfView = Mathf.Clamp(GameSettings.Current.FieldOfView, 40f, 100f);

            // Nothing is drawn past the view distance - AtmosphereFog closes the fog in fully
            // there, so the edge is never seen. A little extra so the clip sits inside full fog.
            float view = GameSettings.Current.EffectiveViewDistance;
            camera.farClipPlane = view * 1.05f;

            // Trees/rocks/ore (the WorldResource layer WorldGenerator streams) exist only in the
            // chunks loaded around the player - the Object Draw Distance setting decides how far
            // that is - and are drawn as far as any loaded chunk reaches; past it the far-plane
            // impostors take over. Spherical, so turning the camera doesn't make them pop.
            int resourceLayer = LayerMask.NameToLayer(_resourceLayerName);
            if (resourceLayer >= 0)
            {
                float[] distances = camera.layerCullDistances;
                distances[resourceLayer] = Mathf.Min(view, NAV.World.Generation.WorldGenerator.ResourceDrawDistance(GameSettings.Current));
                camera.layerCullDistances = distances;
                // Only the built-in renderer supports spherical culling; under URP setting it just
                // logs a warning every time (URP culls by plane distance either way).
                if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null)
                {
                    camera.layerCullSpherical = true;
                }
            }
        }

        private void LateUpdate()
        {
            Vector2 look = _inputHandler.LookInput;
            float sensitivity = _sensitivity * Mathf.Max(0.05f, GameSettings.Current.MouseSensitivity);
            float invert = GameSettings.Current.InvertY ? -1f : 1f;
            _yaw += look.x * sensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * sensitivity * invert, _minPitch, _maxPitch);
            float distanceLimit = _distance;
            if (_focus != null)
            {
                Vector3 toFocus = _focus.position - _target.position;
                toFocus.y = 0f;
                if (toFocus.sqrMagnitude > 0.01f)
                {
                    float wantedYaw = Quaternion.LookRotation(toFocus).eulerAngles.y + FocusSideAngle;
                    float ease = 1f - Mathf.Exp(-FocusTurnSpeed * Time.unscaledDeltaTime);
                    _yaw = Mathf.LerpAngle(_yaw, wantedYaw, ease);
                    _pitch = Mathf.Lerp(_pitch, FocusPitch, ease);
                }

                distanceLimit = Mathf.Min(_distance, FocusDistance);
            }

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            // Eases in to the conversation's closer view and back out after it.
            _easingFocus = _focus != null || (_easingFocus && Mathf.Abs(_viewDistance - distanceLimit) > 0.05f);
            _viewDistance = _viewDistance < 0f ? distanceLimit
                : _easingFocus ? Mathf.MoveTowards(_viewDistance, distanceLimit, _returnSpeed * 0.5f * Time.unscaledDeltaTime)
                : Mathf.Lerp(_viewDistance, distanceLimit, 1f - Mathf.Exp(-ZoomPace * Time.unscaledDeltaTime));
            Vector3 pivot = Pivot();
            float reach = Mathf.Min(_viewDistance, CollideDistance(pivot, rotation));
            Vector3 position = pivot - rotation * Vector3.forward * reach;
            if (_camera != null)
            {
                // With something close behind it the picture's corners would poke through the wall.
                _camera.nearClipPlane = reach < _viewDistance - 0.05f || (pivot - _target.position).sqrMagnitude > 0.0025f ? CloseNearPlane : _nearPlane;
            }

            float fromHead = Vector3.Distance(position, Head);
            HideBody(fromHead < (_bodyHidden ? ShowBodyDistance : HideBodyDistance));

            float shake = CurrentShake();
            if (shake > 0f)
            {
                // Rough, quick wobble on top of where the player looks (the orbit stays put).
                float t = Time.time * 28f;
                rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * shake,
                    (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * shake,
                    (Mathf.PerlinNoise(t, 5.1f) - 0.5f) * shake);
            }

            // Never below the water surface (no underwater view yet) - a swimmer looking up keeps
            // the camera on the surface instead of seeing the lake bed from below.
            if (WaterBody.TryGetSurface(position, out float waterHeight) && position.y < waterHeight + WaterClearance)
            {
                position.y = waterHeight + WaterClearance;
            }

            transform.position = position;
            transform.rotation = rotation;
        }

        /// <summary>The point the camera goes round: over the shoulder, but not on the other side of a wall the
        /// player stands beside - drawn in towards the head as far as that takes.</summary>
        private Vector3 Pivot()
        {
            Vector3 shoulder = _target.position;
            Vector3 head = Head;
            Vector3 offset = shoulder - head;
            float length = offset.magnitude;
            return length < 0.01f ? shoulder : head + offset / length * ClearDistance(head, offset / length, length);
        }

        private Vector3 Head
        {
            get
            {
                Vector3 body = _motor != null ? _motor.transform.position : _target.position;
                return new Vector3(body.x, _target.position.y, body.z);
            }
        }

        /// <summary>How far from origin along direction there is room for the camera, up to distance.</summary>
        private float ClearDistance(Vector3 origin, Vector3 direction, float distance)
        {
            float allowed = distance;
            int count = Physics.SphereCastNonAlloc(origin, _collisionRadius, direction, _hits, distance, _collisionLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (Ignored(hit.collider))
                {
                    continue;
                }

                if (hit.distance > 0f)
                {
                    allowed = Mathf.Min(allowed, hit.distance);
                }
                else if (hit.collider.Raycast(new Ray(origin, direction), out RaycastHit ahead, distance))
                {
                    // Touching it from the start (hugging a wall): only what lies straight ahead counts.
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, ahead.distance - TouchGap));
                }
            }

            // A thin shell (a gable, a tent roof) isn't met from its inner side - look back from outside.
            count = Physics.RaycastNonAlloc(origin + direction * allowed, -direction, _hits, allowed, _collisionLayers, QueryTriggerInteraction.Ignore);
            float back = 0f;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider is MeshCollider { convex: false } && !Ignored(_hits[i].collider))
                {
                    back = Mathf.Max(back, _hits[i].distance + TouchGap);
                }
            }

            return Mathf.Max(0f, allowed - back);
        }

        /// <summary>How far behind the pivot the camera can be: pulled in at once in front of
        /// the ground or anything solid between them, eased back
        /// out when the way is clear. Never under the terrain either.</summary>
        private float CollideDistance(Vector3 origin, Quaternion rotation)
        {
            Vector3 back = -(rotation * Vector3.forward);
            float allowed = ClearDistance(origin, back, _distance);

            // The terrain under the camera point (a sphere cast can slip through a terrain seam).
            for (float d = allowed; d > _minDistance; d -= 0.25f)
            {
                Vector3 point = origin + back * d;
                Terrain terrain = TerrainAt(point);
                if (terrain == null || point.y >= terrain.SampleHeight(point) + terrain.transform.position.y + _groundClearance)
                {
                    break;
                }

                allowed = d - 0.25f;
            }

            allowed = Mathf.Max(_minDistance, allowed);
            _currentDistance = _currentDistance < 0f || allowed < _currentDistance
                ? allowed
                : Mathf.MoveTowards(_currentDistance, allowed, _returnSpeed * Time.deltaTime);
            return _currentDistance;
        }

        /// <summary>The player, creatures, loose items and anything moving don't push the camera.</summary>
        private bool Ignored(Collider collider)
        {
            if (collider.transform.IsChildOf(_target.root) || collider is CharacterController)
            {
                return true;
            }

            if (collider.attachedRigidbody != null && !collider.attachedRigidbody.isKinematic)
            {
                return true;
            }

            return collider.GetComponentInParent<NAV.Gameplay.Combat.IDamageable>() != null;
        }

        private static Terrain TerrainAt(Vector3 point)
        {
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                Vector3 origin = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (point.x >= origin.x && point.z >= origin.z && point.x < origin.x + size.x && point.z < origin.z + size.z)
                {
                    return terrain;
                }
            }

            return null;
        }
    }
}
