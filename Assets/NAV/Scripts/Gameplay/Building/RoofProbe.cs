using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// "Is there a roof over this spot?" - shared by everything that must stand under a roof
    /// (the workbench, the bed). Five rays go up from a little above the spot (the centre and
    /// four around it); the ray straight up must hit a roof, and at least RaysNeeded of the
    /// five - a spot under the edge of a roof (a 45-degree-turned hut, an overhang without a
    /// collider) still counts. The first solid thing above must be a placed building piece
    /// other than the one asking; terrain, trees or nothing at all mean open sky. Characters
    /// and rigidbodies (the player standing on the roof, creatures, logs) are not a roof.
    /// </summary>
    public static class RoofProbe
    {
        private const float RayStartHeight = 1.4f;
        private const float RayLength = 25f;
        private const float RayOffset = 0.45f;
        private const int RaysNeeded = 3;

        private static readonly Vector2[] RayOffsets =
        {
            Vector2.zero, new(1f, 0f), new(-1f, 0f), new(0f, 1f), new(0f, -1f),
        };

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>True if position is sheltered; ownPiece (may be null) is skipped, so a
        /// piece's own collider above its pivot doesn't count as its roof.</summary>
        public static bool HasRoof(Vector3 position, BuildingPiece ownPiece)
        {
            int covered = 0;
            Vector3 origin = position + Vector3.up * RayStartHeight;
            foreach (Vector2 offset in RayOffsets)
            {
                Vector3 start = origin + new Vector3(offset.x, 0f, offset.y) * RayOffset;
                if (RayHitsRoof(start, ownPiece))
                {
                    covered++;
                }
                else if (offset == Vector2.zero)
                {
                    // Nothing right above the spot itself - not sheltered, however the rest look.
                    return false;
                }
            }

            return covered >= RaysNeeded;
        }

        private static bool RayHitsRoof(Vector3 start, BuildingPiece ownPiece)
        {
            int count = Physics.RaycastNonAlloc(start, Vector3.up, Hits, RayLength, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool roof = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance >= nearest)
                {
                    continue;
                }

                BuildingPiece piece = hit.collider.GetComponentInParent<BuildingPiece>();
                if (piece != null && piece == ownPiece)
                {
                    continue;
                }

                if (hit.collider is CharacterController || hit.collider.attachedRigidbody != null)
                {
                    continue;
                }

                nearest = hit.distance;
                roof = piece != null && piece.IsPlaced;
            }

            return roof;
        }
    }
}
