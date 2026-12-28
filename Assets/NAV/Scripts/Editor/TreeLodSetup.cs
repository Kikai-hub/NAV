using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using NAV.World.Generation;

namespace NAV.Editor
{
    /// <summary>
    /// Four detail levels for the world's trees (developer, 2026-11-30: "trees have no LODs - 4 levels,
    /// the farthest an impostor"). For each tree prefab with a baked impostor (ImpostorSet):
    ///   LOD0 - the model as it is;
    ///   LOD1, LOD2 - the pack's own lower LODs where the model has them (UNS spruces, HP larch/cedar),
    ///          otherwise meshes simplified by Unity's MeshLodUtility (each level about half the
    ///          triangles of the previous) - saved in Art/TreeLods, same materials (wind included);
    ///   LOD3 - the tree's impostor: a quad with its NAV/Impostor material (the same 8-view atlas the far
    ///          plane draws), no shadows; it stays until the chunk unloads and the far plane takes over.
    /// A LODGroup on the prefab root switches them by screen height (Thresholds, divided by the quality
    /// level's LOD bias - 2 on "PC"), cross-fading between the mesh levels. The pack's own LOD renderers
    /// that aren't used are switched off; earlier NAV_LOD children are rebuilt. Re-run after adding a tree,
    /// re-baking impostors or changing the materials (run Set Up Tree Wind first).
    /// Trees without an impostor (bog oak) get LOD0-LOD2 and are culled at the impostor threshold.
    /// </summary>
    internal static class TreeLodSetup
    {
        private const string MeshFolder = "Assets/NAV/Art/TreeLods";
        private const string ImpostorSetPath = "Assets/NAV/ScriptableObjects/World/TreeImpostors.asset";
        private const string ChildPrefix = "NAV_LOD";

        // Screen-relative heights where LOD0 -> 1, 1 -> 2, 2 -> impostor and impostor -> culled hand
        // over, before the LOD bias (x2 on PC): a 17 m spruce goes to LOD1 at ~30 m, LOD2 ~60 m,
        // impostor ~100 m; a 31 m ancient spruce at ~55 / 105 / 190 m (the first try - 40 / 80 / 160 m
        // for the spruce - left the dense forest at 45 ms in the editor; the mist there hides the swap).
        // 2026-12-28: LOD2 from ~35 m on instead of ~45 (0.5 -> 0.65).
        private static readonly float[] Thresholds = { 1.0f, 0.65f, 0.28f, 0.004f };

        private static readonly string[] TreePrefabNames =
        {
            "UNS_Spruce_WoodNode", "AncientSpruce_WoodNode",
            "Birch_A_WoodNode", "Birch_B_WoodNode", "Birch_C_WoodNode",
            "HP_Larch_Tree_WoodNode", "HP_Cedar_Tree_03_WoodNode", "AncientLarch_WoodNode", "AncientCedar_WoodNode",
            "OldOak_WoodNode", "BogOak_WoodNode",
            "NSK_tree01_WoodNode", "NSK_tree02_WoodNode", "NSK_tree03_WoodNode", "NSK_tree04_WoodNode",
        };

        [MenuItem("NAV/World/Build Tree LODs")]
        private static void Build()
        {
            var impostors = AssetDatabase.LoadAssetAtPath<ImpostorSet>(ImpostorSetPath);
            if (impostors == null)
            {
                string guid = FirstGuid("t:ImpostorSet");
                impostors = guid != null ? AssetDatabase.LoadAssetAtPath<ImpostorSet>(AssetDatabase.GUIDToAssetPath(guid)) : null;
            }

            if (impostors == null)
            {
                Debug.LogError("TreeLodSetup: no ImpostorSet asset - bake the impostors first (NAV > World > Bake Tree Impostors).");
                return;
            }

            if (!AssetDatabase.IsValidFolder(MeshFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Art", "TreeLods");
            }

            var report = new List<string>();
            foreach (string prefabName in TreePrefabNames)
            {
                string path = FindPrefab(prefabName);
                if (path == null)
                {
                    report.Add(prefabName + ": not found");
                    continue;
                }

                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Material impostor = impostors.Find(asset);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    report.Add(prefabName + ": " + BuildLods(root, prefabName, impostor) + ShadowProxy(root));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("TreeLodSetup:\n" + string.Join("\n", report));
        }

        private static string BuildLods(GameObject root, string prefabName, Material impostor)
        {
            // Our own children from an earlier run go first.
            var old = new List<GameObject>();
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith(ChildPrefix))
                {
                    old.Add(child.gameObject);
                }
            }

            foreach (GameObject child in old)
            {
                Object.DestroyImmediate(child);
            }

            // The pack's LOD levels, by the models' "..._LOD<n>" names (UNS, HP) - not by a LODGroup,
            // which this tool overwrites, so a re-run sees the same levels. No such names = one level.
            var byLevel = new SortedDictionary<int, List<Renderer>>();
            var all = new List<Renderer>();
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                all.Add(renderer);
                var match = System.Text.RegularExpressions.Regex.Match(renderer.name, @"_LOD(\d+)$");
                if (match.Success)
                {
                    int n = int.Parse(match.Groups[1].Value);
                    if (!byLevel.TryGetValue(n, out List<Renderer> list))
                    {
                        byLevel[n] = list = new List<Renderer>();
                    }

                    list.Add(renderer);
                }
            }

