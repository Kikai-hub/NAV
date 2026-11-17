using UnityEngine;
using NAV.Core.Characters;

namespace NAV.Presentation.Character
{
    /// <summary>
    /// Shows a character's look on a hero model (2026-11-17): the body mesh for the sex, the skin
    /// tone (the masked skin of the base map tinted into a render texture by Hidden/NAV/SkinTint and
    /// set as _BaseMap through a MaterialPropertyBlock - the shared Hero_Body material is never
    /// changed), and the hair style and beard as models on the head bone in the hair colour.
    /// Sits on the player's hero (Apply Current Character on - it takes the character picked at the
    /// menu campfire), on the hero of NetworkPlayer (NetworkAvatar applies the owner's look) and on
    /// the menu's campfire hero (the character screen applies the look being made).
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterAppearanceView : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int MaskId = Shader.PropertyToID("_MaskTex");
        private static readonly int ScaleId = Shader.PropertyToID("_Scale");

        [Tooltip("The body's skinned renderer (Hero_BodyMesh).")]
        [SerializeField] private SkinnedMeshRenderer _body;
        [Tooltip("Optional - the head bone hair and beards hang on. Empty = the humanoid Animator's head bone.")]
        [SerializeField] private Transform _head;
        [Tooltip("On for the player's own hero in the game scene: shows the character picked at the menu campfire (CharacterProfileStore.Current) on Start.")]
        [SerializeField] private bool _applyCurrentCharacter;

        private CharacterAppearanceCatalog _catalog;
        private Material _tintMaterial;
        private RenderTexture _tinted;
        private MaterialPropertyBlock _block;
        private GameObject _hair;
        private GameObject _beard;

        /// <summary>The look shown now (a copy), or null before the first Apply.</summary>
        public CharacterAppearance Current { get; private set; }

        private void Awake()
        {
            if (_body == null)
            {
                Debug.LogError($"{nameof(CharacterAppearanceView)} on '{name}' has no Body renderer - assign Hero_BodyMesh.", this);
                enabled = false;
                return;
            }

            if (_head == null)
            {
                Animator animator = GetComponentInParent<Animator>();
                if (animator != null && animator.isHuman)
                {
                    _head = animator.GetBoneTransform(HumanBodyBones.Head);
                }
            }
        }

        private void Start()
        {
            if (enabled && _applyCurrentCharacter && CharacterProfileStore.Current != null && Current == null)
            {
                Apply(CharacterProfileStore.Current.Appearance);
            }
        }

        public void Apply(CharacterAppearance appearance)
        {
            if (!enabled || appearance == null)
            {
                return;
            }

            _catalog ??= CharacterAppearanceCatalog.Load();
            if (_catalog == null)
            {
                return;
            }

            Current = appearance.Clone();
            Mesh body = _catalog.BodyFor(appearance.Sex);
            if (body != null && _body.sharedMesh != body)
            {
                _body.sharedMesh = body;
            }

            ApplySkin(_catalog.SkinColor(appearance.SkinToneIndex));
            Color hairColor = _catalog.HairColorAt(appearance.HairColorIndex);
            _hair = ReplacePart(_hair, _catalog.Find(_catalog.HairStyles, appearance.HairStyleId, appearance.Sex), hairColor);
            _beard = ReplacePart(_beard, _catalog.Find(_catalog.Beards, appearance.BeardId, appearance.Sex), hairColor);
        }

        private void ApplySkin(Color wanted)
        {
            _block ??= new MaterialPropertyBlock();
            _body.GetPropertyBlock(_block);

            Texture baseMap = _body.sharedMaterial != null && _body.sharedMaterial.HasProperty(BaseMapId) ? _body.sharedMaterial.GetTexture(BaseMapId) : null;
            Color reference = _catalog.ReferenceSkinColor.linear;
            Color target = wanted.linear;
            var scale = new Vector4(target.r / Mathf.Max(reference.r, 0.001f), target.g / Mathf.Max(reference.g, 0.001f), target.b / Mathf.Max(reference.b, 0.001f), 0f);
            bool unchanged = Mathf.Abs(scale.x - 1f) < 0.01f && Mathf.Abs(scale.y - 1f) < 0.01f && Mathf.Abs(scale.z - 1f) < 0.01f;

            if (baseMap == null || _catalog.SkinMask == null || _catalog.SkinTintShader == null || unchanged)
            {
                if (!unchanged && baseMap != null)
                {
                    Debug.LogError($"{nameof(CharacterAppearanceView)}: the catalog has no skin mask or tint shader - the skin tone can't be shown. Run NAV > Character > Bake Hero Skin Mask.", this);
                }

                _block.Clear();
                _body.SetPropertyBlock(_block);
                return;
            }

            if (_tintMaterial == null)
            {
                _tintMaterial = new Material(_catalog.SkinTintShader) { hideFlags = HideFlags.HideAndDontSave };
            }

            if (_tinted == null || _tinted.width != baseMap.width || _tinted.height != baseMap.height)
            {
                ReleaseTexture();
                _tinted = new RenderTexture(baseMap.width, baseMap.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = $"{name} skin",
                    useMipMap = true,
                    autoGenerateMips = true,
                    wrapMode = baseMap.wrapMode,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 4,
                    hideFlags = HideFlags.HideAndDontSave
                };
                _tinted.Create();
            }

            _tintMaterial.SetTexture(MaskId, _catalog.SkinMask);
            _tintMaterial.SetVector(ScaleId, scale);
            Graphics.Blit(baseMap, _tinted, _tintMaterial);
            _block.SetTexture(BaseMapId, _tinted);
            _body.SetPropertyBlock(_block);
        }

        private GameObject ReplacePart(GameObject current, CharacterAppearanceCatalog.Part part, Color color)
        {
            if (current != null)
            {
                Destroy(current);
            }

            if (part == null || _head == null)
            {
                return null;
            }

            GameObject instance = Instantiate(part.Prefab, _head, false);
            instance.name = part.Prefab.name;
            var block = new MaterialPropertyBlock();
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = _body.gameObject.layer;
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                renderer.SetPropertyBlock(block);
            }

            return instance;
        }

        private void ReleaseTexture()
        {
            if (_tinted != null)
            {
                _tinted.Release();
                Destroy(_tinted);
                _tinted = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseTexture();
            if (_tintMaterial != null)
            {
                Destroy(_tintMaterial);
            }
        }
    }
}
