using NAV.Gameplay.Npc;
using NAV.Gameplay.Story;
using UnityEngine;

namespace NAV.Presentation.Npc
{
    /// <summary>
    /// "!" over a resident who offers a quest, "?" over one waiting for a quest to be handed in
    /// (VILLAGE_PLAN V5). World-sized 3D text like the speech line above it (developer's rule:
    /// Valheim-style world labels, close range only, never screen markers) - Kurale font, dark
    /// shadow, NAV/WorldText, turned to the camera, only within Visible Distance. Asks StoryState
    /// twice a second; hidden while the resident is down or talking.
    /// </summary>
    [RequireComponent(typeof(NpcActor), typeof(NpcBrain))]
    public class NpcQuestMarker : MonoBehaviour
    {
        private const int FontSize = 96;
        private const float LineHeightPerSize = FontSize / 10f;
        private const float CheckSeconds = 0.5f;

        [SerializeField] private Font _font;
        [Tooltip("NAV/WorldText - depth tested.")]
        [SerializeField] private Shader _textShader;
        [SerializeField] private Color _offerColor = new(1f, 0.8f, 0.25f);
        [SerializeField] private Color _turnInColor = new(0.55f, 0.95f, 0.45f);
        [SerializeField] private Color _shadowColor = new(0.08f, 0.04f, 0.02f, 0.9f);
        [SerializeField, Min(0.01f)] private float _letterHeight = 0.4f;
        [Tooltip("Height of the mark above the resident's feet (m) - above the speech line.")]
        [SerializeField, Min(0.5f)] private float _height = 2.25f;
        [SerializeField, Min(1f)] private float _visibleDistance = 25f;

        private NpcActor _actor;
        private NpcBrain _brain;
        private Transform _label;
        private TextMesh _text;
        private TextMesh _shadow;
        private Material _material;
        private float _nextCheck;
        private string _shown;

        // The resident's name over their head (VILLAGE_PLAN V9), close by only; hidden while they talk or lie.
        private const float NameDistance = 10f;
        private const float NameHeight = 1.92f;
        private const float NameLetter = 0.2f;
        private Transform _nameLabel;
        private TextMesh _nameText;
        private TextMesh _nameShadow;

        private void Awake()
        {
            _actor = GetComponent<NpcActor>();
            _brain = GetComponent<NpcBrain>();
            if (_font == null || _textShader == null)
            {
                Debug.LogError($"{nameof(NpcQuestMarker)} on '{name}' has no Font or Text Shader - quest marks are not shown.", this);
                enabled = false;
                return;
            }

            _material = new Material(_textShader) { name = "NpcQuestMarker (runtime)", mainTexture = _font.material.mainTexture };
            Font.textureRebuilt += HandleFontTextureRebuilt;
            _label = new GameObject($"{name} Quest Mark").transform;
            _shadow = CreateText("Shadow", _shadowColor, 0);
            _shadow.transform.localPosition = new Vector3(1f, -1f, 1f) * (_letterHeight * 0.06f);
            WorldTextOutline.Add(_shadow, _letterHeight * 0.06f);
            _text = CreateText("Text", _offerColor, 1);
            _label.gameObject.SetActive(false);

            _nameLabel = new GameObject($"{name} Name").transform;
            _nameShadow = CreateText("Shadow", _shadowColor, 0, _nameLabel, NameLetter);
            _nameShadow.transform.localPosition = new Vector3(1f, -1f, 1f) * (NameLetter * 0.06f);
            WorldTextOutline.Add(_nameShadow, NameLetter * 0.06f);
            _nameText = CreateText("Text", new Color(0.96f, 0.92f, 0.82f), 1, _nameLabel, NameLetter);
            _nameLabel.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (_label != null)
            {
                _label.gameObject.SetActive(false);
            }

            if (_nameLabel != null)
            {
                _nameLabel.gameObject.SetActive(false);
            }

            _shown = null;
        }

        private void OnDestroy()
        {
            if (_label != null)
            {
                Destroy(_label.gameObject);
            }

            if (_nameLabel != null)
            {
                Destroy(_nameLabel.gameObject);
            }

            if (_material != null)
            {
                Font.textureRebuilt -= HandleFontTextureRebuilt;
                Destroy(_material);
            }
        }

        /// <summary>"!", "?" or null (tests).</summary>
        public string CurrentMark => _shown;

        private void LateUpdate()
        {
            if (_label == null)
            {
                return;
            }

            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + CheckSeconds;
                SetMark(PickMark());
            }

            UpdateName();

            if (_shown == null)
            {
                return;
            }

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            bool far = camera == null || (camera.transform.position - transform.position).sqrMagnitude > _visibleDistance * _visibleDistance;
            _text.gameObject.SetActive(!far);
            _shadow.gameObject.SetActive(!far);
            // A slow bob so the mark reads as alive.
            _label.position = transform.position + Vector3.up * (_height + Mathf.Sin(Time.time * 2f) * 0.04f);
            if (camera != null)
            {
                Vector3 look = _label.position - camera.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.0001f)
                {
                    _label.rotation = Quaternion.LookRotation(look);
                }
            }
        }

        private void UpdateName()
        {
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            bool show = camera != null && _actor.Definition != null && _actor.IsAlive && !_brain.IsLying
                && _brain.State != NpcBrainState.Talking
                && (camera.transform.position - transform.position).sqrMagnitude < NameDistance * NameDistance;
            if (_nameLabel.gameObject.activeSelf != show)
            {
                _nameLabel.gameObject.SetActive(show);
                if (show)
                {
                    _nameText.text = _nameShadow.text = _actor.DisplayName;
                }
            }

            if (!show)
            {
                return;
            }

            _nameLabel.position = transform.position + Vector3.up * NameHeight;
            Vector3 look = _nameLabel.position - camera.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f)
            {
                _nameLabel.rotation = Quaternion.LookRotation(look);
            }
        }

        private string PickMark()
        {
            StoryState story = StoryState.Instance;
            if (story == null || _actor.Definition == null || !_actor.IsAlive || _brain.State == NpcBrainState.Talking)
            {
                return null;
            }

            string id = _actor.Definition.Id;
            if (story.AwaitsTurnIn(id))
            {
                return "?";
            }

            // A resident with a trade talks about their work, not a quest (their cart quest belongs to the meeting).
            if (!_brain.IsWild && _actor.Definition.Trade != null)
            {
                return null;
            }

            return story.OfferedBy(id) != null ? "!" : null;
        }

        private void SetMark(string mark)
        {
            if (mark == _shown)
            {
                return;
            }

            _shown = mark;
            _label.gameObject.SetActive(mark != null);
            if (mark != null)
            {
                _text.text = mark;
                _shadow.text = mark;
                _text.color = mark == "?" ? _turnInColor : _offerColor;
            }
        }

        private void HandleFontTextureRebuilt(Font font)
        {
            if (font == _font)
            {
                _material.mainTexture = _font.material.mainTexture;
            }
        }

        private TextMesh CreateText(string objectName, Color color, int sortingOrder) => CreateText(objectName, color, sortingOrder, _label, _letterHeight);

        private TextMesh CreateText(string objectName, Color color, int sortingOrder, Transform parent, float letterHeight)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            TextMesh text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = FontSize;
            text.characterSize = letterHeight / LineHeightPerSize;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.fontStyle = FontStyle.Bold;
            MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = sortingOrder;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            return text;
        }
    }
}
