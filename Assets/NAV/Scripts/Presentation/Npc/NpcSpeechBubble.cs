using UnityEngine;
using NAV.Gameplay.Npc;

namespace NAV.Presentation.Npc
{
    /// <summary>
    /// A resident's short lines over the head ("Time to work.", "A beast! Run!") - VILLAGE_PLAN V4
    /// "barks". World-sized 3D text like the gravestone name (developer's rule: Valheim-style world
    /// labels, close range only, never screen markers): Kurale font, dark shadow, NAV/WorldText
    /// (walls and trees hide it), turned to the camera, shown for a few seconds and only within
    /// Visible Distance of the camera. Lines are English keys, translated here.
    /// </summary>
    [RequireComponent(typeof(NpcBrain))]
    public class NpcSpeechBubble : MonoBehaviour
    {
        private const int FontSize = 64;
        private const float LineHeightPerSize = FontSize / 10f;

        [SerializeField] private Font _font;
        [Tooltip("NAV/WorldText - depth tested.")]
        [SerializeField] private Shader _textShader;
        [SerializeField] private Color _color = new(1f, 0.95f, 0.85f);
        [SerializeField] private Color _shadowColor = new(0.08f, 0.04f, 0.02f, 0.9f);
        [SerializeField, Min(0.01f)] private float _letterHeight = 0.24f;
        [Tooltip("Height of the text above the resident's feet (m).")]
        [SerializeField, Min(0.5f)] private float _height = 2.2f;
        [SerializeField, Min(0.5f)] private float _showSeconds = 4f;
        [SerializeField, Min(1f)] private float _visibleDistance = 18f;
        [Tooltip("Longest line before it wraps (characters).")]
        [SerializeField, Min(10)] private int _wrapAt = 28;

        private NpcBrain _brain;
        private Transform _label;
        private TextMesh _text;
        private TextMesh _shadow;
        private Material _material;
        private float _hideAt;

        private void Awake()
        {
            _brain = GetComponent<NpcBrain>();
            if (_font == null || _textShader == null)
            {
                Debug.LogError($"{nameof(NpcSpeechBubble)} on '{name}' has no Font or Text Shader - lines are not shown.", this);
                enabled = false;
                return;
            }

            _material = new Material(_textShader) { name = "NpcSpeechBubble (runtime)", mainTexture = _font.material.mainTexture };
            Font.textureRebuilt += HandleFontTextureRebuilt;
            _label = new GameObject($"{name} Line").transform;
            _shadow = CreateText("Shadow", _shadowColor, 0);
            _shadow.transform.localPosition = new Vector3(1f, -1f, 1f) * (_letterHeight * 0.06f);
            WorldTextOutline.Add(_shadow, _letterHeight * 0.06f);
            _text = CreateText("Text", _color, 1);
            _label.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_brain != null)
            {
                _brain.Said += HandleSaid;
            }
        }

        private void OnDisable()
        {
            if (_brain != null)
            {
                _brain.Said -= HandleSaid;
            }

            if (_label != null)
            {
                _label.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_label != null)
            {
                Destroy(_label.gameObject);
            }

            if (_material != null)
            {
                Font.textureRebuilt -= HandleFontTextureRebuilt;
                Destroy(_material);
            }
        }

        /// <summary>The line currently shown, or null (tests).</summary>
        public string CurrentLine => _label != null && _label.gameObject.activeSelf ? _text.text : null;

        private void HandleSaid(NpcBrain brain, string line)
        {
            if (_label == null)
            {
                return;
            }

            string text = Wrap(NAV.Core.Localization.Loc.T(line));
            _text.text = text;
            _shadow.text = text;
            _hideAt = Time.time + _showSeconds;
            _label.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_label == null || !_label.gameObject.activeSelf)
            {
                return;
            }

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            bool far = camera == null || (camera.transform.position - transform.position).sqrMagnitude > _visibleDistance * _visibleDistance;
            if (Time.time >= _hideAt)
            {
                _label.gameObject.SetActive(false);
                return;
            }

            _text.gameObject.SetActive(!far);
            _shadow.gameObject.SetActive(!far);
            _label.position = transform.position + Vector3.up * _height;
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

        private void HandleFontTextureRebuilt(Font font)
        {
            if (font == _font)
            {
                _material.mainTexture = _font.material.mainTexture;
            }
        }

        private TextMesh CreateText(string objectName, Color color, int sortingOrder)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(_label, false);
            TextMesh text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = FontSize;
            text.characterSize = _letterHeight / LineHeightPerSize;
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

        private string Wrap(string line)
        {
            if (string.IsNullOrEmpty(line) || line.Length <= _wrapAt)
            {
                return line;
            }

            var result = new System.Text.StringBuilder();
            int lineLength = 0;
            foreach (string word in line.Split(' '))
            {
                if (lineLength > 0 && lineLength + 1 + word.Length > _wrapAt)
                {
                    result.Append('\n');
                    lineLength = 0;
                }
                else if (lineLength > 0)
                {
                    result.Append(' ');
                    lineLength++;
                }

                result.Append(word);
                lineLength += word.Length;
            }

            return result.ToString();
        }
    }
}
