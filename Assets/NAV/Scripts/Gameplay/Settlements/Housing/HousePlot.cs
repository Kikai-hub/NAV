using System.Collections.Generic;
using NAV.Core.Localization;
using NAV.Gameplay.Building;
using NAV.Gameplay.Interaction;
using NAV.Gameplay.Npc;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// The "plot post" (VILLAGE_PLAN V7): a stake the player sets inside the fence to mark where a
    /// resident's house stands and whose it is - E cycles the trade (only trades no other plot has yet,
    /// or "anyone"). A house on the plot (a bed within Radius under a roof, between walls, with a door -
    /// HouseProbe) is moved into by a resident of that trade (HousingSystem); the carpenter builds houses
    /// on plots from blueprints (ConstructionSystem). The trade is saved with the piece (IPieceState).
    /// </summary>
    [RequireComponent(typeof(BuildingPiece))]
    public class HousePlot : MonoBehaviour, IInteractable, IPieceState
    {
        private static readonly List<HousePlot> AllPlots = new();

        [Tooltip("How far from the post the house (its bed) may stand (m).")]
        [SerializeField, Min(2f)] private float _radius = 6f;

        private BuildingPiece _piece;

        public static IReadOnlyList<HousePlot> All => AllPlots;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllPlots.Clear();
        }

        /// <summary>The NPC definition id of the trade this plot is for; empty = anyone.</summary>
        public string Trade { get; private set; } = string.Empty;

        public float Radius => _radius;

        /// <summary>Who lives here now (HousingSystem keeps it), or null.</summary>
        public NpcActor Occupant { get; set; }

        /// <summary>The bed of the house on this plot (HousingSystem keeps it), or null.</summary>
        public Bed HouseBed { get; set; }

        public bool IsPlaced => _piece != null && _piece.IsPlaced;

        /// <summary>The trade, or every trade change (the HUD, the carpenter's panel listen).</summary>
        public static event System.Action<HousePlot> TradeChanged;

        private void Awake()
        {
            _piece = GetComponent<BuildingPiece>();
        }

        private void OnEnable()
        {
            AllPlots.Add(this);
        }

        private void OnDisable()
        {
            AllPlots.Remove(this);
        }

        public string TradeName => string.IsNullOrEmpty(Trade) ? Loc.T("anyone") : NameOf(Trade);

        public string InteractionPrompt => Occupant != null
            ? Loc.F("{0}'s house", Occupant.DisplayName)
            : Loc.F("House plot: {0} (change)", TradeName);

        public bool CanInteract(GameObject interactor) => IsPlaced && Occupant == null;

        /// <summary>E: the next trade no other plot has.</summary>
        public void Interact(GameObject interactor)
        {
            List<string> trades = FreeTrades();
            int index = trades.IndexOf(Trade);
            SetTrade(trades[(index + 1) % trades.Count]);
        }

        public void SetTrade(string trade)
        {
            Trade = trade ?? string.Empty;
            TradeChanged?.Invoke(this);
        }

        /// <summary>"anyone" and every trade (NPC kind with bodies) no other plot is for.</summary>
        private List<string> FreeTrades()
        {
            var trades = new List<string> { string.Empty };
            NpcManager npcs = NpcManager.Instance;
            if (npcs == null)
            {
                return trades;
            }

            foreach (NpcDefinition definition in npcs.Definitions)
            {
                if (definition == null || definition.Id == "Villager")
                {
                    continue;
                }

                bool taken = false;
                foreach (HousePlot other in AllPlots)
                {
                    taken |= other != this && other.IsPlaced && other.Trade == definition.Id;
                }

                if (!taken || definition.Id == Trade)
                {
                    trades.Add(definition.Id);
                }
            }

            return trades;
        }

        private static string NameOf(string trade)
        {
            NpcDefinition definition = NpcManager.Instance != null ? NpcManager.Instance.DefinitionById(trade) : null;
            return definition != null ? definition.DisplayName : trade;
        }

        /// <summary>A resident of this kind may live here.</summary>
        public bool Accepts(NpcDefinition definition) => definition != null && (string.IsNullOrEmpty(Trade) || Trade == definition.Id);

        public string SaveState() => Trade;

        public void RestoreState(string state) => SetTrade(state);
    }
}
