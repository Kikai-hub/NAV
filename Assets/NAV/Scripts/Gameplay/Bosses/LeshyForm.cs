using System;
using System.Collections;
using UnityEngine;
using NAV.Gameplay.AI;

namespace NAV.Gameplay.Bosses
{
    /// <summary>
    /// The Leshy's two forms (idea from a subscriber, accepted by the developer 2026-12-04):
    ///  - met by chance while the forest isn't angry he is SMALL and harmless - a little old forest
    ///    spirit (SmallScale of his size, a bit smaller than the player) wandering his forest;
    ///  - provoked (hit, or a tree felled before his eyes) he grows into the huge angry form during
    ///    his roar (GrowSeconds), the ground bursting round his feet;
    ///  - sent by the angry forest he comes huge from the start (ForestWrath never makes him small).
    /// The whole object is scaled, so colliders, the NavMesh agent's size and the ragdoll follow;
    /// presentation that works in metres (walk playback, foot IK, dust, footsteps) reads Scale.
    /// Health and blows are the same in both forms - a small one never fights (provoking him is
    /// what makes him big).
    /// </summary>
    [RequireComponent(typeof(Creature))]
    public class LeshyForm : MonoBehaviour
    {
        [Tooltip("Size of the small form as a share of the full one (the 2026-12-05 models are 4.6 m tall; 0.32 = ~1.5 m).")]
        [SerializeField, Range(0.1f, 1f)] private float _smallScale = 0.32f;
        [Tooltip("The big angry body (the boss prefab's Model). With a Small Model the forms are two models (developer's 2026-12-05 models).")]
        [SerializeField] private GameObject _bigModel;
        [Tooltip("Optional - the small peaceful body (ModelSmall), shown while small; swapped for the big one under the growth's burst of dust.")]
        [SerializeField] private GameObject _smallModel;
        [Tooltip("Share of the growth at which the small body gives way to the big one.")]
        [SerializeField, Range(0f, 1f)] private float _swapAt = 0.3f;
        [Tooltip("The small form walks at this share of his speed (short legs; the walk clip plays faster).")]
        [SerializeField, Range(0.1f, 1f)] private float _smallMoveSpeed = 0.55f;
        [Tooltip("Seconds the growth takes - within the roar's deep inhale, so he cries out already huge.")]
        [SerializeField, Min(0.1f)] private float _growSeconds = 1.1f;

        private Creature _creature;
        private Vector3 _fullScale;
        private Coroutine _growing;

        /// <summary>Current size relative to the full form (SmallScale .. 1).</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>True while in the small, peaceful form (not while growing).</summary>
        public bool IsSmall { get; private set; }

        /// <summary>The growth into the big form began / ended - dust, shake, sound.</summary>
        public event Action GrowthStarted;
        public event Action GrowthFinished;

        private void Awake()
        {
            _creature = GetComponent<Creature>();
            _fullScale = transform.localScale;
            ShowSmallModel(false);
        }

        private void OnEnable()
        {
            _creature.Provoked += Grow;
        }

        private void OnDisable()
        {
            _creature.Provoked -= Grow;
        }

        /// <summary>Shrinks him at once into the small form (ForestWrath, a peaceful coming -
        /// right after he is spawned, before anyone sees him).</summary>
        public void TakeSmallForm()
        {
            if (_growing != null)
            {
                StopCoroutine(_growing);
                _growing = null;
            }

            IsSmall = true;
            SetScale(_smallScale);
            ShowSmallModel(true);
            SetSpeedMultiplier(_smallMoveSpeed);
        }

        /// <summary>Grows into the big form (provoked). Nothing if already big.</summary>
        public void Grow()
        {
            if (!IsSmall || !_creature.IsAlive)
            {
                return;
            }

            IsSmall = false;
            SetSpeedMultiplier(1f);
            _growing = StartCoroutine(Growing());
        }

        private IEnumerator Growing()
        {
            GrowthStarted?.Invoke();
            float from = Scale;
            float time = 0f;
            while (time < _growSeconds)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / _growSeconds);
                if (t >= _swapAt)
                {
                    ShowSmallModel(false);
                }

                // Eased out with a slight overshoot - a living tree straightening up.
                float eased = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
                SetScale(Mathf.LerpUnclamped(from, 1f, eased));
                yield return null;
            }

            ShowSmallModel(false);
            SetScale(1f);
            _growing = null;
            GrowthFinished?.Invoke();
        }

        private void ShowSmallModel(bool small)
        {
            if (_smallModel == null || _bigModel == null)
            {
                return;
            }

            _smallModel.SetActive(small);
            _bigModel.SetActive(!small);
        }

        // The small body stands where the big one would (LegGrounding lifts the big model onto the ground).
        private void LateUpdate()
        {
            if (_smallModel != null && _bigModel != null && _smallModel.activeSelf)
            {
                _smallModel.transform.localPosition = _bigModel.transform.localPosition;
            }
        }

        // Creature applies its multiplier when it next picks a speed; the walk under way changes now.
        private void SetSpeedMultiplier(float multiplier)
        {
            float before = _creature.SpeedMultiplier;
            _creature.SpeedMultiplier = multiplier;
            if (TryGetComponent(out UnityEngine.AI.NavMeshAgent agent) && before > 0f)
            {
                agent.speed *= multiplier / before;
            }
        }

        private void SetScale(float scale)
        {
            Scale = scale;
            transform.localScale = _fullScale * scale;
        }
    }
}
