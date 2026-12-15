using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Building;
using NAV.Gameplay.Interaction;

namespace NAV.Gameplay.Settlements
{
    /// <summary>
    /// The chief's seat building piece (VILLAGE_PLAN V3): built in the player's house it founds the
    /// village - the house becomes the chief's, the fence rises around it. Settlement does the work
    /// (it hears PlayerBuilding.PieceBuilt); the seat only knows where it stands and offers E
    /// "Found the village" again when founding was refused (no roof/walls/door yet - the player
    /// finishes the house and tries again without rebuilding the seat). The pivot is at floor level.
    /// </summary>
    [RequireComponent(typeof(BuildingPiece))]
    public class ChiefSeat : MonoBehaviour, IInteractable
    {
        /// <summary>Every enabled seat, placed or not (see IsPlaced).</summary>
        public static readonly List<ChiefSeat> All = new();

        private BuildingPiece _piece;

        public BuildingPiece Piece => _piece;
        public bool IsPlaced => enabled && _piece != null && _piece.IsPlaced;

        /// <summary>Fires when this seat is switched off (demolished or unloaded).</summary>
        public event System.Action<ChiefSeat> Removed;

        private void Awake()
        {
            _piece = GetComponent<BuildingPiece>();
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            Removed?.Invoke(this);
        }

        public string InteractionPrompt => NAV.Core.Localization.Loc.T("Found the village");

        /// <summary>Only while this seat could (re)found the village: no village yet, or a dormant
        /// one whose seat is gone. The seat of a working village has nothing to do on E.</summary>
        public bool CanInteract(GameObject interactor)
        {
            Settlement settlement = Settlement.Instance;
            return IsPlaced && settlement != null && settlement.Seat != this && (!settlement.IsFounded || settlement.IsDormant);
        }

        public void Interact(GameObject interactor)
        {
            Settlement settlement = Settlement.Instance;
            if (settlement != null)
            {
                settlement.TryFound(this);
            }
        }

        /// <summary>The placed seat nearest to position within maxDistance, or null (a loaded
        /// village finds its seat again this way).</summary>
        public static ChiefSeat FindNear(Vector3 position, float maxDistance)
        {
            ChiefSeat best = null;
            float bestSqr = maxDistance * maxDistance;
            foreach (ChiefSeat seat in All)
            {
                if (seat == null || !seat.IsPlaced)
                {
                    continue;
                }

                float sqr = (seat.transform.position - position).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = seat;
                }
            }

            return best;
        }
    }
}
