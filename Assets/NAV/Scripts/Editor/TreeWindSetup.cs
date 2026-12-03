using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// Makes the world's trees and bushes sway in the wind (developer, 2026-11-30: "they stand like
    /// posts"). For every tree/bush prefab NAV spawns (TreePrefabNames, found under Assets/NAV/Prefabs)
    /// each URP Lit material on its renderers gets a NAV copy in Materials/TreeWind using the
    /// NAV/TreeWind shader (same properties, so the same look) and the prefab's renderers are pointed
    /// at the copies - the packs' own materials stay untouched (rocks, decor and the menu still use
    /// them). Crown materials (names with Leaves / Branch / Atlas / Needle) get the leaf flutter
    /// (_NAV_LEAVES); bark and wood only sway. Re-run after adding a tree prefab or re-importing a pack:
    /// copies are refreshed from their source material.
    /// </summary>
    internal static class TreeWindSetup
    {
        private const string MaterialFolder = "Assets/NAV/Materials/TreeWind";
        private const string ShaderName = "NAV/TreeWind";
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string LeavesKeyword = "_NAV_LEAVES";

        private static readonly string[] TreePrefabNames =
        {
            "UNS_Spruce_WoodNode", "AncientSpruce_WoodNode",
            "Birch_A_WoodNode", "Birch_B_WoodNode", "Birch_C_WoodNode",
            "HP_Larch_Tree_WoodNode", "HP_Cedar_Tree_03_WoodNode", "AncientLarch_WoodNode", "AncientCedar_WoodNode",
            "OldOak_WoodNode", "BogOak_WoodNode",
            "NSK_tree01_WoodNode", "NSK_tree02_WoodNode", "NSK_tree03_WoodNode", "NSK_tree04_WoodNode",
            "NSK_bush02_WoodNode", "NSK_bush03_WoodNode", "NSK_bush04_WoodNode", "NSK_bush05_WoodNode", "NSK_bush06_WoodNode",
            "NSK_bush02", "NSK_bush03", "NSK_bush04", "NSK_bush05", "NSK_bush06",
            "DeadTree_A", "DeadTree_B", "DeadTree_C",
        };

        private static readonly string[] LeafWords = { "leaves", "leaf", "branch", "atlas", "needle", "crown", "foliage" };

        [MenuItem("NAV/Visual/Set Up Tree Wind")]
        private static void SetUp()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"TreeWindSetup: shader '{ShaderName}' not found (Assets/NAV/Shaders/TreeWind.shader).");
                return;
            }

            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Materials", "TreeWind");
            }

            var copies = new Dictionary<Material, Material>();
            int prefabs = 0;
            var missing = new List<string>();
            foreach (string prefabName in TreePrefabNames)
            {
                string path = FindPrefab(prefabName);
                if (path == null)
                {
                    missing.Add(prefabName);
                    continue;
                }

                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                bool changed = false;
                foreach (Renderer renderer in contents.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is ParticleSystemRenderer)
                    {
                        continue;
                    }

                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material copy = GetWindCopy(materials[i], shader, copies);
                        if (copy != null && copy != materials[i])
                        {
                            materials[i] = copy;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        renderer.sharedMaterials = materials;
                    }
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    prefabs++;
                }

                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"TreeWindSetup: {prefabs} prefabs now use {copies.Count} NAV/TreeWind materials in {MaterialFolder}."
                      + (missing.Count > 0 ? " Not found: " + string.Join(", ", missing) : string.Empty));
        }

        private static Material GetWindCopy(Material source, Shader shader, Dictionary<Material, Material> copies)
        {
            if (source == null)
            {
                return null;
            }

            if (source.shader == shader)
            {
                return source; // already a wind material (re-run)
            }

            if (source.shader == null || source.shader.name != LitShaderName)
            {
                return null; // only Lit materials have the same properties
            }

            if (copies.TryGetValue(source, out Material known))
            {
                return known;
            }

            string path = $"{MaterialFolder}/{source.name}_Wind.mat";
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (copy == null)
            {
                copy = new Material(source);
                AssetDatabase.CreateAsset(copy, path);
            }
            else
            {
                copy.CopyPropertiesFromMaterial(source);
            }

            copy.shader = shader;
            copy.name = source.name + "_Wind";
            copy.shaderKeywords = source.shaderKeywords;
            copy.renderQueue = source.renderQueue;
            copy.enableInstancing = true;
            bool leaves = IsLeaves(source.name);
            copy.SetFloat("_NAVLeaves", leaves ? 1f : 0f);
            if (leaves)
            {
                copy.EnableKeyword(LeavesKeyword);
            }
            else
            {
                copy.DisableKeyword(LeavesKeyword);
            }

            EditorUtility.SetDirty(copy);
            copies[source] = copy;
            return copy;
        }

        private static bool IsLeaves(string materialName)
        {
            string lower = materialName.ToLowerInvariant();
            foreach (string word in LeafWords)
            {
                if (lower.Contains(word))
                {
                    return true;
                }
            }

            return false;
        }

        private static string FindPrefab(string prefabName)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{prefabName} t:Prefab", new[] { "Assets/NAV/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == prefabName)
                {
                    return path;
                }
            }

            return null;
        }
    }
}
