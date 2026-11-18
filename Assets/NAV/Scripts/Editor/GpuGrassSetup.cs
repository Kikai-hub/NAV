using System.Collections.Generic;
using NAV.World.Biomes;
using NAV.World.Generation;
using NAV.World.Generation.Grass;
using ProceduralGrass;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up GPU Grass (2026-11-18 pilot) - the developer's "Procedural Grass GPU"
    /// pack (Aletuno) on the plains and birch groves:
    ///   - NAV's own copies of what the pack keeps in its Demos folder (a decoration, its settings
    ///     and render settings, the grass material with its textures, the wind noise, two clump
    ///     shapes) go to Art/Grass and ScriptableObjects/World/GpuGrass, so the Demos folder can be
    ///     deleted and the look tuned without touching the pack;
    ///   - ScriptableObjects/World/GpuGrassProfile.asset lists the biomes and is assigned to
    ///     DefaultWorldGenerationSettings (clear that field to go back to the terrain grass).
    /// Style: the pack's preset named in <see cref="SourcePreset"/> (copied once; re-running keeps
    /// NAV's copies and only refreshes the profile).
    /// </summary>
    public static class GpuGrassSetup
    {
        private const string Pack = "Assets/ProceduralGrass";
        private const string DemoSOs = Pack + "/Demos/DemoAssets/GrassSOs/";
        public const string SourcePreset = DemoSOs + "RealisticGrassExamples/1_Meadow/MeadowGrass.asset";
        private const string ArtFolder = "Assets/NAV/Art/Grass";
        private const string DataFolder = "Assets/NAV/ScriptableObjects/World/GpuGrass";
        private const string ProfilePath = "Assets/NAV/ScriptableObjects/World/GpuGrassProfile.asset";
        private const string SettingsPath = "Assets/NAV/ScriptableObjects/World/DefaultWorldGenerationSettings.asset";
        private const string Biomes = "Assets/NAV/ScriptableObjects/Biomes/";
        private const string WindNoise = Pack + "/Demos/DemoAssets/Textures/noiseTexture.png";

        [MenuItem("NAV/Visual/Set Up GPU Grass")]
        public static void Run()
        {
            EnsureFolder(ArtFolder);
            EnsureFolder(DataFolder);

            var decoration = CopyDecoration(SourcePreset);
            if (decoration == null)
            {
                return;
            }

            var baseClump = CopyAsset<ClumpPorpertiesSO>(DemoSOs + "_CommonSOs/GrassBase.asset", DataFolder + "/NAV_GrassBase.asset", fresh =>
            {
                fresh.height = 0.45f;
                fresh.heightRandom = 0.25f;
            });
            var tallClump = CopyAsset<ClumpPorpertiesSO>(DemoSOs + "_CommonSOs/GrassHigh.asset", DataFolder + "/NAV_GrassTall.asset", fresh =>
            {
                fresh.height = 0.95f; // the pack's 2 m reeds are taller than the hero's waist
                fresh.heightRandom = 0.3f;
            });
            Texture2D wind = CopyAsset<Texture2D>(WindNoise, ArtFolder + "/GrassWindNoise.png", null);

            var profile = AssetDatabase.LoadAssetAtPath<GpuGrassProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<GpuGrassProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var so = new SerializedObject(profile);
            so.FindProperty("_decoration").objectReferenceValue = decoration;
            so.FindProperty("_baseClump").objectReferenceValue = baseClump;
            so.FindProperty("_tallClump").objectReferenceValue = tallClump;
            so.FindProperty("_windTexture").objectReferenceValue = wind;
            SerializedProperty biomes = so.FindProperty("_biomes");
            biomes.ClearArray();
            foreach (string name in new[] { "PlainsBiome", "BirchGroveBiome" })
            {
                var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(Biomes + name + ".asset");
                if (biome == null)
                {
                    Debug.LogError($"GpuGrassSetup: biome {name} not found.");
                    continue;
                }

                biomes.InsertArrayElementAtIndex(biomes.arraySize);
                biomes.GetArrayElementAtIndex(biomes.arraySize - 1).objectReferenceValue = biome;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);

            var settings = AssetDatabase.LoadAssetAtPath<WorldGenerationSettings>(SettingsPath);
            if (settings != null)
            {
                var settingsSo = new SerializedObject(settings);
                settingsSo.FindProperty("_gpuGrass").objectReferenceValue = profile;
                settingsSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError($"GpuGrassSetup: {SettingsPath} not found - assign the profile by hand.");
            }

            TuneMeadowGround();
            AssetDatabase.SaveAssets();
            Debug.Log($"GpuGrassSetup: GPU grass ({decoration.name}) on plains and birch groves - profile {ProfilePath}.");
        }

        // Ground under the meadow grass (2026-11-18, report V4): the UNS grass texture was a saturated
        // lime (~0.24/0.47/0.05) that shone between the blades and on the far plains. A grey lift
        // (min) and less green (max) give the concept's olive meadow. remap = tex * (max - min) + min.
        public static readonly Vector4 PlainsGroundMin = new(0.06f, 0.05f, 0.05f, 0f);
        public static readonly Vector4 PlainsGroundMax = new(0.72f, 0.62f, 0.75f, 1f);
        public static readonly Vector4 GroveGroundMin = new(0.07f, 0.06f, 0.04f, 0f);
        public static readonly Vector4 GroveGroundMax = new(0.80f, 0.68f, 0.62f, 1f);

        /// <summary>Mutes the plains and grove ground layers towards the concept's olive (see above).</summary>
        public static void TuneMeadowGround()
        {
            SetRemap("Assets/NAV/Art/Terrain/PlainsLayer.terrainlayer", PlainsGroundMin, PlainsGroundMax);
            SetRemap("Assets/NAV/Art/Terrain/GroveLayer.terrainlayer", GroveGroundMin, GroveGroundMax);
        }

        private static void SetRemap(string path, Vector4 min, Vector4 max)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                Debug.LogError($"GpuGrassSetup: {path} not found.");
                return;
            }

            layer.diffuseRemapMin = min;
            layer.diffuseRemapMax = max;
            EditorUtility.SetDirty(layer);
        }

        /// <summary>NAV's copy of a pack decoration: its settings, render settings and material
        /// (with textures) copied too; the compute shaders stay the pack's (outside Demos).</summary>
        private static TerrainDecorationSO CopyDecoration(string sourcePath)
        {
            var source = AssetDatabase.LoadAssetAtPath<TerrainDecorationSO>(sourcePath);
            if (source == null)
            {
                Debug.LogError($"GpuGrassSetup: {sourcePath} not found - is the Procedural Grass pack imported with its Demos folder?");
                return null;
            }

            string target = DataFolder + "/NAV_GpuGrass.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainDecorationSO>(target);
            if (existing != null)
            {
                UseNavShader(existing.proceduralMaterial);
                return existing;
            }

            var sourceSettings = (ProceduralGrassSettingsSO)source.proceduralSettings;
            var settings = CopyAsset<ProceduralGrassSettingsSO>(AssetDatabase.GetAssetPath(sourceSettings), DataFolder + "/NAV_GpuGrassSettings.asset", null);
            var render = CopyAsset<RenderSettingsSO>(AssetDatabase.GetAssetPath(sourceSettings.renderSettings), DataFolder + "/NAV_GpuGrassRender.asset", null);
            settings.renderSettings = render;
            EditorUtility.SetDirty(settings);

            Material material = CopyAsset<Material>(AssetDatabase.GetAssetPath(source.proceduralMaterial), ArtFolder + "/NAV_GpuGrass.mat", null);
            CopyDemoTextures(material);
            UseNavShader(material);

            AssetDatabase.CopyAsset(sourcePath, target);
            var copy = AssetDatabase.LoadAssetAtPath<TerrainDecorationSO>(target);
            copy.proceduralMaterial = material;
            copy.proceduralSettings = settings;
            EditorUtility.SetDirty(copy);
            return copy;
        }

        /// <summary>NAV's copy of the pack's grass shader (Shaders/NAVGpuGrass.shader): scene fog,
        /// specular fading with distance, blades sinking in towards the draw distance (2026-11-18).</summary>
        private static void UseNavShader(Material material)
        {
            Shader shader = Shader.Find("NAV/GpuGrass");
            if (material == null || shader == null)
            {
                Debug.LogError("GpuGrassSetup: shader NAV/GpuGrass not found - the grass keeps the pack's shader (no fog).");
                return;
            }

            if (material.shader != shader)
            {
                material.shader = shader; // same property names - the values carry over
                EditorUtility.SetDirty(material);
            }
        }

        private static void CopyDemoTextures(Material material)
        {
            Shader shader = material.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Texture)
                {
                    continue;
                }

                string name = shader.GetPropertyName(i);
                Texture texture = material.GetTexture(name);
                string path = texture != null ? AssetDatabase.GetAssetPath(texture) : null;
                if (string.IsNullOrEmpty(path) || !path.Contains("/Demos/"))
                {
                    continue;
                }

                var copy = CopyAsset<Texture>(path, ArtFolder + "/" + System.IO.Path.GetFileName(path), null);
                material.SetTexture(name, copy);
            }

            EditorUtility.SetDirty(material);
        }

        /// <summary>Copies an asset once (keeps an existing copy) and returns the copy.</summary>
        private static T CopyAsset<T>(string from, string to, System.Action<T> onFirstCopy) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(to);
            if (existing != null)
            {
                return existing;
            }

            if (!AssetDatabase.CopyAsset(from, to))
            {
                Debug.LogError($"GpuGrassSetup: could not copy {from} to {to}.");
                return null;
            }

            var copy = AssetDatabase.LoadAssetAtPath<T>(to);
            if (onFirstCopy != null)
            {
                onFirstCopy(copy);
                EditorUtility.SetDirty(copy);
            }

            return copy;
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
