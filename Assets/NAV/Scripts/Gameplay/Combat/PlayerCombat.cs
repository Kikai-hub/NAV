using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Player;
using NAV.Gameplay.Building;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Items;
using NAV.Gameplay.Stats;

namespace NAV.Gameplay.Combat
{
    /// <summary>
    /// Drives the player's side of melee combat: attacking (contact hit detection + damage +
    /// stamina cost + cooldown) and blocking/parrying incoming damage.
    /// Implements IDamageable itself (rather than PlayerHealth doing so) so block/parry
    /// mitigation has exactly one place to live - PlayerHealth stays the dumb HP store it
    /// already is, this decides how much of an incoming hit actually reaches it.
    /// The weapon used is whatever PlayerEquipment holds in the main hand (its item's
    /// WeaponDefinition), falling back to UnarmedWeapon (fists) when nothing - or a tool
    /// without combat stats, like the hammer - is held.
    ///
    /// An attack starts on input (cooldown + stamina spent, AttackStarted fires so
    /// Presentation plays the weapon's swing). Damage is dealt by contact: while the swing is
    /// striking, each striking capsule (Hitbox Source - the held model's MeleeHitbox and/or the
    /// free fists, following the animated hands) is swept every frame between its previous and
    /// current pose, and whatever it touches is hit - IDamageable targets (creatures, dummies)
    /// take damage, IMeleeHitReceivers (trees, rocks) take a gather-hit - each at most once per
    /// swing. "Striking" comes from the attack animation itself (Hitbox Source's IsStriking -
    /// each combo variant has its own timing); if the source has no strike timing, the
    /// weapon's HitWindowStart..End is used instead. Without a Hitbox Source it falls back to
    /// one camera-ray hit at HitWindowStart.
    ///
    /// Every combat number goes through PlayerStats (modifier pipeline, MODIFIER_PIPELINE_PLAN
    /// step P3) when the player has one: damage (at the hit, with the target's нечисть flag),
    /// attack stamina (computed once per attack), attack speed (cooldown, fallback hit window
    /// and - via SwingSpeed - the animation), reach (extra length added to the striking
    /// capsules and the aim checks), block reduction, block stamina, parry window, armour.
    /// With no modifiers each of them is the weapon's own value.
    /// </summary>
    public class PlayerCombat : MonoBehaviour, IDamageable
    {
        private const int MaxSweepSteps = 12;
        private const int MaxCapsules = 4;
        // A swing whose animation never reports striking (missing state, interrupted) ends here.
        private const float MaxSwingSeconds = 2f;

        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private PlayerStamina _stamina;
        [SerializeField] private Transform _cameraTransform;
        [Tooltip("Optional - source of the held weapon. Without it the player always fights with Unarmed Weapon.")]
        [SerializeField] private PlayerEquipment _equipment;
        [Tooltip("Fists: used whenever the main hand holds nothing with combat stats.")]
        [SerializeField] private WeaponDefinition _unarmedWeapon;
        [Tooltip("Optional - the modifier pipeline (skills, perks, food). Empty = found on this GameObject; none = weapon values as they are.")]
        [SerializeField] private PlayerStats _stats;

        [Header("Hit Detection")]
        [SerializeField] private LayerMask _hitLayers = ~0;
        [Tooltip("Something implementing IMeleeHitboxSource (HeldItemView on the character model) - the weapon/fist capsule swept for contact hits. Empty = camera-ray fallback.")]
        [SerializeField] private MonoBehaviour _hitboxSource;
        [Tooltip("Upper bound on the aim raycast (crosshair target query and the no-hitbox fallback), separate from the weapon's own Range - the ray starts at the camera, but a hit only counts as in range if it's also within Range of the player's own position. Same split PlayerInteractor uses: in third person the camera sits well behind/above the player.")]
        [SerializeField] private float _maxAimDistance = 15f;

        [Tooltip("How much wider (m) than its shape the weapon is against living targets, so a blade that looks like it touched did. Trees, rocks and walls need real contact.")]
        [SerializeField, Range(0f, 0.3f)] private float _livingTargetMargin = 0.1f;
        [Tooltip("Seconds the blade still strikes after the clip's striking part ends: some swings only reach the target as they slow down.")]
        [SerializeField, Range(0f, 0.2f)] private float _followThroughSeconds = 0.05f;

