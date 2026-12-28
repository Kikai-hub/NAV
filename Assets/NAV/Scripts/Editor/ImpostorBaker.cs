using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NAV.Gameplay.Items;
using NAV.World.Biomes;
using NAV.World.Generation;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > World > Bake Tree Impostors: for every tree any biome spawns (a resource prefab
    /// felled with an axe), renders it from 8 sides (orthographic, evenly lit, transparent
    /// background) into one atlas row (Art/Impostors/Imp_{tree}.png), makes a NAV/Impostor
    /// material with its size, collects them into ScriptableObjects/World/TreeImpostors and
    /// assigns that to the scene's WorldGenerator (scene saved). Frame k is the tree seen from
    /// k * 45 degrees around its forward axis - the angle the shader picks by. Re-run after
    /// adding or changing trees.
    /// </summary>
    internal static class ImpostorBaker
    {
        private const string AtlasFolder = "Assets/NAV/Art/Impostors";
        private const string MaterialFolder = "Assets/NAV/Materials/Impostors";
        private const string SetPath = "Assets/NAV/ScriptableObjects/World/TreeImpostors.asset";
        private const int Frames = 8;
        private const int FrameHeight = 256;
        private const int BakeLayer = 31;
        private static readonly int SeasonOnId = Shader.PropertyToID("_NAV_SeasonOn");
        private static readonly int FoliageAmountId = Shader.PropertyToID("_NAV_FoliageAmount");
        private static readonly int FoliageTintId = Shader.PropertyToID("_NAV_FoliageTint");
        // Birch crowns are closed blobs, the others let the light through (ImpostorCompare, 2026-12-28).
        private const float BirchSunSide = 0.45f;

        [MenuItem("NAV/World/Bake Tree Impostors")]
        private static void BakeAll() => Bake(false);

        /// <summary>Only the trees that have an impostor already - after their look changed.</summary>
        [MenuItem("NAV/World/Re-bake Existing Tree Impostors")]
        private static void Rebake() => Bake(true);

        private static void Bake(bool existingOnly)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("ImpostorBaker: exit Play Mode first.");
                return;
            }

            Shader shader = Shader.Find("NAV/Impostor");
            if (shader == null)
            {
                Debug.LogError("ImpostorBaker: shader NAV/Impostor not found.");
                return;
            }

            Directory.CreateDirectory(AtlasFolder);
            Directory.CreateDirectory(MaterialFolder);

            var set = AssetDatabase.LoadAssetAtPath<ImpostorSet>(SetPath);
            var trees = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:BiomeDefinition"))
            {
                var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (BiomeResourceSpawn spawn in biome.ResourceSpawns)
                {
                    // Young trees are too small to be seen that far.
                    var node = spawn.Prefab != null && !spawn.Late ? spawn.Prefab.GetComponent<ResourceNode>() : null;
                    if (node != null && node.Definition != null && node.Definition.RequiredTool == ToolType.Axe && !trees.Contains(spawn.Prefab)
                        && (!existingOnly || set != null && set.Find(spawn.Prefab) != null))
                    {
                        trees.Add(spawn.Prefab);
                    }
                }
            }

            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ImpostorSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            var serializedSet = new SerializedObject(set);
            SerializedProperty entries = serializedSet.FindProperty("_entries");
            entries.arraySize = trees.Count;
            for (int i = 0; i < trees.Count; i++)
            {
                Material material = BakeTree(trees[i], shader);
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Prefab").objectReferenceValue = trees[i];
                entry.FindPropertyRelative("Material").objectReferenceValue = material;
            }

            serializedSet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            WorldGenerator generator = Object.FindAnyObjectByType<WorldGenerator>(FindObjectsInactive.Include);
            if (generator != null)
            {
                var serialized = new SerializedObject(generator);
                serialized.FindProperty("_impostors").objectReferenceValue = set;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
                EditorSceneManager.SaveScene(generator.gameObject.scene);
            }
            else
            {
                Debug.LogWarning("ImpostorBaker: no WorldGenerator in the open scene - assign TreeImpostors to its Impostors field by hand.");
            }

            Debug.Log($"ImpostorBaker: baked {trees.Count} tree impostors into {AtlasFolder}.");
        }

        private static Material BakeTree(GameObject prefab, Shader shader)
        {
            GameObject instance = Object.Instantiate(prefab);
            var cameraObject = new GameObject("ImpostorCamera");
            var keyObject = new GameObject("ImpostorKey");
            var fillObject = new GameObject("ImpostorFill");
            bool fog = RenderSettings.fog;
            var fogMode = RenderSettings.fogMode;
            float fogDensity = RenderSettings.fogDensity;
            Color fogColour = RenderSettings.fogColor;
            float reflections = RenderSettings.reflectionIntensity;
            var ambientMode = RenderSettings.ambientMode;
            Color ambient = RenderSettings.ambientLight;
            // The scene's own lights too, or its sun shines on some of the sides: those views were half again as bright and
            // the far tree lit up as one walked round it (2026-12-28).
            var sceneLights = new List<Light>();
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.enabled && light.gameObject != keyObject && light.gameObject != fillObject)
                {
                    light.enabled = false;
                    sceneLights.Add(light);
                }
            }

            try
            {
                // On but empty and black, not off: with it off TreeWind.hlsl mixes 40 % of the fog's blue into the crowns.
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0f;
                RenderSettings.fogColor = Color.black;
                RenderSettings.reflectionIntensity = 0f; // the sky's blue
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);

                Vector3 pivot = new Vector3(0f, -10000f, 0f);
                instance.transform.SetPositionAndRotation(pivot, Quaternion.identity);
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer = BakeLayer;
                }

                foreach (LODGroup group in instance.GetComponentsInChildren<LODGroup>())
                {
                    group.ForceLOD(0);
                }

                Bounds bounds = default;
                bool any = false;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    if (renderer is BillboardRenderer)
                    {
                        continue;
                    }

                    if (!any)
                    {
                        bounds = renderer.bounds;
                        any = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }

                float yMin = bounds.min.y - pivot.y;
                float yMax = bounds.max.y - pivot.y;
                float radius = Mathf.Max(Mathf.Abs(bounds.min.x - pivot.x), Mathf.Abs(bounds.max.x - pivot.x), Mathf.Abs(bounds.min.z - pivot.z), Mathf.Abs(bounds.max.z - pivot.z));
                float height = yMax - yMin;
                int frameWidth = Mathf.Clamp(Mathf.RoundToInt(FrameHeight * 2f * radius / height), 64, 256);

                var target = new RenderTexture(frameWidth, FrameHeight, 24, RenderTextureFormat.ARGB32);
                var camera = cameraObject.AddComponent<Camera>();
                camera.enabled = false;
                camera.cullingMask = 1 << BakeLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.orthographic = true;
                camera.orthographicSize = height * 0.5f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = radius * 4f + height * 2f + 20f;
                camera.targetTexture = target;
                camera.aspect = (float)frameWidth / FrameHeight;

                var key = keyObject.AddComponent<Light>();
                key.type = LightType.Directional;
                key.intensity = 0.9f;
                key.cullingMask = 1 << BakeLayer;
                var fill = fillObject.AddComponent<Light>();
                fill.type = LightType.Directional;
                fill.intensity = 0.3f;
                fill.cullingMask = 1 << BakeLayer;

                // Trees that drop their leaves get a second row above: the same views without them, for autumn and winter.
                bool deciduous = false;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    foreach (Material part in renderer.sharedMaterials)
                    {
                        deciduous |= part != null && part.IsKeywordEnabled("_NAV_DECIDUOUS");
                    }
                }

                int rows = deciduous ? 2 : 1;
                var atlas = new Texture2D(frameWidth * Frames, FrameHeight * rows, TextureFormat.RGBA32, false);
                Vector3 centre = pivot + Vector3.up * (yMin + yMax) * 0.5f;
                var read = new Texture2D(frameWidth, FrameHeight, TextureFormat.RGBA32, false);
                // Warm-up: the first render of a fresh instance can come out empty (the
                // procedural birches did) - render once and throw it away.
                camera.transform.position = centre + Vector3.forward * (radius * 2f + height + 10f);
                camera.transform.LookAt(centre);
                camera.Render();
                for (int k = 0; k < Frames; k++)
                {
                    float angle = k * Mathf.PI * 2f / Frames;
                    var direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    camera.transform.position = centre + direction * (radius * 2f + height + 10f);
                    camera.transform.LookAt(centre);
                    // Light from over the viewer's shoulder, fill from the other side.
                    keyObject.transform.rotation = Quaternion.LookRotation(-direction + Vector3.down * 0.8f);
                    fillObject.transform.rotation = Quaternion.LookRotation(direction + Vector3.down * 0.3f);
                    for (int row = 0; row < rows; row++)
                    {
                        // The game's own way to a bare tree: winter for the leaf materials (TreeWind.hlsl).
                        Shader.SetGlobalFloat(SeasonOnId, row);
                        Shader.SetGlobalFloat(FoliageAmountId, 0f);
                        Shader.SetGlobalVector(FoliageTintId, Vector4.one);
                        camera.Render();

                        RenderTexture previous = RenderTexture.active;
                        RenderTexture.active = target;
                        read.ReadPixels(new Rect(0, 0, frameWidth, FrameHeight), 0, 0);
                        read.Apply();
                        RenderTexture.active = previous;
                        atlas.SetPixels(k * frameWidth, row * FrameHeight, frameWidth, FrameHeight, read.GetPixels());
                    }
                }

                Shader.SetGlobalFloat(SeasonOnId, 0f);

                Object.DestroyImmediate(read);
                target.Release();
                Object.DestroyImmediate(target);

                Bleed(atlas, 4);
                atlas.Apply();
                string atlasPath = $"{AtlasFolder}/Imp_{prefab.name}.png";
                File.WriteAllBytes(atlasPath, atlas.EncodeToPNG());
                Object.DestroyImmediate(atlas);
                AssetDatabase.ImportAsset(atlasPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                // Keeps the leaves' alpha coverage in the smaller mips - without it thin leaves
                // drop under the cutoff at a distance and only the trunk is left.
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.4f;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();

                string materialPath = $"{MaterialFolder}/Imp_{prefab.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, materialPath);
                }

                material.shader = shader;
                material.SetTexture("_Atlas", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
                material.SetFloat("_Frames", Frames);
                material.SetFloat("_Rows", rows);
                material.SetVector("_Size", new Vector4(radius * 2f, height, 0f, 0f));
                material.SetFloat("_BaseY", yMin);
                material.SetFloat("_SunSide", prefab.name.StartsWith("Birch") ? BirchSunSide : 0f);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }
            finally
            {
                foreach (Light light in sceneLights)
                {
                    light.enabled = true;
                }

                RenderSettings.fog = fog;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.fogColor = fogColour;
                RenderSettings.reflectionIntensity = reflections;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientLight = ambient;
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(keyObject);
                Object.DestroyImmediate(fillObject);
            }
        }

        /// <summary>Spreads the colour of opaque pixels into the transparent ones around them
        /// (alpha untouched), so mipmapped edges don't fade to the black of the empty background.</summary>
        private static void Bleed(Texture2D texture, int passes)
        {
            int width = texture.width;
            int height = texture.height;
            Color[] pixels = texture.GetPixels();
            var filled = new bool[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                filled[i] = pixels[i].a > 0.1f;
            }

            for (int pass = 0; pass < passes; pass++)
            {
                var next = (bool[])filled.Clone();
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int i = y * width + x;
                        if (filled[i])
                        {
                            continue;
                        }

                        Color sum = Color.clear;
                        int count = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= width || ny >= height || !filled[ny * width + nx])
                                {
                                    continue;
                                }

                                sum += pixels[ny * width + nx];
                                count++;
                            }
                        }

                        if (count > 0)
                        {
                            Color colour = sum / count;
                            colour.a = pixels[i].a;
                            pixels[i] = colour;
                            next[i] = true;
                        }
                    }
                }

                filled = next;
            }

            texture.SetPixels(pixels);
        }
    }
}
