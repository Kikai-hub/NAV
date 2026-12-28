using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>What a piece does for the comfort of a room. Only the best piece of each group counts,
    /// so ten chests are no better than one - a room wants different things. Serialized in piece
    /// definitions - never renumber, only append.</summary>
    public enum ComfortGroup
    {
        None = 0,
        Fire = 1,
        Bed = 2,
        Table = 3,
        Seat = 4,
        Storage = 5,
        Craft = 6,
        Decor = 7,
    }

    /// <summary>
    /// How cosy a spot is (B3, 2026-12-28): 0 outside; indoors 1, plus the best piece of each
    /// ComfortGroup nearby (BuildingPieceDefinition.Comfort). Indoors = a roof overhead (RoofProbe) and
    /// building pieces most of the way round. PlayerRest turns it into the rested bonus.
    /// </summary>
    public static class Comfort
    {
        private const int WallRays = 12;
        private const float WallRayHeight = 1.2f;
        // A storey: furniture upstairs doesn't count downstairs.
        private const float MaxHeightDifference = 2.5f;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Dictionary<ComfortGroup, BuildingPieceDefinition> Best = new();

        /// <summary>The comfort at a point on the floor. counted (optional) gets the pieces it is made of.</summary>
        public static int Measure(Vector3 position, ComfortSettings settings, List<BuildingPieceDefinition> counted = null)
        {
            counted?.Clear();
            if (!IsIndoors(position, settings))
            {
                return 0;
            }

            Best.Clear();
            foreach (BuildingPiece piece in BuildingPiece.AllPieces)
            {
                if (piece == null || piece.Definition.ComfortGroup == ComfortGroup.None || piece.Definition.Comfort <= 0)
                {
                    continue;
                }

                Vector3 offset = piece.transform.position - position;
                float height = Mathf.Abs(offset.y);
                offset.y = 0f;
                if (height > MaxHeightDifference || offset.sqrMagnitude > settings.Radius * settings.Radius)
                {
                    continue;
                }

                if (!Best.TryGetValue(piece.Definition.ComfortGroup, out BuildingPieceDefinition best) || piece.Definition.Comfort > best.Comfort)
                {
                    Best[piece.Definition.ComfortGroup] = piece.Definition;
                }
            }

            int level = 1;
            foreach (BuildingPieceDefinition definition in Best.Values)
            {
                level += definition.Comfort;
                counted?.Add(definition);
            }

            return level;
        }

        public static bool IsIndoors(Vector3 position, ComfortSettings settings)
        {
            if (!RoofProbe.HasRoof(position, null))
            {
                return false;
            }

            int walls = 0;
            for (int i = 0; i < WallRays; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 360f / WallRays, 0f) * Vector3.forward;
                int count = Physics.RaycastNonAlloc(position + Vector3.up * WallRayHeight, direction, Hits, settings.WallDistance, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < count; h++)
                {
                    BuildingPiece piece = Hits[h].collider.GetComponentInParent<BuildingPiece>();
                    if (piece != null && piece.IsPlaced)
                    {
                        walls++;
                        break;
                    }
                }
            }

            return walls >= Mathf.CeilToInt(settings.EnclosedShare * WallRays);
        }
    }
}
