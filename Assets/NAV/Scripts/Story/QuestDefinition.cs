using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    public enum QuestState
    {
        NotStarted,
        /// <summary>Taken; objectives not all done yet.</summary>
        Active,
        /// <summary>Every objective done - go back to the giver (quests with Turn In At Giver).</summary>
        ReadyToTurnIn,
        Completed,
        Failed,
    }

    public enum QuestObjectiveType
    {
        /// <summary>Talk to the NPC whose definition id is Target.</summary>
        Talk,
        /// <summary>Carry Count of item Target (kept by the player).</summary>
        Gather,
        /// <summary>Carry Count of item Target; they are handed over when the quest is turned in.</summary>
        Deliver,
        /// <summary>Kill Count creatures whose definition (asset) name is Target.</summary>
        Kill,
        /// <summary>Build Count pieces with id Target.</summary>
        Build,
        /// <summary>Plant Count saplings of tree species Target (empty = any).</summary>
        Plant,
        /// <summary>Reach a place - not made yet (stub, never completes).</summary>
        Visit,
        /// <summary>Escort someone - not made yet (stub, never completes).</summary>
        Escort,
    }

    [Serializable]
    public class QuestObjectiveDefinition
    {
        [SerializeField] private QuestObjectiveType _type;
        [Tooltip("NPC definition id / item id / creature asset name / piece id / tree species id.")]
        [SerializeField] private string _target;
        [SerializeField, Min(1)] private int _count = 1;
        [Tooltip("English text for the journal, e.g. \"Bring wood\" (the count is added).")]
        [SerializeField] private string _text;

        public QuestObjectiveDefinition()
        {
        }

        public QuestObjectiveDefinition(QuestObjectiveType type, string target, int count, string text)
        {
            _type = type;
            _target = target;
            _count = Mathf.Max(1, count);
            _text = text;
        }

        public QuestObjectiveType Type => _type;
        public string Target => _target;
        public int Count => Mathf.Max(1, _count);
        public string Text => _text;
    }

    [Serializable]
    public class QuestItemReward
    {
        [SerializeField] private string _itemId;
        [SerializeField, Min(1)] private int _amount = 1;

        public QuestItemReward()
        {
        }

        public QuestItemReward(string itemId, int amount)
        {
            _itemId = itemId;
            _amount = amount;
        }

        public string ItemId => _itemId;
        public int Amount => Mathf.Max(1, _amount);
    }

    /// <summary>
    /// A quest (VILLAGE_PLAN V5): who gives it, what to do (objectives, all at once), whether to
    /// come back to the giver, and the reward. Started by a dialogue action (or the console
    /// `quest start`); its progress lives in QuestLog. Texts are English localization keys.
    /// </summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "NAV/Story/Quest Definition")]
    public class QuestDefinition : ScriptableObject
    {
        [Tooltip("Stable id written into saves and used by dialogues.")]
        [SerializeField] private string _id;
        [SerializeField] private string _title;
        [SerializeField, TextArea(2, 5)] private string _description;
        [Tooltip("The NPC definition id of who gives it (and takes it back). Their head shows ! / ?.")]
        [SerializeField] private string _giverNpcId;
        [Tooltip("The giver offers it (the ! over the head) only when all of these hold.")]
        [SerializeField] private List<StoryCondition> _offerConditions = new();
        [SerializeField] private List<QuestObjectiveDefinition> _objectives = new();
        [Tooltip("Done objectives make it 'ready' - it completes when handed in at the giver (a dialogue's Turn In Quest). Off: it completes by itself.")]
        [SerializeField] private bool _turnInAtGiver = true;

        [Header("Reward")]
        [SerializeField] private List<QuestItemReward> _itemRewards = new();
        [SerializeField] private List<StoryAction> _rewardActions = new();

        public string Id => _id;
        public string Title => _title;
        public string Description => _description;
        public string GiverNpcId => _giverNpcId;
        public IReadOnlyList<StoryCondition> OfferConditions => _offerConditions;
        public IReadOnlyList<QuestObjectiveDefinition> Objectives => _objectives;
        public bool TurnInAtGiver => _turnInAtGiver;
        public IReadOnlyList<QuestItemReward> ItemRewards => _itemRewards;
        public IReadOnlyList<StoryAction> RewardActions => _rewardActions;

        /// <summary>Fills the quest from code (editor builders, tests).</summary>
        public void Set(string id, string title, string description, string giverNpcId, bool turnInAtGiver,
            IEnumerable<QuestObjectiveDefinition> objectives, IEnumerable<QuestItemReward> rewards = null,
            IEnumerable<StoryCondition> offerConditions = null, IEnumerable<StoryAction> rewardActions = null)
        {
            _id = id;
            _title = title;
            _description = description;
            _giverNpcId = giverNpcId;
            _turnInAtGiver = turnInAtGiver;
            _objectives = new List<QuestObjectiveDefinition>(objectives);
            _itemRewards = rewards != null ? new List<QuestItemReward>(rewards) : new List<QuestItemReward>();
            _offerConditions = offerConditions != null ? new List<StoryCondition>(offerConditions) : new List<StoryCondition>();
            _rewardActions = rewardActions != null ? new List<StoryAction>(rewardActions) : new List<StoryAction>();
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                _id = name;
            }
        }
    }
}
