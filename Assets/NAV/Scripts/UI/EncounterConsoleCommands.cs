using System;
using System.Text;
using NAV.Gameplay.Encounters;
using NAV.Gameplay.Player;
using NAV.World.Generation;
using NAV.World.Generation.Hybrid;
using UnityEngine;

namespace NAV.UI
{
    /// <summary>
    /// Meeting commands for the developer console (VILLAGE_PLAN V6):
    ///   encounters                  - what became of each meeting, and the camps of this world (distance)
    ///   encounter.trigger [id]      - puts a meeting spot 15 m in front of you (id: encounter or NPC id; default the first)
    ///   encounter goto              - takes you to the nearest meeting camp of the world
    ///   encounter rescue            - the beasts at the nearest spot drop dead
    ///   encounter arrive            - everyone on the way reaches the village now
    ///   encounter reset             - forgets every meeting
    /// </summary>
    public static class EncounterConsoleCommands
    {
        private const string NoRegistry = "No EncounterRegistry in this scene (NAV > Settlement > Set Up Encounters).";

        public static void Register(Func<PlayerMotor> player)
        {
            DevConsole.Register("encounters", "encounters", "Lists the meetings (stage) and this world's meeting camps.", _ => List(player()));
            DevConsole.Register("encounter.trigger", "encounter.trigger [encounter or npc id]", "Puts a meeting spot 15 m in front of you.", args => Trigger(player(), args));
            DevConsole.Register("encounter", "encounter goto|rescue|arrive|reset",
                "Goes to the nearest camp, kills the beasts at the nearest spot, brings everyone on the way, or forgets all meetings.", args => Command(player(), args));
        }

        private static string List(PlayerMotor player)
        {
            EncounterRegistry registry = EncounterRegistry.Instance;
            if (registry == null)
            {
                return NoRegistry;
            }

            var text = new StringBuilder();
            foreach (var record in registry.Records)
            {
                text.AppendLine($"{record.Key}: {record.NpcId} {(NAV.Story.EncounterStage)record.Stage}{(record.Stage == (int)NAV.Story.EncounterStage.Invited ? $" (arrives at game hour {record.ArrivalHours:0.0})" : string.Empty)}");
            }

            if (text.Length == 0)
            {
                text.AppendLine("No meetings yet.");
            }

            text.Append($"Village room: {registry.VillageHasRoom}, on the way: {registry.OnTheWay}.");
            WorldGenerator world = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
            if (world != null && player != null)
            {
                foreach (PoiPlacement poi in world.PointsOfInterest)
                {
                    if (poi.Definition.Prefab != null && poi.Definition.Prefab.GetComponent<NpcEncounterSite>() != null)
                    {
                        float distance = Vector2.Distance(new Vector2(poi.Position.x, poi.Position.z), new Vector2(player.transform.position.x, player.transform.position.z));
                        text.AppendLine().Append($"Camp {poi.Definition.Id}:{poi.Index} at ({poi.Position.x:0}, {poi.Position.z:0}), {distance:0} m");
                    }
                }
            }

            return text.ToString();
        }

        private static string Trigger(PlayerMotor player, string[] args)
        {
            if (player == null)
            {
                return "No player.";
            }

            GameObject prefab = FindCampPrefab(args.Length > 0 ? args[0] : null);
            if (prefab == null)
            {
                return args.Length > 0 ? $"No meeting '{args[0]}' among this world's points of interest." : "No meeting camps among this world's points of interest.";
            }

            Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            Vector3 position = player.transform.position + forward * 15f;
            if (Physics.Raycast(position + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore))
            {
                position = hit.point;
            }

            GameObject spot = UnityEngine.Object.Instantiate(prefab, position, Quaternion.LookRotation(-forward));
            spot.name = prefab.name + " (console)";
            return $"{prefab.name} placed at {position:F0}; it wakes when you are within its wake distance (on the NavMesh).";
        }

        private static GameObject FindCampPrefab(string id)
        {
            WorldGenerator world = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
            if (world == null)
            {
                return null;
            }

            foreach (PoiPlacement poi in world.PointsOfInterest)
            {
                GameObject prefab = poi.Definition.Prefab;
                NpcEncounterSite site = prefab != null ? prefab.GetComponent<NpcEncounterSite>() : null;
                if (site == null || site.Definition == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(id)
                    || string.Equals(site.Definition.Id, id, StringComparison.OrdinalIgnoreCase)
                    || (site.Definition.Npc != null && string.Equals(site.Definition.Npc.Id, id, StringComparison.OrdinalIgnoreCase)))
                {
                    return prefab;
                }
            }

            return null;
        }

        private static string Command(PlayerMotor player, string[] args)
        {
            EncounterRegistry registry = EncounterRegistry.Instance;
            if (registry == null)
            {
                return NoRegistry;
            }

            if (args.Length == 0)
            {
                return List(player);
            }

            switch (args[0].ToLowerInvariant())
            {
                case "arrive":
                    return $"{registry.ArriveAll()} on the way - they arrive within a second (if there is a village).";
                case "reset":
                    registry.ResetAll();
                    return "Every meeting forgotten (spots already set up keep their scene until you walk away).";
                case "rescue":
                {
                    NpcEncounterSite site = NearestSite(player);
                    return site == null ? "No meeting spot set up near you (come within its wake distance)." : $"{site.KillThreats()} beasts at {site.Key} dropped dead.";
                }
                case "goto":
                {
                    if (player == null)
                    {
                        return "No player.";
                    }

                    WorldGenerator world = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
                    PoiPlacement? best = null;
                    float bestDistance = float.MaxValue;
                    foreach (PoiPlacement poi in world != null ? world.PointsOfInterest : Array.Empty<PoiPlacement>())
                    {
                        if (poi.Definition.Prefab == null || poi.Definition.Prefab.GetComponent<NpcEncounterSite>() == null)
                        {
                            continue;
                        }

                        float distance = (poi.Position - player.transform.position).sqrMagnitude;
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = poi;
                        }
                    }

                    if (best == null)
                    {
                        return "No meeting camps in this world.";
                    }

                    Vector3 target = best.Value.Position + new Vector3(0f, 2f, -25f);
                    player.Teleport(world.LiftAboveGround(target), Quaternion.identity);
                    return $"Went to {best.Value.Definition.Id}:{best.Value.Index} (25 m south of it).";
                }
                default:
                    throw new ArgumentException($"Unknown '{args[0]}'.");
            }
        }

        private static NpcEncounterSite NearestSite(PlayerMotor player)
        {
            NpcEncounterSite best = null;
            float bestDistance = float.MaxValue;
            foreach (NpcEncounterSite site in UnityEngine.Object.FindObjectsByType<NpcEncounterSite>(FindObjectsSortMode.None))
            {
                float distance = player != null ? (site.transform.position - player.transform.position).sqrMagnitude : 0f;
                if (site.Npc != null && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = site;
                }
            }

            return best;
        }
    }
}
