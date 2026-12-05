using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The Leshy's two bodies from the developer's own models (2026-12-05, Tripo exports prepared in Blender:
    /// bones renamed to mixamorig:*, 4.6 m tall, T-pose): Leshy_Angry.fbx (the big angry form) and
    /// Leshy_Passive.fbx (the small peaceful one - same height, LeshyForm scales it down).
    /// "Build Leshy From Tripo Models": importer settings (Generic, metres, no clips), the angry form's PBR maps
    /// (metallic + roughness packed into one URP map), Leshy_Body.mat / Leshy_Small.mat, and the two model
    /// prefabs - Leshy_Model.prefab (replacing the old Mixamo-skinned one, same asset) and Leshy_SmallModel.prefab.
    /// Then it runs Build Leshy Animations (the clips are baked against the new bind pose) and Build Leshy Boss
    /// (Model, ModelSmall, foot IK, ragdoll). The old LeshyModelSetup path (Leshy.fbx + skinned source) is no
    /// longer used.
    /// </summary>
    internal static class LeshyTripoSetup
    {
        private const string Folder = LeshyModelSetup.Folder;
        private const string AngryFbx = Folder + "Leshy_Angry.fbx";
        private const string PassiveFbx = Folder + "Leshy_Passive.fbx";
        private const string Textures = Folder + "Textures/";
        private const string BodyMaterial = Folder + "Leshy_Body.mat";
        private const string SmallMaterial = Folder + "Leshy_Small.mat";

        [MenuItem("NAV/Characters/Build Leshy From Tripo Models")]
        private static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Leshy (Tripo): stop Play Mode first.");
                return;
            }

            ConfigureModel(AngryFbx);
            ConfigureModel(PassiveFbx);
            ConfigureTexture(Textures + "LeshyAngry_Normal.png", normal: true);
            ConfigureTexture(Textures + "LeshyAngry_Metallic.png", linear: true);
            ConfigureTexture(Textures + "LeshyAngry_Roughness.png", linear: true);
            Texture2D packed = PackMetallicSmoothness(Textures + "LeshyAngry_Metallic.png", Textures + "LeshyAngry_Roughness.png",
                Textures + "LeshyAngry_MetallicSmoothness.png");

            Material body = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterial) ?? CreateMaterial(BodyMaterial);
            body.SetTexture("_BaseMap", Load<Texture2D>(Textures + "LeshyAngry_Albedo.png"));
            body.SetTexture("_BumpMap", Load<Texture2D>(Textures + "LeshyAngry_Normal.png"));
            body.SetTexture("_MetallicGlossMap", packed);
            body.SetFloat("_Metallic", 1f);
            body.SetFloat("_Smoothness", 1f);
            body.EnableKeyword("_NORMALMAP");
            body.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(body);

            Material small = AssetDatabase.LoadAssetAtPath<Material>(SmallMaterial) ?? CreateMaterial(SmallMaterial);
            small.SetTexture("_BaseMap", Load<Texture2D>(Textures + "LeshyPassive_Albedo.png"));
            small.SetFloat("_Metallic", 0f);
            small.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(small);
            AssetDatabase.SaveAssets();

            BuildModelPrefab(AngryFbx, body, LeshyModelSetup.ModelPrefabPath);
            BuildModelPrefab(PassiveFbx, small, LeshyModelSetup.SmallModelPrefabPath);
            AssetDatabase.SaveAssets();

            LeshyAnimationSetup.Build();
            EditorApplication.ExecuteMenuItem("NAV/Bosses/Build Leshy Boss");
            Debug.Log("Leshy (Tripo): both bodies built, clips re-baked, boss prefab rebuilt.");
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static void ConfigureModel(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }

        private static void ConfigureTexture(string path, bool normal = false, bool linear = false)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                return;
            }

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

        // URP Lit: metallic in R, smoothness (1 - roughness) in A.
        private static Texture2D PackMetallicSmoothness(string metallicPath, string roughnessPath, string outPath)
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
            ConfigureTexture(outPath, linear: true);
            return Load<Texture2D>(outPath);
        }

        private static Material CreateMaterial(string path)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildModelPrefab(string fbxPath, Material material, string prefabPath)
        {
            var source = Load<GameObject>(fbxPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    renderer.sharedMaterial = material;
                    renderer.updateWhenOffscreen = false;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }

                var animator = instance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = instance.AddComponent<Animator>();
                }

                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                // A plain prefab (unpacked), so the old Leshy_Model asset keeps its GUID and the boss prefab its link.
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