        [Header("Attack Input")]
        [Tooltip("An attack pressed up to this many seconds before the weapon is ready again is remembered and comes out as soon as it is. 0 = such a press is lost.")]
        [SerializeField, Range(0f, 0.6f)] private float _attackBufferSeconds = 0.35f;

        [Header("Block")]
        [Tooltip("Width (degrees) of the front a raised guard covers, centred on where the player looks. Blows from outside it land as if there were no guard.")]
        [SerializeField, Range(30f, 360f)] private float _blockArcDegrees = 180f;

        [Header("Build Mode")]
        [Tooltip("Optional. When assigned, Attack does nothing here while build mode is active - PlayerBuilding owns Attack (placing a piece) in that state instead, matching the existing 'Attack does whatever the current tool/mode says' convention.")]
        [SerializeField] private PlayerBuilding _building;

        // Found on the player; while it is active LMB plants instead of swinging.
        private NAV.Gameplay.Player.PlayerTreePlanting _planting;

        private float _nextAttackTime;
        // A press that came too early: the weapon it was meant for and until when it counts.
        private WeaponDefinition _bufferedWeapon;
        private float _bufferedUntil;
        private float _blockStartTime = -1f;
        // A broken guard stays down until the block button is let go.
        private bool _guardBroken;

        private IMeleeHitboxSource _hitbox;
        private PlayerMotor _motor;

        // How long an attack keeps the body facing the camera's direction (PlayerMotor.FaceAim)
        // at least - covers the wind-up and the strike of every swing.
        private const float AttackFaceAimSeconds = 0.6f;

        // The swing in flight. Its weapon is captured at the start, so switching weapons
        // mid-swing can't change the hit. Null = no swing.
        private WeaponDefinition _swingWeapon;
        private StatQuery _swingQuery;
        private float _swingSpeed = 1f;
        private float _swingExtraReach;
        private float _swingStartTime;
        private bool _swingHasStruck;
        private float _followThrough;
        private bool _swingAimChecked;
        private bool _hasPreviousCapsules;
        private int _previousCount;
        private readonly MeleeCapsule[] _capsules = new MeleeCapsule[MaxCapsules];
        private readonly MeleeCapsule[] _previousCapsules = new MeleeCapsule[MaxCapsules];
        private readonly HashSet<object> _struckThisSwing = new();

        [Header("Buildings")]
        [Tooltip("Share of its damage a weapon that isn't made for it (blade, spear, fist) does to a building piece.")]
        [SerializeField, Range(0f, 1f)] private float _weakBuildingDamage = 0.4f;
        private readonly Collider[] _overlapBuffer = new Collider[16];

        /// <summary>Fires when an attack starts (input accepted, before anything is hit) with
        /// the weapon swung - for animation/audio.</summary>
        public event System.Action<WeaponDefinition> AttackStarted;

        /// <summary>Fires once per swing, when it starts striking (the animation's strike
        /// moment) - whether or not it touches anything. For the swing whoosh.</summary>
        public event System.Action<WeaponDefinition> StrikeStarted;

        /// <summary>Fires for every new contact a swing makes (once per target per swing) -
        /// for hit particles, sounds and the target's flinch.</summary>
        public event System.Action<MeleeHitInfo> HitLanded;

        /// <summary>A swing landed on a building piece (BuildingPiece.AnyDamaged has the effects).</summary>
        public event System.Action<NAV.Gameplay.Building.BuildingPiece> BuildingStruck;

        /// <summary>Fires for every incoming hit after block/parry was decided, with the damage
        /// that actually reached PlayerHealth (0 for a parry).</summary>
        public event System.Action<IncomingHitResult, float> DamageReceived;

        /// <summary>The weapon attacks/blocks currently use: the held item's weapon, else fists.</summary>
        public WeaponDefinition EquippedWeapon => _equipment != null && _equipment.MainHandWeapon != null
            ? _equipment.MainHandWeapon
            : _unarmedWeapon;
        public bool IsBlocking { get; private set; }

