namespace NAV.Gameplay.Building
{
    /// <summary>
    /// A building piece's own state saved with it (BuildingSaveData.State) - e.g. the trade a house plot is
    /// for (VILLAGE_PLAN V7). One per piece; a short string the component writes and reads back itself.
    /// </summary>
    public interface IPieceState
    {
        string SaveState();

        void RestoreState(string state);
    }
}
