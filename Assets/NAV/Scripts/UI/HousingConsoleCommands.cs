using System;
using System.Collections.Generic;
using System.Text;
using NAV.Gameplay.Items;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Player;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using UnityEngine;

namespace NAV.UI
{
    /// <summary>
    /// Houses for the developer console (VILLAGE_PLAN V7):
    ///   houses                    - plots (trade, house, who lives there), building sites, community chests
    ///   house build [blueprint]   - the carpenter starts on the nearest free plot
    ///   house finish | cancel     - the first site is put up at once (no materials) / every site dropped
    ///   house panel               - opens the carpenter's panel
    ///   storage [fill]            - what the community chests hold / fills the nearest one with a house's materials
    /// </summary>
    public static class HousingConsoleCommands
    {
        public static void Register(Func<PlayerMotor> player)
        {
            DevConsole.Register("houses", "houses", "Lists the house plots, the building sites and the community chests.", _ => List());
            DevConsole.Register("house", "house build [blueprint] | house finish | house cancel | house panel",
                "The carpenter builds on the nearest free plot; finishes the first site at once; drops every site; opens his panel.", args => House(player(), args));
            DevConsole.Register("storage", "storage [fill]", "What the community chests hold; fill puts a house's materials into the nearest one.", args => Storage(player(), args));
        }

        private static string List()
        {
            var text = new StringBuilder();
            text.AppendLine($"Plots: {HousePlot.All.Count}");
            foreach (HousePlot plot in HousePlot.All)
            {
                text.AppendLine($"  {plot.transform.position:F0} for {plot.TradeName}: house {(plot.HouseBed != null ? "yes" : "no")}, lives {(plot.Occupant != null ? plot.Occupant.name : "nobody")}");
            }

            ConstructionSystem system = ConstructionSystem.Instance;
            text.AppendLine($"Sites: {(system != null ? system.Sites.Count : 0)}, carpenter: {(ConstructionSystem.Carpenter != null ? ConstructionSystem.Carpenter.name : "none")}");
            if (system != null)
            {
                foreach (ConstructionSystem.Site site in system.Sites)
                {
                    text.AppendLine($"  {site.Blueprint.Id} at {site.Origin:F0}: {site.NextIndex}/{site.Blueprint.Pieces.Count}{(string.IsNullOrEmpty(site.Missing) ? "" : " - needs " + site.Missing)}");
                }
            }

            text.Append($"Community chests in the village: {VillageStorage.ChestCount}");
            NpcManager npcs = NpcManager.Instance;
            if (npcs != null)
            {
                foreach (NpcActor resident in npcs.Residents)
                {
                    Vector3? home = resident != null ? resident.GetComponent<NpcBrain>().HomePosition : null;
                    text.Append($"\n{resident.name}: {(home.HasValue ? "home at " + home.Value.ToString("F0") : "homeless")}");
                }
            }

            return text.ToString();
        }

        private static string House(PlayerMotor player, string[] args)
        {
            ConstructionSystem system = ConstructionSystem.Instance;
            if (system == null)
            {
                return "No ConstructionSystem (NAV > Settlement > Set Up Housing).";
            }

            string command = args.Length > 0 ? args[0].ToLowerInvariant() : "build";
            switch (command)
            {
                case "finish":
                    return $"{system.FinishFirst()} pieces put up.";
                case "cancel":
                    system.CancelAll();
                    return "Every building site dropped.";
                case "panel":
                    if (NAV.Gameplay.Story.StoryState.Instance != null)
                    {
                        NAV.Gameplay.Story.StoryState.Instance.OpenProfessionPanel(ConstructionSystem.CarpenterId);
                    }

                    return "Carpenter's panel.";
                case "build":
                    HouseBlueprint blueprint = args.Length > 1 ? system.BlueprintById(args[1]) : (system.Blueprints.Count > 0 ? system.Blueprints[0] : null);
                    if (blueprint == null)
                    {
                        return "No such blueprint.";
                    }

                    HousePlot plot = NearestFreePlot(system, player != null ? player.transform.position : Vector3.zero);
                    if (plot == null)
                    {
                        return "No free house plot in the village.";
                    }

                    string problem = system.FindBuildProblem(plot, blueprint);
                    if (problem != null)
                    {
                        return problem;
                    }

                    return system.StartSite(plot, blueprint) ? $"Building {blueprint.Id} on the plot at {plot.transform.position:F0}." : "Could not start.";
                default:
                    throw new ArgumentException($"Unknown '{args[0]}'.");
            }
        }

        private static HousePlot NearestFreePlot(ConstructionSystem system, Vector3 from)
        {
            Settlement village = Settlement.Instance;
            HousePlot best = null;
            float bestSqr = float.MaxValue;
            foreach (HousePlot plot in HousePlot.All)
            {
                if (!plot.IsPlaced || plot.HouseBed != null || system.HasSiteAt(plot) || village == null || !village.Contains(plot.transform.position))
                {
                    continue;
                }

                float sqr = (plot.transform.position - from).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = plot;
                }
            }

            return best;
        }

        private static string Storage(PlayerMotor player, string[] args)
        {
            if (args.Length > 0 && args[0].Equals("fill", StringComparison.OrdinalIgnoreCase))
            {
                ConstructionSystem system = ConstructionSystem.Instance;
                CommunityChest nearest = null;
                float bestSqr = float.MaxValue;
                foreach (CommunityChest chest in CommunityChest.All)
                {
                    float sqr = player != null ? (chest.transform.position - player.transform.position).sqrMagnitude : 0f;
                    if (chest.IsPlaced && sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        nearest = chest;
                    }
                }

                if (nearest == null || system == null || system.Blueprints.Count == 0)
                {
                    return "No community chest (or no blueprint).";
                }

                foreach (KeyValuePair<ItemDefinition, int> cost in system.Blueprints[0].TotalCost(system.Pieces))
                {
                    nearest.Contents.AddItem(cost.Key, cost.Value);
                }

                return $"The chest at {nearest.transform.position:F0} holds a {system.Blueprints[0].Id}'s materials now (what fits).";
            }

            var counts = new Dictionary<string, int>();
            foreach (Gameplay.Inventory.Inventory inventory in VillageStorage.Inventories)
            {
                foreach (var slot in inventory.Slots)
                {
                    if (slot != null && !slot.IsEmpty)
                    {
                        counts.TryGetValue(slot.Definition.DisplayName, out int n);
                        counts[slot.Definition.DisplayName] = n + slot.Quantity;
                    }
                }
            }

            var text = new StringBuilder($"Community chests in the village: {VillageStorage.ChestCount}");
            foreach (KeyValuePair<string, int> pair in counts)
            {
                text.Append($"\n  {pair.Key} x{pair.Value}");
            }

            return text.ToString();
        }
    }
}
