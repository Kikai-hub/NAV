using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Interaction;
using NAV.Gameplay.Player;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// A bed building piece (STEAM_DEMO_PLAN stage 1b, developer 2026-11-30): E lies down and
    /// PlayerSleep skips the night to the morning. The first sleep binds the bed - from then on
    /// the player respawns here after death. Needs a roof over it (RoofProbe, checked when
    /// used, not every frame). WakePose picks a free standing spot beside the bed (either long
    /// side, then the foot end) so a bed pushed against a wall still works.
    /// </summary>
    public class Bed : MonoBehaviour, IInteractable
    {
        /// <summary>Every enabled bed, placed or not (use IsPlaced).</summary>
        public static readonly List<Bed> All = new();

        [Tooltip("Where the player stands up, in the bed's local space (y = floor level). The first free one is used.")]
        [SerializeField] private Vector3[] _wakeOffsets =
        {
            new(0.95f, -0.25f, 0f), new(-0.95f, -0.25f, 0f), new(0f, -0.25f, 1.45f), new(0f, -0.25f, -1.45f),
        };

        private BuildingPiece _piece;

        public bool IsPlaced => enabled && (_piece == null || _piece.IsPlaced);

        public string InteractionPrompt => NAV.Core.Localization.Loc.T("Sleep");

        private void Awake()
        {
            _piece = GetComponent<BuildingPiece>();
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        public bool CanInteract(GameObject interactor) => IsPlaced;

        public void Interact(GameObject interactor)
        {
            PlayerSleep sleep = interactor != null ? interactor.GetComponentInParent<PlayerSleep>() : null;
            if (sleep != null)
            {
                sleep.TrySleep(this);
            }
        }

        public bool IsSheltered => RoofProbe.HasRoof(transform.position, _piece);

        /// <summary>A free spot beside the bed facing away from it; falls back to the first
        /// offset when everything around is blocked (the player is teleported anyway).</summary>
        public void GetWakePose(out Vector3 position, out Quaternion rotation)
        {
            Vector3 fallback = transform.TransformPoint(_wakeOffsets.Length > 0 ? _wakeOffsets[0] : Vector3.zero);
            position = fallback;
            foreach (Vector3 offset in _wakeOffsets)
            {
                Vector3 feet = transform.TransformPoint(offset) + Vector3.up * 0.05f;
                // A standing player: capsule 0.35 m radius from 0.4 m to 1.6 m above the feet.
                if (!Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.6f, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    position = feet;
                    break;
                }
            }

            Vector3 away = position - transform.position;
            away.y = 0f;
            rotation = away.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(away.normalized, Vector3.up) : transform.rotation;
        }

        /// <summary>The placed bed nearest to position within maxDistance, or null (a saved
        /// binding finds its bed again after loading this way).</summary>
        public static Bed FindNear(Vector3 position, float maxDistance)
        {
            Bed best = null;
            float bestSqr = maxDistance * maxDistance;
            foreach (Bed bed in All)
            {
                if (bed == null || !bed.IsPlaced)
                {
                    continue;
                }

                float sqr = (bed.transform.position - position).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = bed;
                }
            }

            return best;
        }
    }
}
