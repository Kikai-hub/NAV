using NAV.Presentation.Audio;
using NAV.Presentation.Weather;
using NAV.World.Biomes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up Wind Effects (2026-11-18) - wires the developer's Vefects "Wind VFX URP"
    /// pack into WorldGenTest (must be the open scene):
    ///   - a "WindEffects" object (<see cref="WindEffects"/>): leaves in forests and groves, petals
    ///     and grass blades over meadows, dust motes by day, streaks and trails in a strong wind -
    ///     all turned along and scaled by WorldWind;
    ///   - the wind sound is replaced (developer's choice): AmbienceController plays the pack's two
    ///     environmental loops by WorldWind strength instead of the biomes' Nature-Essentials wind
    ///     loops (the biome assets keep their clips, they're just not played while these are set);
    ///   - the two loops are imported as streamed Vorbis like the other long loops.
    /// Safe to re-run (sets values).
    /// </summary>
    public static class WindEffectsSetup
    {
        private const string Pack = "Assets/Vefects/Wind VFX URP";
        private const string Particles = Pack + "/VFX/Particles/";
        private const string Biomes = "Assets/NAV/ScriptableObjects/Biomes/";
        private const string CalmLoop = Pack + "/SFX/SFX_Vefects_Wind_VFX_Wind_Environmental_Loop_01.wav";
        private const string StrongLoop = Pack + "/SFX/SFX_Vefects_Wind_VFX_Wind_Environmental_Loop_02.wav";

        [MenuItem("NAV/Visual/Set Up Wind Effects")]
        public static void Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "WorldGenTest")
            {
                EditorUtility.DisplayDialog("Wind Effects", "Open Assets/Scenes/WorldGenTest.unity first.", "OK");
                return;
            }

            SetUpEffects();
            SetUpSound();
            ReadableNavMeshSources();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("WindEffectsSetup: wind effects and wind sound set up in WorldGenTest.");
        }

        private static void SetUpEffects()
        {
            var effects = Object.FindAnyObjectByType<WindEffects>(FindObjectsInactive.Include);
            if (effects == null)
            {
                effects = new GameObject("WindEffects").AddComponent<WindEffects>();
            }

            var so = new SerializedObject(effects);
            SerializedProperty list = so.FindProperty("_effects");
            list.ClearArray();
            AddEffect(list, WindEffects.Kind.ForestDebris, "VFX_Wind_Debris_Tree_Leaves_01_Colored_Closer", 1f, 2.5f);
            AddEffect(list, WindEffects.Kind.ForestDebris, "VFX_Wind_Debris_Tree_Leaves_03_Colored_Closer", 0.6f, 4f);
            AddEffect(list, WindEffects.Kind.MeadowDebris, "VFX_Wind_Debris_Flower_Petals_01_Colored_Closer", 0.8f, 1.5f);
            AddEffect(list, WindEffects.Kind.MeadowDebris, "VFX_Wind_Debris_Grass_Blades_01", 0.25f, 1.5f);
            AddEffect(list, WindEffects.Kind.DustMotes, "VFX_Wind_Dust_Specs_01", 0.5f, 2f);
            AddEffect(list, WindEffects.Kind.WindStreaks, "VFX_Wind_Flows_01", 1f, 5f);
            AddEffect(list, WindEffects.Kind.WindStreaks, "VFX_Wind_Flows_Trails_01", 1f, 2f);

            SetBiomes(so.FindProperty("_forestBiomes"), "ForestBiome", "DenseForestBiome", "BirchGroveBiome");
            SetBiomes(so.FindProperty("_meadowBiomes"), "PlainsBiome", "BirchGroveBiome");
            // Night fireflies and morning ground mist (2026-11-18, report V11/V13).
            so.FindProperty("_fireflyMaterial").objectReferenceValue = BuildFireflyMaterial();
            so.FindProperty("_mistMaterial").objectReferenceValue = BuildMistMaterial();
            so.FindProperty("_mistSheetTiles").vector2IntValue = System.IO.File.Exists(MistAtlasPath) ? new Vector2Int(MistAtlasColumns, MistAtlasRows) : Vector2Int.one;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Mist cloud variants (2026-11-18: "сгенерируй в pixellab еще варианты ... хаотичный вид") ----

        private const string MistAtlasPath = NightFolder + "/MistClouds.png";
        private const string MistSourceFolder = NightFolder + "/MistSources";
        private const int MistAtlasColumns = 4;
        private const int MistAtlasRows = 2;
        private const int MistTile = 256;

        /// <summary>NAV > Visual > Build Mist Cloud Atlas: MistCloud.png and the PixelLab variants in
        /// MistSources (128 px) packed into MistClouds.png, 4x2 tiles of 256 px - each particle picks a
        /// random tile (WindEffects' texture sheet). The variants are softened like MistCloud: scaled up,
        /// blurred (premultiplied, so no dark fringes) and faded to clear at the tile edge, so no tile
        /// bleeds into its neighbour and no puff shows a square.</summary>
        [MenuItem("NAV/Visual/Build Mist Cloud Atlas")]
        public static void BuildMistAtlas()
        {
            var sources = new System.Collections.Generic.List<string>();
            if (System.IO.File.Exists(NightFolder + "/MistCloud.png"))
            {
                sources.Add(NightFolder + "/MistCloud.png");
            }

            if (System.IO.Directory.Exists(MistSourceFolder))
            {
                string[] files = System.IO.Directory.GetFiles(MistSourceFolder, "*.png");
                System.Array.Sort(files, System.StringComparer.Ordinal);
                sources.AddRange(files);
            }

            int capacity = MistAtlasColumns * MistAtlasRows;
            if (sources.Count < capacity)
            {
                Debug.LogError($"WindEffectsSetup: {capacity} mist clouds needed for the atlas, found {sources.Count} (MistCloud.png + {MistSourceFolder}).");
                return;
            }

            int width = MistTile * MistAtlasColumns;
            int height = MistTile * MistAtlasRows;
            var atlas = new Color[width * height];
            for (int i = 0; i < capacity; i++)
            {
                Color[] tile = SoftTile(sources[i], softenSource: !sources[i].EndsWith("/MistCloud.png")); // MistCloud is already soft
                int ox = (i % MistAtlasColumns) * MistTile;
                int oy = (MistAtlasRows - 1 - i / MistAtlasColumns) * MistTile;
                for (int y = 0; y < MistTile; y++)
                {
                    System.Array.Copy(tile, y * MistTile, atlas, (oy + y) * width + ox, MistTile);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(atlas);
            texture.Apply();
            System.IO.File.WriteAllBytes(MistAtlasPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(MistAtlasPath);
            if (AssetImporter.GetAtPath(MistAtlasPath) is TextureImporter importer)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            Debug.Log($"WindEffectsSetup: {MistAtlasPath} built from {capacity} clouds.");
        }

        /// <summary>One cloud as a 256-px tile, straight alpha. PixelLab's 128-px sprites are scaled up,
        /// blurred twice (3-px box, premultiplied) and faded out over the last 20 px of the tile.</summary>
        private static Color[] SoftTile(string path, bool softenSource)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(System.IO.File.ReadAllBytes(path));
            var tile = new Color[MistTile * MistTile];
            for (int y = 0; y < MistTile; y++)
            {
                for (int x = 0; x < MistTile; x++)
                {
                    Color c = source.GetPixelBilinear((x + 0.5f) / MistTile, (y + 0.5f) / MistTile);
                    if (softenSource)
                    {
                        // PixelLab's wisps are greyer than MistCloud - lifted toward white so no puff reads as a dirty patch.
                        float alpha = c.a;
                        c = Color.Lerp(c, Color.white, 0.4f);
                        c.a = alpha;
                    }

                    tile[y * MistTile + x] = new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                }
            }

            Object.DestroyImmediate(source);
            if (softenSource)
            {
                tile = BoxBlur(BoxBlur(tile, 3), 3);
            }

            const float edge = 20f;
            for (int y = 0; y < MistTile; y++)
            {
                for (int x = 0; x < MistTile; x++)
                {
                    float border = Mathf.Min(Mathf.Min(x, MistTile - 1 - x), Mathf.Min(y, MistTile - 1 - y));
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(border / edge));
                    Color p = tile[y * MistTile + x] * fade;
                    tile[y * MistTile + x] = p.a > 0.0001f ? new Color(p.r / p.a, p.g / p.a, p.b / p.a, p.a) : new Color(1f, 1f, 1f, 0f);
                }
            }

            return tile;
        }

        private static Color[] BoxBlur(Color[] pixels, int radius)
        {
            var horizontal = new Color[pixels.Length];
            var result = new Color[pixels.Length];
            float weight = 1f / (radius * 2 + 1);
            for (int y = 0; y < MistTile; y++)
            {
                for (int x = 0; x < MistTile; x++)
                {
                    Color sum = Color.clear;
                    for (int k = -radius; k <= radius; k++)
                    {
                        sum += pixels[y * MistTile + Mathf.Clamp(x + k, 0, MistTile - 1)];
                    }

                    horizontal[y * MistTile + x] = sum * weight;
                }
            }

            for (int y = 0; y < MistTile; y++)
            {
                for (int x = 0; x < MistTile; x++)
                {
                    Color sum = Color.clear;
                    for (int k = -radius; k <= radius; k++)
                    {
                        sum += horizontal[Mathf.Clamp(y + k, 0, MistTile - 1) * MistTile + x];
                    }

                    result[y * MistTile + x] = sum * weight;
                }
            }

            return result;
        }

        private const string NightFolder = "Assets/NAV/Art/VFX/Night";

        /// <summary>The runtime NavMesh build reads the meshes of world pickups; two weren't readable
        /// ("will work in playmode in the editor but not in player"): the loose branch's Stick_3
        /// (since 2026-11-14) and the flint SM_Rocks_11 a loose stone becomes (LooseItemVariant).</summary>
        private static void ReadableNavMeshSources()
        {
            foreach (string path in new[]
            {
                "Assets/Static Soul Studio/Wood Pack/Meshes/Stick_3.fbx",
                "Assets/PolyOne/Rocks Stylized/Model/SM_Rocks_11.fbx",
            })
            {
                if (AssetImporter.GetAtPath(path) is ModelImporter importer && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }
                else if (AssetImporter.GetAtPath(path) == null)
                {
                    Debug.LogWarning($"WindEffectsSetup: {path} not found - its mesh stays unreadable.");
                }
            }
        }

        /// <summary>One soft round puff with a little cloudy noise (generated, 128 px - the fire pack's
        /// smoke has cartoon outlines that read as a stained-glass sky when big) on a lit alpha URP
        /// particle material with soft edges against the ground.</summary>
        private static Material BuildMistMaterial()
        {
            if (!AssetDatabase.IsValidFolder(NightFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Art/VFX", "Night");
            }

            string texturePath = NightFolder + "/MistPuff.png";
            if (!System.IO.File.Exists(texturePath))
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size;
                        float v = (y + 0.5f) / size;
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                        float falloff = Mathf.SmoothStep(1f, 0f, d);
                        float noise = Mathf.PerlinNoise(u * 4f + 3.1f, v * 4f + 7.7f) * 0.65f + Mathf.PerlinNoise(u * 9f + 1.3f, v * 9f + 5.2f) * 0.35f;
                        float a = Mathf.Clamp01(falloff * falloff * (0.55f + 0.6f * noise));
                        // Premultiplied (URP's Alpha mode blends One/OneMinusSrcAlpha): white RGB
                        // in the clear corners drew every puff as a pale square.
                        texture.SetPixel(x, y, new Color(a, a, a, a));
                    }
                }

                System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(texturePath);
                if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }

            // 2026-11-18: the developer asked for PixelLab clouds - MistCloud.png (a PixelLab fog puff,
            // softened) is used when present, the generated puff otherwise; and NAV/SoftMist, because
            // URP's particle shaders fogged the clear corners into pale squares.
            string cloudPath = NightFolder + "/MistCloud.png";
            if (!System.IO.File.Exists(MistAtlasPath) && System.IO.Directory.Exists(MistSourceFolder))
            {
                BuildMistAtlas();
            }

            if (System.IO.File.Exists(MistAtlasPath))
            {
                // Several clouds in one sheet; WindEffects gives each puff a random tile.
                texturePath = MistAtlasPath;
            }
            else if (System.IO.File.Exists(cloudPath))
            {
                texturePath = cloudPath;
                if (AssetImporter.GetAtPath(cloudPath) is TextureImporter cloudImporter && cloudImporter.wrapMode != TextureWrapMode.Clamp)
                {
                    cloudImporter.alphaIsTransparency = true;
                    cloudImporter.wrapMode = TextureWrapMode.Clamp;
                    cloudImporter.SaveAndReimport();
                }
            }

            string materialPath = NightFolder + "/NAV_GroundMist.mat";
            Shader shader = Shader.Find("NAV/SoftMist");
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.shaderKeywords = new string[0];
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_LightAmount", 0.7f);
            material.SetFloat("_SoftFade", 3f);
            material.SetFloat("_CameraFadeNear", 4f);
            material.SetFloat("_CameraFadeFar", 14f);
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A soft glowing dot (generated, 64 px) on an additive URP particle material.</summary>
        private static Material BuildFireflyMaterial()
        {
            if (!AssetDatabase.IsValidFolder(NightFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Art/VFX", "Night");
            }

            string texturePath = NightFolder + "/FireflyDot.png";
            if (!System.IO.File.Exists(texturePath))
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float core = Mathf.Clamp01(1f - d / 0.25f);
                        float halo = Mathf.Pow(Mathf.Clamp01(1f - d), 3f);
                        float a = Mathf.Clamp01(core + halo * 0.6f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }

                System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(texturePath);
                if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer)
                {
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
            }

            string materialPath = NightFolder + "/NAV_Firefly.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f); // additive
            material.SetFloat("_ColorMode", 0f);
            UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI.SetMaterialKeywords(material);
            BaseShaderGUI.SetMaterialKeywords(material, null, UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI.SetMaterialKeywords);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddEffect(SerializedProperty list, WindEffects.Kind kind, string prefabName, float rateScale, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Particles + prefabName + ".prefab");
            if (prefab == null)
            {
                Debug.LogError($"WindEffectsSetup: {Particles}{prefabName}.prefab not found - skipped.");
                return;
            }

            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            SerializedProperty element = list.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("Kind").enumValueIndex = (int)kind;
            element.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
            element.FindPropertyRelative("RateScale").floatValue = rateScale;
            element.FindPropertyRelative("Height").floatValue = height;
        }

        private static void SetBiomes(SerializedProperty array, params string[] names)
        {
            array.ClearArray();
            foreach (string name in names)
            {
                var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(Biomes + name + ".asset");
                if (biome == null)
                {
                    Debug.LogError($"WindEffectsSetup: biome {name} not found.");
                    continue;
                }

                array.InsertArrayElementAtIndex(array.arraySize);
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = biome;
            }
        }

        private static void SetUpSound()
        {
            AudioClip calm = ImportLoop(CalmLoop);
            AudioClip strong = ImportLoop(StrongLoop);
            var ambience = Object.FindAnyObjectByType<AmbienceController>(FindObjectsInactive.Include);
            if (ambience == null)
            {
                Debug.LogError("WindEffectsSetup: no AmbienceController in the scene - the wind sound was not set.");
                return;
            }

            var so = new SerializedObject(ambience);
            so.FindProperty("_calmWind").objectReferenceValue = calm;
            so.FindProperty("_strongWind").objectReferenceValue = strong;
            // Developer (2026-11-18): far too loud - the Vefects loops are mastered ~25 dB (x18 RMS)
            // louder than the Nature-Essentials wind they replace (-15.9 vs -41.1 dBFS). Ordinary
            // biomes now sit at about the old wind's level, mountains and peaks 2.5x that (the
            // developer's 20 % / 50 % ratio).
            so.FindProperty("_worldWindVolume").floatValue = 0.02f;
            so.FindProperty("_highWindVolume").floatValue = 0.05f;
            SetBiomes(so.FindProperty("_highWindBiomes"), "MountainsBiome", "SnowPeaksBiome");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip ImportLoop(string path)
        {
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.Streaming || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.loadType = AudioClipLoadType.Streaming;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.6f;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogError($"WindEffectsSetup: {path} not found.");
            }

            return clip;
        }
    }
}
