using NAV.World.Generation;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The scanned ground textures (2026-12-15, the developer's Megascans set from "текстуры"):
    ///   NAV > Visual > Apply Ground Textures - import settings of Art/Terrain/Ground/* (albedo and
    ///   normal 2048 with streaming mips, mask 1024 linear), each biome's terrain layer gets its
    ///   albedo + normal + mask (R metallic 0, G AO, B height, A smoothness) and a tile size near
    ///   the scan's real size, and the scene's terrain template gets NAV_TerrainLit - URP Terrain
    ///   Lit with height-based blending, so biome borders follow pebbles, moss and roots instead of
    ///   a smeared straight line. The textures were baked from the 4K scans by a one-off script
    ///   (4K -> 2K box filter; mask packed from AO / Displacement / Roughness). Safe to re-run.
    /// </summary>
    internal static class GroundTexturesSetup
    {
        private const string GroundFolder = "Assets/NAV/Art/Terrain/Ground/";
        private const string LayerFolder = "Assets/NAV/Art/Terrain/";
        private const string MaterialPath = LayerFolder + "NAV_TerrainLit.mat";

        // Layer, ground set, tile size (m), albedo tint.
        private static readonly (string layer, string set, float tile, Color tint)[] Layers =
        {
            ("PlainsLayer", "Plains", 3f, Color.white),
            ("GroveLayer", "Grove", 2f, Color.white),
            ("ForestLayer", "Forest", 3.5f, Color.white),
            ("DenseForestLayer", "DenseForest", 3f, Color.white),
            ("BlackForestLayer", "BlackForest", 3f, new Color(1.25f, 1.25f, 1.25f)),
            ("SwampLayer", "Swamp", 2.5f, Color.white),
            ("MountainsLayer", "Mountains", 3f, Color.white),
            ("CliffLayer", "Cliff", 7f, Color.white),
            ("DesertLayer", "Desert", 3f, Color.white),
            ("OceanLayer", "Ocean", 3f, Color.white),
            ("SeaIslandsLayer", "SeaIslands", 2f, Color.white),
            ("PermafrostLayer", "Permafrost", 3f, Color.white),
            ("SnowPeaksLayer", "SnowPeaks", 4f, Color.white),
        };

        // 2026-12-15, developer: "соединить вариации на биомах, чтоб земля не выглядела так однородно".
        // Biome, its main layer, variant sets (folder under Ground/Variants), their tile size (m).
        private const string VariantFolder = GroundFolder + "Variants/";
        private const string VariantLayerFolder = LayerFolder + "Variants/";
        private static readonly (string biome, string mainLayer, string[] sets, float tile)[] Variants =
        {
            ("PlainsBiome", "PlainsLayer", new[] { "PlainsB", "PlainsC" }, 2.5f),
            ("BirchGroveBiome", "GroveLayer", new[] { "GroveB", "GroveC" }, 3f),
            ("ForestBiome", "ForestLayer", new[] { "ForestB", "ForestC" }, 3f),
            ("DenseForestBiome", "DenseForestLayer", new[] { "DenseForestB", "DenseForestC" }, 3.5f),
            ("BlackForestBiome", "BlackForestLayer", new[] { "BlackForestB", "BlackForestC" }, 3f),
            ("SwampBiome", "SwampLayer", new[] { "SwampB" }, 2.5f),
            ("MountainsBiome", "MountainsLayer", new[] { "MountainsB", "MountainsC" }, 3f),
            ("DesertBiome", "DesertLayer", new[] { "DesertB" }, 2.5f),
            ("SeaIslandsBiome", "SeaIslandsLayer", new[] { "SeaIslandsB" }, 3f),
            ("PermafrostBiome", "PermafrostLayer", new[] { "PermafrostB" }, 3f),
            ("SnowPeaksBiome", "SnowPeaksLayer", new[] { "SnowPeaksB" }, 4f),
        };
        // How far a variant's brightness is pulled towards its biome's main ground (0 = as scanned, 1 =
        // the same) - patches should read as the same place, not as stains.
        private const float BrightnessMatch = 0.35f;

        [MenuItem("NAV/Visual/Apply Ground Textures")]
        private static void Apply()
        {
            ApplyMain();
            ApplyVariants();
            ApplySnow();
        }

        // The lying snow's surface (SnowCover -> SnowDetail.hlsl): the SnowPeaks (fresh) and SnowPeaksB
        // (wind-swept) scans, on the open scene's SnowCover.
        private static void ApplySnow()
        {
            var snow = Object.FindAnyObjectByType<NAV.World.Weather.SnowCover>(FindObjectsInactive.Include);
            if (snow == null)
            {
                Debug.LogWarning("GroundTexturesSetup: no SnowCover in the open scene - open WorldGenTest to give the snow its texture.");
                return;
            }

            string a = GroundFolder + "SnowPeaks/SnowPeaks";
            string b = VariantFolder + "SnowPeaksB/SnowPeaksB";
            var albedoA = AssetDatabase.LoadAssetAtPath<Texture2D>(a + "_Albedo.jpg");
            var albedoB = AssetDatabase.LoadAssetAtPath<Texture2D>(b + "_Albedo.jpg");
            Color mean = (MeanColour(albedoA) + MeanColour(albedoB)) * 0.5f;
            var so = new SerializedObject(snow);
            so.FindProperty("_albedoA").objectReferenceValue = albedoA;
            so.FindProperty("_normalA").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(a + "_Normal.jpg");
            so.FindProperty("_maskA").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(a + "_Mask.png");
            so.FindProperty("_albedoB").objectReferenceValue = albedoB;
            so.FindProperty("_normalB").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(b + "_Normal.jpg");
            so.FindProperty("_maskB").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(b + "_Mask.png");
            so.FindProperty("_albedoMean").colorValue = new Color(mean.r, mean.g, mean.b, 1f);
            so.ApplyModifiedProperties();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(snow.gameObject.scene);
            Debug.Log($"GroundTexturesSetup: snow surface on '{snow.name}' (mean {mean}).", snow);
        }

        private static Color MeanColour(Texture texture)
        {
            if (texture == null)
            {
                return new Color(0.68f, 0.69f, 0.71f, 1f);
            }

            var target = RenderTexture.GetTemporary(32, 32, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            Graphics.Blit(texture, target);
            var read = new Texture2D(32, 32, TextureFormat.RGBAHalf, false, true);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, 32, 32), 0, 0, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Color sum = Color.black;
            foreach (Color c in read.GetPixels())
            {
                sum += c;
            }

            Object.DestroyImmediate(read);
            return sum / (32 * 32);
        }

        private static void ApplyVariants()
        {
            if (!AssetDatabase.IsValidFolder(VariantLayerFolder.TrimEnd('/')))
            {
                AssetDatabase.CreateFolder(LayerFolder.TrimEnd('/'), "Variants");
            }

            var footsteps = AssetDatabase.LoadAssetAtPath<NAV.Presentation.Audio.FootstepProfile>("Assets/NAV/ScriptableObjects/Audio/FootstepProfile.asset");
            SerializedObject footstepsObject = footsteps != null ? new SerializedObject(footsteps) : null;
            int made = 0;
            foreach (var entry in Variants)
            {
                var biome = AssetDatabase.LoadAssetAtPath<NAV.World.Biomes.BiomeDefinition>("Assets/NAV/ScriptableObjects/Biomes/" + entry.biome + ".asset");
                var main = AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerFolder + entry.mainLayer + ".terrainlayer");
                if (biome == null || main == null)
                {
                    Debug.LogError($"GroundTexturesSetup: missing {entry.biome} or {entry.mainLayer}.");
                    continue;
                }

                float mainLuminance = Luminance(main.diffuseTexture) * ((Vector3)(Vector4)main.diffuseRemapMax).magnitude / Mathf.Sqrt(3f);
                var variants = new System.Collections.Generic.List<TerrainLayer>();
                foreach (string set in entry.sets)
                {
                    string folder = VariantFolder + set + "/";
                    Texture2D albedo = Import(folder + set + "_Albedo.jpg", TextureImporterType.Default, true, 2048);
                    Texture2D normal = Import(folder + set + "_Normal.jpg", TextureImporterType.NormalMap, false, 2048);
                    Texture2D mask = Import(folder + set + "_Mask.png", TextureImporterType.Default, false, 1024);
                    if (albedo == null || normal == null || mask == null)
                    {
                        Debug.LogError($"GroundTexturesSetup: missing textures of variant {set}.");
                        continue;
                    }

                    string path = VariantLayerFolder + set + "Layer.terrainlayer";
                    var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                    if (layer == null)
                    {
                        layer = new TerrainLayer();
                        AssetDatabase.CreateAsset(layer, path);
                    }

                    float own = Luminance(albedo);
                    float tint = own > 0.0001f ? Mathf.Clamp(Mathf.Lerp(1f, mainLuminance / own, BrightnessMatch), 0.4f, 1.6f) : 1f;
                    layer.diffuseTexture = albedo;
                    layer.normalMapTexture = normal;
                    layer.maskMapTexture = mask;
                    layer.normalScale = 1f;
                    layer.tileSize = new Vector2(entry.tile, entry.tile);
                    layer.tileOffset = Vector2.zero;
                    layer.diffuseRemapMin = Vector4.zero;
                    layer.diffuseRemapMax = new Vector4(tint, tint, tint, 1f);
                    layer.maskMapRemapMin = Vector4.zero;
                    layer.maskMapRemapMax = Vector4.one;
                    layer.metallic = 0f;
                    layer.smoothness = 0f;
                    EditorUtility.SetDirty(layer);
                    variants.Add(layer);
                    made++;
                    if (footstepsObject != null)
                    {
                        CopyFootsteps(footstepsObject, main, layer);
                    }
                }

                var biomeObject = new SerializedObject(biome);
                SerializedProperty list = biomeObject.FindProperty("_groundVariants");
                list.arraySize = variants.Count;
                for (int i = 0; i < variants.Count; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = variants[i];
                }

                biomeObject.ApplyModifiedPropertiesWithoutUndo();
            }

            footstepsObject?.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"GroundTexturesSetup: {made} ground variants on {Variants.Length} biomes.");
        }

        /// <summary>Gives a ground added by another setup (UndergrowthSetup's moss) the steps of a main one.</summary>
        internal static void AddFootsteps(TerrainLayer main, TerrainLayer variant)
        {
            var footsteps = AssetDatabase.LoadAssetAtPath<NAV.Presentation.Audio.FootstepProfile>("Assets/NAV/ScriptableObjects/Audio/FootstepProfile.asset");
            if (footsteps != null)
            {
                var profile = new SerializedObject(footsteps);
                CopyFootsteps(profile, main, variant);
                profile.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // The variant sounds like its biome's main ground.
        private static void CopyFootsteps(SerializedObject profile, TerrainLayer main, TerrainLayer variant)
        {
            SerializedProperty surfaces = profile.FindProperty("_terrain");
            SerializedProperty source = null;
            for (int i = 0; i < surfaces.arraySize; i++)
            {
                SerializedProperty surface = surfaces.GetArrayElementAtIndex(i);
                Object layer = surface.FindPropertyRelative("Layer").objectReferenceValue;
                if (layer == variant)
                {
                    return;
                }

                if (layer == main)
                {
                    source = surface;
                }
            }

            if (source == null)
            {
                return; // the main ground uses the default steps - so does the variant
            }

            int index = surfaces.arraySize;
            surfaces.InsertArrayElementAtIndex(index);
            SerializedProperty copy = surfaces.GetArrayElementAtIndex(index);
            copy.FindPropertyRelative("Layer").objectReferenceValue = variant;
            SerializedProperty clips = copy.FindPropertyRelative("Clips");
            SerializedProperty from = source.FindPropertyRelative("Clips");
            clips.arraySize = from.arraySize;
            for (int i = 0; i < from.arraySize; i++)
            {
                clips.GetArrayElementAtIndex(i).objectReferenceValue = from.GetArrayElementAtIndex(i).objectReferenceValue;
            }
        }

        // Mean luminance of a texture (linear), from a small GPU-filtered copy.
        private static float Luminance(Texture texture)
        {
            if (texture == null)
            {
                return 0f;
            }

            var target = RenderTexture.GetTemporary(32, 32, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            Graphics.Blit(texture, target);
            var read = new Texture2D(32, 32, TextureFormat.RGBAHalf, false, true);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, 32, 32), 0, 0, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            float sum = 0f;
            foreach (Color c in read.GetPixels())
            {
                sum += c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            }

            Object.DestroyImmediate(read);
            return sum / (32 * 32);
        }

        private static void ApplyMain()
        {
            int done = 0;
            foreach (var entry in Layers)
            {
                string folder = GroundFolder + entry.set + "/";
                Texture2D albedo = Import(folder + entry.set + "_Albedo.jpg", TextureImporterType.Default, true, 2048);
                Texture2D normal = Import(folder + entry.set + "_Normal.jpg", TextureImporterType.NormalMap, false, 2048);
                Texture2D mask = Import(folder + entry.set + "_Mask.png", TextureImporterType.Default, false, 1024);
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(LayerFolder + entry.layer + ".terrainlayer");
                if (layer == null || albedo == null || normal == null || mask == null)
                {
                    Debug.LogError($"GroundTexturesSetup: missing layer or textures for {entry.layer} ({entry.set}).");
                    continue;
                }

                layer.diffuseTexture = albedo;
                layer.normalMapTexture = normal;
                layer.maskMapTexture = mask;
                layer.normalScale = 1f;
                layer.tileSize = new Vector2(entry.tile, entry.tile);
                layer.tileOffset = Vector2.zero;
                layer.diffuseRemapMin = Vector4.zero;
                layer.diffuseRemapMax = new Vector4(entry.tint.r, entry.tint.g, entry.tint.b, 1f);
                layer.maskMapRemapMin = Vector4.zero;
                layer.maskMapRemapMax = Vector4.one;
                layer.metallic = 0f;
                layer.smoothness = 0f; // with a mask map the smoothness comes from its alpha
                EditorUtility.SetDirty(layer);
                done++;
            }

            Material material = TerrainMaterial();
            var generator = Object.FindAnyObjectByType<WorldGenerator>(FindObjectsInactive.Include);
            if (generator != null)
            {
                var template = (Terrain)new SerializedObject(generator).FindProperty("_terrain").objectReferenceValue;
                if (template != null)
                {
                    Undo.RecordObject(template, "Terrain material");
                    template.materialTemplate = material;
                    EditorUtility.SetDirty(template);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(template.gameObject.scene);
                }
            }
            else
            {
                Debug.LogWarning("GroundTexturesSetup: no WorldGenerator in the open scene - open WorldGenTest to give its terrain template the material.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"GroundTexturesSetup: {done} terrain layers updated, terrain material {MaterialPath}.");
        }

        private static Material TerrainMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("NAV/Terrain Lit")) { name = "NAV_TerrainLit" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.shader = Shader.Find("NAV/Terrain Lit");

            // No height-based blend since the ground variants (2026-12-15): URP does it only on tiles with
            // up to 4 layers, and tiles now often have more - neighbouring tiles would blend differently
            // and show a line on their edge. The soft linear blend (biome borders, variant patches) is used.
            material.SetFloat("_EnableHeightBlend", 0f);
            material.SetFloat("_HeightTransition", 0f);
            material.DisableKeyword("_TERRAIN_BLEND_HEIGHT");
            material.SetFloat("_EnableInstancedPerPixelNormal", 1f);
            material.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Import(string path, TextureImporterType type, bool srgb, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    return null;
                }
            }

            bool changed = importer.textureType != type || importer.sRGBTexture != srgb || importer.maxTextureSize != maxSize
                           || !importer.streamingMipmaps || importer.anisoLevel != 8 || importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter;
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.maxTextureSize = maxSize;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            importer.anisoLevel = 8;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.alphaSource = type == TextureImporterType.NormalMap || path.EndsWith("_Mask.png") ? importer.alphaSource : TextureImporterAlphaSource.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (changed)
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
