using UnityEngine;
using NAV.Gameplay.Interaction;
using NAV.Gameplay.Items;

namespace NAV.World.Trees
{
    /// <summary>
    /// E on a freshly planted sapling digs it up again and gives the sapling back (a tree planted
    /// in the wrong spot isn't lost). Only saplings - a young tree stays until it can be felled.
    /// </summary>
    public class PlantedSapling : MonoBehaviour, IInteractable
    {
        /// <summary>The planted tree's shown object (TreeGrowthSystem's key for it).</summary>
        public GameObject Tree { get; set; }

        public string InteractionPrompt => NAV.Core.Localization.Loc.T("Dig up the sapling");

        public bool CanInteract(GameObject interactor) => TreeGrowthSystem.Instance != null && Tree != null;

        public void Interact(GameObject interactor)
        {
            TreeGrowthSystem growth = TreeGrowthSystem.Instance;
            ItemDefinition item = growth != null ? growth.DigUp(Tree) : null;
            if (item == null)
            {
                return;
            }

            var inventory = interactor != null ? interactor.GetComponentInParent<NAV.Gameplay.Inventory.PlayerInventory>() : null;
            int left = inventory != null ? inventory.Inventory.AddItem(item, 1) : 1; // AddItem returns what didn't fit
            if (left > 0)
            {
                ItemPickup.SpawnInWorld(item, left, transform.position + Vector3.up * 0.5f, Quaternion.identity, Vector3.up);
            }
        }
    }
}
