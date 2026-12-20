using UnityEngine;
using NAV.Gameplay.Interaction;

namespace NAV.Gameplay.Npc
{
    /// <summary>
    /// E on a resident: "Talk: Zhdan". With a dialogue (NpcDefinition.Dialogue) and the dialogue
    /// window in the scene (it sets <see cref="ConversationHandler"/>), the conversation opens
    /// (VILLAGE_PLAN V5); otherwise they stop, turn to the player and say a short line (NpcBrain.TalkTo).
    /// </summary>
    [RequireComponent(typeof(NpcActor), typeof(NpcBrain))]
    public class NpcInteractable : MonoBehaviour, IInteractable
    {
        /// <summary>Opens a conversation with the resident (the dialogue UI registers it); true when it opened.</summary>
        public static System.Func<NpcActor, GameObject, bool> ConversationHandler { get; set; }

        /// <summary>Opens a village resident's menu (talk and orders - NpcMenuUI registers it); true when it opened.</summary>
        public static System.Func<NpcActor, GameObject, bool> MenuHandler { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ConversationHandler = null;
            MenuHandler = null;
        }

        private NpcActor _actor;
        private NpcBrain _brain;

        private void Awake()
        {
            _actor = GetComponent<NpcActor>();
            _brain = GetComponent<NpcBrain>();
        }

        public string InteractionPrompt => NAV.Core.Localization.Loc.F("Talk: {0}", _actor.DisplayName);

        public bool CanInteract(GameObject interactor) => _actor.IsAlive && _brain.State != NpcBrainState.Fleeing;

        public void Interact(GameObject interactor)
        {
            // Residents (not the people met out in the world) offer their menu first.
            if (_actor.NpcId > 0 && MenuHandler != null && MenuHandler(_actor, interactor))
            {
                return;
            }

            Talk(interactor);
        }

        /// <summary>The conversation, or a short line without one.</summary>
        public void Talk(GameObject interactor)
        {
            if (_actor.Definition != null && _actor.Definition.Dialogue != null && ConversationHandler != null
                && ConversationHandler(_actor, interactor))
            {
                return;
            }

            _brain.TalkTo(interactor != null ? interactor.transform : null);
        }
    }
}
