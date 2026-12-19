namespace NAV.Story
{
    /// <summary>How far a meeting in the world (VILLAGE_PLAN V6) has gone - in order, so "at least" works.</summary>
    public enum EncounterStage
    {
        /// <summary>Not met yet, or in trouble and waiting for help.</summary>
        Waiting = 0,
        /// <summary>Saved - waits at the spot to be invited.</summary>
        Rescued = 1,
        /// <summary>Invited - on the way to the village.</summary>
        Invited = 2,
        /// <summary>Lives in the village.</summary>
        Joined = 3,
    }

    /// <summary>
    /// What dialogues and quests may ask of or do to the game, without knowing its classes
    /// (StoryState implements it over the player's inventory, the village, the clock and the
    /// seasons; tests use a fake). Items are named by their ItemDefinition id.
    /// </summary>
    public interface IStoryWorld
    {
        /// <summary>How many of the item the player carries.</summary>
        int CountItem(string itemId);

        /// <summary>Gives the player the items (what doesn't fit lands at their feet); returns how many were given.</summary>
        int GiveItem(string itemId, int amount);

        /// <summary>Takes the items from the player; returns how many were taken.</summary>
        int TakeItem(string itemId, int amount);

        /// <summary>The player's village level; -1 when there is no village.</summary>
        int VillageLevel { get; }

        /// <summary>Clock hour 0..24.</summary>
        float Hour { get; }

        /// <summary>The current season as its NAV.World.Seasons.Season number (Spring 0 ... Winter 3).</summary>
        int Season { get; }

        /// <summary>The village exists and has room for one more resident (counting those on the way).</summary>
        bool VillageHasRoom { get; }

        /// <summary>The furthest stage the meeting with this NPC (definition id) has reached in this world.</summary>
        EncounterStage EncounterStageOf(string npcId);

        /// <summary>The one the player is talking to is a woman (Russian lines differ: "пришёл" / "пришла").</summary>
        bool SpeakerFemale { get; }
        /// <summary>The one spoken to lives in the village.</summary>
        bool SpeakerIsResident { get; }

        /// <summary>A resident with this trade lives in the village (trades come with V8 - false until then).</summary>
        bool HasProfession(string professionId);

        /// <summary>Invites a rescued NPC (definition id) to the village (V6).</summary>
        void InviteNpc(string npcId);

        /// <summary>Opens a trade's panel (V8).</summary>
        void OpenProfessionPanel(string professionId);
    }

    /// <summary>Everything a dialogue or a quest runs against: the flags, the quest log and the game.</summary>
    public sealed class StoryContext
    {
        public StoryContext(WorldFlags flags, QuestLog quests, IStoryWorld world)
        {
            Flags = flags;
            Quests = quests;
            World = world;
        }

        public WorldFlags Flags { get; }
        public QuestLog Quests { get; }
        public IStoryWorld World { get; }
    }
}
