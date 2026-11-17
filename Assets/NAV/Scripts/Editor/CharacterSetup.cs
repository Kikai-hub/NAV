using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NAV.Presentation.Character;

namespace NAV.Editor
{
    /// <summary>
    /// Character creation set-up (2026-11-17), re-runnable:
    /// <list type="bullet">
    /// <item><b>NAV > Character > Bake Hero Skin Mask</b> - Hero_SkinMask.png next to the hero's
    /// textures: the hero's base map holds skin and clothes in one texture (skin and trousers almost
    /// the same brown), so the skin is told apart by where it is on the body - everything above
    /// the belt (torso, arms, hands, neck, head) is skin, the belt and everything below it
    /// (trousers, leg wraps, shoes) is clothing. Each texel takes the T-pose height of the surface
    /// it covers; the edge at the belt is feathered over a few centimetres. Also measures the map's
    /// average skin colour into the catalog. If the developer paints the PNG by hand afterwards,
    /// don't re-run this (it overwrites it).</item>
    /// <item><b>NAV > Character > Build Character Catalog</b> - Resources/CharacterAppearanceCatalog:
    /// the hero body, the mask, the tint shader, default skin tones and hair colours (lists that
    /// already have entries are kept).</item>
    /// <item><b>NAV > Character > Add Appearance To Heroes</b> - CharacterAppearanceView on
    /// WorldGenTest's Player/Hero (shows the picked character) and on NetworkPlayer's hero.</item>
    /// </list>
    /// </summary>
    public static class CharacterSetup
    {
        private const string HeroModelPath = "Assets/NAV/Art/Models/Characters/Hero/Hero.fbx";
        private const string HeroMaterialPath = "Assets/NAV/Art/Models/Characters/Hero/Hero_Body.mat";
        private const string SkinMaskPath = "Assets/NAV/Art/Models/Characters/Hero/Textures/Hero_SkinMask.png";
        private const string CatalogPath = "Assets/NAV/Resources/CharacterAppearanceCatalog.asset";
        private const string TintShaderPath = "Assets/NAV/Shaders/SkinTint.shader";
        private const string GameScenePath = "Assets/Scenes/WorldGenTest.unity";
        private const string NetworkPlayerPath = "Assets/NAV/Resources/NetworkPlayer.prefab";

        private const int MaskSize = 1024;

        // Skin starts this far above the hips bone (T-pose): the top of the belt is ~8-12 cm up.
        private const float SkinFromAboveHips = 0.085f;
        private const float SkinFullAboveHips = 0.125f;

        [MenuItem("NAV/Character/Bake Hero Skin Mask")]
        public static void BakeSkinMask()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HeroModelPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(HeroMaterialPath);
            if (model == null || material == null)
            {
                Debug.LogError($"{nameof(CharacterSetup)}: {HeroModelPath} or {HeroMaterialPath} is missing.");
                return;
            }

            GameObject instance = Object.Instantiate(model);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                Animator animator = instance.GetComponent<Animator>();
                Transform hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                if (renderer == null || hips == null)
                {
                    Debug.LogError($"{nameof(CharacterSetup)}: the hero model has no skinned renderer or humanoid hips.");
                    return;
                }

                var baked = new Mesh();
                renderer.BakeMesh(baked, true);
                Vector3[] vertices = baked.vertices;
                Vector2[] uvs = renderer.sharedMesh.uv;
                int[] triangles = renderer.sharedMesh.triangles;
                Object.DestroyImmediate(baked);
                var heights = new float[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    heights[i] = renderer.transform.TransformPoint(vertices[i]).y - hips.position.y;
                }

                float[] mask = Rasterize(uvs, triangles, heights);
                WriteMask(mask);
                Color reference = MeasureSkin(material.GetTexture("_BaseMap"), mask);

