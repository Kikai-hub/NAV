using NAV.Gameplay.Player;
using UnityEngine;

namespace NAV.Presentation.Character
{
    /// <summary>
    /// The dead character's name above their gravestone, as in Valheim (developer, 2026-11-17:
    /// "надпись ... должна отображаться только над надгробием и не должна быть видно издалека
    /// (того же размера как и надгробие)"). A 3D text (TextMesh, the game's Kurale font, dark
    /// shadow behind) standing in the world just above the stone: it gets smaller with distance
    /// like the stone itself, trees and hills hide it (Text Shader NAV/WorldText), it always turns to the camera and stays
    /// upright while the stone rocks on water. Shown only up close - fades out between
    /// Visible Distance and Visible Distance + Fade Distance. Hidden when the stone has no
    /// OwnerName (the Old Belongings stone). Sits on the Gravestone prefab next to Gravestone;
    /// the text object is created at runtime outside the stone (so the stone's scale and rocking
    /// don't bend it).
    /// </summary>
    [RequireComponent(typeof(Gravestone))]
    public class GravestoneNameLabel : MonoBehaviour
    {
        [SerializeField] private Font _font;
        [Tooltip("NAV/WorldText - depth tested, so trees and walls hide the name (the font's own material draws over everything).")]
        [SerializeField] private Shader _textShader;
        [SerializeField] private Color _color = new(1f, 0.82f, 0.45f);
        [SerializeField] private Color _shadowColor = new(0.08f, 0.04f, 0.02f, 0.9f);
        [Tooltip("Letter height in the world (m).")]
        [SerializeField, Min(0.01f)] private float _letterHeight = 0.26f;
        [Tooltip("Gap between the top of the stone and the text (m).")]
        [SerializeField, Min(0f)] private float _heightAboveStone = 0.25f;
        [Tooltip("The name is fully visible up to this distance (m)...")]
        [SerializeField, Min(1f)] private float _visibleDistance = 15f;
        [Tooltip("...and fades out over this many metres after it.")]
        [SerializeField, Min(0.1f)] private float _fadeDistance = 5f;

        private const int FontSize = 64;
        /// <summary>A TextMesh line is about fontSize * characterSize / 10 metres tall.</summary>
        private const float LineHeightPerSize = FontSize / 10f;
        /// <summary>Shadow offset as a share of the letter height.</summary>
        private const float ShadowOffset = 0.06f;

        private Gravestone _stone;
        private Collider _collider;
        private Transform _label;
        private TextMesh _text;
        private TextMesh _shadow;
        private Renderer _textRenderer;
        private Renderer _shadowRenderer;
        private UnityEngine.Camera _camera;
        private Material _material;

        private void Awake()
        {
            _stone = GetComponent<Gravestone>();
            _collider = GetComponent<Collider>();
            if (_font == null || _textShader == null)
            {
                Debug.LogError($"{nameof(GravestoneNameLabel)} on '{name}' has no Font or Text Shader - the name above the gravestone is not shown.", this);
                enabled = false;
                return;
            }

            _material = new Material(_textShader) { name = "GravestoneNameLabel (runtime)", mainTexture = _font.material.mainTexture };
            Font.textureRebuilt += HandleFontTextureRebuilt;
            _label = new GameObject($"{name} Name").transform;
            _shadow = CreateText("Shadow", _shadowColor, 0);
            _shadow.transform.localPosition = new Vector3(1f, -1f, 1f) * (_letterHeight * ShadowOffset);
            NAV.Presentation.Npc.WorldTextOutline.Add(_shadow, _letterHeight * ShadowOffset);
            _text = CreateText("Text", _color, 1);
            _shadowRenderer = _shadow.GetComponent<Renderer>();
            _textRenderer = _text.GetComponent<Renderer>();
            _stone.OwnerNameChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_stone != null)
            {
                _stone.OwnerNameChanged -= Refresh;
            }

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

        /// <summary>The dynamic font's atlas can be rebuilt (bigger) when new letters appear.</summary>
        private void HandleFontTextureRebuilt(Font font)
        {
            if (font == _font)
            {
                _material.mainTexture = _font.material.mainTexture;
            }
        }

        private void OnEnable()
        {
            if (_label != null)
            {
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (_label != null)
            {
                _label.gameObject.SetActive(false);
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
            MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = sortingOrder;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            return text;
        }

        private void Refresh()
        {
            string owner = _stone.OwnerName;
            bool show = enabled && !string.IsNullOrWhiteSpace(owner);
            _label.gameObject.SetActive(show);
            if (show)
            {
                _text.text = owner;
                _shadow.text = owner;
            }
        }

        private void LateUpdate()
        {
            if (!_label.gameObject.activeSelf)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = UnityEngine.Camera.main;
                if (_camera == null)
                {
                    return;
                }
            }

            Bounds bounds = _collider.bounds;
            _label.position = new Vector3(bounds.center.x, bounds.max.y + _heightAboveStone, bounds.center.z);
            Vector3 toLabel = _label.position - _camera.transform.position;
            float distance = toLabel.magnitude;
            float alpha = 1f - Mathf.Clamp01((distance - _visibleDistance) / _fadeDistance);
            bool visible = alpha > 0f;
            _textRenderer.enabled = visible;
            _shadowRenderer.enabled = visible;
            if (!visible)
            {
                return;
            }

            if (distance > 0.001f)
            {
                _label.rotation = Quaternion.LookRotation(toLabel / distance, _camera.transform.up);
            }

            _text.color = new Color(_color.r, _color.g, _color.b, _color.a * alpha);
            _shadow.color = new Color(_shadowColor.r, _shadowColor.g, _shadowColor.b, _shadowColor.a * alpha);
        }
    }
}
