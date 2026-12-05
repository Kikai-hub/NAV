using NAV.Presentation.Character;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The two hero bodies from the developer's models (2026-12-05): Hero.fbx (the Bogatyr) and Hero_Female.fbx (the
    /// female warrior, fitted in Blender to the Bogatyr's skeleton - same mixamorig bones, her own proportions and
    /// weights). "Set Up Hero Bodies": Hero_Female.fbx imported like Hero.fbx (same scale), the female material
    /// (albedo, normal, metallic + smoothness packed), both skin masks by colour (warm orange, saturated, light - the
    /// skin; trousers, hair and wraps stay out) with each body's average skin colour, and the character catalog's
    /// body entries (meshes, models, materials, masks). With a female body there the campfire screen offers Body.
    /// </summary>
    internal static class HeroBodySetup
    {
        private const string Folder = "Assets/NAV/Art/Models/Characters/Hero/";
        private const string Textures = Folder + "Textures/";
        private const string CatalogPath = "Assets/NAV/Resources/CharacterAppearanceCatalog.asset";

        [MenuItem("NAV/Character/Set Up Hero Bodies")]
        private static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Hero bodies: stop Play Mode first.");
                return;
            }

            var male = (ModelImporter)AssetImporter.GetAtPath(Folder + "Hero.fbx");
            var female = (ModelImporter)AssetImporter.GetAtPath(Folder + "Hero_Female.fbx");
            female.globalScale = male.globalScale;
            female.useFileScale = male.useFileScale;
            female.animationType = ModelImporterAnimationType.Generic;
            female.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            female.importAnimation = false;
            female.materialImportMode = ModelImporterMaterialImportMode.None;
            female.SaveAndReimport();

            Texture(Textures + "Female_Normal.png", normal: true);
            Texture(Textures + "Female_Metallic.png", linear: true);
            Texture(Textures + "Female_Roughness.png", linear: true);
            Texture2D packed = Pack(Textures + "Female_Metallic.png", Textures + "Female_Roughness.png", Textures + "Female_MetallicSmoothness.png");

            string materialPath = Folder + "Hero_Female_Body.mat";
            var maleMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Hero_Body.mat");
            var femaleMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (femaleMaterial == null)
            {
                femaleMaterial = new Material(maleMaterial);
                AssetDatabase.CreateAsset(femaleMaterial, materialPath);
            }

            femaleMaterial.CopyPropertiesFromMaterial(maleMaterial);
            femaleMaterial.SetTexture("_BaseMap", Load<Texture2D>(Textures + "Female_Albedo.png"));
            femaleMaterial.SetTexture("_MainTex", Load<Texture2D>(Textures + "Female_Albedo.png"));
            femaleMaterial.SetTexture("_BumpMap", Load<Texture2D>(Textures + "Female_Normal.png"));
            femaleMaterial.SetTexture("_MetallicGlossMap", packed);
            // Two-sided: her sash stands off the shirt, and from above the hollow between them showed the ground through.
            femaleMaterial.SetFloat("_Cull", 0f);
            femaleMaterial.doubleSidedGI = true;
            EditorUtility.SetDirty(femaleMaterial);

            Color maleSkin = SkinMask(Textures + "Bogatyr_Albedo.png", Textures + "Hero_SkinMask.png");
            Color femaleSkin = SkinMask(Textures + "Female_Albedo.png", Textures + "Hero_Female_SkinMask.png");

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CatalogPath);
            var so = new SerializedObject(catalog);
            so.FindProperty("_maleBody").objectReferenceValue = MeshOf(Folder + "Hero.fbx");
            so.FindProperty("_femaleBody").objectReferenceValue = MeshOf(Folder + "Hero_Female.fbx");
            so.FindProperty("_maleBodyModel").objectReferenceValue = Load<GameObject>(Folder + "Hero.fbx");
            so.FindProperty("_femaleBodyModel").objectReferenceValue = Load<GameObject>(Folder + "Hero_Female.fbx");
            so.FindProperty("_maleMaterial").objectReferenceValue = maleMaterial;
            so.FindProperty("_femaleMaterial").objectReferenceValue = femaleMaterial;
            so.FindProperty("_skinMask").objectReferenceValue = Load<Texture2D>(Textures + "Hero_SkinMask.png");
            so.FindProperty("_femaleSkinMask").objectReferenceValue = Load<Texture2D>(Textures + "Hero_Female_SkinMask.png");
            so.FindProperty("_referenceSkinColor").colorValue = maleSkin;
            so.FindProperty("_femaleReferenceSkinColor").colorValue = femaleSkin;
            so.FindProperty("_femaleAnimator").objectReferenceValue = BuildFemaleAnimator();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Hero bodies: male and female set up (skin {ColorUtility.ToHtmlStringRGB(maleSkin)} / {ColorUtility.ToHtmlStringRGB(femaleSkin)}).");
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private const string PlayerController = "Assets/NAV/Animations/Player/PlayerAnimatorController.controller";
        private const string FemaleController = "Assets/NAV/Animations/Player/PlayerAnimator_Female.overrideController";
        private const string FemaleClips = "Assets/Kevin Iglesias/Human Animations/Animations/Female";

        // The player's controller with every HumanM@ clip that has a HumanF@ twin in the pack (idle, walk, run,
        // sprint, fall - same lengths and loop settings) replaced by it. The re-baked .anim clips (attacks, stances,
        // crouch, swim, bow) stay: they were made for the combat layers and their timing.
        private static AnimatorOverrideController BuildFemaleAnimator()
        {
            var baseController = Load<RuntimeAnimatorController>(PlayerController);
            var female = new System.Collections.Generic.Dictionary<string, AnimationClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { FemaleClips }))
            {
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                {
                    if (asset is AnimationClip clip && !clip.name.StartsWith("__preview"))
                    {
                        female[clip.name] = clip;
                    }
                }
            }

            var controller = Load<AnimatorOverrideController>(FemaleController);
            if (controller == null)
            {
                controller = new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(controller, FemaleController);
            }

            controller.runtimeAnimatorController = baseController;
            var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            controller.GetOverrides(overrides);
            int swapped = 0;
            for (int i = 0; i < overrides.Count; i++)
            {
                AnimationClip original = overrides[i].Key;
                AnimationClip twin = null;
                if (original.name.StartsWith("HumanM@"))
                {
                    female.TryGetValue("HumanF@" + original.name.Substring(7), out twin);
                }

                overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(original, twin);
                swapped += twin != null ? 1 : 0;
            }

            controller.ApplyOverrides(overrides);
            EditorUtility.SetDirty(controller);
            Debug.Log($"Hero bodies: female controller - {swapped} clips swapped for the pack's female ones.");
            return controller;
        }

        private static Mesh MeshOf(string fbx)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (asset is Mesh mesh)
                {
                    return mesh;
                }
            }

            return null;
        }

        private static void Texture(string path, bool normal = false, bool linear = false)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (normal)
            {
                importer.textureType = TextureImporterType.NormalMap;
            }

            if (linear)
            {
                importer.sRGBTexture = false;
            }

            importer.SaveAndReimport();
        }

        private static Texture2D Pack(string metallicPath, string roughnessPath, string outPath)
        {
            var metallic = new Texture2D(2, 2);
            metallic.LoadImage(System.IO.File.ReadAllBytes(metallicPath));
            var roughness = new Texture2D(2, 2);
            roughness.LoadImage(System.IO.File.ReadAllBytes(roughnessPath));
            Color32[] m = metallic.GetPixels32();
            Color32[] r = roughness.GetPixels32();
            var packed = new Color32[m.Length];
            for (int i = 0; i < m.Length; i++)
            {
                packed[i] = new Color32(m[i].r, m[i].r, m[i].r, (byte)(255 - r[i].r));
            }

            var texture = new Texture2D(metallic.width, metallic.height, TextureFormat.RGBA32, false);
            texture.SetPixels32(packed);
            texture.Apply();
            System.IO.File.WriteAllBytes(outPath, texture.EncodeToPNG());
            Object.DestroyImmediate(metallic);
            Object.DestroyImmediate(roughness);
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(outPath);
            Texture(outPath, linear: true);
            return Load<Texture2D>(outPath);
        }

        // Skin = warm orange, saturated and light; returns the average skin colour (sRGB).
        private static Color SkinMask(string albedoPath, string maskPath)
        {
            var albedo = new Texture2D(2, 2);
            albedo.LoadImage(System.IO.File.ReadAllBytes(albedoPath));
            Color32[] pixels = albedo.GetPixels32();
            var mask = new Color32[pixels.Length];
            double r = 0, g = 0, b = 0, weight = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                float hue = h <= 0.08f || h >= 0.97f ? 1f : Mathf.Clamp01(1f - (h - 0.08f) / 0.02f);
                float m = hue * Mathf.Clamp01((s - 0.34f) / 0.08f) * Mathf.Clamp01((v - 0.42f) / 0.1f) * (c.r > c.g && c.g > c.b ? 1f : 0f);
                byte mb = (byte)(m * 255f);
                mask[i] = new Color32(mb, mb, mb, 255);
                r += c.r * m;
                g += c.g * m;
                b += c.b * m;
                weight += m;
            }

            var texture = new Texture2D(albedo.width, albedo.height, TextureFormat.RGBA32, false);
            texture.SetPixels32(mask);
            texture.Apply();
            System.IO.File.WriteAllBytes(maskPath, texture.EncodeToPNG());
            Object.DestroyImmediate(albedo);
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
            return weight > 0 ? new Color((float)(r / weight), (float)(g / weight), (float)(b / weight)) : new Color(0.55f, 0.39f, 0.29f);
        }
    }
}
