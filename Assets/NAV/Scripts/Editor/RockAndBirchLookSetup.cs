using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up Mossy Rocks And Birches (2026-11-18, report V3 - "единый стиль: камни со
    /// мхом, берёзы"): the PolyOne stylised rocks were pale beige and bare, the birch crowns a flat
    /// lime green that showed every facet.
    ///   - Materials/Environment/NAV_MossyRock.mat (shader NAV/MossyRock: the rock texture darker and
    ///     cooler, moss on the faces that look up) replaces "Rocks Stylized_M" on the world rocks
    ///     (Prefabs/World/SM_Rocks_03, LooseStone) and on the main menu diorama's rocks (MainMenu must be
    ///     the open scene). Items made of the same mesh (a picked-up stone, flint) keep the bare rock -
    ///     the flint lying among mossy stones is easier to spot.
    ///   - BirchLeaves: the concept's olive instead of lime, matt.
    /// The pack material is untouched. Safe to re-run.
    /// </summary>
    public static class RockAndBirchLookSetup
    {
        private const string PackRockMaterial = "Assets/PolyOne/Rocks Stylized/Materials/Rocks Stylized_M.mat";
        private const string MossyRockPath = "Assets/NAV/Materials/Environment/NAV_MossyRock.mat";
        private const string BirchLeavesPath = "Assets/NAV/Materials/Vegetation/BirchLeaves.mat";
        private static readonly string[] WorldRocks =
        {
            "Assets/NAV/Prefabs/World/SM_Rocks_03.prefab",
            "Assets/NAV/Prefabs/World/LooseStone.prefab",
        };

        public static readonly Color BirchLeafColor = new(0.45f, 0.53f, 0.21f, 1f);

        [MenuItem("NAV/Visual/Set Up Mossy Rocks And Birches")]
        public static void Run()
        {
            var packRock = AssetDatabase.LoadAssetAtPath<Material>(PackRockMaterial);
            Material mossy = BuildMossyRock(packRock);
            if (packRock == null || mossy == null)
            {
                return;
            }

            foreach (string path in WorldRocks)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (Replace(root, packRock, mossy) > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name == "MainMenu")
            {
                int changed = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    changed += Replace(root, packRock, mossy);
                }

                if (changed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            else
            {
                Debug.Log("RockAndBirchLookSetup: MainMenu isn't open - its diorama rocks were left as they are (open it and run again).");
            }

            var leaves = AssetDatabase.LoadAssetAtPath<Material>(BirchLeavesPath);
            if (leaves != null)
            {
                leaves.SetColor("_BaseColor", BirchLeafColor);
                if (leaves.HasProperty("_Smoothness"))
                {
                    leaves.SetFloat("_Smoothness", 0.08f);
                }

                EditorUtility.SetDirty(leaves);
            }
            else
            {
                Debug.LogError($"RockAndBirchLookSetup: {BirchLeavesPath} not found.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("RockAndBirchLookSetup: mossy rocks and olive birches set up.");
        }

        private static Material BuildMossyRock(Material packRock)
        {
            Shader shader = Shader.Find("NAV/MossyRock");
            if (shader == null || packRock == null)
            {
                Debug.LogError("RockAndBirchLookSetup: shader NAV/MossyRock or the pack's rock material is missing.");
                return null;
            }

            string folder = System.IO.Path.GetDirectoryName(MossyRockPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Materials", "Environment");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MossyRockPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MossyRockPath);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", packRock.GetTexture("_BaseMap"));
            material.SetTextureScale("_BaseMap", packRock.GetTextureScale("_BaseMap"));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static int Replace(GameObject root, Material from, Material to)
        {
            int changed = 0;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool any = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == from)
                    {
                        materials[i] = to;
                        any = true;
                    }
                }

                if (any)
                {
                    renderer.sharedMaterials = materials;
                    changed++;
                }
            }

            return changed;
        }
    }
}