            var packLevels = new List<Renderer[]>();
            foreach (List<Renderer> list in byLevel.Values)
            {
                packLevels.Add(list.ToArray());
            }

            if (packLevels.Count == 0)
            {
                packLevels.Add(all.ToArray());
            }

            // One working LODGroup, on the root: a pack's group on a nested model is switched off.
            foreach (LODGroup nested in root.GetComponentsInChildren<LODGroup>(true))
            {
                if (nested.gameObject != root)
                {
                    nested.enabled = false;
                }
            }

            Renderer[] lod0 = packLevels[0];
            var levels = new List<Renderer[]> { lod0 };
            string[] sources = { "model", "", "" };
            var usedPack = new HashSet<int> { 0 };
            long baseTriangles = Triangles(lod0);
            int nextPack = 1;
            for (int level = 1; level <= 2; level++)
            {
                // A pack level counts if it is a real simplification of the model: at most ~1.3x the
                // target share (LOD1 50 %, LOD2 25 %) and at least 10 % - the HP models' "LOD1" is an
                // 8-triangle billboard card, which is no LOD1. Otherwise the level is generated.
                float target = level == 1 ? 0.5f : 0.25f;
                int chosen = -1;
                for (int i = nextPack; i < packLevels.Count; i++)
                {
                    float share = baseTriangles > 0 ? Triangles(packLevels[i]) / (float)baseTriangles : 0f;
                    if (share >= 0.1f && share <= target * 1.3f)
                    {
                        chosen = i;
                        break;
                    }
                }

                if (chosen >= 0)
                {
                    levels.Add(packLevels[chosen]);
                    usedPack.Add(chosen);
                    nextPack = chosen + 1;
                    sources[level] = $"pack LOD{chosen} ({Triangles(packLevels[chosen])} tris)";
                }
                else
                {
                    Renderer[] simplified = Simplified(lod0, prefabName, level);
                    levels.Add(simplified);
                    sources[level] = $"generated ({Triangles(simplified)} tris)";
                }
            }

            // Pack levels we don't use are switched off - outside the LODGroup they'd always draw.
            for (int i = 1; i < packLevels.Count; i++)
            {
                foreach (Renderer renderer in packLevels[i])
                {
                    renderer.enabled = usedPack.Contains(i);
                }
            }

            Renderer impostorRenderer = impostor != null ? CreateImpostor(root, lod0, prefabName, impostor) : null;

            var lods = new List<LOD>();
            for (int i = 0; i < 3; i++)
            {
                lods.Add(new LOD(Thresholds[i], levels[i]));
            }

            if (impostorRenderer != null)
            {
                lods.Add(new LOD(Thresholds[3], new[] { impostorRenderer }));
            }
            else
            {
                // No impostor: LOD2 lasts until the impostor's threshold, then culled.
                lods[2] = new LOD(Thresholds[3], levels[2]);
            }

            LODGroup group = root.GetComponent<LODGroup>();
            if (group == null)
            {
                group = root.AddComponent<LODGroup>();
            }

            group.SetLODs(lods.ToArray());
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.RecalculateBounds();
            return $"LOD0 {baseTriangles} tris, LOD1 {sources[1]}, LOD2 {sources[2]}, LOD3 {(impostorRenderer != null ? "impostor" : "none (culled)")}, size {group.size:F1}";
        }

