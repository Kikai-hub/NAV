using UnityEngine;

namespace NAV.Gameplay.Npc.Jobs
{
    /// <summary>
    /// A resident's job (VILLAGE_PLAN V8): in working hours NpcBrain hands the day to it - it walks the resident
    /// about (NpcLocomotion), sets them working or walking (NpcBrain.SetJobState) and fills the village's stock.
    /// The brain keeps fear, talk, sleep and the clock; a job is stopped whenever work time ends or is interrupted.
    /// </summary>
    public interface INpcJob
    {
        /// <summary>Where the resident stands when idle at work (their spot near the chests, say).</summary>
        Vector3 Anchor { get; }

        /// <summary>What they are doing - for the console and, later, the village panel (English).</summary>
        string Status { get; }

        /// <summary>The work clip for what they do this moment when it isn't the trade's own (the hunter butchering
        /// a kill - Gather, the tool put away), or null for the trade's WorkStyle.</summary>
        NpcWorkStyle? StyleNow { get; }

        /// <summary>Twice a second while it is working time.</summary>
        void Think();

        /// <summary>One round of the trade done while the resident is far from the player and switched off (VILLAGE_PLAN
        /// 2.5): the same result into the chests, under the same conditions, without the walking. NpcManager calls it
        /// every NpcTradeDefinition.AwayRoundHours of working time.</summary>
        void WorkAway();

        /// <summary>Work is over or interrupted (evening, fear, talk): drop what is under way.</summary>
        void Stop();
    }
}
