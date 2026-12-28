using System.Collections.Generic;
using NAV.Gameplay.Items;
using NAV.World.Biomes;
using NAV.World.Generation;
using NAV.World.Generation.Undergrowth;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up Undergrowth (visual rework stage 1, 2026-12-27): builds the plants between the
    /// grass and the trees from the free "Terrain Asset Pack | Terrain Sample" (Assets/TerrainSampleAssets) and
    /// our spruce, and assigns them in the world settings. The pack itself is untouched: NAV copies of the
    /// meshes (transform baked in, normals bent up so leaves don't go black from behind) and materials
    /// (NAV/Undergrowth: our wind and seasons) go to Art/Undergrowth. Re-run after changing the numbers here.
    /// Remove Undergrowth only clears the reference in the settings.
    /// </summary>
    internal static class UndergrowthSetup
    {
        private const string Pack = "Assets/TerrainSampleAssets/";
        private const string Folder = "Assets/NAV/Art/Undergrowth";
        private const string ProfilePath = "Assets/NAV/ScriptableObjects/World/UndergrowthProfile.asset";
        private const string SettingsPath = "Assets/NAV/ScriptableObjects/World/DefaultWorldGenerationSettings.asset";
        private const float NormalsUp = 0.65f;

        [MenuItem("NAV/Visual/Set Up Undergrowth")]
        private static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Art", "Undergrowth");
            }

            var profile = AssetDatabase.LoadAssetAtPath<UndergrowthProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UndergrowthProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            BiomeDefinition forest = Biome("Forest"), dense = Biome("DenseForest"), grove = Biome("BirchGrove"), plains = Biome("Plains");
            UndergrowthBiome[] In(float f, float d, float g, float p) => new[]
            {
                new UndergrowthBiome { Biome = forest, Density = f }, new UndergrowthBiome { Biome = dense, Density = d },
                new UndergrowthBiome { Biome = grove, Density = g }, new UndergrowthBiome { Biome = plains, Density = p },
            };

            // Tints pull the pack's fresh greens towards our warm, olive palette.
            Material fern = PlantMaterial("Fern", "Fern", new Color(0.95f, 0.92f, 0.5f));
            Material bush = PlantMaterial("Bush", "Bush_A", new Color(0.95f, 0.88f, 0.48f));
            Material bushDry = PlantMaterial("BushDry", "BushDry", new Color(1f, 0.84f, 0.6f));
            Material heather = PlantMaterial("Heather", "Heather_A", new Color(1f, 0.84f, 0.58f));
            Material grass = PlantMaterial("Grass", "Grass_A", new Color(0.95f, 0.88f, 0.46f));
            Material grassTall = PlantMaterial("GrassTall", "Grass_C", new Color(0.95f, 0.88f, 0.46f));
            Material grassDry = PlantMaterial("GrassDry", "GrassDry", new Color(1f, 0.88f, 0.62f));
            Material plant = PlantMaterial("Plant", "Plant", new Color(0.95f, 0.92f, 0.5f));

            List<UndergrowthLayer> layers = profile.Layers;
            layers.Clear();
            layers.Add(new UndergrowthLayer
            {
                Name = "Ferns", Meshes = Plants("Fern_A", "Fern_B", "Fern_C"), Materials = new[] { fern }, Biomes = In(0.85f, 0.75f, 0.4f, 0f),
                Spacing = 0.8f, Scale = new Vector2(0.9f, 1.7f), ClumpSize = 14f, ClumpRange = new Vector2(0.3f, 0.5f), DrawDistance = 40f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Forest grass", Meshes = Plants("Grass_A"), Materials = new[] { grass }, Biomes = In(0.8f, 0.45f, 0.4f, 0f),
                Spacing = 0.45f, Scale = new Vector2(1f, 1.8f), ClumpSize = 9f, ClumpRange = new Vector2(0.3f, 0.5f), KeepsPaths = false, DrawDistance = 30f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Tall grass", Meshes = Plants("Grass_C", "Grass_D"), Materials = new[] { grassTall }, Biomes = In(0.45f, 0.15f, 0.5f, 0.35f),
                Spacing = 1.2f, Scale = new Vector2(0.8f, 1.4f), ClumpSize = 18f, ClumpRange = new Vector2(0.42f, 0.6f), DrawDistance = 32f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Dry stalks", Meshes = Plants("GrassDry_A", "GrassDry_B", "GrassDry_C"), Materials = new[] { grassDry }, Biomes = In(0.35f, 0.25f, 0.35f, 0.35f),
                Spacing = 1.1f, Scale = new Vector2(0.9f, 1.5f), ClumpSize = 11f, ClumpRange = new Vector2(0.45f, 0.62f), DrawDistance = 36f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Herbs", Meshes = Plants("Plant_A", "Plant_B", "Plant_C", "Plant_D"), Materials = new[] { plant }, Biomes = In(0.5f, 0.3f, 0.5f, 0.3f),
                Spacing = 1.1f, Scale = new Vector2(0.7f, 1.2f), ClumpSize = 12f, ClumpRange = new Vector2(0.38f, 0.58f), DrawDistance = 36f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Heather", Meshes = Plants("Heather_A", "Heather_B"), Materials = new[] { heather }, Biomes = In(0.7f, 0.2f, 0.5f, 0.2f),
                Spacing = 0.9f, Scale = new Vector2(0.45f, 0.8f), ClumpSize = 26f, ClumpRange = new Vector2(0.48f, 0.62f), DrawDistance = 42f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Bushes", Meshes = Plants("Bush_A", "Bush_B"), Materials = new[] { bush }, Biomes = In(0.6f, 0.45f, 0.5f, 0.12f),
                Spacing = 1.6f, Scale = new Vector2(1f, 1.8f), ClumpSize = 22f, ClumpRange = new Vector2(0.42f, 0.58f), FollowSlope = 0.3f, DrawDistance = 65f, CastShadows = true, EdgeDensity = 0.5f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Dry bushes", Meshes = Plants("BushDry_A", "BushDry_B"), Materials = new[] { bushDry }, Biomes = In(0.25f, 0.35f, 0.12f, 0.08f),
                Spacing = 2.6f, Scale = new Vector2(0.8f, 1.3f), ClumpSize = 20f, ClumpRange = new Vector2(0.4f, 0.6f), FollowSlope = 0.3f, DrawDistance = 55f, CastShadows = true,
            });
            // What lies on the forest floor (second layer, 2026-12-27): dead wood and stones under moss.
            Material palette = Source("SpruceStump").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            Material stump = MossyMaterial("MossyStump", palette, new Color(0.62f, 0.58f, 0.54f), 0.4f);
            Material stone = MossyMaterial("MossyStone", palette, new Color(0.5f, 0.5f, 0.52f), 0.6f);
            layers.Add(new UndergrowthLayer
            {
                Name = "Dead branches", Meshes = new[] { Prop("UNS_Branch", 1, "Branch", 0f) }, Materials = new[] { stump }, Biomes = In(0.5f, 0.6f, 0.3f, 0f),
                Spacing = 2.4f, Scale = new Vector2(0.7f, 1.4f), ClumpSize = 15f, ClumpRange = new Vector2(0.35f, 0.6f), KeepsPaths = false, FollowSlope = 1f, DrawDistance = 32f, HiddenBySnow = true,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Fallen logs", Meshes = new[] { Prop("UNS_Log", 1, "MossyLog", 0.14f) }, Materials = new[] { stump }, Biomes = In(0.35f, 0.55f, 0.15f, 0f),
                Spacing = 7f, Scale = new Vector2(0.8f, 1.7f), ClumpSize = 35f, ClumpRange = new Vector2(0.38f, 0.6f), FollowSlope = 1f, DrawDistance = 60f,
            });
            layers.Add(new UndergrowthLayer
            {
                Name = "Stumps", Meshes = new[] { Prop("UNS_Stump", 1, "MossyStump", 0.35f) }, Materials = new[] { stump }, Biomes = In(0.3f, 0.4f, 0.1f, 0f),
                Spacing = 8f, Scale = new Vector2(0.5f, 0.9f), ClumpSize = 30f, ClumpRange = new Vector2(0.4f, 0.6f), FollowSlope = 0.4f, DrawDistance = 60f,
            });
            // Low flat boulders, sunk into the ground: unlike the ore rocks and the loose stones one can pick up.
            layers.Add(new UndergrowthLayer
            {
                Name = "Mossy stones", Meshes = new[] { Prop("UNS_Standard_Rock_02", 2, "MossyStone_A", 0.15f), Prop("UNS_Standard_Rock_03", 2, "MossyStone_B", 0.1f) },
                Materials = new[] { stone }, Biomes = In(0.4f, 0.5f, 0.2f, 0.05f),
                Spacing = 6.5f, Scale = new Vector2(0.25f, 0.6f), ClumpSize = 28f, ClumpRange = new Vector2(0.42f, 0.6f), FollowSlope = 1f, DrawDistance = 70f,
            });
            foreach (UndergrowthLayer layer in layers)
            {
                layer.HiddenBySnow |= layer.Name is "Ferns" or "Forest grass" or "Herbs";
                layer.DiesInAutumn = DyingPlantsSetup.Dies(layer);
            }

            EditorUtility.SetDirty(profile);
            Assign(profile);
            UseMossGround();
            PointGrownSpruce();
            GameObject young = YoungSprucePrefab();
            PlantYoungSpruces(forest, young, 0.5f);
            PlantYoungSpruces(dense, young, 0.35f);
            PlantYoungSpruces(grove, young, 0.15f);
            PlantYoungSpruces(plains, young, 0.3f, SpawnPattern.ForestEdge);
            BuildStructure(forest, dense, grove);
            // The groups filled up with what the passages and glades lost, and lone spruces out on the meadow.
            GameObject spruce = Source("UNS_Spruce_WoodNode");
            Plant(forest, spruce, SpawnPattern.ForestGroups, 0.9f, 3.6f, new Vector2(0.7f, 1.6f), 2.2f);
            Plant(plains, spruce, SpawnPattern.ForestEdge, 0.3f, 9f, new Vector2(0.35f, 1.1f), 2.5f);
            UndergrowthThinning.Build();
            AssetDatabase.SaveAssets();
            Debug.Log($"UndergrowthSetup: {layers.Count} layers in {ProfilePath}.", profile);
        }

        [MenuItem("NAV/Visual/Remove Forest Structure")]
        private static void RemoveStructure()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<WorldGenerationSettings>(SettingsPath));
            settings.FindProperty("_forestStructure").objectReferenceValue = null;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("NAV/Visual/Remove Undergrowth")]
        private static void Remove()
        {
            Assign(null);
            SwapForestGround(MossLayerPath, ReplacedLayerPath);
            var young = AssetDatabase.LoadAssetAtPath<GameObject>(YoungPrefabPath);
            foreach (string name in new[] { "Forest", "DenseForest", "BirchGrove", "Plains" })
            {
                if (young != null)
                {
                    PlantYoungSpruces(Biome(name), young, 0f);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void Assign(UndergrowthProfile profile)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<WorldGenerationSettings>(SettingsPath));
            settings.FindProperty("_undergrowth").objectReferenceValue = profile;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Moss on the forest ground ----
        // Takes the place of one of the forest's ground variants (ForestB, kept as it is), so a tile has as many
        // layers - and terrain passes - as before.
        private const string ReplacedLayerPath = "Assets/NAV/Art/Terrain/Variants/ForestBLayer.terrainlayer";
        private const string MossLayerPath = "Assets/NAV/Art/Terrain/Variants/ForestMossLayer.terrainlayer";

        private static void UseMossGround()
        {
            var moss = AssetDatabase.LoadAssetAtPath<TerrainLayer>(MossLayerPath);
            if (moss == null)
            {
                moss = new TerrainLayer();
                AssetDatabase.CreateAsset(moss, MossLayerPath);
            }

            string textures = Pack + "Textures/Terrain/Grass_Moss";
            moss.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_BaseColor.tif");
            moss.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_Normal.tif");
            moss.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_MaskMap.tif");
            moss.normalScale = 1.5f;
            moss.tileSize = new Vector2(3.7f, 3.7f);
            moss.diffuseRemapMin = Vector4.zero;
            moss.diffuseRemapMax = new Vector4(0.72f, 0.62f, 0.45f, 1f);
            moss.maskMapRemapMin = Vector4.zero;
            moss.maskMapRemapMax = Vector4.one;
            moss.metallic = 0f;
            moss.smoothness = 0f;
            EditorUtility.SetDirty(moss);
            GroundTexturesSetup.AddFootsteps(AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/NAV/Art/Terrain/ForestLayer.terrainlayer"), moss);
            SwapForestGround(ReplacedLayerPath, MossLayerPath);
        }

        private static void SwapForestGround(string from, string to)
        {
            var old = AssetDatabase.LoadAssetAtPath<TerrainLayer>(from);
            var biome = new SerializedObject(Biome("Forest"));
            SerializedProperty variants = biome.FindProperty("_groundVariants");
            for (int i = 0; i < variants.arraySize; i++)
            {
                SerializedProperty variant = variants.GetArrayElementAtIndex(i);
                if (old != null && variant.objectReferenceValue == old)
                {
                    variant.objectReferenceValue = AssetDatabase.LoadAssetAtPath<TerrainLayer>(to);
                }
            }

            biome.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Dead wood and stones ----

        private static GameObject Source(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/NAV/Prefabs/World", "Assets/InnerverseInteractive" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }

            throw new System.IO.FileNotFoundException("No prefab " + name);
        }

        /// <summary>One detail level of a prop, sunk into the ground by so many metres (at scale 1).</summary>
        private static Mesh Prop(string prefabName, int lod, string name, float sink)
        {
            GameObject prefab = Source(prefabName);
            MeshRenderer renderer = System.Array.Find(prefab.GetComponentsInChildren<MeshRenderer>(true), r => r.name.EndsWith("_LOD" + lod));
            Mesh mesh = Baked(prefab, renderer, name, 0f);
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i].y -= sink;
            }

            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material MossyMaterial(string name, Material source, Color tint, float moss)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("NAV/MossyRock"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_MossAmount", moss);
            material.SetFloat("_MossNoiseScale", 3f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static BiomeDefinition Biome(string name)
        {
            return AssetDatabase.LoadAssetAtPath<BiomeDefinition>($"Assets/NAV/ScriptableObjects/Biomes/{name}Biome.asset");
        }

        // ---- Young spruces ----
        // Real trees (2026-12-27, developer: "they can't be felled"): resource nodes, placed and saved like the
        // others. Two axe blows, a little wood, no trunk or stump.
        private const string YoungPrefabPath = "Assets/NAV/Prefabs/World/Vegetation/YoungSpruce_WoodNode.prefab";
        private const string YoungNodePath = "Assets/NAV/ScriptableObjects/World/Felling/YoungSpruceNode.asset";

        private static GameObject YoungSprucePrefab()
        {
            GameObject grown = Source("UNS_Spruce_WoodNode");
            LOD[] lods = grown.GetComponent<LODGroup>().GetLODs();

            var definition = AssetDatabase.LoadAssetAtPath<ResourceNodeDefinition>(YoungNodePath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ResourceNodeDefinition>();
                AssetDatabase.CreateAsset(definition, YoungNodePath);
            }

            var log = new SerializedObject(AssetDatabase.LoadAssetAtPath<ResourceNodeDefinition>("Assets/NAV/ScriptableObjects/World/Felling/SpruceLogNode.asset"));
            var node = new SerializedObject(definition);
            node.FindProperty("_displayName").stringValue = "Tree";
            node.FindProperty("_hitsToDeplete").intValue = 2;
            node.FindProperty("_requiredTool").intValue = log.FindProperty("_requiredTool").intValue;
            node.FindProperty("_minToolTier").intValue = 1;
            node.FindProperty("_shrinkOnHit").boolValue = false;
            SerializedProperty drops = node.FindProperty("_drops");
            drops.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                SerializedProperty drop = drops.GetArrayElementAtIndex(i);
                drop.FindPropertyRelative("_item").objectReferenceValue = log.FindProperty("_drops").GetArrayElementAtIndex(0).FindPropertyRelative("_item").objectReferenceValue;
                drop.FindPropertyRelative("_amount").intValue = 1;
                drop.FindPropertyRelative("_chance").floatValue = i == 0 ? 1f : 0.5f;
            }

            node.ApplyModifiedPropertiesWithoutUndo();

            var root = new GameObject("YoungSpruce_WoodNode");
            try
            {
                var group = root.AddComponent<LODGroup>();
                var levels = new LOD[2];
                for (int i = 0; i < 2; i++)
                {
                    Renderer source = lods[i + 1].renderers[0];
                    var child = new GameObject("LOD" + i);
                    child.transform.SetParent(root.transform, false);
                    child.AddComponent<MeshFilter>().sharedMesh = PointedTop(Baked(grown, source, i == 0 ? "YoungSpruce_Near" : "YoungSpruce", 0f));
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = source.sharedMaterials;
                    levels[i] = new LOD(i == 0 ? 0.5f : 0.06f, new Renderer[] { renderer });
                }

                group.SetLODs(levels);
                group.fadeMode = LODFadeMode.CrossFade;
                group.RecalculateBounds();
                // Wider than the thin trunk, so that an axe finds it.
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.radius = 0.8f;
                capsule.height = 11f;
                capsule.center = new Vector3(0f, 5.5f, 0f);
                var resource = new SerializedObject(root.AddComponent<ResourceNode>());
                resource.FindProperty("_definition").objectReferenceValue = definition;
                resource.ApplyModifiedPropertiesWithoutUndo();
                root.AddComponent<YieldToBuildings>();
                return PrefabUtility.SaveAsPrefabAsset(root, YoungPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>The grown spruce gets the pointed top too - from a distance its stick stood out against the sky.
        /// Only the meshes of its prefab are swapped for NAV copies; the pack's own model stays as it is.</summary>
        private static void PointGrownSpruce()
        {
            string path = AssetDatabase.GetAssetPath(Source("UNS_Spruce_WoodNode"));
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                LOD[] lods = root.GetComponent<LODGroup>().GetLODs();
                for (int i = 0; i < 3; i++)
                {
                    Renderer renderer = lods[i].renderers[0];
                    var filter = renderer.GetComponent<MeshFilter>();
                    string name = "Spruce_Pointed_LOD" + i;
                    if (filter.sharedMesh.name == name || renderer.transform.childCount > 0)
                    {
                        continue;
                    }

                    // The child's own offset and turn are baked into the copy.
                    filter.sharedMesh = PointedTop(Baked(root, renderer, name, 0f));
                    renderer.transform.SetParent(root.transform, false);
                    renderer.transform.localPosition = Vector3.zero;
                    renderer.transform.localRotation = Quaternion.identity;
                    renderer.transform.localScale = Vector3.one;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>The pack's trunk ends in a thick cut-off stick above the needles: its top is drawn together
        /// to a point just inside them.</summary>
        private static Mesh PointedTop(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            float needles = float.MinValue;
            foreach (int i in mesh.GetTriangles(0))
            {
                needles = Mathf.Max(needles, vertices[i].y);
            }

            var top = new HashSet<int>();
            Vector3 centre = Vector3.zero;
            foreach (int i in mesh.GetTriangles(1))
            {
                if (vertices[i].y > needles - 0.9f && top.Add(i))
                {
                    centre += vertices[i];
                }
            }

            if (top.Count > 0)
            {
                centre /= top.Count;
                foreach (int i in top)
                {
                    vertices[i] = new Vector3(centre.x, needles - 0.5f, centre.z);
                }
            }

            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Adds the young spruces to a biome's resources (last, and Late: older saved ids stay), or takes them out.</summary>
        private static void PlantYoungSpruces(BiomeDefinition biome, GameObject prefab, float density, SpawnPattern pattern = SpawnPattern.Anywhere)
        {
            Plant(biome, prefab, pattern, density, 5.5f, new Vector2(0.12f, 0.33f), 1.6f);
        }

        private const string StructurePath = "Assets/NAV/ScriptableObjects/World/ForestStructure.asset";

        private static void BuildStructure(BiomeDefinition forest, BiomeDefinition dense, BiomeDefinition grove)
        {
            var structure = AssetDatabase.LoadAssetAtPath<ForestStructureProfile>(StructurePath);
            if (structure == null)
            {
                structure = ScriptableObject.CreateInstance<ForestStructureProfile>();
                AssetDatabase.CreateAsset(structure, StructurePath);
            }

            var serialized = new SerializedObject(structure);
            serialized.FindProperty("_betweenGroups").floatValue = 0.62f;
            serialized.FindProperty("_gladeBelow").floatValue = 0.2f;
            serialized.FindProperty("_atEdge").floatValue = 0.6f;
            SerializedProperty woods = serialized.FindProperty("_woods");
            var entries = new (BiomeDefinition biome, float strength)[] { (forest, 1f), (dense, 0.4f), (grove, 0.4f) };
            woods.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                woods.GetArrayElementAtIndex(i).FindPropertyRelative("Biome").objectReferenceValue = entries[i].biome;
                woods.GetArrayElementAtIndex(i).FindPropertyRelative("Strength").floatValue = entries[i].strength;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<WorldGenerationSettings>(SettingsPath));
            settings.FindProperty("_forestStructure").objectReferenceValue = structure;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Plant(BiomeDefinition biome, GameObject prefab, SpawnPattern pattern, float density, float spacing, Vector2 scale, float clearance)
        {
            var serialized = new SerializedObject(biome);
            SerializedProperty spawns = serialized.FindProperty("_resourceSpawns");
            int index = -1;
            for (int i = 0; i < spawns.arraySize; i++)
            {
                SerializedProperty known = spawns.GetArrayElementAtIndex(i);
                if (known.FindPropertyRelative("_late").boolValue && known.FindPropertyRelative("_prefab").objectReferenceValue == prefab)
                {
                    index = i;
                }
            }

            if (index < 0)
            {
                index = spawns.arraySize++;
            }

            SerializedProperty spawn = spawns.GetArrayElementAtIndex(index);
            spawn.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
            spawn.FindPropertyRelative("_density").floatValue = density;
            spawn.FindPropertyRelative("_minSpacing").floatValue = spacing;
            spawn.FindPropertyRelative("_scale").vector2Value = scale;
            spawn.FindPropertyRelative("_heightAboveWater").vector2Value = new Vector2(0.5f, 1000f);
            spawn.FindPropertyRelative("_clearance").floatValue = clearance;
            spawn.FindPropertyRelative("_pattern").intValue = (int)pattern;
            spawn.FindPropertyRelative("_late").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Mesh[] Plants(params string[] names)
        {
            var meshes = new Mesh[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}Prefabs/{names[i]}.prefab");
                meshes[i] = Baked(prefab, prefab.GetComponentInChildren<MeshRenderer>(), names[i], NormalsUp);
            }

            return meshes;
        }

        private static Mesh Baked(GameObject prefab, Renderer renderer, string name, float normalsUp)
        {
            Mesh source = renderer.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 matrix = prefab.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            string path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            mesh = created ? new Mesh() : mesh;
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = source.indexFormat;
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
                normals[i] = Vector3.Slerp(normalMatrix.MultiplyVector(normals[i]).normalized, Vector3.up, normalsUp).normalized;
                if (i < tangents.Length)
                {
                    Vector3 t = matrix.MultiplyVector(tangents[i]);
                    t = Vector3.ProjectOnPlane(t, normals[i]).normalized;
                    tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                }
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = source.uv;
            mesh.subMeshCount = source.subMeshCount;
            for (int s = 0; s < source.subMeshCount; s++)
            {
                mesh.SetTriangles(source.GetTriangles(s), s);
            }

            mesh.RecalculateBounds();
            if (created)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material PlantMaterial(string name, string texture, Color tint)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("NAV/Undergrowth"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("NAV/Undergrowth");
            string textures = $"{Pack}Textures/Details/{texture}";
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_BaseColor.tif"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_Normal.tif"));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.4f);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.SetFloat("_NAVLeaves", 1f);
            material.SetFloat("_NAVDeciduous", 1f);
            foreach (string keyword in new[] { "_ALPHATEST_ON", "_NORMALMAP", "_NAV_LEAVES", "_NAV_DECIDUOUS", "_SPECULARHIGHLIGHTS_OFF", "_ENVIRONMENTREFLECTIONS_OFF" })
            {
                material.EnableKeyword(keyword);
            }

            material.enableInstancing = true;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
