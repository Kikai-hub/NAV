using System;
using System.Collections.Generic;
using NAV.Core.Localization;
using NAV.Gameplay.Building;
using NAV.Gameplay.Player;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// Choosing where the carpenter builds (VILLAGE_PLAN V7, developer 2026-12-18: "игрок подходит к
    /// строителю ... она появляется как призрак ... игрок выбирает место; сильный склон - нельзя"). After
    /// a house is picked in the carpenter's panel the whole house follows the player's aim as a ghost - its
    /// middle where the camera looks, the door toward the player; R turns it by 90 deg, the wheel by 15;
    /// LMB places it, RMB / Esc gives up. The ghost is green where the house can stand and red (with the
    /// reason, Problem) where not: outside the fence, ground too steep, something in the way (building
    /// pieces, trees, rocks), water. Placing puts down a house plot post at the house's door side and
    /// starts the building site (ConstructionSystem) - the carpenter does the rest. While placing the
    /// player's swing is held back (PlayerCombat asks IsPlacing). On the Settlement object.
    /// </summary>
    public class BlueprintPlacer : MonoBehaviour
    {
        private const float MaxAimDistance = 40f;
        private const float RotateStep = 90f;
        private const float WheelStep = 15f;
        private const string PlotPieceId = "HousePlotPostPiece";

        [SerializeField] private PlayerInputHandler _input;
        [Tooltip("Optional - found in the scene when empty.")]
        [SerializeField] private ConstructionSystem _construction;

        private HouseBlueprint _blueprint;
        private Transform _ghostRoot;
        private readonly List<Renderer> _ghostRenderers = new();
        private Material _valid;
        private Material _invalid;
        private bool _showsValid;
        private float _yaw;
        private Vector3 _origin;
        private Vector3 _centreOffset;
        private bool _hasAim;
        private int _startedFrame;

        public static BlueprintPlacer Instance { get; private set; }

        /// <summary>A house is being placed (the swing, the pause menu and the other panels hold back).</summary>
        public static bool IsPlacing => Instance != null && Instance._blueprint != null;

        /// <summary>Why the house can't stand where the ghost is (translated), or null.</summary>
        public string Problem { get; private set; }

        public HouseBlueprint Blueprint => _blueprint;

        /// <summary>What blocks the house now (a collider's name, for the console / debugging), or null.</summary>
        public string Blocker { get; private set; }

        /// <summary>A line for the HUD, already translated.</summary>
        public event Action<string> Message;

        private void OnEnable()
        {
            Instance = this;
            if (_construction == null)
            {
                _construction = GetComponent<ConstructionSystem>();
            }

            if (_input == null)
            {
                _input = FindAnyObjectByType<PlayerInputHandler>();
            }

            if (_input != null)
            {
                _input.AttackPerformed += HandleConfirm;
                _input.SecondaryPerformed += Cancel;
                _input.RotatePiecePerformed += HandleRotate;
                _input.CycleNextPerformed += HandleWheelNext;
                _input.CyclePreviousPerformed += HandleWheelPrevious;
            }
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.AttackPerformed -= HandleConfirm;
                _input.SecondaryPerformed -= Cancel;
                _input.RotatePiecePerformed -= HandleRotate;
                _input.CycleNextPerformed -= HandleWheelNext;
                _input.CyclePreviousPerformed -= HandleWheelPrevious;
            }

            Cancel();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Starts placing this house (the carpenter's panel).</summary>
        public void Begin(HouseBlueprint blueprint)
        {
            Cancel();
            if (blueprint == null || blueprint.Pieces.Count == 0 || _construction == null || _construction.Pieces == null)
            {
                return;
            }

            PlayerBuilding building = FindAnyObjectByType<PlayerBuilding>();
            _valid = building != null ? building.ValidGhostMaterial : null;
            _invalid = building != null ? building.InvalidGhostMaterial : null;
            _blueprint = blueprint;
            _startedFrame = Time.frameCount;
            Camera view = Camera.main;
            _yaw = view != null ? view.transform.eulerAngles.y : 0f;

            // The house's middle (its pieces' average) - that is what sits under the aim.
            Vector3 sum = Vector3.zero;
            foreach (HouseBlueprint.Piece piece in blueprint.Pieces)
            {
                sum += piece.Position;
            }

            _centreOffset = sum / blueprint.Pieces.Count;
            _centreOffset.y = 0f;
            BuildGhost();
            Message?.Invoke(Loc.T("Choose a place for the house: LMB - build here, R / wheel - turn, RMB / Esc - cancel."));
        }

        public void Cancel()
        {
            if (_ghostRoot != null)
            {
                Destroy(_ghostRoot.gameObject);
            }

            _ghostRoot = null;
            _ghostRenderers.Clear();
            _blueprint = null;
            Problem = null;
        }

        private void BuildGhost()
        {
            _ghostRoot = new GameObject($"House Ghost ({_blueprint.Id})").transform;
            for (int i = 0; i < _blueprint.Pieces.Count; i++)
            {
                BuildingPieceDefinition definition = _construction.Pieces.Get(_blueprint.Pieces[i].PieceId);
                if (definition == null)
                {
                    continue;
                }

                // Built at the origin facing +Z; the root moves and turns the whole house.
                GameObject ghost = PiecePlacer.Ghost(definition, _blueprint.Pieces[i].Position, _blueprint.Pieces[i].Rotation, _ghostRoot, _valid);
                _ghostRenderers.AddRange(ghost.GetComponentsInChildren<Renderer>());
            }

            BuildingPieceDefinition post = _construction.Pieces.Get(PlotPieceId);
            if (post != null)
            {
                GameObject ghost = PiecePlacer.Ghost(post, Vector3.zero, Quaternion.identity, _ghostRoot, _valid);
                _ghostRenderers.AddRange(ghost.GetComponentsInChildren<Renderer>());
            }

            _showsValid = true;
        }

        private void Update()
        {
            if (_blueprint == null)
            {
                return;
            }

            // Another window took over (dialogue, menu) - the ghost waits hidden.
            bool menu = _input != null && _input.MenuOpen;
            _ghostRoot.gameObject.SetActive(!menu);
            if (menu)
            {
                return;
            }

            Camera view = Camera.main;
            if (view == null)
            {
                return;
            }

            _hasAim = AimGround(view.transform, out Vector3 aim);
            if (!_hasAim)
            {
                Problem = Loc.T("Aim at the ground.");
                ShowValid(false);
                return;
            }

            Quaternion turn = Quaternion.Euler(0f, _yaw, 0f);
            _origin = aim - turn * _centreOffset;
            if (GroundUnder(_origin, out float originGround))
            {
                _origin.y = originGround;
            }

            // The post stands on the ground where aimed; the house at the highest ground under it.
            Vector3 house = ConstructionSystem.OnGround(_blueprint, _origin, _yaw);
            _ghostRoot.SetPositionAndRotation(house, turn);
            Problem = FindProblem(house, _yaw);
            ShowValid(Problem == null);
        }

        /// <summary>Why the house can't stand here (translated), or null.</summary>
        public string FindProblem(Vector3 origin, float yaw)
        {
            Settlement village = Settlement.Instance;
            if (village == null || !village.IsFounded)
            {
                return Loc.T("There is no village to build in.");
            }

            for (int i = 0; i < _blueprint.Pieces.Count; i++)
            {
                _blueprint.WorldPose(i, origin, yaw, out Vector3 position, out Quaternion _);
                if (!village.Contains(position))
                {
                    return Loc.T("The house must stand inside the village fence.");
                }
            }

            if (NAV.Gameplay.Environment.WaterBody.TryGetSurface(origin, out float water) && water > origin.y - 0.2f)
            {
                return Loc.T("You can't build on water.");
            }

            string ground = ConstructionSystem.GroundProblem(_blueprint, origin, yaw);
            if (ground != null)
            {
                return ground;
            }

            return SomethingInTheWay(origin, yaw) ? Loc.T("Something is in the way.") : null;
        }

        private static readonly Collider[] Overlaps = new Collider[32];

        /// <summary>Smaller than this (m tall) does not block a house - bushes, stones, sticks to pick up.</summary>
        private const float SmallObstacle = 1f;

        /// <summary>A placed building piece, a tree or a rock where the house's foundations go.</summary>
        private bool SomethingInTheWay(Vector3 origin, float yaw)
        {
            Blocker = null;
            for (int i = 0; i < _blueprint.Pieces.Count; i++)
            {
                if (_blueprint.Pieces[i].Position.y > 0.5f)
                {
                    continue;
                }

                _blueprint.WorldPose(i, origin, yaw, out Vector3 position, out Quaternion rotation);
                int count = Physics.OverlapBoxNonAlloc(position + Vector3.up * 1.2f, new Vector3(0.9f, 1f, 0.9f), Overlaps, rotation, ~0, QueryTriggerInteraction.Ignore);
                for (int c = 0; c < count; c++)
                {
                    Collider hit = Overlaps[c];
                    if (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic)
                    {
                        continue; // loose items, logs
                    }

                    if (hit is CharacterController || hit is TerrainCollider || hit.GetComponentInParent<NAV.Gameplay.Npc.NpcActor>() != null)
                    {
                        continue;
                    }

                    if (_input != null && hit.transform.IsChildOf(_input.transform))
                    {
                        continue; // the player's own colliders
                    }

                    BuildingPiece piece = hit.GetComponentInParent<BuildingPiece>();
                    bool blocks = piece != null && piece.IsPlaced;
                    if (!blocks && hit.GetComponentInParent<NAV.Gameplay.Items.ResourceNode>() != null)
                    {
                        blocks = hit.bounds.size.y >= SmallObstacle;
                    }

                    if (blocks)
                    {
                        Blocker = $"{hit.name} ({(piece != null ? piece.name : hit.transform.root.name)})";
                        return true;
                    }
                }
            }

            return false;
        }

        private static readonly RaycastHit[] AimHits = new RaycastHit[16];

        /// <summary>Where the camera looks on the ground (not on characters, ghosts or loose things).</summary>
        private bool AimGround(Transform view, out Vector3 point)
        {
            point = default;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, AimHits, MaxAimDistance, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = AimHits[i].collider;
                if (hit is CharacterController || (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic)
                    || hit.GetComponentInParent<NAV.Gameplay.Npc.NpcActor>() != null
                    || (_input != null && hit.transform.IsChildOf(_input.transform)))
                {
                    continue;
                }

                if (AimHits[i].distance < nearest)
                {
                    nearest = AimHits[i].distance;
                    point = AimHits[i].point;
                }
            }

            return nearest < float.MaxValue;
        }

        private static bool GroundUnder(Vector3 point, out float height) => ConstructionSystem.GroundHeight(point, out height);

        private void ShowValid(bool valid)
        {
            if (valid == _showsValid)
            {
                return;
            }

            _showsValid = valid;
            Material material = valid ? _valid : _invalid;
            if (material == null)
            {
                return;
            }

            foreach (Renderer renderer in _ghostRenderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = material;
                }

                renderer.sharedMaterials = materials;
            }
        }

        // ---- input ----

        private void HandleRotate()
        {
            if (_blueprint != null)
            {
                _yaw += RotateStep;
            }
        }

        private void HandleWheelNext()
        {
            if (_blueprint != null)
            {
                _yaw += WheelStep;
            }
        }

        private void HandleWheelPrevious()
        {
            if (_blueprint != null)
            {
                _yaw -= WheelStep;
            }
        }

        private void HandleConfirm()
        {
            if (_blueprint == null || Time.frameCount == _startedFrame || (_input != null && _input.MenuOpen))
            {
                return;
            }

            if (!_hasAim || Problem != null)
            {
                Message?.Invoke(Problem ?? Loc.T("Aim at the ground."));
                return;
            }

            BuildingPieceDefinition postDefinition = _construction.Pieces.Get(PlotPieceId);
            BuildingPiece post = postDefinition != null ? PiecePlacer.Place(postDefinition, _origin, Quaternion.Euler(0f, _yaw, 0f)) : null;
            HousePlot plot = post != null ? post.GetComponent<HousePlot>() : null;
            if (plot == null)
            {
                Debug.LogError($"[Housing] No house plot post piece '{PlotPieceId}' - the house can't be placed.", this);
                return;
            }

            HouseBlueprint blueprint = _blueprint;
            Cancel();
            _construction.StartSite(plot, blueprint);
        }

        /// <summary>Esc gives up too (called by the carpenter's panel UI, which reads the key).</summary>
        public void CancelFromKey() => Cancel();
    }
}
