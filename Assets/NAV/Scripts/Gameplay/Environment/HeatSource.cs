using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Environment
{
    /// <summary>
    /// Something that warms the air around it - a campfire, a forge, a furnace. Within Radius the
    /// cold doesn't bite (PlayerCold). Registered while enabled; a placed building piece only counts
    /// once it is placed (not its ghost).
    /// </summary>
    public class HeatSource : MonoBehaviour
    {
        private static readonly List<HeatSource> Active = new();

        [SerializeField, Min(0.5f)] private float _radius = 5f;

        [Tooltip("An open fire a pot can hang over (the campfire), not one inside a furnace.")]
        [SerializeField] private bool _open;

        private NAV.Gameplay.Building.BuildingPiece _piece;
        // How far its lowest solid part is below its pivot: where the feet of a tripod over it stand.
        private float _foot;

        private void Awake()
        {
            _piece = GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>();
            if (_open && (_piece != null ? _piece.gameObject : gameObject).TryGetComponent(out BoxCollider body))
            {
                _foot = (body.size.y * 0.5f - body.center.y) * body.transform.lossyScale.y; // not bounds: they are empty until physics has run
            }
        }

        private void OnEnable()
        {
            Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        // Higher or lower than this it is on another floor, not beside the fire.
        private const float SameLevel = 3.5f;

        /// <summary>The nearest fire within this distance (m, over the ground) of the point.</summary>
        public static bool TryNearest(Vector3 position, float within, out Vector3 fire)
        {
            fire = default;
            float best = within * within;
            bool found = false;
            foreach (HeatSource source in Active)
            {
                Vector3 offset = source.transform.position - position;
                float height = Mathf.Abs(offset.y);
                offset.y = 0f;
                float sqr = offset.sqrMagnitude;
                if (sqr <= best && height <= SameLevel && (source._piece == null || source._piece.IsPlaced))
                {
                    best = sqr;
                    fire = source.transform.position;
                    found = true;
                }
            }

            return found;
        }

        // A pot hangs this far above its fire at most.
        private const float PotHeight = 1.5f;

        /// <summary>The nearest open fire within this distance (m, over the ground) on the same floor; foot is
        /// the middle of its base.</summary>
        public static bool TryNearestOpen(Vector3 position, float within, out Vector3 foot)
        {
            foot = default;
            float best = within * within;
            bool found = false;
            foreach (HeatSource source in Active)
            {
                Vector3 offset = source.transform.position - position;
                if (!source._open || Mathf.Abs(offset.y) > PotHeight || (source._piece != null && !source._piece.IsPlaced))
                {
                    continue;
                }

                offset.y = 0f;
                if (offset.sqrMagnitude <= best)
                {
                    best = offset.sqrMagnitude;
                    foot = source.transform.position + Vector3.down * source._foot;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>True when a heat source warms the point.</summary>
        public static bool IsWarmAt(Vector3 position)
        {
            foreach (HeatSource source in Active)
            {
                if (source._piece != null && !source._piece.IsPlaced)
                {
                    continue;
                }

                if ((source.transform.position - position).sqrMagnitude <= source._radius * source._radius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
