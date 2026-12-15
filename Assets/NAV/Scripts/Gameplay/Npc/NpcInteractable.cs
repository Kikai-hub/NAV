using UnityEngine;
using NAV.Gameplay.Interaction;

namespace NAV.Gameplay.Npc
{
    /// <summary>
    /// E on a resident: "Talk: Zhdan" - they stop, turn to the player and say a line (NpcBrain.TalkTo).
    /// The dialogue system (VILLAGE_PLAN V5) takes this over later.
    /// </summary>
    [RequireComponent(typeof(NpcActor), typeof(NpcBrain))]
    public class NpcInteractable : MonoBehaviour, IInteractable
    {
        private NpcActor _actor;
        private NpcBrain _brain;

        private void Awake()
        {
            _actor = GetComponent<NpcActor>();
            _brain = GetComponent<NpcBrain>();
        }

        public string InteractionPrompt => NAV.Core.Localization.Loc.F("Talk: {0}", _actor.Definition != null ? _actor.Definition.DisplayName : name);

        public bool CanInteract(GameObject interactor) => _actor.IsAlive && _brain.State != NpcBrainState.Fleeing;

        public void Interact(GameObject interactor)
        {
            _brain.TalkTo(interactor != null ? interactor.transform : null);
        }
    }
}
