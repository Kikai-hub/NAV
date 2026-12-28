namespace NAV.Gameplay.Stats
{
    /// <summary>
    /// A number the modifier pipeline can change (MODIFIER_PIPELINE_PLAN_v0.1.md §2, the stat
    /// vocabulary of SKILLS_AND_PERKS_v0.1.md §4). Values are serialized in perk data - never
    /// renumber them, only append.
    /// </summary>
    public enum StatId
    {
        /// <summary>Weapon damage of a hit / arrow.</summary>
        Damage = 0,
        /// <summary>Attack speed - higher is faster (divides the cooldown, speeds the animation).</summary>
        AttackSpeed = 1,
        /// <summary>Stamina per swing / shot.</summary>
        AttackStamina = 2,
        /// <summary>Melee reach in metres.</summary>
        Range = 3,
        /// <summary>Fraction of damage a held block removes (0..1).</summary>
        BlockReduction = 4,
        /// <summary>Stamina per blocked hit.</summary>
        BlockStamina = 5,
        /// <summary>Parry window in seconds.</summary>
        ParryWindow = 6,
        /// <summary>Armour (flat, as ArmorMath takes it).</summary>
        Armor = 7,
        MaxHealth = 8,
        MaxStamina = 9,
        /// <summary>Stamina regeneration per second.</summary>
        StaminaRegen = 10,
        SprintSpeed = 11,
        /// <summary>Stamina per second while sprinting.</summary>
        SprintStamina = 12,
        JumpHeight = 13,
        /// <summary>Stamina per jump.</summary>
        JumpStamina = 14,
        CrouchSpeed = 15,
        /// <summary>How far creatures notice the player (a multiplier on visibility, lower = harder to see).</summary>
        Stealth = 16,
        SwimSpeed = 17,
        /// <summary>Stamina per second while swimming.</summary>
        SwimStamina = 18,
        /// <summary>Hits dealt to trees / rock per tool swing.</summary>
        GatherDamage = 19,
        /// <summary>Seconds to a full bow draw.</summary>
        DrawTime = 20,
        /// <summary>Arrow speed at full draw.</summary>
        ProjectileSpeed = 21,
        /// <summary>Health regeneration per second (base + food).</summary>
        HealthRegen = 22,
    }
}
