using System.Collections.Generic;
using NAV.Gameplay.Building;
using NAV.Gameplay.Inventory;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// Marks a chest as the village's (VILLAGE_PLAN V7, decision 4): a separate building piece, so the
    /// residents only ever take from (and later put into) these - never from the player's own chests.
    /// Every placed community chest inside the fence is part of VillageStorage.
    /// </summary>
    [RequireComponent(typeof(StorageContainer))]
    public class CommunityChest : MonoBehaviour
    {
        private static readonly List<CommunityChest> AllChests = new();

        private StorageContainer _container;
        private BuildingPiece _piece;

        public static IReadOnlyList<CommunityChest> All => AllChests;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllChests.Clear();
        }

        public Inventory.Inventory Contents => _container != null ? _container.Contents : null;

        /// <summary>A real placed chest (not a ghost or a build preview).</summary>
        public bool IsPlaced => _piece == null || _piece.IsPlaced;

        private void Awake()
        {
            _container = GetComponent<StorageContainer>();
            _piece = GetComponent<BuildingPiece>();
        }

        private void OnEnable()
        {
            AllChests.Add(this);
        }

        private void OnDisable()
        {
            AllChests.Remove(this);
        }
    }
}