        /// <summary>A melee swing is in flight (from the click until its striking part is over).</summary>
        public bool IsSwinging => _swingWeapon != null;

        private PlayerDodge _dodge;
        private bool IsRolling => _dodge != null && _dodge.IsRolling;

        /// <summary>Attack-speed multiplier of the swing just started (1 = the weapon's own pace) -
        /// PlayerAnimator and the swing sounds scale the animation by it.</summary>
        public float SwingSpeed => _swingSpeed;

        /// <summary>The held item's tool type (an axe item is both a weapon and the felling tool).</summary>
        private ToolType HeldTool => _equipment != null && _equipment.MainHand != null ? _equipment.MainHand.ToolType : ToolType.None;

        /// <summary>The pipeline's context for the weapon in hand.</summary>
        private StatQuery QueryFor(WeaponDefinition weapon) => WeaponStats.QueryFor(weapon, HeldTool);

        /// <summary>Melee reach of this weapon after modifiers.</summary>
        private float RangeOf(WeaponDefinition weapon) => PlayerStats.Read(_stats, StatId.Range, weapon.Range, QueryFor(weapon));

        /// <summary>True while the camera-forward aim ray is currently on a live IDamageable
        /// within the equipped weapon's Range - a read-only query (no cooldown/stamina/damage
        /// side effects) for the crosshair to reflect "you're looking at something attackable",
        /// separate from a swing actually connecting.</summary>
        public bool HasTargetInSight { get; private set; }

        public bool IsAlive => _health != null && _health.IsAlive;
        public float CurrentHealth => _health != null ? _health.CurrentHealth : 0f;
        public float MaxHealth => _health != null ? _health.MaxHealth : 0f;

        private void Awake()
        {
            _dodge = GetComponent<PlayerDodge>();
            if (_inputHandler == null || _health == null || _stamina == null || _cameraTransform == null || _unarmedWeapon == null)
            {
                Debug.LogError($"{nameof(PlayerCombat)} on '{name}' is missing a required reference (InputHandler/Health/Stamina/CameraTransform/UnarmedWeapon).", this);
                enabled = false;
                return;
            }

            if (_stats == null)
            {
                _stats = GetComponent<PlayerStats>();
            }

            _planting = GetComponent<NAV.Gameplay.Player.PlayerTreePlanting>();

            _hitbox = _hitboxSource as IMeleeHitboxSource;
            // Same GameObject - the body turns to the aim for attacks/blocks (optional).
            _motor = GetComponent<PlayerMotor>();
            if (_hitboxSource != null && _hitbox == null)
            {
                Debug.LogError($"{nameof(PlayerCombat)} on '{name}': Hitbox Source '{_hitboxSource.name}' does not implement {nameof(IMeleeHitboxSource)} - using the camera-ray fallback.", this);
            }
        }

        private void OnEnable()
        {
            if (_inputHandler == null)
            {
                return;
            }

            _inputHandler.AttackPerformed += HandleAttack;
        }

        private void OnDisable()
        {
            if (_inputHandler == null)
            {
                return;
            }

            _inputHandler.AttackPerformed -= HandleAttack;
            _bufferedWeapon = null;
        }

        private void Update()
        {
            bool buildModeActive = _building != null && _building.IsBuildModeActive;
            // With the hammer in hand RMB toggles build mode instead of blocking.
            bool rmbIsBuilding = _building != null && _building.UsesSecondaryAction;
            bool wantsToBlock = !buildModeActive && !rmbIsBuilding && _inputHandler.BlockHeld;
            if (!wantsToBlock)
            {
                _guardBroken = false;
            }

            wantsToBlock &= !_guardBroken;

            if (wantsToBlock && !IsBlocking)
            {
                _blockStartTime = Time.time;
                // Raising the guard after the click is a change of mind.
                _bufferedWeapon = null;
            }

            wantsToBlock &= !IsRolling;
            IsBlocking = wantsToBlock;
            if (IsBlocking && _motor != null)
            {
                // A raised block faces where the player looks, like an attack.
                _motor.FaceAim(0.1f);
            }

            TickBufferedAttack();
            HasTargetInSight = !buildModeActive && FindTargetInSight() != null;
        }

