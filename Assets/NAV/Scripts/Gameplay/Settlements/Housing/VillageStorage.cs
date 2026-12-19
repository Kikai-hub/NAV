using System.Collections.Generic;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// The village's stock (VILLAGE_PLAN V7): what lies in the community chests inside the fence, counted
    /// and taken as one pool. The carpenter builds from it; the trades (V8) will fill it.
    /// </summary>
    public static class VillageStorage
    {
        private static readonly List<Inventory.Inventory> Scratch = new();

        /// <summary>The community chests' inventories inside the village (none without a village).</summary>
        public static IReadOnlyList<Inventory.Inventory> Inventories
        {
            get
            {
                Scratch.Clear();
                Settlement village = Settlement.Instance;
                if (village == null || !village.IsFounded)
                {
                    return Scratch;
                }

                foreach (CommunityChest chest in CommunityChest.All)
                {
                    if (chest != null && chest.IsPlaced && chest.Contents != null && village.Contains(chest.transform.position))
                    {
                        Scratch.Add(chest.Contents);
                    }
                }

                return Scratch;
            }
        }

        public static int ChestCount => Inventories.Count;

        public static int Count(ItemDefinition item)
        {
            if (item == null)
            {
                return 0;
            }

            int total = 0;
            foreach (Inventory.Inventory inventory in Inventories)
            {
                total += inventory.GetTotalQuantity(item);
            }

            return total;
        }

        public static bool Has(IReadOnlyList<RecipeIngredient> cost)
        {
            foreach (RecipeIngredient ingredient in cost)
            {
                if (ingredient.Item != null && Count(ingredient.Item) < ingredient.Amount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Puts items into the community chests (first that has room). Returns what didn't fit.</summary>
        public static int Add(ItemDefinition item, int amount)
        {
            foreach (Inventory.Inventory inventory in Inventories)
            {
                if (amount <= 0)
                {
                    break;
                }

                amount = inventory.AddItem(item, amount);
            }

            return amount;
        }

        /// <summary>Takes this many of one item (only when all of them are there).</summary>
        public static bool Take(ItemDefinition item, int amount)
        {
            if (item == null || Count(item) < amount)
            {
                return false;
            }

            foreach (Inventory.Inventory inventory in Inventories)
            {
                if (amount <= 0)
                {
                    break;
                }

                amount -= inventory.RemoveItem(item, amount);
            }

            return true;
        }

        /// <summary>Takes the whole cost (only when all of it is there). False and nothing taken otherwise.</summary>
        public static bool TryTake(IReadOnlyList<RecipeIngredient> cost)
        {
            if (!Has(cost))
            {
                return false;
            }

            foreach (RecipeIngredient ingredient in cost)
            {
                if (ingredient.Item == null)
                {
                    continue;
                }

                int left = ingredient.Amount;
                foreach (Inventory.Inventory inventory in Inventories)
                {
                    if (left <= 0)
                    {
                        break;
                    }

                    left -= inventory.RemoveItem(ingredient.Item, left);
                }
            }

            return true;
        }
    }
}
