namespace NAV.Gameplay.Combat
{
    /// <summary>An attacker whose blow can be parried: PlayerCombat calls it on the blow's
    /// attacker (HitInfo.Attacker) when the player meets it with a perfect parry.</summary>
    public interface IParryable
    {
        void OnParried();
    }
}
