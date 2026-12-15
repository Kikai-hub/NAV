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
            // The controller first: switching it rebinds the Animator, which puts every bone back to its bind-time
            // offset - after that the body and its bone lengths (2026-12-06: the female kept the Bogatyr's shoulders).
            ApplyMotion(appearance.Sex);
            Mesh body = _catalog.BodyFor(appearance.Sex);
            if (body != null && _body.sharedMesh != body)
            {
                _body.sharedMesh = body;
                MapBones(_catalog.BodyModelFor(appearance.Sex), body);
            }

            Material material = _catalog.MaterialFor(appearance.Sex);
            if (material != null && _body.sharedMaterial != material)
            {
                _body.sharedMaterial = material;
            }

            ApplySkin(_catalog.SkinColor(appearance.SkinToneIndex), appearance.Sex);
            Color hairColor = _catalog.HairColorAt(appearance.HairColorIndex);
            _hair = ReplacePart(_hair, _catalog.Find(_catalog.HairStyles, appearance.HairStyleId, appearance.Sex), hairColor);
            _beard = ReplacePart(_beard, _catalog.Find(_catalog.Beards, appearance.BeardId, appearance.Sex), hairColor);
        }

        // The female body moves with the pack's female clips (developer 2026-12-05): her override of the player's
        // controller (idle, walk, run, sprint, fall). Only a hero that runs that controller is switched - the menu's
        // campfire hero keeps its own.
        private void ApplyMotion(CharacterSex sex)
        {
            AnimatorOverrideController female = _catalog.FemaleAnimator;
            Animator animator = GetComponentInParent<Animator>();
            if (female == null || animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            RuntimeAnimatorController current = animator.runtimeAnimatorController;
            RuntimeAnimatorController male = female.runtimeAnimatorController;
            RuntimeAnimatorController wanted = sex == CharacterSex.Female ? female : male;
            Avatar avatar = _catalog.AvatarFor(sex);
            bool switchController = (current == male || current == female) && current != wanted;
            bool switchAvatar = (current == male || current == female) && avatar != null && animator.avatar != avatar;
            if (!switchController && !switchAvatar)
            {
                return;
            }

            // Switching the controller or rebinding resets every parameter: a hero that already held a sword (body
            // applied after the save's equipment) opened the hand round it (2026-12-06). The values are carried over.
            AnimatorControllerParameter[] parameters = animator.isInitialized ? animator.parameters : new AnimatorControllerParameter[0];
            var values = new float[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                values[i] = parameters[i].type switch
                {
                    AnimatorControllerParameterType.Bool => animator.GetBool(parameters[i].nameHash) ? 1f : 0f,
                    AnimatorControllerParameterType.Int => animator.GetInteger(parameters[i].nameHash),
                    AnimatorControllerParameterType.Float => animator.GetFloat(parameters[i].nameHash),
                    _ => 0f,
                };
            }

            if (switchController)
            {
                animator.runtimeAnimatorController = wanted;
            }

            // Her own avatar: the humanoid Animator puts every bone at its avatar's offset each frame (her shoulders).
            if (switchAvatar)
            {
                animator.avatar = avatar;
                animator.Rebind();
            }

            // Both controllers share the player's parameters (the female one overrides clips only).
            for (int i = 0; i < parameters.Length; i++)
            {
                switch (parameters[i].type)
                {
                    case AnimatorControllerParameterType.Bool:
                        animator.SetBool(parameters[i].nameHash, values[i] > 0.5f);
                        break;
                    case AnimatorControllerParameterType.Int:
                        animator.SetInteger(parameters[i].nameHash, (int)values[i]);
                        break;
                    case AnimatorControllerParameterType.Float:
                        animator.SetFloat(parameters[i].nameHash, values[i]);
                        break;
                }
            }
        }

        // A body mesh lists its bones in its own order: the renderer's bones are rebuilt from the model it came from,
        // by name, out of the hero's skeleton (both bodies are skinned to the same mixamorig skeleton, 2026-12-05).
        private void MapBones(GameObject model, Mesh mesh)
        {
            if (model == null)
            {
                return;
            }

            SkinnedMeshRenderer source = null;
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == mesh)
                {
                    source = renderer;
                }
            }

            if (source == null)
            {
                return;
            }

            Animator animator = GetComponentInParent<Animator>();
            Transform skeleton = animator != null ? animator.transform : transform.root;
            var byName = new System.Collections.Generic.Dictionary<string, Transform>();
            foreach (Transform t in skeleton.GetComponentsInChildren<Transform>(true))
            {
                byName.TryAdd(t.name, t);
            }

            Transform[] sourceBones = source.bones;
            var bones = new Transform[sourceBones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (sourceBones[i] == null || !byName.TryGetValue(sourceBones[i].name, out bones[i]))
                {
                    Debug.LogWarning($"{nameof(CharacterAppearanceView)}: bone '{(sourceBones[i] != null ? sourceBones[i].name : "?")}' of {mesh.name} not found on {skeleton.name}.", this);
                }
            }

            _body.bones = bones;
            if (source.rootBone != null && byName.TryGetValue(source.rootBone.name, out Transform root))
            {
                _body.rootBone = root;
            }

            ApplyProportions(model, byName);
        }

        // Each body has its own bone lengths on the shared skeleton (2026-12-06, developer: the female's shoulders
        // stuck out - her joints had been moved onto the Bogatyr's): the skeleton's bone offsets are taken from the
        // body's model. Animations set rotations only; the hips' position is the animation's, so it is left alone.
        private static void ApplyProportions(GameObject model, System.Collections.Generic.Dictionary<string, Transform> skeleton)
        {
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name.StartsWith("mixamorig:") && bone.name != "mixamorig:Hips"
                    && skeleton.TryGetValue(bone.name, out Transform target))
                {
                    target.localPosition = bone.localPosition;
                }
            }
        }

        private void ApplySkin(Color wanted, CharacterSex sex)
        {
            _block ??= new MaterialPropertyBlock();
            _body.GetPropertyBlock(_block);

            Texture baseMap = _body.sharedMaterial != null && _body.sharedMaterial.HasProperty(BaseMapId) ? _body.sharedMaterial.GetTexture(BaseMapId) : null;
            Color reference = _catalog.ReferenceSkinFor(sex).linear;
            Texture2D mask = _catalog.SkinMaskFor(sex);
            Color target = wanted.linear;
            var scale = new Vector4(target.r / Mathf.Max(reference.r, 0.001f), target.g / Mathf.Max(reference.g, 0.001f), target.b / Mathf.Max(reference.b, 0.001f), 0f);
            bool unchanged = Mathf.Abs(scale.x - 1f) < 0.01f && Mathf.Abs(scale.y - 1f) < 0.01f && Mathf.Abs(scale.z - 1f) < 0.01f;

            if (baseMap == null || mask == null || _catalog.SkinTintShader == null || unchanged)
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

            _tintMaterial.SetTexture(MaskId, mask);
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
