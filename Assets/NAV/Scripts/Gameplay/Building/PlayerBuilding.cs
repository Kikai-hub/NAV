using System;
using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// Drives placement mode: aiming a translucent "ghost" preview of the selected
    /// BuildingPieceDefinition in front of the camera, rotating/cycling it, snapping it onto
    /// nearby placed pieces' BuildingSnapPoints, and building the real piece (paying its cost)
    /// when placement is valid. "Known pieces" is the serialized catalog; the build menu only
    /// lists those already discovered - every material found (PlayerCrafting's discovery,
    /// BuildingPieceDefinition.IsUnlocked), Valheim style (2026-10-24).
    ///
    /// Support (B2, 2026-12-28, StructureSystem): a piece nothing holds up can't be placed. The ghost and
    /// the placed piece under the crosshair show how firmly they stand - blue on the ground, then
    /// green to red. Overlaps aren't checked.
    ///
    /// Snap point by hand (B5, 2026-12-28): the choose-point key (the old build toggle, B) goes through the
    /// held piece's own snap points; the chosen one, marked, is put on the point under the crosshair
    /// and R turns the piece about it by quarters. After the last one the piece snaps by itself again.
    ///
    /// Building needs the hammer (2026-10-18): build mode is only available while a Hammer
    /// tool is held in the main hand (PlayerEquipment). RMB (PlayerInputHandler.Secondary)
    /// toggles it on and off, and putting the
    /// hammer away (switching items, dropping it) leaves build mode. In build mode LMB places
    /// the piece (PiecePlaced fires - PlayerAnimator plays a hammer strike) with a short
    /// cooldown matching that strike.
    ///
    /// Build menu (BuildMenuUIController, opened with the inventory key in build mode) picks
    /// either a piece (SelectPiece) or the Demolish tool (SelectDemolish). With Demolish the
    /// ghost is hidden, the placed piece under the crosshair is tinted red (DemolishTarget) and
    /// LMB removes it and drops its full cost as pickups where it stood (not straight into the
    /// inventory) - Valheim-style. PieceDemolished fires for the same hammer strike. The Repair tool
    /// (SelectRepair) works the same way: the aimed piece is tinted by its health and LMB mends it,
    /// for free, wherever that piece could be built (its workbench nearby).
    ///
    /// Build area (2026-10-18): a piece whose definition RequiresWorkbench can only be placed
    /// inside a placed workbench's BuildRadius (Workbench.AnyBuildAreaContains) - the ghost goes
    /// red and PlacementHint explains why. The workbench and campfire themselves can go anywhere.
    /// </summary>
    public class PlayerBuilding : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private PlayerInventory _playerInventory;
        [SerializeField] private Transform _cameraTransform;
        [Tooltip("The held item - build mode needs a Hammer tool in the main hand.")]
        [SerializeField] private PlayerEquipment _equipment;
        [Tooltip("Every piece in the game. Which ones the build menu shows is decided by discovery (BuildingPieceDefinition.IsUnlocked).")]
        [SerializeField] private List<BuildingPieceDefinition> _knownPieces = new();
        [Tooltip("Discovery source - pieces show once their materials have been found. Empty = every piece is available (test scenes).")]
        [SerializeField] private NAV.Gameplay.Crafting.PlayerCrafting _crafting;

        [Header("Placement")]
        [Tooltip("Seconds between two placements - about the length of the hammer strike animation.")]
        [SerializeField, Min(0f)] private float _placeCooldown = 0.6f;
        [SerializeField] private float _maxPlacementDistance = 15f;
        [SerializeField] private float _rotationStepDegrees = 45f;
        [SerializeField] private LayerMask _placementLayers = ~0;

        [Header("Snapping")]
        [SerializeField] private float _snapRadius = 0.75f;
        [SerializeField] private float _snapSearchRadius = 6f;

        [Header("Ghost Materials")]
        [SerializeField] private Material _validGhostMaterial;
        [SerializeField] private Material _invalidGhostMaterial;

        [Header("Demolish")]
        [Tooltip("How far from the player (not the camera) a piece can be demolished.")]
        [SerializeField, Min(0.5f)] private float _demolishRange = 8f;
        [Tooltip("Tint applied to the piece that LMB would demolish.")]
        [SerializeField] private Color _demolishTint = new(1f, 0.35f, 0.3f, 1f);
        [Tooltip("Tint of a piece in good order under the Repair tool; a damaged one is between this and the Demolish tint.")]
        [SerializeField] private Color _intactTint = new(0.45f, 1f, 0.5f, 1f);
        [Tooltip("Sideways push on the materials dropped by a demolished piece.")]
        [SerializeField, Min(0f)] private float _dropScatterForce = 1.5f;
        [Tooltip("Upward push on the materials dropped by a demolished piece.")]
        [SerializeField, Min(0f)] private float _dropUpwardForce = 2f;

        // Snap tie-break: a target point turned 90 degrees across the held ghost counts as this
        // much extra squared distance (~0.17 m) - see TryApplySnap.
        private const float SnapTurnPenalty = 0.03f;

        // The snap point chosen by hand; -1 = the nearest pair, as always.
        private int _chosenSnap = -1;
        private GameObject _chosenMarker;
        private Vector3 _aimPoint;
        private const float ChosenSnapReach = 1.2f;
        private const float MarkerSize = 0.18f;

        private int _selectedIndex;
        private readonly List<BuildingPieceDefinition> _availablePieces = new();
        private GameObject _ghostInstance;
        private readonly List<BuildingSnapPoint> _ghostSnapPoints = new();
        private float _ghostYawOffset;
        // How far the ghost's pivot sits above its bottom (solid colliders) - put on the ground
        // that far up - and above its lowest snap point - put on a building piece that far up,
        // so a roof's eave or a gable's base lands on the wall top the player aims at.
        // The porch: how far (m) from a floor's edge and how far under it the aim may be.
        private const float LeadsOutReach = 1.1f;
        private const float LeadsOutHeight = 2f;
        // A floor's edge points are this near (m) to its middle in height; a wall's are a metre off.
        private const float FloorEdgeHeight = 0.3f;
        private float _pieceHalfHeight;
        private float _lowestSnapOffset = float.NaN;
        private bool _hasValidHit;
        private bool? _ghostAppliedValid;
        private float _nextPlaceTime;
        private bool _demolishSelected;
        private bool _repairSelected;
        // The health share the Repair highlight was drawn for.
        private float _highlightedShare;
        private BuildingPiece _toolTarget;

        /// <summary>Fires after a piece is built - for the hammer strike animation/sound.</summary>
        public event Action<BuildingPieceDefinition> PiecePlaced;

        /// <summary>Fires after a piece is demolished with the hammer.</summary>
        public event Action<BuildingPieceDefinition> PieceDemolished;

        /// <summary>Fires after a piece is mended with the hammer.</summary>
        public event Action<BuildingPieceDefinition> PieceRepaired;

        /// <summary>A piece this player just built (the instance) - multiplayer builds it on the other machines.</summary>
        public event Action<BuildingPiece> PieceBuilt;

        /// <summary>A piece this player is about to demolish (still alive) - multiplayer removes it elsewhere.</summary>
        public event Action<BuildingPiece> PieceDemolishing;

        /// <summary>Build mode turned on/off, or the selection (piece / Demolish) changed - for
        /// the build menu.</summary>
        public event Action StateChanged;

        /// <summary>The list of available pieces changed (a new one was discovered, or a save
        /// was loaded) - the build menu rebuilds its slots.</summary>
        public event Action PiecesChanged;

        public bool IsBuildModeActive { get; private set; }

        /// <summary>Pieces the player can build so far, Valheim style: a piece shows up once
        /// every one of its materials has been found (PlayerCrafting's discovery).</summary>
        public IReadOnlyList<BuildingPieceDefinition> KnownPieces => _availablePieces;
        public int SelectedIndex => _selectedIndex;

        /// <summary>The Demolish tool is selected instead of a piece.</summary>
        public bool IsDemolishSelected => _demolishSelected;

        /// <summary>The Repair tool is selected instead of a piece.</summary>
        public bool IsRepairSelected => _repairSelected;

        private bool ToolSelected => _demolishSelected || _repairSelected;

        /// <summary>The placed piece LMB would demolish right now, or null.</summary>
        public BuildingPiece DemolishTarget => _demolishSelected ? _toolTarget : null;

        /// <summary>LMB would mend the aimed piece right now.</summary>
        public bool CanRepair => IsBuildModeActive && _repairSelected && _toolTarget != null && _toolTarget.IsDamaged && IsInAreaOf(_toolTarget);

        /// <summary>The green/red see-through ghost materials (planting a sapling uses the same).</summary>
        public Material ValidGhostMaterial => _validGhostMaterial;
        public Material InvalidGhostMaterial => _invalidGhostMaterial;

        /// <summary>A Hammer tool is in the main hand - build mode can be used.</summary>
        public bool HoldsHammer => _equipment != null && _equipment.HasTool(ToolType.Hammer);

        /// <summary>RMB belongs to building (toggling build mode) right now, not to blocking -
        /// PlayerCombat checks this.</summary>
        public bool UsesSecondaryAction => HoldsHammer || IsBuildModeActive;
        /// <summary>Where the build ghost stands now, or null (not building).</summary>
        public Vector3? GhostPosition => _ghostInstance != null && _ghostInstance.activeInHierarchy ? _ghostInstance.transform.position : null;

        public BuildingPieceDefinition SelectedPiece => _availablePieces.Count > 0 ? _availablePieces[_selectedIndex] : null;
        public bool IsPlacementValid => _hasValidHit;
        public bool IsSnapped { get; private set; }

        /// <summary>Tests and tools: aim along this ray instead of the camera's (null = the camera).</summary>
        public Ray? AimOverride { get; set; }

        /// <summary>Tests and tools: the yaw the held piece turns by on top of the aim (R steps it).</summary>
        public float GhostYawOffset
        {
            get => _ghostYawOffset;
            set => _ghostYawOffset = Mathf.Repeat(value, 360f);
        }

        public bool CanAffordSelected => SelectedPiece != null && SelectedPiece.CanAfford(_playerInventory.Inventory);
        public bool CanPlace => IsBuildModeActive && !ToolSelected && _hasValidHit && CanAffordSelected && IsInBuildArea
            && (SelectedPiece == null || !SelectedPiece.FloatsOnWater || _onWater) && !_occupied && _ghostSupport.Stands;

        // How the ghost would be held where it is.
        private StructureReading _ghostSupport;
        private Color _ghostColour;
        private MaterialPropertyBlock _ghostBlock;
        private int _highlightedVersion;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>How the selected piece would be held where the ghost is.</summary>
        public StructureReading GhostSupport => _ghostSupport;

        // The snapped spot already holds the same piece (a second roof slope on top of the first).
        private bool _occupied;

        // Water (m) a floating piece needs under it.
        private const float MinFloatDepth = 0.6f;
        // Aimed this near (m) to a campfire, a pot goes over it.
        private const float FireSnapReach = 1.3f;
        private bool _onWater;

        /// <summary>The ghost stands where the selected piece may go: anywhere for pieces that
        /// don't need a workbench, else inside some placed workbench's build radius - of the
        /// piece's RequiredStation kind and level, when it names one.</summary>
        public bool IsInBuildArea => SelectedPiece == null || !SelectedPiece.RequiresWorkbench
            || (_ghostInstance != null && NAV.Gameplay.Crafting.Workbench.AnyBuildAreaContains(_ghostInstance.transform.position,
                SelectedPiece.RequiredStation, SelectedPiece.RequiredStationLevel));

        /// <summary>A placed piece stands where it could be built: near the station it needs.</summary>
        private static bool IsInAreaOf(BuildingPiece piece) => !piece.Definition.RequiresWorkbench
            || NAV.Gameplay.Crafting.Workbench.AnyBuildAreaContains(piece.transform.position, piece.Definition.RequiredStation, piece.Definition.RequiredStationLevel);

        /// <summary>Under the Repair tool: the aimed piece's health and what keeps it from being mended.</summary>
        private string RepairHint
        {
            get
            {
                if (_toolTarget == null)
                {
                    return NAV.Core.Localization.Loc.T("Aim at a building piece");
                }

                if (!_toolTarget.IsDamaged)
                {
                    return NAV.Core.Localization.Loc.F("{0}: in good order", _toolTarget.Definition.DisplayName);
                }

                string health = NAV.Core.Localization.Loc.F("{0}: {1}% intact", _toolTarget.Definition.DisplayName, Mathf.Clamp(Mathf.RoundToInt(_toolTarget.HealthShare * 100f), 1, 99));
                return IsInAreaOf(_toolTarget) ? health : health + "\n" + StationHint(_toolTarget.Definition);
            }
        }

        private static string StationHint(BuildingPieceDefinition piece) => piece.RequiredStation != null
            ? NAV.Core.Localization.Loc.F("Needs a {0} (level {1}) nearby", piece.RequiredStation.DisplayName, piece.RequiredStationLevel)
            : NAV.Core.Localization.Loc.T("Needs a workbench nearby");

        /// <summary>Why the selected piece can't be placed right now (for the HUD), or null
        /// when it can (or build mode is off / Demolish is selected).</summary>
        public string PlacementHint
        {
            get
            {
                if (IsBuildModeActive && _repairSelected)
                {
                    return RepairHint;
                }

                if (!IsBuildModeActive || _demolishSelected || SelectedPiece == null)
                {
                    return null;
                }

                if (!_hasValidHit)
                {
                    return NAV.Core.Localization.Loc.T("Aim at the ground");
                }

                if (SelectedPiece.FloatsOnWater && !_onWater)
                {
                    return NAV.Core.Localization.Loc.T("Place it on deeper water");
                }

                if (!IsInBuildArea)
                {
                    return StationHint(SelectedPiece);
                }

                if (_occupied)
                {
                    return NAV.Core.Localization.Loc.T("Already built here");
                }

                if (!_ghostSupport.Stands)
                {
                    return NAV.Core.Localization.Loc.T(_ghostSupport.Attached ? "Too far from the ground - it needs a support" : "Nothing holds it up here");
                }

                if (!CanAffordSelected)
                {
                    return NAV.Core.Localization.Loc.T("Not enough materials");
                }

                return _chosenSnap >= 0
                    ? NAV.Core.Localization.Loc.F("Attach by point {0} of {1}", _chosenSnap + 1, _ghostSnapPoints.Count) : null;
            }
        }

        private void Awake()
        {
            if (_inputHandler == null || _playerInventory == null || _cameraTransform == null || _equipment == null)
            {
                Debug.LogError($"{nameof(PlayerBuilding)} on '{name}' is missing a required reference (InputHandler/PlayerInventory/CameraTransform/Equipment).", this);
                enabled = false;
            }

            if (_crafting == null)
            {
                Debug.LogWarning($"{nameof(PlayerBuilding)} on '{name}' has no PlayerCrafting - every building piece is available without discovery.", this);
            }
            else
            {
                _crafting.DiscoveryChanged += RefreshAvailablePieces;
            }

            RefreshAvailablePieces();
        }

        private void OnDestroy()
        {
            if (_crafting != null)
            {
                _crafting.DiscoveryChanged -= RefreshAvailablePieces;
            }
        }

        private void RefreshAvailablePieces()
        {
            BuildingPieceDefinition selected = SelectedPiece;
            int position = 0;
            bool changed = false;
            foreach (BuildingPieceDefinition piece in _knownPieces)
            {
                if (piece == null || !NAV.Gameplay.Demo.DemoMode.Allows(piece) || (_crafting != null && !piece.IsUnlocked(_crafting.IsDiscovered)))
                {
                    continue;
                }

                if (position >= _availablePieces.Count || _availablePieces[position] != piece)
                {
                    changed = true;
                    _availablePieces.Insert(position, piece);
                }

                position++;
            }

            // Anything left past the end was un-discovered (a different save was loaded).
            if (_availablePieces.Count > position)
            {
                changed = true;
                _availablePieces.RemoveRange(position, _availablePieces.Count - position);
            }

            if (!changed)
            {
                return;
            }

            // Keep the same piece selected - its index moves when a new one appears before it.
            int index = selected != null ? _availablePieces.IndexOf(selected) : -1;
            _selectedIndex = Mathf.Max(0, index);
            if (index < 0 && IsBuildModeActive && !ToolSelected)
            {
                if (_availablePieces.Count > 0)
                {
                    SpawnGhost();
                }
                else
                {
                    DestroyGhost();
                }
            }

            PiecesChanged?.Invoke();
        }

        private void OnEnable()
        {
            if (_inputHandler == null || _equipment == null)
            {
                return;
            }

            _inputHandler.SecondaryPerformed += HandleToggleBuild;
            _inputHandler.AttackPerformed += HandlePlace;
            _inputHandler.RotatePiecePerformed += HandleRotate;
            _inputHandler.ToggleBuildPerformed += HandleChooseSnap;
            _inputHandler.CycleNextPerformed += HandleCycleNext;
            _inputHandler.CyclePreviousPerformed += HandleCyclePrevious;
            _equipment.Changed += HandleEquipmentChanged;
        }

        private void OnDisable()
        {
            if (_inputHandler == null || _equipment == null)
            {
                return;
            }

            _inputHandler.SecondaryPerformed -= HandleToggleBuild;
            _inputHandler.AttackPerformed -= HandlePlace;
            _inputHandler.RotatePiecePerformed -= HandleRotate;
            _inputHandler.ToggleBuildPerformed -= HandleChooseSnap;
            _inputHandler.CycleNextPerformed -= HandleCycleNext;
            _inputHandler.CyclePreviousPerformed -= HandleCyclePrevious;
            _equipment.Changed -= HandleEquipmentChanged;

            // Disabled (e.g. on death) - leave build mode entirely, not just hide the ghost.
            ExitBuildMode();
        }

        private void HandleEquipmentChanged()
        {
            if (IsBuildModeActive && !HoldsHammer)
            {
                ExitBuildMode();
            }
        }

        private void Update()
        {
            if (!IsBuildModeActive)
            {
                return;
            }

            if (ToolSelected)
            {
                UpdateToolTarget();
            }
            else
            {
                UpdateGhost();
            }
        }

        /// <summary>Build menu: switch to placing this piece.</summary>
        public void SelectPiece(int index)
        {
            if (index < 0 || index >= _availablePieces.Count)
            {
                return;
            }

            _demolishSelected = false;
            _repairSelected = false;
            SetToolTarget(null);
            _selectedIndex = index;
            if (IsBuildModeActive)
            {
                SpawnGhost();
            }

            StateChanged?.Invoke();
        }

        /// <summary>Build menu: switch to the Demolish tool.</summary>
        public void SelectDemolish() => SelectTool(true);

        /// <summary>Build menu: switch to the Repair tool.</summary>
        public void SelectRepair() => SelectTool(false);

        private void SelectTool(bool demolish)
        {
            _demolishSelected = demolish;
            _repairSelected = !demolish;
            SetToolTarget(null);
            DestroyGhost();
            StateChanged?.Invoke();
        }

        private void HandleToggleBuild()
        {
            if (IsBuildModeActive)
            {
                ExitBuildMode();
            }
            else if (HoldsHammer)
            {
                EnterBuildMode();
            }
        }

        private void EnterBuildMode()
        {
            if (!HoldsHammer)
            {
                return;
            }

            if (_availablePieces.Count == 0)
            {
                Debug.LogWarning($"{nameof(PlayerBuilding)} on '{name}' has no known building pieces to place.", this);
                return;
            }

            IsBuildModeActive = true;
            _ghostYawOffset = 0f;
            if (!ToolSelected)
            {
                SpawnGhost();
            }

            StateChanged?.Invoke();
        }

        private void ExitBuildMode()
        {
            bool wasActive = IsBuildModeActive;
            IsBuildModeActive = false;
            DestroyGhost();
            SetToolTarget(null);
            if (wasActive)
            {
                StateChanged?.Invoke();
            }
        }

        // The wheel steps through the pieces (and leaves the Demolish and Repair tools).
        private void HandleCycleNext()
        {
            if (!IsBuildModeActive || _availablePieces.Count == 0)
            {
                return;
            }

            SelectPiece(ToolSelected ? _selectedIndex : (_selectedIndex + 1) % _availablePieces.Count);
        }

        private void HandleCyclePrevious()
        {
            if (!IsBuildModeActive || _availablePieces.Count == 0)
            {
                return;
            }

            SelectPiece(ToolSelected ? _selectedIndex : (_selectedIndex - 1 + _availablePieces.Count) % _availablePieces.Count);
        }

        /// <summary>The held piece's next snap point; after the last, back to snapping by itself.</summary>
        private void HandleChooseSnap()
        {
            if (!IsBuildModeActive || ToolSelected || _ghostInstance == null || _ghostSnapPoints.Count == 0)
            {
                return;
            }

            _chosenSnap = _chosenSnap + 1 < _ghostSnapPoints.Count ? _chosenSnap + 1 : -1;
            ShowChosenMarker();
        }

        private void ShowChosenMarker()
        {
            if (_chosenMarker != null)
            {
                Destroy(_chosenMarker);
            }

            if (_chosenSnap < 0)
            {
                return;
            }

            _chosenMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(_chosenMarker.GetComponent<Collider>());
            _chosenMarker.transform.SetParent(_ghostSnapPoints[_chosenSnap].transform, false);
            Vector3 scale = _chosenMarker.transform.lossyScale;
            _chosenMarker.transform.localScale = new Vector3(MarkerSize / scale.x, MarkerSize / scale.y, MarkerSize / scale.z);
            var renderer = _chosenMarker.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ghostAppliedValid = null; // gets the ghost's material with the rest
        }

        private void HandleRotate()
        {
            if (!IsBuildModeActive || ToolSelected)
            {
                return;
            }

            _ghostYawOffset = (_ghostYawOffset + _rotationStepDegrees) % 360f;
        }

        private void HandlePlace()
        {
            if (IsBuildModeActive && _demolishSelected)
            {
                TryDemolishTarget();
                return;
            }

            if (IsBuildModeActive && _repairSelected)
            {
                TryRepairTarget();
                return;
            }

            if (!CanPlace || Time.time < _nextPlaceTime)
            {
                return;
            }

            _nextPlaceTime = Time.time + _placeCooldown;
            BuildingPieceDefinition piece = SelectedPiece;
            piece.PayCost(_playerInventory.Inventory);

            GameObject instance = Instantiate(piece.Prefab, _ghostInstance.transform.position, _ghostInstance.transform.rotation);
            if (instance.TryGetComponent(out BuildingPiece buildingPiece))
            {
                buildingPiece.Configure(piece);
                PieceBuilt?.Invoke(buildingPiece);
            }
            else
            {
                Debug.LogError($"Prefab for '{piece.DisplayName}' has no BuildingPiece component.", instance);
            }

            Debug.Log($"{name} built {piece.DisplayName}.", this);
            PiecePlaced?.Invoke(piece);
        }

        // --- Demolish and Repair ---

        private void UpdateToolTarget()
        {
            BuildingPiece target = null;
            if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, _maxPlacementDistance, _placementLayers, QueryTriggerInteraction.Ignore)
                && Vector3.Distance(transform.position, hit.point) <= _demolishRange)
            {
                BuildingPiece piece = hit.collider.GetComponentInParent<BuildingPiece>();
                if (piece != null && piece.IsPlaced)
                {
                    target = piece;
                }
            }

            SetToolTarget(target);
            if (_toolTarget != null && _toolTarget.HealthShare != _highlightedShare)
            {
                HighlightToolTarget(); // struck or mended while aimed at
            }
        }

        private void TryRepairTarget()
        {
            if (!CanRepair || Time.time < _nextPlaceTime)
            {
                return;
            }

            _nextPlaceTime = Time.time + _placeCooldown;
            _toolTarget.Repair();
            HighlightToolTarget();
            Debug.Log($"{name} repaired {_toolTarget.Definition.DisplayName}.", this);
            PieceRepaired?.Invoke(_toolTarget.Definition);
        }

        private void TryDemolishTarget()
        {
            if (_toolTarget == null || Time.time < _nextPlaceTime)
            {
                return;
            }

            _nextPlaceTime = Time.time + _placeCooldown;
            BuildingPiece piece = _toolTarget;
            BuildingPieceDefinition definition = piece.Definition;
            SetToolTarget(null);
            PieceDemolishing?.Invoke(piece);

            PieceRemoval.Remove(piece, _dropScatterForce, _dropUpwardForce);
            Debug.Log($"{name} demolished {definition.DisplayName} (materials dropped).", this);
            PieceDemolished?.Invoke(definition);
        }

        private void SetToolTarget(BuildingPiece target)
        {
            if (target == _toolTarget)
            {
                return;
            }

            if (_toolTarget != null)
            {
                PieceTint.Apply(_toolTarget);
            }

            _toolTarget = target;
            HighlightToolTarget();
        }

        /// <summary>Demolish: red. Repair: from red (nearly broken) to green (nothing to mend). While placing: how
        /// firmly the piece stands.</summary>
        private void HighlightToolTarget()
        {
            if (_toolTarget == null)
            {
                return;
            }

            _highlightedShare = _toolTarget.HealthShare;
            _highlightedVersion = BuildingPiece.Version;
            if (!ToolSelected)
            {
                StructureReading reading = StructureSystem.Read(_toolTarget);
                PieceTint.Apply(_toolTarget, reading.Matters ? StructureSystem.ColourOnWood(reading) : null);
                return;
            }

            PieceTint.Apply(_toolTarget, _demolishSelected ? _demolishTint : Color.Lerp(_demolishTint, _intactTint, _highlightedShare));
        }

        private void SpawnGhost()
        {
            DestroyGhost();

            BuildingPieceDefinition piece = SelectedPiece;
            if (piece == null || piece.Prefab == null)
            {
                return;
            }

            _ghostInstance = Instantiate(piece.Prefab);
            _ghostInstance.name = $"{piece.Prefab.name} (Ghost)";

            // Bounds are read right after Instantiate, while the ghost still sits at the
            // identity transform Instantiate(prefab) gives it - at that instant world bounds
            // and "local, unrotated" bounds are the same thing. Assumes pieces only ever yaw
            // (RotatePiece is Y-only), so this half-height stays valid at any yaw. Must run
            // BEFORE colliders are disabled below - a disabled Collider's .bounds collapses to
            // zero, which silently zeroed this out and put the ghost's pivot (not its bottom)
            // back on the hit point, exactly the sinking-into-the-ground bug this was meant to
            // fix. Renderer.bounds is used instead of Collider.bounds for the same reason and
            // because it's the visible mesh that actually needs to sit on the surface.
            _pieceHalfHeight = ComputeHalfHeight(_ghostInstance);
            _lowestSnapOffset = ComputeLowestSnapOffset(_ghostInstance);

            foreach (Collider col in _ghostInstance.GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }

            foreach (Rigidbody rb in _ghostInstance.GetComponentsInChildren<Rigidbody>())
            {
                rb.isKinematic = true;
            }

            // The ghost is a visual only: switch off every behaviour on it except the snap
            // points (data the snap search reads). Otherwise the copy's own scripts run - its
            // BuildingPiece registered as a placed piece (the prefab carries its Definition) and
            // a workbench ghost counted as a real workbench, opening a build area wherever the
            // player merely aimed it.
            foreach (MonoBehaviour behaviour in _ghostInstance.GetComponentsInChildren<MonoBehaviour>())
            {
                if (behaviour is not BuildingSnapPoint)
                {
                    behaviour.enabled = false;
                }
            }

            // Effects (a campfire's flame and smoke) don't play on the ghost - the ghost material
            // would turn them into coloured squares.
            foreach (ParticleSystem particles in _ghostInstance.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = particles.main;
                main.playOnAwake = false;
                if (particles.TryGetComponent(out ParticleSystemRenderer particleRenderer))
                {
                    particleRenderer.enabled = false;
                }
            }

            _chosenSnap = -1;
            _ghostSnapPoints.Clear();
            _ghostSnapPoints.AddRange(_ghostInstance.GetComponentsInChildren<BuildingSnapPoint>());

            _ghostAppliedValid = null;
            _ghostInstance.SetActive(false);
        }

        // Uses the piece's own Collider bounds, not its Renderer(s) - every piece is
        // guaranteed exactly one via [RequireComponent(typeof(Collider))], and unlike a
        // Renderer it stays a clean, level footprint no matter what a piece's *visual* mesh
        // looks like (e.g. a purely cosmetic tilted child mesh on a roof piece). Bounds are
        // still read right after Instantiate, before anything below disables the collider -
        // a disabled Collider's .bounds collapses to zero, which is exactly the silent-zero
        // bug this method was already written once to avoid (see the SpawnGhost comment).
        /// <summary>The pivot's height above the piece's bottom - its solid colliders (a root
        /// marker trigger, like the door's 5 cm one, used to sink the door a metre into the
        /// floor), else its renderers. Read at the Instantiate pose, so relative to it.</summary>
        private static float ComputeHalfHeight(GameObject instance)
        {
            float bottom = float.MaxValue;
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
            {
                if (!collider.isTrigger)
                {
                    bottom = Mathf.Min(bottom, collider.bounds.min.y);
                }
            }

            if (bottom == float.MaxValue)
            {
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                }
            }

            return bottom == float.MaxValue ? 0f : Mathf.Max(0f, instance.transform.position.y - bottom);
        }

        /// <summary>The pivot's height above the lowest snap point (NaN if it has none).</summary>
        private static float ComputeLowestSnapOffset(GameObject instance)
        {
            float lowest = float.MaxValue;
            foreach (BuildingSnapPoint point in instance.GetComponentsInChildren<BuildingSnapPoint>())
            {
                lowest = Mathf.Min(lowest, point.transform.position.y);
            }

            return lowest == float.MaxValue ? float.NaN : instance.transform.position.y - lowest;
        }

        private void DestroyGhost()
        {
            if (_ghostInstance != null)
            {
                // OnDisable can run while Play Mode is shutting down (edit mode), where Destroy
                // is not allowed.
                if (Application.isPlaying)
                {
                    Destroy(_ghostInstance);
                }
                else
                {
                    DestroyImmediate(_ghostInstance);
                }

                _ghostInstance = null;
            }

            _ghostSnapPoints.Clear();
            IsSnapped = false;
        }

        private void UpdateGhost()
        {
            if (_ghostInstance == null)
            {
                return;
            }

            Ray aim = AimOverride ?? new Ray(_cameraTransform.position, _cameraTransform.forward);
            _hasValidHit = Physics.Raycast(aim, out RaycastHit hit, _maxPlacementDistance, _placementLayers, QueryTriggerInteraction.Ignore);

            if (!_hasValidHit)
            {
                _ghostInstance.SetActive(false);
                IsSnapped = false;
                SetToolTarget(null);
                return;
            }

            // On a building piece, by the lowest snap point (it attaches there); elsewhere by its bottom.
            bool onBuilding = !float.IsNaN(_lowestSnapOffset) && hit.collider.GetComponentInParent<BuildingPiece>() != null;
            Vector3 anchoredPosition = hit.point + Vector3.up * (onBuilding ? _lowestSnapOffset : _pieceHalfHeight);
            _onWater = false;
            if (SelectedPiece != null && SelectedPiece.FloatsOnWater && NAV.Core.WorldWater.HasSea)
            {
                // A boat sits on the surface (its pivot is the waterline) - only where the aim
                // reaches the bottom deep enough below it.
                float sea = NAV.Core.WorldWater.SeaHeight;
                anchoredPosition.y = sea;
                _onWater = hit.point.y <= sea - MinFloatDepth;
            }

            _ghostInstance.SetActive(true);
            _ghostInstance.transform.SetPositionAndRotation(anchoredPosition, GhostRotation());

            _aimPoint = hit.point;
            if (SelectedPiece != null && SelectedPiece.LeadsOut)
            {
                // It hangs from its top edge, and the player aims at the floor's edge, at the ground before the door
                // or past the edge under the floor: tried at the aim, higher and higher above it, and back along the look.
                IsSnapped = false;
                float step = LeadsOutReach * 0.5f;
                for (float far = 0f; far <= LeadsOutHeight && !IsSnapped; far += step)
                {
                    _ghostInstance.transform.SetPositionAndRotation(hit.point + Vector3.up * far, GhostRotation());
                    TryApplySnap();
                    if (!IsSnapped)
                    {
                        _ghostInstance.transform.SetPositionAndRotation(hit.point - aim.direction.normalized * far, GhostRotation());
                        TryApplySnap();
                    }
                }

                if (!IsSnapped)
                {
                    _ghostInstance.transform.SetPositionAndRotation(anchoredPosition, GhostRotation());
                }
            }
            else
            {
                TryApplySnap();
            }

            if (SelectedPiece != null && SelectedPiece.StandsOverFire
                && NAV.Gameplay.Environment.HeatSource.TryNearestOpen(_aimPoint, FireSnapReach, out Vector3 fire))
            {
                _ghostInstance.transform.position = fire + Vector3.up * _pieceHalfHeight;
                IsSnapped = true;
            }

            _occupied = IsSnapped && SameAlreadyHere();
            _ghostSupport = StructureSystem.ReadAt(SelectedPiece, _ghostInstance.transform.position, _ghostInstance.transform.rotation);

            BuildingPiece aimed = hit.collider.GetComponentInParent<BuildingPiece>();
            SetToolTarget(aimed != null && aimed.IsPlaced ? aimed : null);
            if (_toolTarget != null && _highlightedVersion != BuildingPiece.Version)
            {
                HighlightToolTarget(); // something was built or fell nearby
            }

            bool canPlaceNow = CanPlace;
            if (_ghostAppliedValid != canPlaceNow)
            {
                ApplyGhostMaterial(canPlaceNow ? _validGhostMaterial : _invalidGhostMaterial);
                _ghostAppliedValid = canPlaceNow;
                _ghostColour = default;
            }

            if (canPlaceNow && _ghostSupport.Matters)
            {
                ColourGhost(StructureSystem.ColourOf(_ghostSupport));
            }
        }

        /// <summary>The valid ghost in the colour of its support, as see-through as its material.</summary>
        private void ColourGhost(Color colour)
        {
            if (colour == _ghostColour || _validGhostMaterial == null)
            {
                return;
            }

            _ghostColour = colour;
            colour.a = _validGhostMaterial.HasProperty(BaseColorId) ? _validGhostMaterial.GetColor(BaseColorId).a : 0.5f;
            _ghostBlock ??= new MaterialPropertyBlock();
            _ghostBlock.SetColor(BaseColorId, colour);
            foreach (Renderer renderer in _ghostInstance.GetComponentsInChildren<Renderer>())
            {
                if (renderer is not ParticleSystemRenderer)
                {
                    renderer.SetPropertyBlock(_ghostBlock);
                }
            }
        }

        /// <summary>
        /// If any of the ghost's own snap points lies within _snapRadius of a snap point
        /// belonging to an already-placed piece, snaps the whole ghost onto it - both position
        /// AND rotation, so e.g. two foundations end up edge-to-edge and parallel instead of
        /// just touching at a corner at whatever angle the player was holding it. Rotation
        /// comes from the target snap point's own world rotation (parent piece rotation +
        /// the point's own local rotation), not just the parent's - that per-point rotation is
        /// what lets, say, a foundation's four edge points each orient an attaching wall
        /// correctly regardless of which of the four edges it's snapping to (see
        /// UNITY_SETUP_NEXT_STEPS.md's snap point authoring steps for how those are set up).
        /// Only the closest pair across all nearby pieces wins.
        /// </summary>
        private void TryApplySnap()
        {
            IsSnapped = false;

            if (_ghostSnapPoints.Count == 0)
            {
                return;
            }

            if (_chosenSnap >= 0)
            {
                ApplyChosenSnap(_ghostSnapPoints[_chosenSnap]);
                return;
            }

            float reach = SelectedPiece != null && SelectedPiece.LeadsOut ? LeadsOutReach : _snapRadius;
            float bestScore = reach * reach;
            BuildingSnapPoint bestGhostPoint = null;
            BuildingSnapPoint bestTargetPoint = null;
            Quaternion held = _ghostInstance.transform.rotation;

            foreach (BuildingPiece placed in BuildingPiece.AllPieces)
            {
                if (placed == null)
                {
                    continue;
                }

                // Cheap broad-phase cull before touching its snap points - keeps the search
                // bounded regardless of how many pieces exist in the world.
                if (Vector3.Distance(placed.transform.position, _ghostInstance.transform.position) > _snapSearchRadius)
                {
                    continue;
                }

                foreach (BuildingSnapPoint targetPoint in placed.SnapPoints)
                {
                    if (targetPoint == null || (SelectedPiece != null && SelectedPiece.LeadsOut && !IsOuterEdge(placed, targetPoint)))
                    {
                        continue;
                    }

                    foreach (BuildingSnapPoint ghostPoint in _ghostSnapPoints)
                    {
                        // Only match points of the same Kind - e.g. a Palisade's Corner points
                        // should only pull toward a Foundation's actual corners, never its
                        // edge midpoints (which Walls/Doors/Roof use). Without this, whichever
                        // point is merely closest wins regardless of what it conceptually is.
                        if (targetPoint.Kind != ghostPoint.Kind)
                        {
                            continue;
                        }

                        // Distance first; a small extra for a target point turned across the
                        // way the player holds the ghost breaks ties - where two walls meet at a
                        // corner their top points coincide, and a roof should follow the wall
                        // running the way the player faces, not the perpendicular one.
                        float turn = Quaternion.Angle(targetPoint.transform.rotation, held);
                        float score = (targetPoint.transform.position - ghostPoint.transform.position).sqrMagnitude
                            + SnapTurnPenalty * Mathf.Min(turn, 180f - turn) / 90f;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestGhostPoint = ghostPoint;
                            bestTargetPoint = targetPoint;
                        }
                    }
                }
            }

            if (bestGhostPoint == null)
            {
                return;
            }

            // Orient first - rotating the ghost moves every child snap point with it, so the
            // ghost snap point's world position has to be re-read afterward, not reused from
            // the search above, or the translate step below would align against a stale
            // (pre-rotation) position and miss.
            // A directional piece (a roof slope, a gable, a carved door) may face either way
            // along the target point: its front (+Z - the roof's eave, the door's наличник) turns
            // towards the player, and R (two presses) turns it the other way.
            Quaternion rotation = bestTargetPoint.transform.rotation;
            if (SelectedPiece != null && SelectedPiece.RisesTowardCentre)
            {
                rotation = HighSideTowardCentre(rotation, bestTargetPoint);
            }
            else if (SelectedPiece != null && SelectedPiece.LeadsOut)
            {
                rotation = LeadingOut(rotation, bestTargetPoint);
            }
            else if (SelectedPiece != null && SelectedPiece.Directional)
            {
                Quaternion flipped = rotation * Quaternion.Euler(0f, 180f, 0f);
                Quaternion wanted = GhostRotation() * Quaternion.Euler(0f, 180f, 0f);
                if (Quaternion.Angle(wanted, flipped) < Quaternion.Angle(wanted, rotation))
                {
                    rotation = flipped;
                }
            }

            _ghostInstance.transform.rotation = rotation;

            // Turned 180, the matched point swung to the piece's other end - its mirror twin
            // (a gable's other base corner) is now the one by the target; align that instead,
            // or the piece would slide a whole span past the target.
            float nearest = float.MaxValue;
            foreach (BuildingSnapPoint ghostPoint in _ghostSnapPoints)
            {
                float sqrDistance = (bestTargetPoint.transform.position - ghostPoint.transform.position).sqrMagnitude;
                if (ghostPoint.Kind == bestTargetPoint.Kind && sqrDistance < nearest)
                {
                    nearest = sqrDistance;
                    bestGhostPoint = ghostPoint;
                }
            }

            _ghostInstance.transform.position += bestTargetPoint.transform.position - bestGhostPoint.transform.position;
            IsSnapped = true;
        }

        /// <summary>The chosen point goes onto the placed snap point nearest to where the player aims, the piece
        /// turned about it by the quarter turn nearest to how it is held.</summary>
        private void ApplyChosenSnap(BuildingSnapPoint chosen)
        {
            BuildingSnapPoint target = null;
            float best = ChosenSnapReach * ChosenSnapReach;
            foreach (BuildingPiece placed in BuildingPiece.AllPieces)
            {
                if (placed == null || (placed.transform.position - _aimPoint).sqrMagnitude > _snapSearchRadius * _snapSearchRadius)
                {
                    continue;
                }

                foreach (BuildingSnapPoint point in placed.SnapPoints)
                {
                    float distance = point != null ? (point.transform.position - _aimPoint).sqrMagnitude : float.MaxValue;
                    if (distance < best)
                    {
                        best = distance;
                        target = point;
                    }
                }
            }

            if (target == null)
            {
                return;
            }

            Quaternion held = GhostRotation();
            Quaternion rotation = held;
            float least = float.MaxValue;
            for (int quarter = 0; quarter < 4; quarter++)
            {
                Quaternion turned = Quaternion.Euler(0f, target.transform.eulerAngles.y + quarter * 90f, 0f);
                float angle = Quaternion.Angle(turned, held);
                if (angle < least)
                {
                    least = angle;
                    rotation = turned;
                }
            }

            _ghostInstance.transform.rotation = rotation;
            _ghostInstance.transform.position += target.transform.position - chosen.transform.position;
            IsSnapped = true;
        }

        /// <summary>Of the two ways a roof slope or a gable can sit on its target (as the target
        /// point turns it, or 180 degrees round), the one whose high side - its highest snap
        /// point - ends up nearer the middle of the building: the average of the pieces round the
        /// target. So a slope rises to the ridge and a half gable to the apex however the player
        /// holds it (two halves of an end wall no longer both rise the same way).</summary>
        /// <summary>A floor's edge (not a wall's foot or top) on the player's side of it, with no other floor beyond.</summary>
        private bool IsOuterEdge(BuildingPiece owner, BuildingSnapPoint edge)
        {
            Vector3 outward = edge.transform.position - owner.transform.position;
            if (Mathf.Abs(outward.y) > FloorEdgeHeight)
            {
                return false;
            }

            outward.y = 0f;
            Vector3 eye = (AimOverride ?? new Ray(_cameraTransform.position, _cameraTransform.forward)).origin;
            if (outward.sqrMagnitude < 0.01f || Vector3.Dot(eye - edge.transform.position, outward) <= 0f)
            {
                return false;
            }

            Vector3 beyond = owner.transform.position + 2f * outward;
            foreach (BuildingPiece other in BuildingPiece.AllPieces)
            {
                if (other != null && other != owner && (other.transform.position - beyond).sqrMagnitude < 0.04f)
                {
                    return false;
                }
            }

            return true;
        }

        private static Quaternion LeadingOut(Quaternion rotation, BuildingSnapPoint target)
        {
            Vector3 outward = target.transform.position - target.GetComponentInParent<BuildingPiece>().transform.position;
            outward.y = 0f;
            Quaternion best = rotation;
            float most = float.MinValue;
            for (int quarter = 0; quarter < 4; quarter++)
            {
                Quaternion turned = rotation * Quaternion.Euler(0f, 90f * quarter, 0f);
                float along = Vector3.Dot(turned * Vector3.forward, outward);
                if (along > most)
                {
                    most = along;
                    best = turned;
                }
            }

            return best;
        }

        private Quaternion HighSideTowardCentre(Quaternion rotation, BuildingSnapPoint target)
        {
            Vector3 centre = Vector3.zero;
            int count = 0;
            foreach (BuildingPiece placed in BuildingPiece.AllPieces)
            {
                // Structure only (walls, floors, roofs) - a workbench or a chest beside the house
                // doesn't move its middle.
                if (placed != null && placed.SnapPoints.Count > 0
                    && (placed.transform.position - target.transform.position).sqrMagnitude <= _snapSearchRadius * _snapSearchRadius)
                {
                    centre += placed.transform.position;
                    count++;
                }
            }

            if (count == 0)
            {
                return rotation;
            }

            centre /= count;
            BuildingSnapPoint highest = null;
            foreach (BuildingSnapPoint point in _ghostSnapPoints)
            {
                if (highest == null || point.transform.localPosition.y > highest.transform.localPosition.y + 0.01f)
                {
                    highest = point;
                }
            }

            Quaternion flipped = rotation * Quaternion.Euler(0f, 180f, 0f);
            return HighSideDistance(rotation, target, highest, centre) <= HighSideDistance(flipped, target, highest, centre) ? rotation : flipped;
        }

        /// <summary>Where the high point lands (flat distance to the centre) if the ghost is turned
        /// so and its nearest matching point put on the target.</summary>
        private float HighSideDistance(Quaternion rotation, BuildingSnapPoint target, BuildingSnapPoint highest, Vector3 centre)
        {
            Transform ghost = _ghostInstance.transform;
            Quaternion previous = ghost.rotation;
            ghost.rotation = rotation;
            BuildingSnapPoint attach = null;
            float nearest = float.MaxValue;
            foreach (BuildingSnapPoint point in _ghostSnapPoints)
            {
                float d = (target.transform.position - point.transform.position).sqrMagnitude;
                if (point.Kind == target.Kind && d < nearest)
                {
                    nearest = d;
                    attach = point;
                }
            }

            Vector3 offset = attach != null ? target.transform.position - attach.transform.position : Vector3.zero;
            Vector3 high = highest.transform.position + offset - centre;
            ghost.rotation = previous;
            high.y = 0f;
            return high.sqrMagnitude;
        }

        /// <summary>A placed piece of the same kind at the ghost's pose (5 cm, 5 degrees).</summary>
        private bool SameAlreadyHere()
        {
            Transform ghost = _ghostInstance.transform;
            foreach (BuildingPiece placed in BuildingPiece.AllPieces)
            {
                // One fire holds one thing: a rack or a cauldron.
                if (placed != null && placed.Definition != null && placed.Definition.StandsOverFire && SelectedPiece.StandsOverFire
                    && (placed.transform.position - ghost.position).sqrMagnitude < 0.25f)
                {
                    return true;
                }

                if (placed != null && placed.Definition == SelectedPiece
                    && (placed.transform.position - ghost.position).sqrMagnitude < 0.0025f
                    && Quaternion.Angle(placed.transform.rotation, ghost.rotation) < 5f)
                {
                    return true;
                }
            }

            return false;
        }

        private Quaternion GhostRotation()
        {
            return Quaternion.Euler(0f, _cameraTransform.eulerAngles.y + _ghostYawOffset, 0f);
        }

        private void ApplyGhostMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            foreach (Renderer renderer in _ghostInstance.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                {
                    continue;
                }

                renderer.sharedMaterial = material;
                renderer.SetPropertyBlock(null); // the support colour of a valid ghost (ColourGhost)
            }
        }
    }
}
