using System.Collections.Generic;
using NAV.Gameplay.Building;
using NAV.Gameplay.Npc.Jobs;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// A trade's work station (VILLAGE_PLAN V8): the herbalist's table, the carpenter's workbench - a building piece the
    /// resident works at (HerbalistJob brews, CarpenterJob makes stock). HousingSystem sets one up in the house the
    /// resident moves into (NpcTradeDefinition.HomeStation); the player can build them too.
    /// </summary>
    public class TradeStation : MonoBehaviour
    {
        private static readonly List<TradeStation> AllStations = new();

        [SerializeField] private NpcTradeKind _trade;

        private BuildingPiece _piece;

        public static IReadOnlyList<TradeStation> All => AllStations;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllStations.Clear();
        }

        public NpcTradeKind Trade => _trade;

        /// <summary>A real placed station (not a ghost or a build preview).</summary>
        public bool IsPlaced => _piece == null || _piece.IsPlaced;

        /// <summary>Where the resident stands to work at it: in front of it.</summary>
        public Vector3 WorkSpot => transform.position + transform.forward * 0.9f;

        /// <summary>The nearest placed station of this trade inside the village, or null.</summary>
        public static TradeStation Nearest(NpcTradeKind trade, Vector3 from)
        {
            Settlement village = Settlement.Instance;
            TradeStation best = null;
            float bestSqr = float.MaxValue;
            foreach (TradeStation station in AllStations)
            {
                if (station == null || station._trade != trade || !station.IsPlaced || village == null || !village.Contains(station.transform.position))
                {
                    continue;
                }

                float sqr = (station.transform.position - from).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = station;
                }
            }

            return best;
        }

        public void EditorConfigure(NpcTradeKind trade) => _trade = trade;

        private void Awake()
        {
            _piece = GetComponent<BuildingPiece>();
        }

        private void OnEnable()
        {
            AllStations.Add(this);
        }

        private void OnDisable()
        {
            AllStations.Remove(this);
        }
    }
}
