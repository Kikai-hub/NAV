using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Story
{
    public enum StoryActionType
    {
        /// <summary>Flag Key = Number.</summary>
        SetFlag,
        /// <summary>Flag Key += Number.</summary>
        AddToFlag,
        /// <summary>Gives Number (min 1) of item Key.</summary>
        GiveItem,
        /// <summary>Takes Number (min 1) of item Key.</summary>
        TakeItem,
        /// <summary>Starts quest Key.</summary>
        StartQuest,
        /// <summary>Hands quest Key in at its giver (takes delivered items, gives the reward) - when it is ready.</summary>
        TurnInQuest,
        /// <summary>Invites NPC Key to the village (V6).</summary>
        InviteNpc,
        /// <summary>Opens trade Key's panel (V8).</summary>
        OpenProfessionPanel,
    }

    /// <summary>One thing a dialogue does (an Action node, or an answer chosen).</summary>
    [Serializable]
    public class StoryAction
    {
        [SerializeField] private StoryActionType _type;
        [Tooltip("Flag name, item id, quest id, NPC id or trade id.")]
        [SerializeField] private string _key;
        [SerializeField] private int _number = 1;

        public StoryAction()
        {
        }

        public StoryAction(StoryActionType type, string key, int number = 1)
        {
            _type = type;
            _key = key;
            _number = number;
        }

        public StoryActionType Type => _type;
        public string Key => _key;
        public int Number => _number;

        public void Execute(StoryContext context)
        {
            switch (_type)
            {
                case StoryActionType.SetFlag:
                    context.Flags.Set(_key, _number);
                    break;
                case StoryActionType.AddToFlag:
                    context.Flags.Add(_key, _number);
                    break;
                case StoryActionType.GiveItem:
                    context.World.GiveItem(_key, Mathf.Max(1, _number));
                    context.Quests.Refresh(context);
                    break;
                case StoryActionType.TakeItem:
                    context.World.TakeItem(_key, Mathf.Max(1, _number));
                    context.Quests.Refresh(context);
                    break;
                case StoryActionType.StartQuest:
                    context.Quests.Start(_key, context);
                    break;
                case StoryActionType.TurnInQuest:
                    context.Quests.TurnIn(_key, context);
                    break;
                case StoryActionType.InviteNpc:
                    context.World.InviteNpc(_key);
                    break;
                case StoryActionType.OpenProfessionPanel:
                    context.World.OpenProfessionPanel(_key);
                    break;
                default:
                    StoryLog.Error($"[Story] Unknown action type {_type}.");
                    break;
            }
        }

        public static void ExecuteAll(IReadOnlyList<StoryAction> actions, StoryContext context)
        {
            if (actions == null)
            {
                return;
            }

            for (int i = 0; i < actions.Count; i++)
            {
                actions[i]?.Execute(context);
            }
        }

        public override string ToString() => $"{_type} {_key} {_number}";
    }
}
