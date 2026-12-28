using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using NAV.World.Generation.Undergrowth;

namespace NAV.Editor
{
    /// <summary>
    /// The undergrowth's far meshes (2026-12-28): a plant is a bunch of separate leaves and stalks (18-55 of them), so
    /// the copy drawn past the near patches keeps every second one, evenly around the plant and over its height, and
    /// makes it wider - the same mass of green for about half the triangles. Plants under 200 triangles stay as they are.
    /// Run again after Set Up Undergrowth changes a mesh (that menu runs it itself).
    /// </summary>
    internal static class UndergrowthThinning
    {
        private const string Folder = "Assets/NAV/Art/Undergrowth";
        private const int SmallestTriangles = 200;
        private const int FewestLeaves = 12;
        private const float Wider = 1.4f;

        [MenuItem("NAV/Visual/Thin Far Undergrowth")]
        internal static void Build()
        {
            var report = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:UndergrowthProfile"))
            {
                var profile = AssetDatabase.LoadAssetAtPath<UndergrowthProfile>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (UndergrowthLayer layer in profile.Layers)
                {
                    layer.FarMeshes = layer.Meshes.Select(m => Thinned(m, report)).ToArray();
                }

                EditorUtility.SetDirty(profile);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"{nameof(UndergrowthThinning)}:\n" + string.Join("\n", report));
        }

        private static Mesh Thinned(Mesh source, List<string> report)
        {
            if (source == null || source.subMeshCount != 1 || source.GetIndexCount(0) / 3 < SmallestTriangles)
            {
                return null;
            }

            int[] triangles = source.triangles;
            Vector3[] vertices = source.vertices;
            List<List<int>> leaves = Leaves(vertices, triangles);
            if (leaves.Count < FewestLeaves)
            {
                return null;
            }

            // Every second leaf in the order of compass, low and high ones apart: no side and no storey goes bald.
            float middle = source.bounds.center.y;
            List<(List<int> Leaf, Vector3 Centre)> ordered = leaves
                .Select(l => (l, l.Aggregate(Vector3.zero, (sum, i) => sum + vertices[i]) / l.Count))
                .OrderBy(l => l.Item2.y > middle).ThenBy(l => Mathf.Atan2(l.Item2.z, l.Item2.x)).ToList();
            var indices = new List<int>();
            for (int k = 0; k < ordered.Count; k += 2)
            {
                Vector3 centre = ordered[k].Centre;
                foreach (int i in ordered[k].Leaf.Distinct())
                {
                    Vector3 v = vertices[i];
                    vertices[i] = new Vector3(centre.x + (v.x - centre.x) * Wider, v.y, centre.z + (v.z - centre.z) * Wider);
                }

                indices.AddRange(ordered[k].Leaf);
            }

            string path = $"{Folder}/{source.name}_Far.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            Mesh copy = Object.Instantiate(source);
            copy.vertices = vertices;
            copy.SetIndices(indices, MeshTopology.Triangles, 0, true);
            copy.Optimize(); // drops nothing by itself, orders the rest for the GPU
            Compact(copy);
            copy.name = source.name + "_Far";
            if (isNew)
            {
                AssetDatabase.CreateAsset(copy, path);
                mesh = copy;
            }
            else
            {
                EditorUtility.CopySerialized(copy, mesh);
                Object.DestroyImmediate(copy);
            }

            EditorUtility.SetDirty(mesh);
            report.Add($"{source.name}: {triangles.Length / 3} -> {indices.Count / 3} triangles, {source.vertexCount} -> {mesh.vertexCount} vertices");
            return mesh;
        }

        /// <summary>The triangles' indices by connected piece (vertices at the same place count as one).</summary>
        private static List<List<int>> Leaves(Vector3[] vertices, int[] triangles)
        {
            var at = new Dictionary<Vector3Int, int>();
            var parent = new List<int>();
            var id = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3Int key = Vector3Int.RoundToInt(vertices[i] * 2000f);
                if (!at.TryGetValue(key, out int found))
                {
                    found = parent.Count;
                    parent.Add(found);
                    at[key] = found;
                }

                id[i] = found;
            }

            int Root(int x)
            {
                while (parent[x] != x)
                {
                    x = parent[x] = parent[parent[x]];
                }

                return x;
            }

            for (int t = 0; t < triangles.Length; t += 3)
            {
                parent[Root(id[triangles[t]])] = Root(id[triangles[t + 1]]);
                parent[Root(id[triangles[t + 1]])] = Root(id[triangles[t + 2]]);
            }

            var pieces = new Dictionary<int, List<int>>();
            foreach (int index in triangles)
            {
                int root = Root(id[index]);
                if (!pieces.TryGetValue(root, out List<int> piece))
                {
                    pieces[root] = piece = new List<int>();
                }

                piece.Add(index);
            }

            return pieces.Values.ToList();
        }

        /// <summary>Drops the vertices no triangle uses any more.</summary>
        private static void Compact(Mesh mesh)
        {
            int[] triangles = mesh.triangles;
            int[] used = triangles.Distinct().OrderBy(i => i).ToArray();
            var to = new Dictionary<int, int>();
            for (int i = 0; i < used.Length; i++)
            {
                to[used[i]] = i;
            }

            T[] Pick<T>(T[] all) => all.Length == 0 ? all : used.Select(i => all[i]).ToArray();
            Vector3[] vertices = Pick(mesh.vertices), normals = Pick(mesh.normals);
            Vector4[] tangents = Pick(mesh.tangents);
            Color32[] colours = Pick(mesh.colors32);
            var uvs = new List<(int Channel, int Width, Vector4[] Values)>();
            for (int channel = 0; channel < 4; channel++)
            {
                var attribute = (VertexAttribute)((int)VertexAttribute.TexCoord0 + channel);
                if (mesh.HasVertexAttribute(attribute))
                {
                    var values = new List<Vector4>();
                    mesh.GetUVs(channel, values);
                    uvs.Add((channel, mesh.GetVertexAttributeDimension(attribute), Pick(values.ToArray())));
                }
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.colors32 = colours;
            foreach ((int channel, int width, Vector4[] values) in uvs)
            {
                // Each keeps its own width: the wind shader reads what a wider one leaves in zw.
                if (width == 2) mesh.SetUVs(channel, values.Select(v => new Vector2(v.x, v.y)).ToArray());
                else if (width == 3) mesh.SetUVs(channel, values.Select(v => new Vector3(v.x, v.y, v.z)).ToArray());
                else mesh.SetUVs(channel, values);
            }

            mesh.triangles = triangles.Select(i => to[i]).ToArray();
            mesh.RecalculateBounds();
        }
    }
}
