using System;
using System.Collections.Generic;
using UnityEngine;
using NAV.Core.Characters;

namespace NAV.Presentation.Character
{
    /// <summary>
    /// Everything the character creation at the menu campfire offers (2026-11-17), in one asset:
    /// <c>Assets/NAV/Resources/CharacterAppearanceCatalog.asset</c> (made by NAV > Character > Build
    /// Character Catalog). Adding a body, a hair style or a beard is data only - fill its entry here
    /// and the creation screen shows the choice (a choice with a single option is hidden). Until the
    /// female body, hair and beard models exist (asked of the developer) there is one body and
    /// "none" for both, so only the skin tone can be picked.
    /// </summary>
    [CreateAssetMenu(menuName = "NAV/Character/Appearance Catalog", fileName = "CharacterAppearanceCatalog")]
    public class CharacterAppearanceCatalog : ScriptableObject
    {
        public const string ResourcePath = "CharacterAppearanceCatalog";

        [Serializable]
        public class SkinTone
        {
            public string Name;
            [Tooltip("The skin colour this tone should look like (sRGB) - compared with Reference Skin Color to tint the skin.")]
            public Color Color = Color.white;
        }

        [Serializable]
        public class HairColor
        {
            public string Name;
            public Color Color = Color.white;
        }

        /// <summary>A hair style or a beard: a rigid model hung on the head bone.</summary>
        [Serializable]
        public class Part
        {
            [Tooltip("Stable id saved in character profiles - never rename once released.")]
            public string Id;
            [Tooltip("English name shown on the creation screen (translated through Loc).")]
            public string DisplayName;
            [Tooltip("Model parented to the head bone (mixamorig:Head) at its own local position/rotation. Its renderers take the hair colour on their base colour.")]
            public GameObject Prefab;
            public bool ForMale = true;
            public bool ForFemale = true;

            public bool Fits(CharacterSex sex) => sex == CharacterSex.Female ? ForFemale : ForMale;
        }

        [Header("Bodies")]
        [Tooltip("The male body mesh - the hero's own (Hero.fbx). Empty keeps whatever mesh the renderer has.")]
        [SerializeField] private Mesh _maleBody;
        [Tooltip("The female body mesh, skinned to the SAME skeleton as the hero (same bones, same order). Empty = there is no female body yet, and the Body choice is hidden.")]
        [SerializeField] private Mesh _femaleBody;
        [Tooltip("The models the two meshes come from (Hero.fbx / Hero_Female.fbx): their bone names map a mesh onto the hero's skeleton when it is swapped (2026-12-05).")]
        [SerializeField] private GameObject _maleBodyModel;
        [SerializeField] private GameObject _femaleBodyModel;
        [Tooltip("Each body's own material (its texture maps). Empty = the renderer keeps its material.")]
        [SerializeField] private Material _maleMaterial;
        [SerializeField] private Material _femaleMaterial;
        [Tooltip("The female body's skin mask and its average skin colour (sRGB). Empty mask = the male one.")]
        [SerializeField] private Texture2D _femaleSkinMask;
        [Tooltip("The player's controller with the pack's female locomotion clips (HumanF@) - the female body moves with it (2026-12-05).")]
        [SerializeField] private AnimatorOverrideController _femaleAnimator;
        [Tooltip("Humanoid avatars of the two bodies (Hero.fbx / Hero_Female.fbx): the Animator writes each bone's offset from its avatar every frame, so a body's own proportions need its own avatar (2026-12-06).")]
        [SerializeField] private Avatar _maleAvatar;
        [SerializeField] private Avatar _femaleAvatar;
        [SerializeField] private Color _femaleReferenceSkinColor = new(0.55f, 0.39f, 0.29f);

        [Header("Skin")]
        [Tooltip("R = how much a texel of the hero's base map is skin (1) or clothing (0). Baked by NAV > Character > Bake Hero Skin Mask.")]
        [SerializeField] private Texture2D _skinMask;
        [Tooltip("The average skin colour of the hero's base map (sRGB) - the bake measures it.")]
        [SerializeField] private Color _referenceSkinColor = new(0.55f, 0.39f, 0.29f);
        [Tooltip("Hidden/NAV/SkinTint - tints the masked skin of the base map into a render texture.")]
        [SerializeField] private Shader _skinTintShader;
        [SerializeField] private List<SkinTone> _skinTones = new();
        [Tooltip("The skin tone a new character starts with (index into Skin Tones).")]
        [SerializeField, Min(0)] private int _defaultSkinTone;

