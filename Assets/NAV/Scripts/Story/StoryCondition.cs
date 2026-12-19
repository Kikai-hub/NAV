using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    public enum StoryConditionType
    {
        /// <summary>Flag Key is not 0.</summary>
        FlagSet,
        /// <summary>Flag Key is at least Number.</summary>
        FlagAtLeast,
        /// <summary>The player carries at least Number (min 1) of item Key.</summary>
        HasItem,
        /// <summary>Quest Key is in state Quest State.</summary>
        QuestState,
        /// <summary>The village exists and its level is at least Number.</summary>
        VillageLevelAtLeast,
        /// <summary>A resident with trade Key lives in the village.</summary>
        HasProfession,
        /// <summary>The clock is between From Hour and To Hour (wraps over midnight when From &gt; To).</summary>
        HourBetween,
        /// <summary>The season is Number (Spring 0, Summer 1, Autumn 2, Winter 3).</summary>
        Season,
        /// <summary>The village exists and has room for one more resident.</summary>
        VillageHasRoom,
        /// <summary>The one spoken to is a woman (for lines that differ by gender in Russian).</summary>
        SpeakerFemale,
        /// <summary>The meeting with NPC Key has reached at least stage Number (Waiting 0, Rescued 1, Invited 2, Joined 3).</summary>
        EncounterStageAtLeast,
        /// <summary>The one spoken to already lives in the village (not a meeting's NPC).</summary>
        SpeakerIsResident,
    }

    /// <summary>One test a dialogue branch, an answer or a quest offer depends on.</summary>
    [Serializable]
    public class StoryCondition
    {
        [SerializeField] private StoryConditionType _type;
        [Tooltip("Flag name, item id, quest id or trade id - whatever the type asks for.")]
        [SerializeField] private string _key;
        [Tooltip("Flag value / item count / village level / season number.")]
        [SerializeField] private int _number;
        [SerializeField] private QuestState _questState;
        [SerializeField, Range(0f, 24f)] private float _fromHour;
        [SerializeField, Range(0f, 24f)] private float _toHour = 24f;
        [Tooltip("True when the test fails instead.")]
        [SerializeField] private bool _negate;

        public StoryCondition()
        {
        }

        public StoryCondition(StoryConditionType type, string key = null, int number = 0, bool negate = false)
        {
            _type = type;
            _key = key;
            _number = number;
            _negate = negate;
        }

        public static StoryCondition Quest(string questId, QuestState state, bool negate = false) =>
            new(StoryConditionType.QuestState, questId, 0, negate) { _questState = state };

        public static StoryCondition Encounter(string npcId, EncounterStage atLeast, bool negate = false) =>
            new(StoryConditionType.EncounterStageAtLeast, npcId, (int)atLeast, negate);

        public static StoryCondition Hours(float from, float to) =>
            new(StoryConditionType.HourBetween) { _fromHour = from, _toHour = to };

        public StoryConditionType Type => _type;
        public string Key => _key;
        public int Number => _number;
        public QuestState QuestState => _questState;
        public bool Negate => _negate;

        public bool Evaluate(StoryContext context)
        {
            return Test(context) != _negate;
        }

        private bool Test(StoryContext context)
        {
            switch (_type)
            {
                case StoryConditionType.FlagSet:
                    return context.Flags.IsSet(_key);
                case StoryConditionType.FlagAtLeast:
                    return context.Flags.Get(_key) >= _number;
                case StoryConditionType.HasItem:
                    return context.World.CountItem(_key) >= Mathf.Max(1, _number);
                case StoryConditionType.QuestState:
                    return context.Quests.GetState(_key) == _questState;
                case StoryConditionType.VillageLevelAtLeast:
                    return context.World.VillageLevel >= 0 && context.World.VillageLevel >= _number;
                case StoryConditionType.HasProfession:
                    return context.World.HasProfession(_key);
                case StoryConditionType.HourBetween:
                    float hour = context.World.Hour;
                    return _fromHour <= _toHour ? hour >= _fromHour && hour < _toHour : hour >= _fromHour || hour < _toHour;
                case StoryConditionType.Season:
                    return context.World.Season == _number;
                case StoryConditionType.VillageHasRoom:
                    return context.World.VillageHasRoom;
                case StoryConditionType.SpeakerIsResident:
                    return context.World.SpeakerIsResident;
                case StoryConditionType.SpeakerFemale:
                    return context.World.SpeakerFemale;
                case StoryConditionType.EncounterStageAtLeast:
                    return (int)context.World.EncounterStageOf(_key) >= _number;
                default:
                    StoryLog.Error($"[Story] Unknown condition type {_type}.");
                    return false;
            }
        }

        /// <summary>True when every condition holds (an empty or missing list holds).</summary>
        public static bool All(IReadOnlyList<StoryCondition> conditions, StoryContext context)
        {
            if (conditions == null)
            {
                return true;
            }

            for (int i = 0; i < conditions.Count; i++)
            {
                if (conditions[i] != null && !conditions[i].Evaluate(context))
                {
                    return false;
                }
            }

            return true;
        }

        public override string ToString() => $"{(_negate ? "not " : string.Empty)}{_type} {_key} {(_type == StoryConditionType.QuestState ? _questState.ToString() : _number.ToString())}";
    }
}
