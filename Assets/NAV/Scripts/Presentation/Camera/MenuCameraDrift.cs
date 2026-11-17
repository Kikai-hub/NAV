using UnityEngine;

namespace NAV.Presentation.Camera
{
    /// <summary>
    /// The main menu camera breathes a little (2026-11-13): a slow sway and drift round where it was
    /// placed, so the diorama behind the menu feels alive without pulling the eye from the buttons.
    /// Since 2026-11-17 it also glides between two poses: the title view where it was placed and the
    /// campfire, where the character is made (Play -> <see cref="MoveToCampfire"/>, Back ->
    /// <see cref="MoveToTitle"/>). The pose is a Transform in the scene (MenuCamera_Campfire, put
    /// there by NAV > Character > Build Menu Character Corner).
    /// </summary>
    public class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _moveMetres = 0.12f;
        [SerializeField, Min(0f)] private float _turnDegrees = 0.8f;
        [SerializeField, Min(0.01f)] private float _speed = 0.12f;
        [Tooltip("Optional - where the camera stands for the character screen (position and rotation).")]
        [SerializeField] private Transform _campfirePose;
        [Tooltip("Seconds the glide between the title view and the campfire takes.")]
        [SerializeField, Min(0.1f)] private float _glideSeconds = 1.8f;
        [Tooltip("The sway at the campfire, as a share of the title view's (it is a close-up).")]
        [SerializeField, Range(0f, 1f)] private float _campfireSway = 0.4f;

        private Vector3 _titlePosition;
        private Quaternion _titleRotation;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation;
        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private float _fromSway = 1f;
        private float _sway = 1f;
        private float _glide = 1f;
        private bool _atCampfire;

        /// <summary>True from the moment the camera heads for the campfire until it heads back.</summary>
        public bool AtCampfire => _atCampfire;

        /// <summary>True while gliding between the poses.</summary>
        public bool IsGliding => _glide < 1f;

        private void Awake()
        {
            _titlePosition = transform.position;
            _titleRotation = transform.rotation;
            _basePosition = _titlePosition;
            _baseRotation = _titleRotation;
        }

        public void MoveToCampfire()
        {
            if (_campfirePose != null && !_atCampfire)
            {
                _atCampfire = true;
                StartGlide();
            }
        }

        public void MoveToTitle()
        {
            if (_atCampfire)
            {
                _atCampfire = false;
                StartGlide();
            }
        }

        private void StartGlide()
        {
            _fromPosition = _basePosition;
            _fromRotation = _baseRotation;
            _fromSway = _sway;
            _glide = 0f;
        }

        private void LateUpdate()
        {
            if (_glide < 1f)
            {
                _glide = Mathf.Min(1f, _glide + Time.unscaledDeltaTime / _glideSeconds);
                // Smootherstep: no jolt when it sets off or arrives.
                float t = _glide * _glide * _glide * (_glide * (_glide * 6f - 15f) + 10f);
                Vector3 toPosition = _atCampfire ? _campfirePose.position : _titlePosition;
                Quaternion toRotation = _atCampfire ? _campfirePose.rotation : _titleRotation;
                _basePosition = Vector3.Lerp(_fromPosition, toPosition, t);
                _baseRotation = Quaternion.Slerp(_fromRotation, toRotation, t);
                _sway = Mathf.Lerp(_fromSway, _atCampfire ? _campfireSway : 1f, t);
            }

            float time = Time.unscaledTime * _speed;
            var offset = new Vector3(Mathf.Sin(time * 1.3f), Mathf.Sin(time * 0.9f + 1f) * 0.5f, Mathf.Sin(time * 0.7f + 2f) * 0.6f) * (_moveMetres * _sway);
            transform.position = _basePosition + _baseRotation * offset;
            float turn = _turnDegrees * _sway;
            transform.rotation = _baseRotation * Quaternion.Euler(Mathf.Sin(time * 0.8f + 0.5f) * turn * 0.5f, Mathf.Sin(time * 0.6f) * turn, 0f);
        }
    }
}
