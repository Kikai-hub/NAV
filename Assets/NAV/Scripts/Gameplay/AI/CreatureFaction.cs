using System;

namespace NAV.Gameplay.AI
{
    /// <summary>What a creature is to the others (A5) - CreatureDefinition Faction and Hunts. Saved in assets:
    /// only append.</summary>
    [Flags]
    public enum CreatureFaction
    {
        None = 0,
        /// <summary>Hunted: the deer.</summary>
        Prey = 1,
        Beast = 2,
        /// <summary>The unclean: volkolak, bog lurker.</summary>
        Unclean = 4,
        /// <summary>The Leshy.</summary>
        Forest = 8,
    }
}
