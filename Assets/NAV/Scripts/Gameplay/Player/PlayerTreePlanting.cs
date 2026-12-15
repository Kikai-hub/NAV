using UnityEngine;
using NAV.Gameplay.Building;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;
using NAV.World.Trees;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// Planting a sapling (VILLAGE_PLAN V2): with a sapling item in the main hand a see-through
    /// sapling follows the aim on the ground - green where it may go, red where not (the reason is
    /// shown under the crosshair, PlantingHint) - and LMB plants it (one sapling from the
    /// inventory, TreeGrowthSystem.Plant). PlayerCombat doesn't swing while this is active.
    /// The rules themselves are TreeGrowthSystem.FindPlantingProblem, shared with the lumberjack.
    /// </summary>
    public class PlayerTreePlanting : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler _inputHandler;
        [SerializeField] private PlayerEquipment _equipment;
        [SerializeField] private PlayerInventory _inventory;
        [Tooltip("Aim from here (the camera). Main camera when empty.")]
        [SerializeField] private Transform _cameraTransform;
        [Tooltip("Furthest a sapling may be planted from the player, metres.")]
        [SerializeField, Min(1f)] private float _reach = 4.5f;
        [SerializeField, Min(0.1f)] private float _plantCooldown = 0.5f;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        private PlayerBuilding _building;
        private TreeSpeciesDefinition _ghostSpecies;
        private GameObject _ghost;
        private Renderer[] _ghostRenderers;
        private bool _hasPoint;
        private Vector3 _point;
        private string _problem;
        private bool? _shownValid;
        private float _nextPlantTime;

        /// <summary>A sapling is in the hand and a world with tree growth is open.</summary>
        public bool IsActive { get; private set; }

        /// <summary>LMB would plant right now.</summary>
        public bool CanPlantNow => IsActive && _hasPoint && _problem == null;

        /// <summary>The line under the crosshair while active: what LMB does, or why it can't.</summary>
        public string PlantingHint
        {
            get
            {
                if (!IsActive)
                {
                    return null;
                }

                if (!_hasPoint)
                {
                    return NAV.Core.Localization.Loc.T("Aim at the ground");
                }

                return _problem != null
                    ? NAV.Core.Localization.Loc.T(_problem)
                    : NAV.Core.Localization.Loc.F("[LMB] Plant: {0}", _ghostSpecies.DisplayName);
            }
        }

        private void Awake()
        {
            // Not "??=": a missing serialized reference is a Unity fake-null, which ?? doesn't see.
            if (_inputHandler == null)
            {
                _inputHandler = GetComponent<PlayerInputHandler>();
            }

            if (_equipment == null)
            {
                _equipment = GetComponent<PlayerEquipment>();
            }

            if (_inventory == null)
            {
                _inventory = GetComponent<PlayerInventory>();
            }

            _building = GetComponent<PlayerBuilding>();
            if (_inputHandler == null || _equipment == null || _inventory == null)
            {
                Debug.LogError($"{nameof(PlayerTreePlanting)} on '{name}' needs PlayerInputHandler, PlayerEquipment and PlayerInventory.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.AttackPerformed += HandleAttack;
            }
        }

        private void OnDisable()
        {
            if (_inputHandler != null)
            {
                _inputHandler.AttackPerformed -= HandleAttack;
            }

            IsActive = false;
            DestroyGhost();
        }

        private void Update()
        {
            TreeGrowthSystem growth = TreeGrowthSystem.Instance;
            ItemDefinition held = _equipment.MainHand;
            TreeSpeciesDefinition species = growth != null && held != null && held.IsPlantable ? growth.SpeciesForSapling(held) : null;
            IsActive = species != null && !_inputHandler.MenuOpen && (_building == null || !_building.IsBuildModeActive);
            if (!IsActive)
            {
                _hasPoint = false;
                DestroyGhost();
                return;
            }

            if (species != _ghostSpecies || _ghost == null)
            {
                DestroyGhost();
                _ghostSpecies = species;
                _ghost = growth.CreateSaplingGhost(species);
                _ghostRenderers = _ghost != null ? _ghost.GetComponentsInChildren<Renderer>() : new Renderer[0];
                _shownValid = null;
            }

            _hasPoint = FindGround(out RaycastHit hit);
            if (_hasPoint)
            {
                _point = hit.point;
                _problem = growth.FindPlantingProblem(species, hit.point, hit.normal, hit.collider);
            }
            else
            {
                _problem = null;
            }

            if (_ghost != null)
            {
                _ghost.SetActive(_hasPoint);
                if (_hasPoint)
                {
                    _ghost.transform.position = _point;
                    SetGhostLook(_problem == null);
                }
            }
        }

        private void HandleAttack()
        {
            if (!CanPlantNow || Time.time < _nextPlantTime)
            {
                return;
            }

            ItemDefinition item = _equipment.MainHand;
            if (_inventory.Inventory.RemoveItem(item, 1) < 1)
            {
                return;
            }

            _nextPlantTime = Time.time + _plantCooldown;
            TreeGrowthSystem.Instance.Plant(_ghostSpecies, _point, Random.Range(0f, 360f));
        }

        // The ground under the crosshair within reach, looking past the player's own body.
        private bool FindGround(out RaycastHit ground)
        {
            ground = default;
            Transform eye = _cameraTransform != null ? _cameraTransform : (UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform : null);
            if (eye == null)
            {
                return false;
            }

            float length = _reach + Vector3.Distance(eye.position, transform.position) + 1f;
            int count = Physics.RaycastNonAlloc(eye.position, eye.forward, Hits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance >= nearest || hit.collider is CharacterController || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                nearest = hit.distance;
                ground = hit;
                found = true;
            }

            if (!found)
            {
                return false;
            }

            Vector3 flat = ground.point - transform.position;
            flat.y = 0f;
            return flat.magnitude <= _reach;
        }

        private void SetGhostLook(bool valid)
        {
            if (_shownValid == valid || _building == null)
            {
                return;
            }

            _shownValid = valid;
            Material material = valid ? _building.ValidGhostMaterial : _building.InvalidGhostMaterial;
            if (material == null)
            {
                return;
            }

            foreach (Renderer renderer in _ghostRenderers)
            {
                if (renderer == null || renderer is ParticleSystemRenderer)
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

        private void DestroyGhost()
        {
            if (_ghost != null)
            {
                Destroy(_ghost);
            }

            _ghost = null;
            _ghostSpecies = null;
            _ghostRenderers = null;
        }
    }
}
