using System.Collections.Generic;
using NAV.Gameplay.Building;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Building > Make Piece Mesh Levels (2026-12-28): turns on Unity's Mesh LODs in the import settings of the building
    /// pieces' models - the same mesh with simpler index lists, picked by its size on the screen. A log wall has 2.1 k
    /// triangles, a village is hundreds of them. Colliders keep the full mesh. Run again after adding a piece.
    /// </summary>
    internal static class PieceMeshLevels
    {
        private const int SmallestTriangles = 600;
        private const int CoarsestLevel = 3;

        [MenuItem("NAV/Building/Make Piece Mesh Levels")]
        private static void Build()
        {
            var paths = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:BuildingPieceDefinition"))
            {
                var piece = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece == null || piece.Prefab == null)
                {
                    continue;
                }

                foreach (MeshFilter filter in piece.Prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh != null && Triangles(filter.sharedMesh) >= SmallestTriangles)
                    {
                        paths.Add(AssetDatabase.GetAssetPath(filter.sharedMesh));
                    }
                }
            }

            var report = new List<string>();
            foreach (string path in paths)
            {
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                {
                    continue;
                }

                if (!importer.generateMeshLods || importer.maximumMeshLod != CoarsestLevel)
                {
                    importer.generateMeshLods = true;
                    importer.maximumMeshLod = CoarsestLevel;
                    importer.SaveAndReimport();
                }

                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Mesh mesh)
                    {
                        var counts = new List<string>();
                        for (int lod = 0; lod < mesh.lodCount; lod++)
                        {
                            long triangles = 0;
                            for (int sub = 0; sub < mesh.subMeshCount; sub++)
                            {
                                triangles += mesh.GetLod(sub, lod).indexCount / 3;
                            }

                            counts.Add(triangles.ToString());
                        }

                        report.Add($"{mesh.name}: {string.Join(" / ", counts)}");
                    }
                }
            }

            Debug.Log($"{nameof(PieceMeshLevels)}: {paths.Count} models\n" + string.Join("\n", report));
        }

        private static long Triangles(Mesh mesh)
        {
            long total = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                total += mesh.GetIndexCount(sub) / 3;
            }

            return total;
        }
    }
}
