namespace NAV.Gameplay.AI
{
    /// <summary>
    /// Something creatures can see less of (2026-11-14: the player crouching). Visibility scales
    /// the distances at which a creature notices it - 1 = normal, 0.5 = noticed only half as far.
    /// </summary>
    public interface IStealthTarget
    {
        float Visibility { get; }
    }
}
