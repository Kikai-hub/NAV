using System;
using System.Globalization;
using NAV.Gameplay.Building;
using NAV.Gameplay.Player;
using UnityEngine;

namespace NAV.UI
{
    /// <summary>
    /// Building pieces for the developer console: "piece" tells the health of the one nearest to the
    /// crosshair, "piece damage 40" hurts it, "piece repair" mends it. "comfort" tells how cosy the player's
    /// place is and what makes it so, "comfort rest [seconds]" makes them rested.
    /// </summary>
    public static class BuildingConsoleCommands
    {
        private const float Reach = 20f;

        public static void Register(Func<PlayerMotor> player)
        {
            DevConsole.Register("piece", "piece [damage <amount> | repair]",
                "Health and support of the building piece under the crosshair; damages or repairs it.", args => Piece(player(), args));
            DevConsole.Register("comfort", "comfort [rest [seconds]]",
                "Comfort where the player stands and what makes it; rest gives the rested bonus.", args => ComfortHere(player(), args));
        }

        private static string Piece(PlayerMotor player, string[] args)
        {
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (player == null || camera == null)
            {
                return "No player.";
            }

            BuildingPiece piece = Aimed(player.transform, camera.transform, out Vector3 point);
            if (piece == null)
            {
                return "No building piece under the crosshair.";
            }

            if (args.Length > 1 && args[0] == "damage" && float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float amount))
            {
                piece.TakeBlow(amount, point);
                return $"{piece.Definition.DisplayName}: {(piece.IsPlaced ? $"{piece.Health:0}/{piece.MaxHealth:0}" : "destroyed")}.";
            }

            if (args.Length > 0 && args[0] == "repair")
            {
                piece.Repair();
            }

            return $"{piece.Definition.DisplayName}: {(piece.CanBeDamaged ? $"{piece.Health:0}/{piece.MaxHealth:0}" : "can't be damaged")}{Support(piece)}.";
        }

        private static string Support(BuildingPiece piece)
        {
            StructureReading reading = StructureSystem.Read(piece);
            return !reading.Matters ? "" : $", support {reading.Support:0}{(reading.Grounded ? " (on the ground)" : "")}{(reading.Stands ? "" : " - nothing holds it up")}";
        }

        private static string ComfortHere(PlayerMotor player, string[] args)
        {
            if (player == null || !player.TryGetComponent(out PlayerRest rest) || rest.Settings == null)
            {
                return "No player who can rest.";
            }

            if (args.Length > 0 && args[0] == "rest")
            {
                rest.SetRemaining(args.Length > 1 ? DevConsole.Int(args, 1, 0) : rest.Settings.DurationAt(1));
            }

            var counted = new System.Collections.Generic.List<BuildingPieceDefinition>();
            int level = Comfort.Measure(player.transform.position, rest.Settings, counted);
            string made = string.Join(", ", counted.ConvertAll(d => $"{d.DisplayName} +{d.Comfort}"));
            return $"Comfort {level}{(level == 0 ? " (not indoors)" : ": shelter 1" + (made.Length > 0 ? ", " + made : ""))}. Rested for {rest.RemainingSeconds:0} s.";
        }

        private static BuildingPiece Aimed(Transform player, Transform camera, out Vector3 point)
        {
            point = default;
            BuildingPiece nearest = null;
            float best = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(camera.position, camera.forward, Reach, ~0, QueryTriggerInteraction.Ignore))
            {
                BuildingPiece piece = hit.collider.GetComponentInParent<BuildingPiece>();
                if (piece != null && piece.IsPlaced && hit.distance < best && !hit.transform.IsChildOf(player))
                {
                    best = hit.distance;
                    nearest = piece;
                    point = hit.point;
                }
            }

            return nearest;
        }
    }
}
