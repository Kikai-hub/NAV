using UnityEngine;
using NAV.Gameplay.Interaction;

namespace NAV.Gameplay.Player
{
    /// <summary>
    /// GDD_v0.1 section 9 "Death": spawned by PlayerDeath at the death location, holding the
    /// Inventory extracted from the player at that moment (same capacity/slot layout - see
    /// Inventory.ExtractAll). Raycast-interactable (same idiom as ItemPickup/ResourceNode), but
    /// Interact() itself does nothing - it only exists so PlayerInteractor.Interacted fires,
    /// which GravestoneUIController listens for to open a grid panel (same look as the
    /// Inventory panel) the player drags items out of by hand, or empties in one click via its
    /// Move All button. Opening/moving items is deliberately a UI-layer job, not this class's -
    /// see ARCHITECTURE_v0.1.md's "gameplay shouldn't own UI" rule. Destroys itself once
    /// Contents is fully emptied, however that happened.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Gravestone : MonoBehaviour, IInteractable, NAV.Gameplay.Inventory.IItemContainer
    {
        public string ContainerTitle => OldBelongings ? NAV.Core.Localization.Loc.T("Old Belongings") : NAV.Core.Localization.Loc.T("Gravestone");

        /// <summary>The stone that holds a world's things from before character profiles
        /// (SaveManager, 2026-11-17) rather than a death's - only its title and prompt differ.</summary>
        public bool OldBelongings { get; set; }
        public bool IsStorage => false;

        private string _ownerName;

        /// <summary>The name of the character who died here (2026-11-17, developer: shown above
        /// the stone so it can be seen from afar - GravestoneNameLabel). Empty for the Old
        /// Belongings stone.</summary>
        public string OwnerName
        {
            get => _ownerName;
            set
            {
                _ownerName = value;
                OwnerNameChanged?.Invoke();
            }
        }

        public event System.Action OwnerNameChanged;

        // Fully-qualified everywhere in this file (rather than "using NAV.Gameplay.Inventory;"):
        // this namespace, NAV.Gameplay.Player, is a sibling of NAV.Gameplay.Inventory under the
        // shared NAV.Gameplay parent, so the bare name "Inventory" resolves to that sibling
        // *namespace* before a using-directive is even consulted (CS0118) - a using-alias at
        // the top of the file doesn't help either, since the same namespace-first lookup still
        // wins before reaching it.
        public NAV.Gameplay.Inventory.Inventory Contents { get; private set; }

        public string InteractionPrompt => OldBelongings ? NAV.Core.Localization.Loc.T("Open old belongings") : NAV.Core.Localization.Loc.T("Open gravestone");

        [Tooltip("How deep the stone sits in the water when it floats (m, from its bottom to the surface).")]
        [SerializeField, Min(0f)] private float _floatDraft = 0.35f;
        [Tooltip("How far a floating stone rocks on the waves (degrees).")]
        [SerializeField, Min(0f)] private float _rockDegrees = 4f;

        /// <summary>The dead body's layer (Ragdoll's default) - the stone stands where the player
        /// died, so the falling body passes through it instead of being thrown off it.</summary>
        private const string RagdollLayerName = "Ragdoll";
        /// <summary>Water higher than this above the stone's bottom can lift it (the sea's waves included).</summary>
        private const float WaterCheckMargin = 3f;
        /// <summary>How high above the death point the ground search starts (a body half in a slope).</summary>
        private const float GroundSearchUp = 1.5f;
        private const float GroundSearchDistance = 500f;

        private float _bottomY;
        private float _halfHeight;
        private Quaternion _baseRotation;
        private bool _nearWater;
        private float _phase;

        /// <summary>Where the stone stands when the water does not lift it (on the ground or the
        /// bottom) - what the save keeps, so a floating stone floats again after loading.</summary>
        public Vector3 RestingPosition => new(transform.position.x, _bottomY + _halfHeight, transform.position.z);
        public Quaternion RestingRotation => _baseRotation;

        /// <summary>Instantiates prefab with its bottom on groundPosition (ground level under the
        /// death point - see GroundBelow), then fills it with contents. If water stands over that
        /// ground the stone floats on it (2026-11-17, developer: the stone stays where the player
        /// died, and floats when they died in water). Mirrors ItemPickup.SpawnInWorld's role as
        /// the shared spawn path.</summary>
        public static Gravestone Spawn(Gravestone prefab, Vector3 groundPosition, Quaternion rotation, NAV.Gameplay.Inventory.Inventory contents)
        {
            Gravestone instance = Instantiate(prefab, groundPosition, rotation);
            instance.Settle(groundPosition.y);
            instance.Configure(contents);
            return instance;
        }

        /// <summary>Height of the ground (or a floor, or the sea bottom) under point - the first
        /// solid, non-trigger collider below it that is not part of ignore (the dying player) or
        /// a ragdoll. Falls back to point.y when there is nothing below.</summary>
        public static float GroundBelow(Vector3 point, Transform ignore)
        {
            RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * GroundSearchUp, Vector3.down, GroundSearchDistance, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            int ragdollLayer = LayerMask.NameToLayer(RagdollLayerName);
            foreach (RaycastHit hit in hits)
            {
                Transform hitTransform = hit.collider.transform;
                if ((ignore != null && hitTransform.IsChildOf(ignore))
                    || hit.collider.gameObject.layer == ragdollLayer
                    || hit.collider.GetComponentInParent<Gravestone>() != null
                    || hit.collider.GetComponentInParent<NAV.Gameplay.Environment.WaterBody>() != null)
                {
                    continue;
                }

                return hit.point.y;
            }

            return point.y;
        }

        /// <summary>Every gravestone in the world - SaveManager saves them with their contents
        /// (2026-11-12: dying, quitting and loading used to lose the stone and everything in it).</summary>
        public static readonly System.Collections.Generic.List<Gravestone> All = new();

        /// <summary>Puts a saved gravestone back exactly where it stood (already on the ground).</summary>
        public static Gravestone Restore(Gravestone prefab, Vector3 position, Quaternion rotation, NAV.Gameplay.Inventory.Inventory contents)
        {
            Gravestone instance = Instantiate(prefab, position, rotation);
            instance.Settle(position.y - instance.HalfHeight());
            instance.Configure(contents);
            return instance;
        }

        private float HalfHeight() => GetComponent<Collider>().bounds.extents.y;

        /// <summary>Stands the stone with its bottom at bottomY (keeping x/z and rotation), keeps
        /// the dead body from bumping into it, and starts following the water when water could
        /// cover that spot.</summary>
        private void Settle(float bottomY)
        {
            _baseRotation = transform.rotation;
            _halfHeight = HalfHeight();
            _bottomY = bottomY;
            transform.position = new Vector3(transform.position.x, _bottomY + _halfHeight, transform.position.z);
            _phase = Random.value * 10f;

            int ragdollLayer = LayerMask.NameToLayer(RagdollLayerName);
            if (ragdollLayer >= 0)
            {
                foreach (Collider part in GetComponentsInChildren<Collider>())
                {
                    part.excludeLayers |= 1 << ragdollLayer;
                }
            }

            _nearWater = NAV.Gameplay.Environment.WaterBody.TryGetSurface(transform.position, out float surface)
                && surface + WaterCheckMargin > _bottomY;
            FollowWater();
        }

        private void Update()
        {
            if (_nearWater)
            {
                FollowWater();
            }
        }

        /// <summary>Floats on the surface (waves included) when the water is deep enough to lift
        /// the stone, otherwise stands on the bottom; rocks a little while afloat.</summary>
        private void FollowWater()
        {
            Vector3 position = transform.position;
            float standing = _bottomY + _halfHeight;
            float afloat = NAV.Gameplay.Environment.WaterBody.TryGetSurface(position, out float surface)
                ? surface - _floatDraft + _halfHeight
                : float.MinValue;
            position.y = Mathf.Max(standing, afloat);
            transform.position = position;

            float lift = Mathf.Clamp01((afloat - standing) / 0.3f);
            if (lift <= 0f)
            {
                transform.rotation = _baseRotation;
                return;
            }

            float time = Time.time + _phase;
            float pitch = Mathf.Sin(time * 0.9f) * _rockDegrees * lift;
            float roll = Mathf.Sin(time * 0.7f + 1.3f) * _rockDegrees * 0.75f * lift;
            transform.rotation = _baseRotation * Quaternion.Euler(pitch, 0f, roll);
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private void OnDestroy()
        {
            if (Contents != null)
            {
                Contents.Changed -= HandleContentsChanged;
            }
        }

        private void Configure(NAV.Gameplay.Inventory.Inventory contents)
        {
            Contents = contents;
            Contents.Changed += HandleContentsChanged;
        }

        private void HandleContentsChanged()
        {
            if (Contents.IsEmpty)
            {
                Destroy(gameObject);
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return Contents != null && !Contents.IsEmpty;
        }

        public void Interact(GameObject interactor)
        {
            // Intentionally empty - see class doc comment. PlayerInteractor fires Interacted
            // right after calling this, which is what GravestoneUIController actually reacts to.
        }
    }
}
