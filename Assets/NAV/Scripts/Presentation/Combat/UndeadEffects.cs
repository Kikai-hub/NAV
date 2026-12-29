using UnityEngine;
using NAV.Gameplay.AI;

namespace NAV.Presentation.Combat
{
    /// <summary>
    /// Earth and dust round a creature that climbs out of the ground (CreatureDefinition Rise Seconds): clods and
    /// dust while it works its way out and while it goes back under, a cloud over the whole body when the dawn
    /// turns it to dust (Creature.Crumbled). Uses the scene's ImpactEffects; without one it does nothing.
    /// </summary>
    [RequireComponent(typeof(Creature))]
    public class UndeadEffects : MonoBehaviour
    {
        private static readonly Color Ash = new(0.42f, 0.4f, 0.37f, 0.75f);

        [Tooltip("Seconds between two throws of earth.")]
        [SerializeField, Min(0.05f)] private float _interval = 0.2f;
        [SerializeField, Min(0f)] private float _radius = 0.5f;
        [Tooltip("Height (m) of the body the ash comes from.")]
        [SerializeField, Min(0f)] private float _bodyHeight = 1.7f;

        private static ImpactEffects _impacts;
        [Header("Head")]
        [Tooltip("How far (degrees) it lifts its hanging head to look at whoever it is after.")]
        [SerializeField, Range(0f, 90f)] private float _lookDegrees = 60f;

        private Creature _creature;
        private float _next;
        private Transform _head;
        // The way the face points, in the head bone's own space.
        private Vector3 _face;
        private float _look;

        private const float NightDust = 0.16f;
        private static NAV.World.TimeOfDay.WorldClock _clock;
        private static NAV.World.TimeOfDay.WorldClock Clock => _clock != null ? _clock : _clock = FindAnyObjectByType<NAV.World.TimeOfDay.WorldClock>();

        private static ImpactEffects Impacts => _impacts != null ? _impacts : _impacts = FindAnyObjectByType<ImpactEffects>();

        private void Awake()
        {
            _creature = GetComponent<Creature>();
            var animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                // Still in the model's rest pose here: it looks straight ahead.
                _head = animator.GetBoneTransform(HumanBodyBones.Head);
                _face = Quaternion.Inverse(_head.rotation) * transform.forward;
            }
        }

        private void LateUpdate()
        {
            if (_head == null || !_creature.IsAlive)
            {
                return;
            }

            Transform target = _creature.KnowsTargetPosition && !_creature.IsReeling ? _creature.TargetTransform : null;
            _look = Mathf.MoveTowards(_look, target != null ? 1f : 0f, Time.deltaTime * 2.5f);
            if (_look <= 0f)
            {
                return;
            }

            Vector3 face = _head.rotation * _face;
            Vector3 wanted = target != null ? target.position + Vector3.up * 1.5f - _head.position : transform.forward;
            Quaternion turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(face, wanted), _lookDegrees);
            _head.rotation = Quaternion.Slerp(Quaternion.identity, turn, _look) * _head.rotation;
        }

        private void OnEnable() => _creature.Crumbled += HandleCrumbled;

        private void OnDisable() => _creature.Crumbled -= HandleCrumbled;

        private void Update()
        {
            if (!_creature.IsInGround || Time.time < _next || Impacts == null)
            {
                return;
            }

            _next = Time.time + _interval;
            Impacts.Dig(transform.position, _radius, Clock != null && Clock.IsNight ? NightDust : 0.8f);
        }

        private void HandleCrumbled()
        {
            if (Impacts == null)
            {
                return;
            }

            for (float height = 0.1f; height < _bodyHeight; height += 0.35f)
            {
                Impacts.DustCloud(transform.position + Vector3.up * height, 0.4f, 7, Ash);
            }
        }
    }
}
