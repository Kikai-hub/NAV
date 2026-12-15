using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Interaction;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// A door or gate on a building piece: E opens or closes it. Each leaf is a hinge Transform
    /// (pivot on the hinge edge) that swings by its angle around Y; the leaf's own collider is
    /// below the hinge, so it moves with it and the opening becomes passable. Pure toggle state,
    /// not saved - doors load closed. A build-ghost copy has this behaviour switched off by
    /// PlayerBuilding, and an unplaced piece can't be used.
    /// </summary>
    public class BuildingDoor : MonoBehaviour, IInteractable
    {
        [System.Serializable]
        private class Leaf
        {
            public Transform Hinge;
            [Tooltip("Degrees around the hinge's Y when open (sign = which way it swings).")]
            public float OpenAngle = 95f;
        }

        [SerializeField] private Leaf[] _leaves = new Leaf[0];
        [SerializeField, Min(0.05f)] private float _swingSeconds = 0.6f;

        private BuildingPiece _piece;
        private float _openAmount;

        public bool IsOpen { get; private set; }

        /// <summary>The swinging leaves' hinge Transforms (each leaf's collider is under its hinge).</summary>
        public IEnumerable<Transform> Hinges
        {
            get
            {
                foreach (Leaf leaf in _leaves)
                {
                    if (leaf.Hinge != null)
                    {
                        yield return leaf.Hinge;
                    }
                }
            }
        }

        /// <summary>Name shown in the prompt when the door is not a building piece (the village
        /// fence's gates); the piece's own name wins.</summary>
        public string DisplayNameOverride { get; set; }

        public string InteractionPrompt
        {
            get
            {
                string name = _piece != null && _piece.Definition != null ? _piece.Definition.DisplayName
                    : NAV.Core.Localization.Loc.T(string.IsNullOrEmpty(DisplayNameOverride) ? "door" : DisplayNameOverride);
                return IsOpen ? NAV.Core.Localization.Loc.F("Close {0}", name) : NAV.Core.Localization.Loc.F("Open {0}", name);
            }
        }

        private void Awake()
        {
            _piece = GetComponent<BuildingPiece>();

            // The leaves are left out of the NavMesh (VILLAGE_PLAN 12.1): the way through a shut
            // door stays on the mesh and residents open it themselves (NpcLocomotion); creatures
            // still bump into the real leaf collider.
            float leafBottom = float.MaxValue;
            foreach (Leaf leaf in _leaves)
            {
                if (leaf.Hinge != null && leaf.Hinge.GetComponent<Unity.AI.Navigation.NavMeshModifier>() == null)
                {
                    leaf.Hinge.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
                }

                if (leaf.Hinge != null)
                {
                    foreach (Collider collider in leaf.Hinge.GetComponentsInChildren<Collider>(true))
                    {
                        leafBottom = Mathf.Min(leafBottom, collider.bounds.min.y);
                    }
                }
            }

            IgnoreOverheadParts(leafBottom);
        }

        // Parts above the opening (the lintel) are left out of the NavMesh too (2026-12-15, V4): the
        // NavMesh rounds floor and ceiling inwards by a voxel each, so the 1.9 m under a lintel standing
        // on a foundation became less than the agent's 1.75 m and the doorway dropped out of the mesh -
        // residents couldn't get in. Overhead parts never stop anyone on foot; creatures still bump
        // into their real colliders.
        private const float OverheadClearance = 1.2f;

        private void IgnoreOverheadParts(float leafBottom)
        {
            if (leafBottom == float.MaxValue)
            {
                return;
            }

            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger || collider.bounds.min.y < leafBottom + OverheadClearance
                    || collider.GetComponentInParent<Unity.AI.Navigation.NavMeshModifier>() != null)
                {
                    continue;
                }

                var modifier = collider.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
                modifier.ignoreFromBuild = true;
                modifier.applyToChildren = false;
            }
        }

        public bool CanInteract(GameObject interactor) => enabled && (_piece == null || _piece.IsPlaced);

        /// <summary>Opened or closed by a player here (not by SetOpen) - multiplayer sends it.</summary>
        public event System.Action<BuildingDoor, bool> Toggled;

        public void Interact(GameObject interactor)
        {
            IsOpen = !IsOpen;
            Toggled?.Invoke(this, IsOpen);
        }

        /// <summary>Opens or closes it without announcing it (another player did, online).</summary>
        public void SetOpen(bool open)
        {
            IsOpen = open;
        }

        private void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(_openAmount, target))
            {
                return;
            }

            _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime / _swingSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, _openAmount);
            foreach (Leaf leaf in _leaves)
            {
                if (leaf.Hinge != null)
                {
                    leaf.Hinge.localRotation = Quaternion.Euler(0f, leaf.OpenAngle * eased, 0f);
                }
            }
        }
    }
}
