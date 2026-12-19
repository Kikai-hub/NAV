using NAV.Gameplay.Npc;
using NAV.Gameplay.Npc.Jobs;
using UnityEngine;

namespace NAV.Presentation.Npc
{
    /// <summary>
    /// A resident's trade tool in hand and their own work clip (developer 2026-12-19: "у каждой профессии свои
    /// инструменты: лесоруб - топор, охотник - лук, строитель - молот, травница - руки"). From their trade
    /// (NpcDefinition.Trade): the tool's held prefab is shown in the hand socket (B-handProp.R, or .L for the bow -
    /// NpcToolsSetup puts the sockets into each body's fist) through the working hours, and hidden at home and in bed;
    /// the Animator gets WorkStyle (which work state plays - chop, bow, hammer, gather) and HoldingItem /
    /// HoldingLeftItem, so HandGrip closes the fingers round the handle. A hunter's loosed arrow fires Shoot (the
    /// release). Purely visual: reads the brain and the job, never changes them.
    /// </summary>
    [RequireComponent(typeof(NpcActor), typeof(NpcBrain))]
    public class NpcToolView : MonoBehaviour
    {
        private static readonly int WorkStyleHash = UnityEngine.Animator.StringToHash("WorkStyle");
        private static readonly int ShootHash = UnityEngine.Animator.StringToHash("Shoot");
        private static readonly int HoldingItemHash = UnityEngine.Animator.StringToHash("HoldingItem");
        private static readonly int HoldingLeftItemHash = UnityEngine.Animator.StringToHash("HoldingLeftItem");

        private const string RightSocketName = "B-handProp.R";
        private const string LeftSocketName = "B-handProp.L";

        private NpcActor _actor;
        private NpcBrain _brain;
        private UnityEngine.Animator _animator;
        private NpcTradeDefinition _trade;
        private GameObject _tool;
        private bool _shown;
        private bool _hasParameters;
        private HunterJob _hunter;
        private INpcJob _job;
        private int _style = -1;

        private void Awake()
        {
            _actor = GetComponent<NpcActor>();
            _brain = GetComponent<NpcBrain>();
            _animator = GetComponentInChildren<UnityEngine.Animator>();
        }

        private void Start()
        {
            _trade = _actor.Definition != null ? _actor.Definition.Trade : null;
            if (_animator == null)
            {
                enabled = false;
                return;
            }

            foreach (AnimatorControllerParameter parameter in _animator.parameters)
            {
                _hasParameters |= parameter.nameHash == WorkStyleHash;
            }

            if (_hasParameters)
            {
                _animator.SetInteger(WorkStyleHash, (int)(_trade != null ? _trade.WorkStyle : NpcWorkStyle.Hammer));
            }

            if (_trade != null && _trade.ToolPrefab != null)
            {
                Transform socket = Socket(_trade.ToolInLeftHand);
                if (socket == null)
                {
                    Debug.LogWarning($"{nameof(NpcToolView)} on '{name}': the body has no {(_trade.ToolInLeftHand ? LeftSocketName : RightSocketName)} (NAV > Npc > Set Up Work Tools) - no tool shown.", this);
                }
                else
                {
                    _tool = Instantiate(_trade.ToolPrefab, socket, false);
                    _tool.name = _trade.ToolPrefab.name;
                    _tool.transform.localScale *= _trade.ToolScale;
                    StripToPicture(_tool);
                    _tool.SetActive(false);
                }
            }

            _job = GetComponent<INpcJob>();
            _hunter = GetComponent<HunterJob>();
            if (_hunter != null)
            {
                _hunter.Loosed += HandleLoosed;
                _hunter.ArrowOrigin = _tool != null ? _tool.transform : null;
            }
        }

        private void OnDestroy()
        {
            if (_hunter != null)
            {
                _hunter.Loosed -= HandleLoosed;
            }
        }

        private void Update()
        {
            // In hand through the working hours (walking to the trees, stalking, at the site), put away at home and in bed.
            bool working = _actor.IsAlive && _brain.Activity == NpcActivity.Work && !_brain.IsLying
                && _brain.State != NpcBrainState.Fleeing && _brain.State != NpcBrainState.Down;
            // What the body does this moment: the job's own clip (the hunter butchering - Gather, the bow away) or the trade's.
            NpcWorkStyle? now = working && _job != null ? _job.StyleNow : null;
            int style = (int)(now ?? (_trade != null ? _trade.WorkStyle : NpcWorkStyle.Hammer));
            if (_hasParameters && style != _style)
            {
                _style = style;
                _animator.SetInteger(WorkStyleHash, style);
            }

            bool show = working && _tool != null && now == null;
            if (show != _shown)
            {
                _shown = show;
                if (_tool != null)
                {
                    _tool.SetActive(show);
                }

                if (_hasParameters)
                {
                    bool left = _trade != null && _trade.ToolInLeftHand;
                    _animator.SetBool(HoldingItemHash, show && !left);
                    _animator.SetBool(HoldingLeftItemHash, show && left);
                }
            }
        }

        private void HandleLoosed()
        {
            if (_hasParameters)
            {
                _animator.SetTrigger(ShootHash);
            }
        }

        private Transform Socket(bool left)
        {
            if (!_animator.isHuman)
            {
                return null;
            }

            Transform hand = _animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            return hand != null ? hand.Find(left ? LeftSocketName : RightSocketName) : null;
        }

        /// <summary>Only the picture: the held prefab's colliders, bodies and behaviours (hitboxes, the bow's string
        /// logic) would push the body or block rays.</summary>
        private static void StripToPicture(GameObject tool)
        {
            foreach (Rigidbody body in tool.GetComponentsInChildren<Rigidbody>(true))
            {
                Destroy(body);
            }

            foreach (Collider collider in tool.GetComponentsInChildren<Collider>(true))
            {
                Destroy(collider);
            }

            foreach (MonoBehaviour behaviour in tool.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Destroy(behaviour);
            }
        }
    }
}
