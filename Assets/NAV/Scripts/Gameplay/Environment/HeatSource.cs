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

        private NAV.Gameplay.Building.BuildingPiece _piece;

        private void Awake()
        {
            _piece = GetComponentInParent<NAV.Gameplay.Building.BuildingPiece>();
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
