using UnityEngine;

namespace NAV.Presentation.Camera
{
    /// <summary>
    /// A deer grazing in the main menu (developer, 2026-12-20: "олени рядом пасутся"): the pack has no feeding clip,
    /// so the neck and head are bent down over the idle, and now and then raised to look about.
    /// </summary>
    public class MenuGraze : MonoBehaviour
    {
        [SerializeField] private Transform[] _neck = new Transform[0];
        [Tooltip("Degrees each neck bone bends down while feeding.")]
        [SerializeField] private float[] _bend = new float[0];
        [Tooltip("Seconds of one feed - look up - feed round.")]
        [SerializeField, Min(2f)] private float _period = 13f;
        [SerializeField] private float _offset;

        private const float LookSeconds = 3.5f;

        private Quaternion[] _rest;

        private void Start()
        {
            _rest = new Quaternion[_neck.Length];
            for (int i = 0; i < _neck.Length; i++)
            {
                _rest[i] = _neck[i] != null ? _neck[i].localRotation : Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            // With no animator writing the pose each frame, start from the rest pose - or the bends would add up.
            bool still = !TryGetComponent(out Animator animator) || !animator.enabled;
            for (int i = 0; still && i < _neck.Length; i++)
            {
                if (_neck[i] != null)
                {
                    _neck[i].localRotation = _rest[i];
                }
            }

            float t = Mathf.Repeat(Time.time + _offset, _period);
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Min(t / 1.2f, (LookSeconds - t) / 1.2f));
            float chew = Mathf.Sin((Time.time + _offset) * 7f) * 2.5f;
            for (int i = 0; i < _neck.Length && i < _bend.Length; i++)
            {
                if (_neck[i] == null)
                {
                    continue;
                }

                float angle = _bend[i] * (1f - up) + (i == _neck.Length - 1 ? chew * (1f - up) : 0f);
                // Over the animator's pose, about the body's side axis.
                _neck[i].rotation = Quaternion.AngleAxis(angle, transform.right) * _neck[i].rotation;
            }
        }
    }
}