        /// <summary>Lets out a remembered attack once the weapon is ready - unless it has gone
        /// stale, or the player has since died, opened a menu or taken another weapon.</summary>
        private void TickBufferedAttack()
        {
            if (_bufferedWeapon == null)
            {
                return;
            }

            if (Time.time > _bufferedUntil || !IsAlive || _inputHandler.MenuOpen || !ReferenceEquals(_bufferedWeapon, EquippedWeapon))
            {
                _bufferedWeapon = null;
                return;
            }

            if (Time.time >= _nextAttackTime)
            {
                _bufferedWeapon = null;
                HandleAttack();
            }
        }

        // After the Animator has posed the hand this frame, so the capsule is where the
        // weapon is actually drawn.
        private void LateUpdate()
        {
            if (_swingWeapon == null)
            {
                return;
            }

            if (!_health.IsAlive)
            {
                _swingWeapon = null;
                return;
            }

            // Every pose the swing went through since the last frame, in order.
            int samples = _hitbox != null ? _hitbox.SampleCount : 1;
            for (int sample = 0; sample < samples && _swingWeapon != null; sample++)
            {
                TickSwing(sample, Time.deltaTime / samples);
            }
        }

        private void TickSwing(int sample, float sampleSeconds)
        {
            float elapsed = Time.time - _swingStartTime;

            bool striking;
            if (_hitbox != null && _hitbox.HasStrikeTiming)
            {
                // Animation-timed: strike while the attack clip says so and a moment longer; the
                // swing is over once its striking part has passed (or it never came).
                striking = _hitbox.IsStrikingAt(sample);
                if (!striking && _swingHasStruck)
                {
                    _followThrough += sampleSeconds;
                    striking = _followThrough <= _followThroughSeconds;
                }

                if (!striking && (_swingHasStruck || elapsed > MaxSwingSeconds))
                {
                    _swingWeapon = null;
                    return;
                }
            }
            else
            {
                // A faster swing reaches its window sooner (the window is in the weapon's own pace).
                float paced = elapsed * _swingSpeed;
                if (paced > _swingWeapon.HitWindowEnd)
                {
                    _swingWeapon = null;
                    return;
                }

                striking = paced >= _swingWeapon.HitWindowStart;
            }

            // First striking frame of this swing (_swingHasStruck is only set further down).
            if (striking && !_swingHasStruck)
            {
                StrikeStarted?.Invoke(_swingWeapon);
            }

            if (_hitbox == null)
            {
                if (striking)
                {
                    _swingHasStruck = true;
                    StrikeAlongAimRay(_swingWeapon);
                    _swingWeapon = null;
                }

                return;
            }

            // Track the capsules through the whole swing, so the first striking pose sweeps the arc
            // travelled since the one before it.
            int count = _hitbox.GetHitCapsules(sample, _capsules);
            if (_swingExtraReach > 0f)
            {
                ExtendCapsules(count, _swingExtraReach);
            }

            if (count != _previousCount)
            {
                _hasPreviousCapsules = false;
            }

            for (int i = 0; i < count; i++)
            {
                if (striking)
                {
                    MeleeCapsule from = _hasPreviousCapsules ? _previousCapsules[i] : _capsules[i];
                    SweepCapsule(_swingWeapon, from, _capsules[i]);
                }

                _previousCapsules[i] = _capsules[i];
            }

            if (striking && !_swingAimChecked)
            {
                _swingAimChecked = true;
                StrikeReceiverAlongAimRay(_swingWeapon);
            }

            _previousCount = count;
            _hasPreviousCapsules = true;
            _swingHasStruck |= striking;
        }

        /// <summary>
        /// Reach perks (Range above the weapon's own): the weapon's capsule gets longer past its
        /// tip; a fist (a sphere) is stretched forward from the body. The model doesn't change -
        /// the strike just reaches a little further, as the perk says.
        /// </summary>
        private void ExtendCapsules(int count, float extra)
        {
            for (int i = 0; i < count; i++)
            {
                MeleeCapsule capsule = _capsules[i];
                Vector3 axis = capsule.End - capsule.Start;
                Vector3 direction = axis.sqrMagnitude > 0.0001f ? axis.normalized : transform.forward;
                capsule.End += direction * extra;
                _capsules[i] = capsule;
            }
        }

