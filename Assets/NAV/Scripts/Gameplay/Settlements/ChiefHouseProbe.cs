using UnityEngine;
using NAV.Gameplay.Building;

namespace NAV.Gameplay.Settlements
{
    /// <summary>
    /// "Does the chief's seat stand in a house?" (VILLAGE_PLAN 12.5) - a cheap one-off check, no
    /// room flood fill: a roof over the seat (RoofProbe), walls around it (horizontal rays from the
    /// seat, most of them must hit a placed building piece within WallDistance) and a placed door
    /// nearby. Returns the reason it is not a house, or null.
    /// </summary>
    public static class ChiefHouseProbe
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Collider[] Nearby = new Collider[128];

        public static string FindProblem(Vector3 seatFloor, BuildingPiece seatPiece, SettlementDefinition rules)
        {
            if (!RoofProbe.HasRoof(seatFloor, seatPiece))
            {
                return "The chief's seat needs a house: there is no roof over it.";
            }

            if (CountWalls(seatFloor, seatPiece, rules) < rules.WallRaysNeeded)
            {
                return "The chief's seat needs a house: there are not enough walls around it.";
            }

            if (!HasDoorNear(seatFloor, rules.DoorDistance))
            {
                return "The chief's house needs a door.";
            }

            return null;
        }

        public static int CountWalls(Vector3 seatFloor, BuildingPiece seatPiece, SettlementDefinition rules)
        {
            Vector3 origin = seatFloor + Vector3.up * rules.WallRayHeight;
            int walls = 0;
            for (int i = 0; i < rules.WallRays; i++)
            {
                float angle = i * Mathf.PI * 2f / rules.WallRays;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                if (FirstSolidIsPiece(origin, direction, rules.WallDistance, seatPiece))
                {
                    walls++;
                }
            }

            return walls;
        }

        // Like RoofProbe: the nearest solid thing along the ray must be a placed piece; characters
        // and loose rigidbodies (the player, logs) are looked through, terrain and trees are not walls.
        private static bool FirstSolidIsPiece(Vector3 start, Vector3 direction, float length, BuildingPiece ownPiece)
        {
            int count = Physics.RaycastNonAlloc(start, direction, Hits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool wall = false;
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
                wall = piece != null && piece.IsPlaced;
            }

            return wall;
        }

        private static bool HasDoorNear(Vector3 position, float distance)
        {
            int count = Physics.OverlapSphereNonAlloc(position, distance, Nearby, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                BuildingDoor door = Nearby[i].GetComponentInParent<BuildingDoor>();
                if (door == null)
                {
                    continue;
                }

                BuildingPiece piece = door.GetComponent<BuildingPiece>();
                if (piece != null && piece.IsPlaced)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
