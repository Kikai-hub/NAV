using NAV.Presentation.Lighting;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up Campfire Fire (2026-11-18): the campfire's flame was an opaque mesh
    /// "drop" (Flame + FlameCore spheres). This replaces it with the developer's particle fire pack
    /// (VFXPACK_FIRE_WALLCOEUR, Cartoon VFX by Wallcoeur):
    ///   - the pack's materials use the built-in Mobile/Particles shaders, which URP can't draw, so
    ///     NAV keeps its own URP Particles/Unlit copies in Art/VFX/Fire (the pack stays untouched -
    ///     re-importing it can't undo this);
    ///   - Prefabs/VFX/CampfireFire.prefab = the pack's VFX_Fire (flame + glowing curls) and
    ///     VFX_Smoke (a soft column that leans with WorldWind via SmokeWindDrift);
    ///   - Campfire.prefab loses Flame/FlameCore and gets CampfireFire under Visual; its FireLight,
    ///     crackle (AmbientEmitter) and spit are unchanged;
    ///   - the main menu's campfire (MainMenu must be the open scene) gets the same, since the
    ///     diorama holds an unpacked copy. Building the diorama again picks the fire up by itself.
    /// Safe to re-run: materials and the fire prefab are rebuilt in place (same GUIDs).
    /// </summary>
    public static class FireVfxSetup
    {
        private const string PackFolder = "Assets/VFXPACK_FIRE_WALLCOEUR";
        private const string MaterialFolder = "Assets/NAV/Art/VFX/Fire";
        private const string PrefabFolder = "Assets/NAV/Prefabs/VFX";
        public const string FirePrefabPath = PrefabFolder + "/CampfireFire.prefab";
        private const string CampfirePrefabPath = "Assets/NAV/Prefabs/Build/Campfire.prefab";
        private const string FireChildName = "CampfireFire";

        // Size of the pack's fire on the campfire (its flame is ~0.5 m at scale 1; the ring of
        // stones is 1 m across).
        private const float FlameScale = 1.25f;

        [MenuItem("NAV/Visual/Set Up Campfire Fire")]
        public static void Run()
        {
            Material flame = BuildMaterial("NAV_FireFlame", "a_VFX_flame", additive: true);
            Material glow = BuildMaterial("NAV_FireGlow", "A_Smoke", additive: true);
            // Lit: unlit smoke glowed pale in the dark (2026-11-18); lit, it's dark at night and
            // catches the fire's light and the morning sun (it's also the morning ground mist).
            Material smoke = BuildMaterial("NAV_FireSmoke", "A_Smoke_2", additive: false, lit: true);
            if (flame == null || glow == null || smoke == null)
            {
                return;
            }

            GameObject firePrefab = BuildFirePrefab(flame, glow, smoke);
            if (firePrefab == null)
            {
                return;
            }

            PatchCampfirePrefab(firePrefab);
            PatchMenuCampfire(firePrefab);
            GameObject flameOnly = BuildVariant(firePrefab, FlameOnlyPath, keep: "Flame");
            GameObject smokeOnly = BuildVariant(firePrefab, SmokeOnlyPath, keep: "Smoke");
            if (flameOnly != null && smokeOnly != null)
            {
                PatchStations(flameOnly, smokeOnly);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("FireVfxSetup: fire set up (campfire, menu campfire if MainMenu is open, forge, bloomery, charcoal kiln).");
        }

        // ---- The smelting stations (2026-11-18, report V1) ----

        public const string FlameOnlyPath = PrefabFolder + "/StationFlame.prefab";
        public const string SmokeOnlyPath = PrefabFolder + "/StationSmoke.prefab";

        /// <summary>A copy of the campfire fire with only one of its two parts.</summary>
        private static GameObject BuildVariant(GameObject firePrefab, string path, string keep)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab);
            try
            {
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = System.IO.Path.GetFileNameWithoutExtension(path);
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child.name != keep)
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                    else
                    {
                        child.localPosition = Vector3.zero;
                    }
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success)
                {
                    Debug.LogError($"FireVfxSetup: could not save {path}.");
                    return null;
                }

                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Forge: a low flame on the coals and smoke from the chimney (always lit, like its
        /// coal light). Bloomery (its "Working" state): the flame in the mouth instead of the old mesh
        /// drops, smoke from the shaft. Charcoal kiln ("Working"): thick smoke over the mound - it
        /// smoulders, its embers at the vent stay.</summary>
        private static void PatchStations(GameObject flame, GameObject smoke)
        {
            PatchStation("Assets/NAV/Prefabs/Build/Forge.prefab", null, new[] { "Flame", "FlameCore" },
                (flame, "ForgeFire", new Vector3(0f, 0.93f, 0.05f), 0.45f),
                (smoke, "ChimneySmoke", new Vector3(0f, 3.1f, -0.35f), 0.8f));
            PatchStation("Assets/NAV/Prefabs/Build/Bloomery.prefab", "Working", new[] { "Flame", "FlameCore" },
                (flame, "MouthFire", new Vector3(0f, 0.42f, 0.52f), 0.5f),
                (smoke, "ShaftSmoke", new Vector3(0f, 2.1f, 0f), 0.9f));
            PatchStation("Assets/NAV/Prefabs/Build/CharcoalKiln.prefab", "Working", new string[0],
                (smoke, "KilnSmoke", new Vector3(0f, 0.8f, 0f), 1.15f));
        }

        private static void PatchStation(string path, string holderName, string[] removeNames,
            params (GameObject prefab, string name, Vector3 position, float scale)[] parts)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform holder = holderName == null ? root.transform : root.transform.Find(holderName);
                if (holder == null)
                {
                    Debug.LogError($"FireVfxSetup: {path} has no '{holderName}' child - skipped.");
                    return;
                }

                foreach (string oldName in removeNames)
                {
                    Transform old = holder.Find(oldName);
                    if (old != null)
                    {
                        Object.DestroyImmediate(old.gameObject);
                    }
                }

                foreach ((GameObject prefab, string name, Vector3 position, float scale) in parts)
                {
                    Transform previous = holder.Find(name);
                    if (previous != null)
                    {
                        Object.DestroyImmediate(previous.gameObject);
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
                    instance.name = name;
                    instance.transform.localPosition = position;
                    instance.transform.localRotation = Quaternion.identity;
                    instance.transform.localScale = Vector3.one * scale;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---- Materials ----

        private static Material BuildMaterial(string name, string textureName, bool additive, bool lit = false)
        {
            Texture2D texture = FindTexture(textureName);
            if (texture == null)
            {
                Debug.LogError($"FireVfxSetup: texture '{textureName}' not found in {PackFolder}.");
                return null;
            }

            string shaderName = lit ? "Universal Render Pipeline/Particles/Lit" : "Universal Render Pipeline/Particles/Unlit";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"FireVfxSetup: shader '{shaderName}' not found.");
                return null;
            }

            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f); // transparent
            material.SetFloat("_Blend", additive ? 2f : 0f); // additive : alpha
            material.SetFloat("_ColorMode", 0f); // multiply by the particle colour, like the pack's shaders
            material.SetFloat("_Cull", 0f);
            // Soft edges where the flame and smoke meet the logs and the ground.
            material.SetFloat("_SoftParticlesEnabled", 1f);
            material.SetFloat("_SoftParticlesNearFadeDistance", 0f);
            material.SetFloat("_SoftParticlesFarFadeDistance", 0.35f);
            if (lit && material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0f);
            }

            BaseShaderGUI.SetMaterialKeywords(material, null, ParticleGUI.SetMaterialKeywords);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D FindTexture(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Texture2D", new[] { PackFolder }))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                if (texture != null && texture.name == name)
                {
                    return texture;
                }
            }

            return null;
        }

        // ---- The fire prefab ----

        private static GameObject BuildFirePrefab(Material flame, Material glow, Material smoke)
        {
            var packFire = AssetDatabase.LoadAssetAtPath<GameObject>($"{PackFolder}/Prefab/VFX_Fire.prefab");
            var packSmoke = AssetDatabase.LoadAssetAtPath<GameObject>($"{PackFolder}/Prefab/VFX_Smoke.prefab");
            if (packFire == null || packSmoke == null)
            {
                Debug.LogError($"FireVfxSetup: VFX_Fire / VFX_Smoke not found in {PackFolder}/Prefab.");
                return null;
            }

            var root = new GameObject(FireChildName);
            try
            {
                GameObject fire = InstantiateUnpacked(packFire, root.transform, "Flame");
                fire.transform.localScale = Vector3.one * FlameScale;
                foreach (ParticleSystemRenderer renderer in fire.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    string packMaterial = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : string.Empty;
                    renderer.sharedMaterial = packMaterial.Contains("Flame") ? flame : glow;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                foreach (ParticleSystem system in fire.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = system.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }

                GameObject column = InstantiateUnpacked(packSmoke, root.transform, "Smoke");
                column.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                ParticleSystem smokeSystem = column.GetComponent<ParticleSystem>();
                ParticleSystem.MainModule smokeMain = smokeSystem.main;
                smokeMain.scalingMode = ParticleSystemScalingMode.Hierarchy;
                smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
                smokeMain.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
                smokeMain.startColor = new Color(0.55f, 0.53f, 0.5f, 0.32f);
                smokeMain.maxParticles = 40;
                ParticleSystem.EmissionModule smokeEmission = smokeSystem.emission;
                smokeEmission.rateOverTime = 6f;
                var smokeRenderer = column.GetComponent<ParticleSystemRenderer>();
                smokeRenderer.sharedMaterial = smoke;
                smokeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smokeRenderer.receiveShadows = false;
                smokeRenderer.sortingFudge = 10f; // behind the flame when they overlap
                column.AddComponent<SmokeWindDrift>();

                EnsureFolder(PrefabFolder);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, FirePrefabPath, out bool success);
                if (!success)
                {
                    Debug.LogError($"FireVfxSetup: could not save {FirePrefabPath}.");
                    return null;
                }

                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject InstantiateUnpacked(GameObject prefab, Transform parent, string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = name;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            return instance;
        }

        // ---- Placing it ----

        private static void PatchCampfirePrefab(GameObject firePrefab)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(CampfirePrefabPath);
            try
            {
                if (ReplaceFlame(contents.transform, firePrefab))
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, CampfirePrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void PatchMenuCampfire(GameObject firePrefab)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "MainMenu")
            {
                Debug.Log("FireVfxSetup: MainMenu isn't the open scene - its campfire was left as is (open it and run again).");
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    // The diorama strips the gameplay components off its copy - find it by name and shape.
                    if (t.name == "Campfire" && t.Find("Visual") != null)
                    {
                        if (ReplaceFlame(t, firePrefab))
                        {
                            EditorSceneManager.MarkSceneDirty(scene);
                            EditorSceneManager.SaveScene(scene);
                        }

                        return;
                    }
                }
            }

            Debug.LogWarning("FireVfxSetup: no Campfire found in MainMenu.");
        }

        /// <summary>Removes the old mesh flame and puts the fire prefab under Visual (replacing an
        /// earlier copy). Returns true when something changed.</summary>
        private static bool ReplaceFlame(Transform campfire, GameObject firePrefab)
        {
            Transform visual = campfire.Find("Visual");
            if (visual == null)
            {
                Debug.LogError($"FireVfxSetup: '{campfire.name}' has no Visual child.", campfire);
                return false;
            }

            foreach (string oldName in new[] { "Flame", "FlameCore", FireChildName })
            {
                Transform old = visual.Find(oldName);
                while (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                    old = visual.Find(oldName);
                }
            }

            var fire = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab, visual);
            fire.name = FireChildName;
            fire.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            fire.transform.localRotation = Quaternion.identity;
            fire.transform.localScale = Vector3.one;
            return true;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
