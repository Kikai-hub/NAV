using UnityEngine;
using NAV.Gameplay.Environment;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Stats;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// The player's movement (CharacterController): walk/sprint/crouch/wade/swim, turning, jumps.
    /// Sprint, crouch and swim speed, jump height and the crouched visibility (stealth) go through
    /// the modifier pipeline (PlayerStats, MODIFIER_PIPELINE_PLAN step P4) when the player has one.
    /// A jump on land costs stamina (PlayerStaminaStats Jump Stamina Cost, decided 2026-12-06,
    /// GDD §7.4a): without enough stamina the player doesn't jump. Swimming up onto a bank is free.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour, NAV.Gameplay.AI.IStealthTarget
    {
        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private PlayerMovementStats _stats;
        [SerializeField] private PlayerStamina _stamina;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private PlayerInventory _inventory;
        [Tooltip("How quickly the body turns to the camera's direction for an attack/block (seconds) - much snappier than the movement turn, so the swing goes where the player looks.")]
        [SerializeField, Min(0.01f)] private float _aimTurnSmoothTime = 0.05f;

        [Header("Water")]
        [Tooltip("Feet this deep under the surface (m) = swimming: the body floats with the head above water.")]
        [SerializeField, Min(0.3f)] private float _swimDepth = 1.1f;
        [SerializeField, Range(0.1f, 1f)] private float _swimSpeedMultiplier = 0.55f;
        [Tooltip("Speed lost wading, at the deepest point before swimming (0.4 = 40% slower).")]
        [SerializeField, Range(0f, 0.9f)] private float _wadeSlowdown = 0.4f;
        [Tooltip("How hard the water pulls a swimmer back to floating height (1/s).")]
        [SerializeField, Min(0.5f)] private float _buoyancy = 4f;
        [Tooltip("Jump out of the water (m/s up) - to climb onto a bank.")]
        [SerializeField, Min(0f)] private float _swimJumpSpeed = 3.5f;

        [Header("Crouch (hold Ctrl, 2026-11-14)")]
        [SerializeField, Range(0.2f, 1f)] private float _crouchSpeedMultiplier = 0.5f;
        [Tooltip("How far creatures notice a crouching player, as a share of the usual distance.")]
        [SerializeField, Range(0.1f, 1f)] private float _crouchVisibility = 0.5f;

        public bool IsGrounded { get; private set; }

        // 2026-12-18 ("каждый раз ... пауза ... и при спавне анимация показывает прыжок"): CharacterController
        // .isGrounded is only true after a Move that touched the ground - a paused frame (deltaTime 0) or the
        // first frames after a teleport read "in the air", and the animator jumped.
        private const float AirGraceSeconds = 0.25f;
        private float _airTime;
        private bool _jumpedSinceGrounded;

        /// <summary>For the body's look (animator, foot IK): on the ground, or off it only a moment without
        /// having jumped (a step down, a teleport, a pause) - no fall pose for that.</summary>
        public bool LooksGrounded => IsGrounded || (!_jumpedSinceGrounded && _airTime < AirGraceSeconds);

        /// <summary>The player was put somewhere on purpose (spawn, load, respawn, waking up) - the camera
        /// turns behind them, looking at the horizon.</summary>
        public event System.Action Placed;

        /// <summary>Crouched: while Ctrl is held (sprinting or swimming stands up).</summary>
        public bool IsCrouching { get; private set; }

        /// <summary>Creatures notice the player at this share of their usual distances (IStealthTarget).
        /// Stealth modifiers (Sneak skill and perks) act on the crouched share only.</summary>
        public float Visibility => IsCrouching ? PlayerStats.Read(_playerStats, StatId.Stealth, _crouchVisibility) : 1f;

        /// <summary>Fires when a jump on land actually happens (grounded, stamina paid) - for the Jump skill.</summary>
        public event System.Action Jumped;

        private PlayerStats _playerStats;

        // Values before modifiers - the dev console's `stat` bases.
        public float BaseSprintSpeed => _stats.SprintSpeedMultiplier;
        public float BaseCrouchSpeed => _crouchSpeedMultiplier;
        public float BaseSwimSpeed => _swimSpeedMultiplier;
        public float BaseJumpHeight => _stats.JumpHeight;
        public float BaseCrouchVisibility => _crouchVisibility;

        /// <summary>Floating in deep water (see Swim Depth).</summary>
        public bool IsSwimming { get; private set; }

        /// <summary>How deep the feet are under the water surface (0 out of water).</summary>
        public float WaterDepth { get; private set; }

        // Leaving the swim takes a little shallower water than entering it, so standing right at
        // the threshold doesn't flicker between wading and swimming.
        private const float SwimExitHysteresis = 0.2f;
        private const float FloatBobHeight = 0.04f;
        // m/s² the water changes a swimmer's vertical speed by.
        private const float WaterDrag = 15f;
        private const float WaterEntryDrag = 40f;
        public float CurrentSpeed { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsOverloaded { get; private set; }

        /// <summary>In a dodge roll (PlayerDodge): the way it goes is settled, input waits.</summary>
        public bool IsRolling { get; private set; }

        private Vector3 _rollDirection;
        private float _rollDistance;
        private float _rollSeconds;
        private float _rollTime;
        // Quicker at first than at the end, when the body gets up: 1.3 of its mean speed down to 0.7.
        private const float RollStartPace = 1.3f;
        private const float RollEndPace = 0.7f;
        private const float RollTurnSmoothTime = 0.03f;

        /// <summary>Carries the body this far in this direction, whatever is pressed meanwhile.</summary>
        public void BeginRoll(Vector3 direction, float distance, float seconds)
        {
            IsRolling = true;
            _rollDirection = direction;
            _rollDistance = distance;
            _rollSeconds = Mathf.Max(0.05f, seconds);
            _rollTime = 0f;
        }

        /// <summary>World-space move direction this frame (camera-relative input, length 0..1) -
        /// what the locomotion animation reads in the body's own space.</summary>
        public Vector3 MoveDirection { get; private set; }

        /// <summary>True while the body is held facing the camera's direction (FaceAim - an
        /// attack or a raised block).</summary>
        public bool IsFacingAim => Time.time < _faceAimUntil;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _rotationVelocity;
        private bool _jumpQueued;
        private float _faceAimUntil;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _playerStats = GetComponent<PlayerStats>();

            if (_inputHandler == null || _stats == null || _stamina == null || _cameraTransform == null || _inventory == null)
            {
                Debug.LogError($"{nameof(PlayerMotor)} on '{name}' is missing a required reference (InputHandler/Stats/Stamina/CameraTransform/Inventory).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.JumpRequested += HandleJumpRequested;
            }
        }

        private void OnDisable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.JumpRequested -= HandleJumpRequested;
            }
        }

        private void HandleJumpRequested()
        {
            _jumpQueued = true;
        }

        /// <summary>Turns the body to the camera's direction and keeps it there for seconds (an
        /// attack, a raised block). Calls extend, never shorten, the current hold.</summary>
        public void FaceAim(float seconds)
        {
            _faceAimUntil = Mathf.Max(_faceAimUntil, Time.time + seconds);
        }

        /// <summary>Moves the player directly to a position/rotation (e.g. PlayerDeath's
        /// respawn) - CharacterController fights a plain transform.position set while enabled,
        /// so this briefly disables it around the move. Also zeroes vertical velocity so the
        /// player doesn't immediately fall through/launch off the respawn point using
        /// whatever gravity speed they had when they died.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _verticalVelocity = 0f;
            _airTime = 0f;
            _jumpedSinceGrounded = false;
        }

        /// <summary>Teleport, and the view is reset behind the player (spawn, load, respawn, waking up).</summary>
        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            Teleport(position, rotation);
            Placed?.Invoke();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f)
            {
                return; // paused: no move happens, and isGrounded would read false
            }

            IsGrounded = _controller.isGrounded;
            if (IsGrounded)
            {
                _airTime = 0f;
                _jumpedSinceGrounded = false;
            }
            else
            {
                _airTime += Time.deltaTime;
            }

            Vector3 forward = _cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = _cameraTransform.right;
            right.y = 0f;
            right.Normalize();

            Vector2 moveInput = _inputHandler.MoveInput;
            Vector3 moveDirection = forward * moveInput.y + right * moveInput.x;
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            if (IsRolling)
            {
                _rollTime += Time.deltaTime;
                if (_rollTime >= _rollSeconds || IsSwimming)
                {
                    IsRolling = false;
                }
                else
                {
                    moveDirection = _rollDirection;
                    _jumpQueued = false;
                }
            }

            bool hasMoveInput = moveDirection.sqrMagnitude > 0.0001f;
            IsOverloaded = _inventory.Inventory != null && _inventory.Inventory.IsOverloaded;

            bool hasWater = WaterBody.TryGetSurface(transform.position, out float waterSurface);
            WaterDepth = hasWater ? Mathf.Max(0f, waterSurface - transform.position.y) : 0f;
            IsSwimming = WaterDepth >= (IsSwimming ? _swimDepth - SwimExitHysteresis : _swimDepth);

            // Swimming spends stamina slowly and never sprints (at 0 the player drowns - PlayerDrowning).
            if (IsSwimming)
            {
                IsCrouching = false;
                IsSprinting = false;
                _stamina.TickSwim(hasMoveInput, Time.deltaTime);
            }
            else
            {
                // Crouched only while Ctrl is held (the developer, 2026-11-14); sprinting stands up.
                IsCrouching = _inputHandler.CrouchHeld && !(_inputHandler.SprintHeld && hasMoveInput) && !IsRolling;

                IsSprinting = _stamina.TickSprint(_inputHandler.SprintHeld && !IsCrouching && !IsRolling, hasMoveInput, IsOverloaded, Time.deltaTime);
            }

            float speedMultiplier = IsSprinting ? PlayerStats.Read(_playerStats, StatId.SprintSpeed, _stats.SprintSpeedMultiplier) : 1f;
            if (IsOverloaded)
            {
                speedMultiplier *= _stats.OverloadSpeedMultiplier;
            }

            if (IsCrouching)
            {
                speedMultiplier *= PlayerStats.Read(_playerStats, StatId.CrouchSpeed, _crouchSpeedMultiplier);
            }

            if (IsSwimming)
            {
                speedMultiplier *= PlayerStats.Read(_playerStats, StatId.SwimSpeed, _swimSpeedMultiplier);
            }
            else if (WaterDepth > 0f)
            {
                speedMultiplier *= 1f - _wadeSlowdown * Mathf.Clamp01(WaterDepth / _swimDepth);
            }

            float targetSpeed = _stats.WalkSpeed * speedMultiplier;
            if (IsRolling)
            {
                targetSpeed = _rollDistance / _rollSeconds * Mathf.Lerp(RollStartPace, RollEndPace, _rollTime / _rollSeconds);
            }

            MoveDirection = moveDirection;

            // Valheim-style facing: the camera orbits freely (mouse, follows position only) and
            // the body doesn't follow it. Moving turns the body toward where it's going; standing
            // still leaves it as it is (the head looks toward the camera - PlayerAnimator); an
            // attack or a raised block (FaceAim) snaps it to the camera's direction so the swing
            // goes where the player looks.
            bool hasTarget = true;
            float targetYaw = 0f;
            float smoothTime = _stats.RotationSmoothTime;
            if (IsRolling)
            {
                targetYaw = Mathf.Atan2(_rollDirection.x, _rollDirection.z) * Mathf.Rad2Deg;
                smoothTime = RollTurnSmoothTime;
            }
            else if (IsFacingAim)
            {
                targetYaw = _cameraTransform.eulerAngles.y;
                smoothTime = _aimTurnSmoothTime;
            }
            else if (hasMoveInput)
            {
                targetYaw = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
            }
            else
            {
                hasTarget = false;
                _rotationVelocity = 0f;
            }

            if (hasTarget)
            {
                float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref _rotationVelocity, smoothTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            if (IsSwimming)
            {
                // Float: spring back to the height where the head is above water, with a slight
                // bob; a jump pushes up (onto a bank) and the water slows it again.
                float floatHeight = waterSurface - _swimDepth + Mathf.Sin(Time.time * 1.6f) * FloatBobHeight;
                float pull = Mathf.Clamp((floatHeight - transform.position.y) * _buoyancy, -3f, 2f);
                // Eased, not snapped: a jump into deep water dips in (braked hard - about a metre,
                // not to the bottom) and bobs back up.
                float drag = _verticalVelocity < pull ? WaterEntryDrag : WaterDrag;
                _verticalVelocity = Mathf.MoveTowards(_verticalVelocity, pull, drag * Time.deltaTime);
                if (_jumpQueued)
                {
                    _verticalVelocity = _swimJumpSpeed;
                    _jumpQueued = false;
                }
            }
            else
            {
                if (IsGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = _stats.GroundedGravityValue;
                }

                if (_jumpQueued)
                {
                    // Jumping costs stamina; too tired = no jump.
                    if (IsGrounded && _stamina.TrySpendJump())
                    {
                        float height = PlayerStats.Read(_playerStats, StatId.JumpHeight, _stats.JumpHeight);
                        _verticalVelocity = Mathf.Sqrt(-2f * _stats.Gravity * height);
                        _jumpedSinceGrounded = true;
                        Jumped?.Invoke();
                    }
                    _jumpQueued = false;
                }

                _verticalVelocity += _stats.Gravity * Time.deltaTime;
            }

            Vector3 velocity = moveDirection * targetSpeed;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            CurrentSpeed = new Vector2(velocity.x, velocity.z).magnitude;
        }
    }
}