        /// <summary>Same aim/range split as the raycast fallback (camera-forward ray, range
        /// measured from the player's position) but non-mutating - the crosshair query.</summary>
        private IDamageable FindTargetInSight()
        {
            WeaponDefinition weapon = EquippedWeapon;
            if (weapon == null)
            {
                return null;
            }

            if (!Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, _maxAimDistance, _hitLayers, QueryTriggerInteraction.Ignore)
                || Vector3.Distance(transform.position, hit.point) > RangeOf(weapon))
            {
                return null;
            }

            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            return target != null && !ReferenceEquals(target, this) && target.IsAlive ? target : null;
        }

        private void HandleAttack()
        {
            if (_building != null && _building.IsBuildModeActive)
            {
                return;
            }

            // A sapling in the hand: LMB plants it (PlayerTreePlanting), no swing.
            if (_planting != null && _planting.IsActive)
            {
                return;
            }

            // Placing a house for the carpenter (V7): LMB puts it down, no swing.
            if (NAV.Gameplay.Settlements.Housing.BlueprintPlacer.IsPlacing)
            {
                return;
            }

            WeaponDefinition weapon = EquippedWeapon;
            // A bow isn't swung - PlayerArchery draws and looses it.
            if (weapon == null || weapon.IsRanged)
            {
                return;
            }

            if (Time.time < _nextAttackTime || IsRolling)
            {
                _bufferedWeapon = weapon;
                _bufferedUntil = Time.time + _attackBufferSeconds;
                return;
            }

            _bufferedWeapon = null;

            // Cost computed once, checked and spent from the same number (plan §3 rule 4).
            StatQuery query = QueryFor(weapon);
            float staminaCost = PlayerStats.Read(_stats, StatId.AttackStamina, weapon.AttackStaminaCost, query);
            if (_stamina.CurrentStamina < staminaCost)
            {
                return;
            }

            float speed = Mathf.Max(0.01f, PlayerStats.Read(_stats, StatId.AttackSpeed, 1f, query));
            float cooldown = weapon.AttackCooldown / speed;
            _nextAttackTime = Time.time + cooldown;
            _stamina.Spend(staminaCost);
            if (_motor != null)
            {
                // The swing goes where the player looks (turn to the camera's direction) - and
                // only ever in front of the body; PlayerAnimator tilts it to the aim's height.
                _motor.FaceAim(Mathf.Max(AttackFaceAimSeconds, cooldown));
            }

            // A new swing replaces one still in flight; anything the old one already struck
            // stays struck, the new one can hit it again.
            _swingWeapon = weapon;
            _swingQuery = query;
            _swingSpeed = speed;
            _swingExtraReach = Mathf.Max(0f, PlayerStats.Read(_stats, StatId.Range, weapon.Range, query) - weapon.Range);
            _swingStartTime = Time.time;
            _swingHasStruck = false;
            _followThrough = 0f;
            _swingAimChecked = false;
            _hasPreviousCapsules = false;
            _struckThisSwing.Clear();

            AttackStarted?.Invoke(weapon);
        }

        /// <summary>
        /// Tests the capsule's path since last frame: interpolates between the previous and
        /// current pose in steps no longer than the radius (a fast swing moves the tip ~1 m
        /// per frame and would otherwise pass straight through a target).
        /// </summary>
        private void SweepCapsule(WeaponDefinition weapon, MeleeCapsule previous, MeleeCapsule current)
        {
            Vector3 fromStart = previous.Start;
            Vector3 fromEnd = previous.End;
            Vector3 start = current.Start;
            Vector3 end = current.End;
            float radius = current.Radius;

            float travel = Mathf.Max(Vector3.Distance(fromStart, start), Vector3.Distance(fromEnd, end));
            int steps = Mathf.Clamp(Mathf.CeilToInt(travel / Mathf.Max(radius, 0.01f)), 1, MaxSweepSteps);

            // The striking part's travel this frame (a fresh capsule hasn't moved yet - then the
            // player's facing stands in).
            Vector3 motion = (start + end) * 0.5f - (fromStart + fromEnd) * 0.5f;
            Vector3 direction = motion.sqrMagnitude > 0.0001f ? motion.normalized : transform.forward;

            for (int step = 1; step <= steps; step++)
            {
                float t = (float)step / steps;
                Vector3 a = Vector3.Lerp(fromStart, start, t);
                Vector3 b = Vector3.Lerp(fromEnd, end, t);
                StrikeOverlaps(weapon, a, b, radius, direction, false);
                if (_livingTargetMargin > 0f)
                {
                    StrikeOverlaps(weapon, a, b, radius + _livingTargetMargin, direction, true);
                }
            }
        }

