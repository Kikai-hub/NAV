using UnityEngine;
using NAV.Gameplay.Npc;
using NAV.Presentation.Animation;

namespace NAV.Presentation.Npc
{
    /// <summary>
    /// The resident's body (VILLAGE_PLAN V4), on the NPC root: feeds the model's Animator
    /// (Speed, Working, Talking - NpcAnimatorController), lays the model flat while they sleep
    /// (in their bed, or on the ground), and hands the body to its Ragdoll when they go down
    /// (CLAUDE.md Death Rule - the fall keeps their motion and the blow's push), giving it back
    /// to the animator when they recover. A gameplay state is only read here, never changed.
    /// </summary>
    [RequireComponent(typeof(NpcActor), typeof(NpcBrain), typeof(NpcLocomotion))]
    public class NpcAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = UnityEngine.Animator.StringToHash("Speed");
        private static readonly int WorkingHash = UnityEngine.Animator.StringToHash("Working");
        private static readonly int TalkingHash = UnityEngine.Animator.StringToHash("Talking");
        // A still lying pose (NpcSetup "Lying" state, 2026-12-15) - the standing idle on a body turned
        // on its back had the knees up in the air.
        private static readonly int LyingHash = UnityEngine.Animator.StringToHash("Lying");

        [SerializeField] private UnityEngine.Animator _animator;
        [SerializeField] private Ragdoll _ragdoll;
        [Tooltip("Push (m/s) the killing blow gives the falling body.")]
        [SerializeField, Min(0f)] private float _fallPush = 2.5f;

        [Header("Lying down (placeholder pose until a sleep clip exists)")]
        [Tooltip("Model offset while lying in a bed, in the bed's space: height of the mattress, feet towards +Z.")]
        // 2026-12-15: z -0.1 with the straight lying pose (NpcSetup "Lying") - 0.85 put the feet through the
        // footboard and the wall; the head now rests at the headboard's end.
        [SerializeField] private Vector3 _bedOffset = new(0f, 0.32f, -0.1f);
        [SerializeField] private Vector3 _groundOffset = new(0f, 0.12f, -0.1f);

        private NpcActor _actor;
        private NpcBrain _brain;
        private NpcLocomotion _legs;
        private Transform _model;
        private Vector3 _modelPosition;
        private Quaternion _modelRotation;
        private bool _lying;

        private void Awake()
        {
            _actor = GetComponent<NpcActor>();
            _brain = GetComponent<NpcBrain>();
            _legs = GetComponent<NpcLocomotion>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<UnityEngine.Animator>();
            }

            if (_animator == null)
            {
                Debug.LogError($"{nameof(NpcAnimator)} on '{name}' has no Animator on its model.", this);
                enabled = false;
                return;
            }

            _model = _animator.transform;
            _modelPosition = _model.localPosition;
            _modelRotation = _model.localRotation;
        }

        private void OnEnable()
        {
            _actor.WentDown += HandleWentDown;
            _actor.Recovered += HandleRecovered;
        }

        private void OnDisable()
        {
            _actor.WentDown -= HandleWentDown;
            _actor.Recovered -= HandleRecovered;
        }

        private void Update()
        {
            if (_ragdoll != null && _ragdoll.IsActive)
            {
                return;
            }

            _animator.SetFloat(SpeedHash, _legs.Speed01, 0.1f, Time.deltaTime);
            _animator.SetBool(WorkingHash, _brain.State == NpcBrainState.Working);
            _animator.SetBool(TalkingHash, _brain.State == NpcBrainState.Talking);

            bool lying = _brain.IsLying;
            _animator.SetBool(LyingHash, lying);
            if (lying != _lying)
            {
                _lying = lying;
                if (lying)
                {
                    // Flat on the back, head towards -Z (a bed's headboard side), feet at +Z.
                    _model.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    _model.localPosition = _brain.LyingInBed != null ? _bedOffset : _groundOffset;
                }
                else
                {
                    _model.localPosition = _modelPosition;
                    _model.localRotation = _modelRotation;
                }
            }
        }

        private void HandleWentDown(NpcActor actor)
        {
            _model.localPosition = _modelPosition;
            _model.localRotation = _modelRotation;
            _lying = false;
            if (_ragdoll == null)
            {
                Debug.LogWarning($"{name} has no Ragdoll (NAV > Npc > Build Npc Base) - the body can't fall.", this);
                return;
            }

            Vector3 velocity = _legs.Agent != null && _legs.Agent.enabled ? _legs.Agent.velocity : Vector3.zero;
            Vector3 push = actor.LastHitDirection.sqrMagnitude > 0.0001f ? actor.LastHitDirection.normalized * _fallPush : Vector3.zero;
            _ragdoll.Activate(velocity, push);
        }

        private void HandleRecovered(NpcActor actor)
        {
            if (_ragdoll == null || !_ragdoll.IsActive)
            {
                return;
            }

            // Stand up where the body lies (the hips), not where the fall started.
            Transform hips = _animator.isHuman ? _animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            Vector3 at = hips != null ? hips.position : transform.position;
            _ragdoll.Deactivate();
            _legs.Warp(at, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }
    }
}