        [MenuItem("NAV/World/Build Tree Shadow Proxies")]
        private static void BuildShadowProxies()
        {
            var report = new List<string>();
            foreach (string prefabName in TreePrefabNames)
            {
                string path = FindPrefab(prefabName);
                if (path == null)
                {
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    string done = ShadowProxy(root);
                    if (done.Length > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        report.Add(prefabName + done);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("TreeLodSetup shadow proxies:\n" + string.Join("\n", report));
        }

        /// <summary>Near trees cast the shadow of their LOD2 (2026-12-28): a spruce's own 9.7 k triangles went into every shadow
        /// cascade, and on the ground nobody can tell. Only where LOD0 or LOD1 has at least 1.6x LOD2's triangles.</summary>
        private static string ShadowProxy(GameObject root)
        {
            const string proxyName = ChildPrefix + "_Shadow";
            var group = root.GetComponent<LODGroup>();
            if (group == null)
            {
                return "";
            }

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child != null && child.name == proxyName)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            LOD[] lods = group.GetLODs();
            for (int i = 0; i < lods.Length; i++)
            {
                lods[i].renderers = System.Array.FindAll(lods[i].renderers, r => r != null);
            }

            if (lods.Length < 3 || Triangles(lods[0].renderers) < Triangles(lods[2].renderers) * 1.6f)
            {
                return "";
            }

            var proxies = new List<Renderer>();
            foreach (Renderer source in lods[2].renderers)
            {
                var child = new GameObject(proxyName);
                child.transform.SetParent(source.transform.parent, false);
                child.transform.localPosition = source.transform.localPosition;
                child.transform.localRotation = source.transform.localRotation;
                child.transform.localScale = source.transform.localScale;
                child.layer = source.gameObject.layer;
                child.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                proxies.Add(renderer);
            }

            for (int i = 0; i < 2; i++)
            {
                foreach (Renderer renderer in lods[i].renderers)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                var with = new List<Renderer>(lods[i].renderers);
                with.AddRange(proxies);
                lods[i].renderers = with.ToArray();
            }

            // The heavy trees go to their light model a little earlier.
            lods[1].screenRelativeTransitionHeight = Thresholds[1];
            group.SetLODs(lods);
            return $", shadow of LOD2 ({Triangles(proxies.ToArray())} tris)";
        }

        private static long Triangles(Renderer[] renderers)
        {
            long total = 0;
            foreach (Renderer renderer in renderers)
            {
                var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                {
                    total += filter.sharedMesh.GetIndexCount(sub) / 3;
                }
            }

            return total;
        }

        // A copy of each LOD0 renderer with the level's simplified mesh (MeshLodUtility level = level).
        private static Renderer[] Simplified(Renderer[] lod0, string prefabName, int level)
        {
            var result = new List<Renderer>();
            for (int r = 0; r < lod0.Length; r++)
            {
                var source = lod0[r];
                var filter = source.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                Mesh mesh = SimplifiedMesh(filter.sharedMesh, $"{prefabName}_{r}_LOD{level}", level, source.sharedMaterials);
                var child = new GameObject($"{ChildPrefix}{level}_{source.name}");
                child.transform.SetParent(source.transform.parent, false);
                child.transform.localPosition = source.transform.localPosition;
                child.transform.localRotation = source.transform.localRotation;
                child.transform.localScale = source.transform.localScale;
                child.layer = source.gameObject.layer;
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                renderer.shadowCastingMode = source.shadowCastingMode;
                renderer.receiveShadows = source.receiveShadows;
                result.Add(renderer);
            }

            return result.ToArray();
        }

        private static Mesh SimplifiedMesh(Mesh source, string assetName, int level, Material[] materials)
        {
            Mesh generated = Object.Instantiate(source);
            MeshLodUtility.GenerateMeshLods(generated, level + 1);
            int lod = Mathf.Min(level, generated.lodCount - 1);

            // Written straight into the existing asset (2026-12-06): CopySerialized left the editor drawing the old
            // geometry from the GPU, so a rebuild showed nothing until a restart.
            string path = $"{MeshFolder}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear();
            mesh.name = assetName;
            mesh.indexFormat = source.indexFormat;
            mesh.vertices = source.vertices;
            mesh.normals = source.normals;
            mesh.tangents = source.tangents;
            mesh.colors32 = source.colors32;
            // UVs keep their own width (2026-12-06): written as 4D, a 2D channel read zw = 0 instead of (0, 1), and the
            // tree shader's leaves went white / thin on the generated levels.
            var uv2 = new List<Vector2>();
            var uv3 = new List<Vector3>();
            var uv4 = new List<Vector4>();
            for (int channel = 0; channel < 4; channel++)
            {
                var attribute = (UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + channel);
                if (!source.HasVertexAttribute(attribute))
                {
                    continue;
                }

                switch (source.GetVertexAttributeDimension(attribute))
                {
                    case 2: source.GetUVs(channel, uv2); mesh.SetUVs(channel, uv2); break;
                    case 3: source.GetUVs(channel, uv3); mesh.SetUVs(channel, uv3); break;
                    default: source.GetUVs(channel, uv4); mesh.SetUVs(channel, uv4); break;
                }
            }

            // The decimator works on the whole mesh, so a small part could vanish (2026-12-06, developer: "trunks or
            // leaves disappear at some distances" - birch trunks 408 -> 12 triangles, NSK crowns -> 0). Each part
            // keeps at least MinShare of its own triangles: the coarsest generated level that still has them, or
            // the full part.
            float minShare = level <= 1 ? 0.45f : 0.25f;
            mesh.subMeshCount = source.subMeshCount;
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int sourceTriangles = (int)source.GetSubMesh(sub).indexCount / 3;
                int[] indices = source.GetIndices(sub);
                // Leaves are never decimated (2026-12-06): collapsing the birch's crown blobs smeared their UVs white, and thinning
                // leaf cards left the oaks bare a few dozen metres away - the impostor level is where the crown gets cheap.
                bool leaves = sub < materials.Length && materials[sub] != null && materials[sub].name.Contains("Lea");
                for (int l = leaves ? 0 : lod; l >= 1; l--)
                {
                    int[] candidate = generated.GetIndices(sub, l, true);
                    if (candidate.Length / 3 >= Mathf.CeilToInt(sourceTriangles * minShare))
                    {
                        indices = candidate;
                        break;
                    }
                }

                mesh.SetIndices(indices, MeshTopology.Triangles, sub, false);
            }

            mesh.RecalculateBounds();
            Object.DestroyImmediate(generated);

            if (existing != null)
            {
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // The impostor level: a unit quad (x -0.5..0.5, y 0..1 - NAV/Impostor stretches it to the baked
        // size and turns it to the camera) at the root's pivot, with bounds = the tree's, so culling and
        // the LODGroup see the whole tree.
        private static Renderer CreateImpostor(GameObject root, Renderer[] lod0, string prefabName, Material impostor)
        {
            Bounds local = default;
            bool any = false;
            foreach (Renderer renderer in lod0)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                Bounds b = filter.sharedMesh.bounds;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                foreach (Vector3 corner in Corners(b))
                {
                    Vector3 p = toRoot.MultiplyPoint3x4(corner);
                    if (!any)
                    {
                        local = new Bounds(p, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        local.Encapsulate(p);
                    }
                }
            }

            string path = $"{MeshFolder}/{prefabName}_ImpostorQuad.asset";
            var quad = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (quad == null)
            {
                quad = new Mesh();
                AssetDatabase.CreateAsset(quad, path);
            }

            quad.Clear();
            quad.name = prefabName + "_ImpostorQuad";
            quad.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            // A cube around the tree whatever way the quad turns.
            float half = Mathf.Max(local.extents.x, local.extents.z);
            quad.bounds = new Bounds(new Vector3(0f, local.center.y, 0f), new Vector3(half * 2f, local.size.y, half * 2f));
            EditorUtility.SetDirty(quad);

            var child = new GameObject(ChildPrefix + "3_Impostor");
            child.transform.SetParent(root.transform, false);
            child.layer = lod0.Length > 0 ? lod0[0].gameObject.layer : root.layer;
            child.AddComponent<MeshFilter>().sharedMesh = quad;
            var meshRenderer = child.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = impostor;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return meshRenderer;
        }

        private static IEnumerable<Vector3> Corners(Bounds b)
        {
            for (int i = 0; i < 8; i++)
            {
                yield return new Vector3(
                    (i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y,
                    (i & 4) == 0 ? b.min.z : b.max.z);
            }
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

        private static string FirstGuid(string filter)
        {
            string[] guids = AssetDatabase.FindAssets(filter);
            return guids.Length > 0 ? guids[0] : null;
        }
    }
}
