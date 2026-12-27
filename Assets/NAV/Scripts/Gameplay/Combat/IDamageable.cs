namespace NAV.Gameplay.Combat
{
    /// <summary>
    /// Anything that can take combat damage - PlayerCombat (which applies block/parry
    /// mitigation before forwarding to PlayerHealth), Creature, NpcActor and CombatDummy.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        float CurrentHealth { get; }
        float MaxHealth { get; }

        /// <summary>A blow with its attacker, kind and direction - what every attack uses.</summary>
        void TakeHit(in HitInfo hit);

        /// <summary>A bare amount with nothing known about it. Same rules as TakeHit.</summary>
        void TakeDamage(float amount);
    }
}