        [Header("Hair")]
        [SerializeField] private List<HairColor> _hairColors = new();
        [Tooltip("The hair colour a new character starts with (index into Hair Colors).")]
        [SerializeField, Min(0)] private int _defaultHairColor;
        [Tooltip("Hair styles. Leave out a \"bald\" entry - empty id is always available as \"Bald\".")]
        [SerializeField] private List<Part> _hairStyles = new();
        [Tooltip("Beards (men only by default). Empty id is always available as \"No beard\".")]
        [SerializeField] private List<Part> _beards = new();

        public Mesh MaleBody => _maleBody;
        public Mesh FemaleBody => _femaleBody;
        public bool HasFemaleBody => _femaleBody != null;
        public AnimatorOverrideController FemaleAnimator => _femaleAnimator;
        public Avatar AvatarFor(CharacterSex sex) => sex == CharacterSex.Female && _femaleAvatar != null ? _femaleAvatar : _maleAvatar;
        public Texture2D SkinMask => _skinMask;
        public Color ReferenceSkinColor => _referenceSkinColor;
        public Shader SkinTintShader => _skinTintShader;
        public IReadOnlyList<SkinTone> SkinTones => _skinTones;
        public IReadOnlyList<HairColor> HairColors => _hairColors;
        public int DefaultSkinTone => _defaultSkinTone;
        public int DefaultHairColor => _defaultHairColor;

        /// <summary>The look a new character starts with.</summary>
        public CharacterAppearance CreateDefault() => new()
        {
            Sex = CharacterSex.Male,
            SkinToneIndex = _defaultSkinTone,
            HairColorIndex = _defaultHairColor
        };
        public IReadOnlyList<Part> HairStyles => _hairStyles;
        public IReadOnlyList<Part> Beards => _beards;

        private static CharacterAppearanceCatalog _loaded;

        /// <summary>The catalog from Resources (cached); null, with an error, if it is missing.</summary>
        public static CharacterAppearanceCatalog Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<CharacterAppearanceCatalog>(ResourcePath);
                if (_loaded == null)
                {
                    Debug.LogError($"{nameof(CharacterAppearanceCatalog)}: no Resources/{ResourcePath}.asset - run NAV > Character > Build Character Catalog.");
                }
            }

            return _loaded;
        }

        public GameObject BodyModelFor(CharacterSex sex) => sex == CharacterSex.Female && _femaleBody != null ? _femaleBodyModel : _maleBodyModel;

        public Material MaterialFor(CharacterSex sex) => sex == CharacterSex.Female && _femaleBody != null ? _femaleMaterial : _maleMaterial;

        public Texture2D SkinMaskFor(CharacterSex sex) => sex == CharacterSex.Female && _femaleBody != null && _femaleSkinMask != null ? _femaleSkinMask : _skinMask;

        public Color ReferenceSkinFor(CharacterSex sex) => sex == CharacterSex.Female && _femaleBody != null && _femaleSkinMask != null ? _femaleReferenceSkinColor : _referenceSkinColor;

        public Mesh BodyFor(CharacterSex sex) => sex == CharacterSex.Female && _femaleBody != null ? _femaleBody : _maleBody;

        public Color SkinColor(int index) => _skinTones.Count == 0 ? _referenceSkinColor : _skinTones[Mathf.Clamp(index, 0, _skinTones.Count - 1)].Color;

        public Color HairColorAt(int index) => _hairColors.Count == 0 ? new Color(0.25f, 0.17f, 0.1f) : _hairColors[Mathf.Clamp(index, 0, _hairColors.Count - 1)].Color;

        /// <summary>The choices for a sex: "none" (null) first, then the parts that fit.</summary>
        public List<Part> Choices(IReadOnlyList<Part> parts, CharacterSex sex)
        {
            var result = new List<Part> { null };
            foreach (Part part in parts)
            {
                if (part != null && !string.IsNullOrEmpty(part.Id) && part.Prefab != null && part.Fits(sex))
                {
                    result.Add(part);
                }
            }

            return result;
        }

        /// <summary>The part with this id that fits the sex, or null (= none).</summary>
        public Part Find(IReadOnlyList<Part> parts, string id, CharacterSex sex)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (Part part in parts)
            {
                if (part != null && part.Id == id && part.Prefab != null && part.Fits(sex))
                {
                    return part;
                }
            }

            return null;
        }
    }
}