                CharacterAppearanceCatalog catalog = GetOrCreateCatalog();
                var so = new SerializedObject(catalog);
                so.FindProperty("_skinMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(SkinMaskPath);
                so.FindProperty("_referenceSkinColor").colorValue = reference;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                Debug.Log($"{nameof(CharacterSetup)}: baked {SkinMaskPath} ({MaskSize}px), reference skin colour {ColorUtility.ToHtmlStringRGB(reference)}.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Each texel: how much of it is skin, from the interpolated height above the hips;
        /// texels outside every UV island take their neighbours' value (so mip maps and filtering
        /// at island edges don't bleed clothing into skin or back).</summary>
        private static float[] Rasterize(Vector2[] uvs, int[] triangles, float[] heights)
        {
            var mask = new float[MaskSize * MaskSize];
            var written = new bool[MaskSize * MaskSize];
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int i0 = triangles[t], i1 = triangles[t + 1], i2 = triangles[t + 2];
                Vector2 a = uvs[i0] * MaskSize, b = uvs[i1] * MaskSize, c = uvs[i2] * MaskSize;
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 1e-8f)
                {
                    continue;
                }

                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))) - 1);
                int maxX = Mathf.Min(MaskSize - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))) + 1);
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))) - 1);
                int maxY = Mathf.Min(MaskSize - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))) + 1);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float w0 = ((b.x - p.x) * (c.y - p.y) - (c.x - p.x) * (b.y - p.y)) / area;
                        float w1 = ((c.x - p.x) * (a.y - p.y) - (a.x - p.x) * (c.y - p.y)) / area;
                        float w2 = 1f - w0 - w1;
                        // A little slack so texels on shared edges are always covered.
                        if (w0 < -0.02f || w1 < -0.02f || w2 < -0.02f)
                        {
                            continue;
                        }

                        float height = w0 * heights[i0] + w1 * heights[i1] + w2 * heights[i2];
                        int index = y * MaskSize + x;
                        mask[index] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SkinFromAboveHips, SkinFullAboveHips, height));
                        written[index] = true;
                    }
                }
            }

            // Grow the islands into the gutter.
            for (int pass = 0; pass < 24; pass++)
            {
                var next = (bool[])written.Clone();
                for (int y = 0; y < MaskSize; y++)
                {
                    for (int x = 0; x < MaskSize; x++)
                    {
                        int index = y * MaskSize + x;
                        if (written[index])
                        {
                            continue;
                        }

                        float sum = 0f;
                        int count = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx >= 0 && ny >= 0 && nx < MaskSize && ny < MaskSize && written[ny * MaskSize + nx])
                                {
                                    sum += mask[ny * MaskSize + nx];
                                    count++;
                                }
                            }
                        }

                        if (count > 0)
                        {
                            mask[index] = sum / count;
                            next[index] = true;
                        }
                    }
                }

                written = next;
            }

            return mask;
        }

        private static void WriteMask(float[] mask)
        {
            var texture = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[mask.Length];
            for (int i = 0; i < mask.Length; i++)
            {
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(mask[i]) * 255f);
                pixels[i] = new Color32(v, v, v, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(SkinMaskPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SkinMaskPath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(SkinMaskPath);
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        /// <summary>The base map's average colour where the mask is fully skin (averaged in linear,
        /// returned as an sRGB colour).</summary>
        private static Color MeasureSkin(Texture baseMap, float[] mask)
        {
            var rt = RenderTexture.GetTemporary(MaskSize, MaskSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(baseMap, rt);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var readable = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, false);
            readable.ReadPixels(new Rect(0, 0, MaskSize, MaskSize), 0, 0);
            readable.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            Color[] pixels = readable.GetPixels();
            Object.DestroyImmediate(readable);
            double r = 0, g = 0, b = 0;
            long count = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (mask[i] < 0.99f)
                {
                    continue;
                }

                Color linear = pixels[i].linear;
                r += linear.r;
                g += linear.g;
                b += linear.b;
                count++;
            }

            if (count == 0)
            {
                Debug.LogError($"{nameof(CharacterSetup)}: the skin mask has no full-skin texels - check the belt height constants.");
                return new Color(0.55f, 0.39f, 0.29f);
            }

            return new Color((float)(r / count), (float)(g / count), (float)(b / count)).gamma;
        }

        [MenuItem("NAV/Character/Build Character Catalog")]
        public static void BuildCatalog()
        {
            CharacterAppearanceCatalog catalog = GetOrCreateCatalog();
            var so = new SerializedObject(catalog);

            Mesh heroMesh = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(HeroModelPath))
            {
                if (asset is Mesh mesh)
                {
                    heroMesh = mesh;
                }
            }

            if (so.FindProperty("_maleBody").objectReferenceValue == null)
            {
                so.FindProperty("_maleBody").objectReferenceValue = heroMesh;
            }

            so.FindProperty("_skinTintShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>(TintShaderPath);
            if (so.FindProperty("_skinMask").objectReferenceValue == null)
            {
                so.FindProperty("_skinMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(SkinMaskPath);
            }

            bool freshTones = so.FindProperty("_skinTones").arraySize == 0;
            bool freshHair = so.FindProperty("_hairColors").arraySize == 0;

            // Light to dark; "Sun-tanned" is the hero texture's own skin (filled from the measured
            // reference colour below, so it shows the map unchanged).
            FillColors(so.FindProperty("_skinTones"), new (string, Color32)[]
            {
                ("Pale", new Color32(232, 196, 170, 255)),
                ("Fair", new Color32(212, 166, 134, 255)),
                ("Light", new Color32(186, 136, 104, 255)),
                ("Sun-tanned", new Color32(0, 0, 0, 0)),
                ("Bronze", new Color32(124, 84, 58, 255)),
                ("Brown", new Color32(96, 63, 42, 255)),
                ("Dark", new Color32(66, 44, 31, 255))
            }, catalog.ReferenceSkinColor);

            FillColors(so.FindProperty("_hairColors"), new (string, Color32)[]
            {
                ("Black", new Color32(26, 21, 18, 255)),
                ("Dark Brown", new Color32(56, 36, 23, 255)),
                ("Brown", new Color32(96, 63, 38, 255)),
                ("Chestnut", new Color32(128, 70, 36, 255)),
                ("Copper", new Color32(156, 70, 32, 255)),
                ("Wheat", new Color32(196, 160, 102, 255)),
                ("Ash Grey", new Color32(140, 134, 128, 255)),
                ("White", new Color32(222, 216, 204, 255))
            }, Color.white);
            if (freshTones)
            {
                so.FindProperty("_defaultSkinTone").intValue = 3;
            }

            if (freshHair)
            {
                so.FindProperty("_defaultHairColor").intValue = 1;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"{nameof(CharacterSetup)}: {CatalogPath} ready - body {(heroMesh != null ? heroMesh.name : "MISSING")}, {catalog.SkinTones.Count} skin tones, {catalog.HairColors.Count} hair colours, {catalog.HairStyles.Count} hair styles, {catalog.Beards.Count} beards.");
        }

        /// <summary>Fills an empty colour list (a colour with alpha 0 takes <paramref name="zeroAlphaColor"/>).</summary>
        private static void FillColors(SerializedProperty list, (string Name, Color32 Color)[] entries, Color zeroAlphaColor)
        {
            if (list.arraySize > 0)
            {
                return;
            }

            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Name").stringValue = entries[i].Name;
                element.FindPropertyRelative("Color").colorValue = entries[i].Color.a == 0 ? zeroAlphaColor : (Color)entries[i].Color;
            }
        }

        private static CharacterAppearanceCatalog GetOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterAppearanceCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            return catalog;
        }

        [MenuItem("NAV/Character/Add Appearance To Heroes")]
        public static void AddAppearanceToHeroes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var opened = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            GameObject hero = GameObject.Find("Player/Hero");
            if (hero == null)
            {
                Debug.LogError($"{nameof(CharacterSetup)}: no Player/Hero in {GameScenePath}.");
            }
            else
            {
                SetUpView(hero, true);
                EditorSceneManager.MarkSceneDirty(opened);
                EditorSceneManager.SaveScene(opened);
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(NetworkPlayerPath);
            try
            {
                var renderer = prefabRoot.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (renderer == null)
                {
                    Debug.LogError($"{nameof(CharacterSetup)}: {NetworkPlayerPath} has no hero renderer.");
                }
                else
                {
                    Animator animator = renderer.GetComponentInParent<Animator>(true);
                    SetUpView(animator != null ? animator.gameObject : renderer.transform.parent.gameObject, false);
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, NetworkPlayerPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            Debug.Log($"{nameof(CharacterSetup)}: CharacterAppearanceView on Player/Hero ({GameScenePath}) and on {NetworkPlayerPath}.");
        }

        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string MenuHeroControllerPath = "Assets/NAV/Animations/Menu/MenuHero.controller";
        private const string IdleClipPath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx";
        private const string CornerRootName = "MenuCharacterCorner";

        // The hero stands behind the campfire (1.6, 9.5), to its right as the camera sees it
        // (developer 2026-11-17: "за костром справа, а не перед ним"), turned to the camera; the
        // camera stands close (developer: "камера должна подходить поближе"), the fire burns at the
        // lower left of the frame in front of him, the panels are on the left. Heights are above ground.
        private static readonly Vector3 MenuHeroSpot = new(2.7f, 0f, 11.25f);
        private static readonly Vector3 CampfireCameraSpot = new(2.3f, 1.45f, 8.3f);
        private static readonly Vector3 CampfireCameraAim = new(2.2f, 1.1f, 11.3f);
        private const float MenuHeroTurn = -15f;

        /// <summary>NAV > Character > Build Menu Character Corner: the hero at the menu's campfire
        /// (MenuHero, idle, CharacterAppearanceView), the camera's campfire pose, and the character
        /// screen wired into the MainMenu scene. Kept apart from the diorama ("MenuCharacterCorner"
        /// root), so re-building the diorama doesn't remove it. Re-runnable.</summary>
        [MenuItem("NAV/Character/Build Menu Character Corner")]
        public static void BuildMenuCorner()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError($"{nameof(CharacterSetup)}: leave Play Mode first.");
                return;
            }

            if (EditorSceneManager.GetActiveScene().path != MenuScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                EditorSceneManager.OpenScene(MenuScenePath);
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HeroModelPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(HeroMaterialPath);
            Camera camera = Camera.main;
            var menu = Object.FindAnyObjectByType<NAV.UI.MainMenuUIController>();
            var drift = camera != null ? camera.GetComponent<NAV.Presentation.Camera.MenuCameraDrift>() : null;
            if (model == null || material == null || camera == null || menu == null || drift == null)
            {
                Debug.LogError($"{nameof(CharacterSetup)}: the MainMenu scene needs the Main Camera with MenuCameraDrift (NAV > UI > Build Main Menu Diorama) and MainMenuUI; the hero model/material must exist.");
                return;
            }

            GameObject old = GameObject.Find(CornerRootName);
            if (old != null)
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(CornerRootName).transform;
            Terrain terrain = Terrain.activeTerrain;
            float ground = terrain != null ? terrain.SampleHeight(MenuHeroSpot) + terrain.transform.position.y : 0f;
            float cameraGround = terrain != null ? terrain.SampleHeight(CampfireCameraSpot) + terrain.transform.position.y : 0f;

            var hero = (GameObject)PrefabUtility.InstantiatePrefab(model);
            hero.name = "MenuHero";
            hero.transform.SetParent(root, false);
            hero.transform.position = new Vector3(MenuHeroSpot.x, ground, MenuHeroSpot.z);
            Vector3 toCamera = CampfireCameraSpot - MenuHeroSpot;
            toCamera.y = 0f;
            // Turned a little towards the fire rather than square to the camera.
            hero.transform.rotation = Quaternion.LookRotation(toCamera) * Quaternion.Euler(0f, MenuHeroTurn, 0f);
            foreach (var renderer in hero.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderer.sharedMaterial = material;
                renderer.updateWhenOffscreen = true;
            }

            Animator animator = hero.GetComponent<Animator>();
            animator.runtimeAnimatorController = GetOrCreateMenuHeroController();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            CharacterAppearanceView view = SetUpView(hero, false);

            var pose = new GameObject("MenuCamera_Campfire").transform;
            pose.SetParent(root, false);
            pose.position = new Vector3(CampfireCameraSpot.x, cameraGround + CampfireCameraSpot.y, CampfireCameraSpot.z);
            pose.rotation = Quaternion.LookRotation(new Vector3(CampfireCameraAim.x, ground + CampfireCameraAim.y, CampfireCameraAim.z) - pose.position);

            var driftSo = new SerializedObject(drift);
            driftSo.FindProperty("_campfirePose").objectReferenceValue = pose;
            driftSo.ApplyModifiedPropertiesWithoutUndo();

            var characters = menu.GetComponent<NAV.UI.CharacterMenuController>();
            if (characters == null)
            {
                characters = menu.gameObject.AddComponent<NAV.UI.CharacterMenuController>();
            }

            var charactersSo = new SerializedObject(characters);
            charactersSo.FindProperty("_camera").objectReferenceValue = drift;
            charactersSo.FindProperty("_hero").objectReferenceValue = view;
            charactersSo.ApplyModifiedPropertiesWithoutUndo();

            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("_characters").objectReferenceValue = characters;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"{nameof(CharacterSetup)}: the hero stands at the menu campfire, the camera has its campfire pose, the character screen is wired ({MenuScenePath} saved).");
        }

        /// <summary>One state: the hero's idle (the same clip as the player's locomotion idle).</summary>
        private static RuntimeAnimatorController GetOrCreateMenuHeroController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(MenuHeroControllerPath);
            if (controller != null)
            {
                return controller;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(MenuHeroControllerPath));
            AnimationClip idle = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(IdleClipPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    idle = clip;
                }
            }

            controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(MenuHeroControllerPath);
            UnityEditor.Animations.AnimatorState state = controller.layers[0].stateMachine.AddState("Idle");
            state.motion = idle;
            controller.layers[0].stateMachine.defaultState = state;
            if (idle == null)
            {
                Debug.LogError($"{nameof(CharacterSetup)}: no idle clip in {IdleClipPath} - the menu hero will stand in T-pose.");
            }

            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>Adds/updates the view on a hero root (the GameObject with the humanoid Animator).</summary>
        public static CharacterAppearanceView SetUpView(GameObject hero, bool applyCurrentCharacter)
        {
            var view = hero.GetComponent<CharacterAppearanceView>();
            if (view == null)
            {
                view = hero.AddComponent<CharacterAppearanceView>();
            }

            var so = new SerializedObject(view);
            so.FindProperty("_body").objectReferenceValue = hero.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Animator animator = hero.GetComponent<Animator>();
            so.FindProperty("_head").objectReferenceValue = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            so.FindProperty("_applyCurrentCharacter").boolValue = applyCurrentCharacter;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
            return view;
        }
    }
}