        private void StrikeOverlaps(WeaponDefinition weapon, Vector3 a, Vector3 b, float radius, Vector3 direction, bool livingOnly)
        {
            int count = Physics.OverlapCapsuleNonAlloc(a, b, radius, _overlapBuffer, _hitLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _overlapBuffer[i];
                if (collider.transform.IsChildOf(transform) || (livingOnly && collider.GetComponentInParent<IDamageable>() == null))
                {
                    continue;
                }

                Strike(weapon, collider, ContactPoint(collider, (a + b) * 0.5f), direction);
            }
        }

        private void StrikeAlongAimRay(WeaponDefinition weapon)
        {
            if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, _maxAimDistance, _hitLayers, QueryTriggerInteraction.Ignore)
                && Vector3.Distance(transform.position, hit.point) <= RangeOf(weapon)
                && !hit.collider.transform.IsChildOf(transform))
            {
                Strike(weapon, hit.collider, hit.point, _cameraTransform.forward);
            }
        }

        /// <summary>
        /// Gathering aim assist: at the start of the strike, whatever IMeleeHitReceiver (tree,
        /// log, rock) the crosshair is on within the weapon's Range is struck as well - a swing
        /// at chest height would otherwise pass over a log lying on the ground. Never applies to
        /// combatants (IDamageable): fighting stays strictly by weapon contact. A receiver the
        /// sweep already touched isn't struck twice (Strike's once-per-swing rule).
        /// </summary>
        private void StrikeReceiverAlongAimRay(WeaponDefinition weapon)
        {
            // The nearest thing on the crosshair that isn't us or a body: another player's avatar
            // (online, often right next to the same tree) or an animal standing in front would
            // otherwise eat the ray, and the tree behind it got no hit.
            int count = Physics.RaycastNonAlloc(_cameraTransform.position, _cameraTransform.forward, _aimHits, _maxAimDistance, _hitLayers, QueryTriggerInteraction.Ignore);
            RaycastHit nearest = default;
            float best = float.MaxValue;
            float body = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = _aimHits[i];
                if (candidate.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (candidate.collider.GetComponentInParent<IDamageable>() != null)
                {
                    body = Mathf.Min(body, candidate.distance);
                    continue;
                }

                if (candidate.distance >= best)
                {
                    continue;
                }

                best = candidate.distance;
                nearest = candidate;
            }

            if (best == float.MaxValue || Vector3.Distance(transform.position, nearest.point) > RangeOf(weapon))
            {
                return;
            }

            // A building the same way - but not the wall behind someone being fought.
            if (nearest.collider.GetComponentInParent<IMeleeHitReceiver>() != null
                || (best < body && nearest.collider.GetComponentInParent<BuildingPiece>() != null))
            {
                Strike(weapon, nearest.collider, nearest.point, _cameraTransform.forward);
            }
        }

        private readonly RaycastHit[] _aimHits = new RaycastHit[16];

        /// <summary>Nearest point on the collider's surface to the probe. ClosestPoint only
        /// supports primitive and convex colliders - others use their bounds instead (close
        /// enough for where to put a particle burst).</summary>
        private static Vector3 ContactPoint(Collider collider, Vector3 probe)
        {
            bool supported = !(collider is TerrainCollider) && !(collider is MeshCollider mesh && !mesh.convex);
            return supported ? collider.ClosestPoint(probe) : collider.ClosestPointOnBounds(probe);
        }

        /// <summary>Hits whatever the collider belongs to, once per swing: a live IDamageable
        /// takes the weapon's damage (and reacts, if IHitReactive), otherwise an
        /// IMeleeHitReceiver (tree, rock) takes a gather-hit. Anything else (ground, walls) is
        /// ignored. Each new contact raises HitLanded.</summary>
        private void Strike(WeaponDefinition weapon, Collider collider, Vector3 point, Vector3 direction)
        {
            IHitSurface surfaceSource = collider.GetComponentInParent<IHitSurface>();
            HitSurface surface = surfaceSource != null ? surfaceSource.Surface : HitSurface.Other;

            // Knockback/fall go away from the player, whatever way the weapon happened to be
            // moving at contact (a fist hook can be travelling back toward the player).
            Vector3 away = point - transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : transform.forward;

            IDamageable damageable = collider.GetComponentInParent<IDamageable>();
            // Another player in a PvE room: the swing passes through, no hit at all.
            if (damageable is IRemoteProxy otherPlayer && !otherPlayer.CanBeHitByPlayers)
            {
                return;
            }

            if (damageable != null && !ReferenceEquals(damageable, this))
            {
                if (damageable.IsAlive && _struckThisSwing.Add(damageable))
                {
                    // From the raw base at the moment of the hit; the нечисть perk and the
                    // silver weapon's own multiplier are separate and each applied once.
                    bool unclean = damageable is IUncleanTarget target && target.IsUnclean;
                    StatQuery query = ReferenceEquals(weapon, _swingWeapon) ? _swingQuery : QueryFor(weapon);
                    float baseDamage = PlayerStats.Read(_stats, StatId.Damage, weapon.Damage, query.AgainstUnclean(unclean));
                    float damage = weapon.DamageAgainst(damageable, baseDamage);
                    damageable.TakeHit(new HitInfo(damage, query.DamageType, transform, point, away,
                        WeaponStats.StaggerPowerOf(weapon)));
                    (damageable as IHitReactive)?.ReactToHit(away);
                    Debug.Log($"{name} hit {collider.name} for {damage} with {weapon.DisplayName}.", this);
                    HitLanded?.Invoke(new MeleeHitInfo(collider, point, direction, away, weapon, surface, true, true, !damageable.IsAlive));
                }

                return;
            }

            IMeleeHitReceiver receiver = collider.GetComponentInParent<IMeleeHitReceiver>();
            if (receiver != null && _struckThisSwing.Add(receiver))
            {
                bool counted = receiver.ReceiveMeleeHit(gameObject, weapon);
                Debug.Log($"{name} struck {collider.name} with {weapon.DisplayName}.", this);
                HitLanded?.Invoke(new MeleeHitInfo(collider, point, direction, away, weapon, surface, counted, false, false));
                return;
            }

            if (receiver == null)
            {
                StrikeBuilding(weapon, collider, point);
            }
        }

        /// <summary>Weapons break buildings too (the developer, 2026-12-28), the player's own as well: axes, tools and
        /// blunt weapons with their whole damage, blades, spears and fists with Weak Building Damage of it. Not
        /// the hammer - that one builds.</summary>
        private void StrikeBuilding(WeaponDefinition weapon, Collider collider, Vector3 point)
        {
            var piece = collider.GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>();
            if (piece == null || !piece.IsPlaced || !piece.CanBeDamaged || (_equipment != null && _equipment.HasTool(ToolType.Hammer))
                || !_struckThisSwing.Add(piece))
            {
                return;
            }

            bool breaks = weapon.WeaponClass is WeaponClass.Tool or WeaponClass.HandAxe or WeaponClass.BattleAxe
                or WeaponClass.Mace or WeaponClass.Warhammer;
            float damage = weapon.Damage * (breaks ? 1f : _weakBuildingDamage);
            piece.TakeBlow(damage, point);
            Debug.Log($"{name} struck {piece.Definition.Id} for {damage} with {weapon.DisplayName}.", this);
            BuildingStruck?.Invoke(piece);
        }

        /// <summary>An arrow the player loosed hit something (ArrowProjectile) - raised as
        /// HitLanded like a melee contact, so hit particles, sounds and the target's flinch work
        /// the same.</summary>
        public void ReportProjectileHit(MeleeHitInfo hit)
        {
            HitLanded?.Invoke(hit);
        }

        /// <summary>A bare amount (console, scripted damage) - see HitInfo.Untyped.</summary>
        public void TakeDamage(float amount) => TakeHit(HitInfo.Untyped(amount));

        /// <summary>
        /// Applies block/parry mitigation to an incoming hit, then forwards whatever remains
        /// to PlayerHealth. A hit landing within the equipped weapon's ParryWindowSeconds of
        /// Block starting to be held is a perfect parry (fully negated, no stamina cost, and the
        /// attacker is thrown off - IParryable); otherwise a held block reduces damage by
        /// BlockDamageReduction and costs BlockStaminaCostPerHit. Without that much stamina the
        /// guard breaks: the hit passes through whole and the block falls. A guard only covers
        /// the front (Block Arc). Not blocking at all passes the hit through unchanged. Worn
        /// armour then reduces what remains (ArmorMath).
        /// </summary>
        public void TakeHit(in HitInfo hit)
        {
            float amount = hit.Amount;
            if (amount <= 0f || _health == null || !_health.IsAlive)
            {
                return;
            }

            if (hit.CanBeDodged && hit.HasDirection && _dodge != null && _dodge.IsUntouchable)
            {
                Debug.Log($"{name} dodged {hit}.", this);
                DamageReceived?.Invoke(IncomingHitResult.Dodged, 0f);
                return;
            }

            WeaponDefinition weapon = EquippedWeapon;
            var result = IncomingHitResult.Hit;
            if (IsBlocking && hit.CanBeBlocked && weapon != null && GuardFaces(hit))
            {
                StatQuery query = QueryFor(weapon);
                float parryWindow = PlayerStats.Read(_stats, StatId.ParryWindow, weapon.ParryWindowSeconds, query);
                bool isParry = Time.time - _blockStartTime <= parryWindow;
                if (isParry)
                {
                    Debug.Log($"{name} parried {hit}.", this);
                    DamageReceived?.Invoke(IncomingHitResult.Parried, 0f);
                    if (hit.Attacker != null)
                    {
                        hit.Attacker.GetComponentInParent<IParryable>()?.OnParried();
                    }

                    return;
                }

                // Checked and spent from the same number, like an attack's cost.
                float staminaCost = PlayerStats.Read(_stats, StatId.BlockStamina, weapon.BlockStaminaCostPerHit, query);
                bool held = _stamina.CurrentStamina >= staminaCost;
                _stamina.Spend(staminaCost);
                if (held)
                {
                    float reduction = PlayerStats.Read(_stats, StatId.BlockReduction, weapon.BlockDamageReduction, query);
                    amount *= 1f - reduction;
                    result = IncomingHitResult.Blocked;
                }
                else
                {
                    result = IncomingHitResult.GuardBroken;
                    _guardBroken = true;
                    IsBlocking = false;
                }
            }

            amount = ApplyArmor(amount);
            Debug.Log($"{name} {result}: {hit}, taking {amount:F1}.", this);
            _health.TakeDamage(amount);
            DamageReceived?.Invoke(result, amount);
        }

        /// <summary>The blow comes from the front the raised guard covers: where the player looks,
        /// not where the body stands - the body takes a moment to turn there (FaceAim), and a parry
        /// raised in that moment has to count. A blow from nowhere in particular
        /// (HitInfo.Untyped) counts as being in front.</summary>
        private bool GuardFaces(in HitInfo hit)
        {
            if (!hit.HasDirection)
            {
                return true;
            }

            Vector3 look = _cameraTransform.forward;
            look.y = 0f;
            if (look.sqrMagnitude < 0.0001f)
            {
                look = transform.forward;
            }

            return Vector3.Angle(look, -hit.Direction) <= _blockArcDegrees * 0.5f;
        }

        // Worn armour (PlayerEquipment) plus armour perks reduces whatever got past the block.
        private float ApplyArmor(float amount)
        {
            float worn = _equipment != null ? _equipment.TotalArmor : 0f;
            float armor = PlayerStats.Read(_stats, StatId.Armor, worn, QueryFor(EquippedWeapon));
            return armor > 0f ? ArmorMath.Reduce(amount, armor) : amount;
        }
    }
}
