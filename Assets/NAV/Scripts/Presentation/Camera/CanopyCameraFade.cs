using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NAV.Presentation.Camera
{
    /// <summary>
    /// Keeps the camera from looking through a wall of needles (2026-11-18, report V10): when the
    /// third-person camera ends up inside a tree's crown (an ellipsoid a bit smaller than the tree's
    /// bounds), that tree is drawn as shadow only until the camera leaves it - the screen stays clear,
    /// the shadow on the ground stays. Trees are found through their trunk colliders near the camera;
    /// what counts as a tree: a renderer taller than <see cref="_minTreeHeight"/> under the collider's
    /// root. Runs after the camera has moved (late execution order). Added by
    /// ThirdPersonCameraController.
    /// Since 2026-12-27 our own trees (NAV/TreeWind) are never hidden: the shader dissolves only their needles
    /// between the camera and the player (_NAV_CameraClear, set here), the trunk and the rest of the crown stay.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CanopyCameraFade : MonoBehaviour
    {
        private const int MaxColliders = 48;

        [Tooltip("Trees whose trunks are within this distance (m) of the camera are checked.")]
        [SerializeField, Min(1f)] private float _searchRadius = 9f;
        [Tooltip("The crown ellipsoid as a fraction of the tree's render bounds (1 = touching the bounds).")]
        [SerializeField, Range(0.3f, 1f)] private float _crownScale = 0.82f;
        [Tooltip("Renderers shorter than this (m) aren't trees (bushes, rocks).")]
        [SerializeField, Min(0.5f)] private float _minTreeHeight = 3f;

        private sealed class Tree
        {
            public Renderer[] Renderers;
            public ShadowCastingMode[] Original;
            public bool Hidden;
        }

        private static readonly int CameraClearId = Shader.PropertyToID("_NAV_CameraClear");
        // Needles are gone up to this share of the way to the player, and all there at the second one.
        private const float ClearFrom = 0.6f;
        private const float ClearTo = 0.9f;
        // Distance (m) from the player up to which it works in full (the camera's own zoom ends at 7.5), and where it is over.
        private const float FullUpTo = 8f;
        private const float NoneFrom = 14f;

        /// <summary>Who must stay visible (the camera's target).</summary>
        public Transform Target { get; set; }

        private readonly Collider[] _colliders = new Collider[MaxColliders];
        private readonly Dictionary<GameObject, Tree> _trees = new();
        private readonly HashSet<GameObject> _insideNow = new();
        private readonly List<GameObject> _drop = new();

        private void LateUpdate()
        {
            Vector3 eye = transform.position;
            float toTarget = Target != null ? Vector3.Distance(eye, Target.position) : 0f;
            // Eases out with the distance: a switch at 12 m made whole crowns appear in one frame (a trailer shot, 2026-12-29).
            float reach = toTarget * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FullUpTo, NoneFrom, toTarget)));
            Shader.SetGlobalVector(CameraClearId, new Vector4(reach * ClearFrom, reach * ClearTo, 0f, reach > 0.1f ? 1f : 0f));
            _insideNow.Clear();
            int count = Physics.OverlapSphereNonAlloc(eye, _searchRadius, _colliders, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _colliders[i];
                if (collider == null || collider.attachedRigidbody != null && !collider.attachedRigidbody.isKinematic)
                {
                    continue;
                }

                GameObject root = RootOf(collider);
                if (_insideNow.Contains(root))
                {
                    continue;
                }

                Tree tree = TreeOf(root);
                if (tree != null && Inside(tree, eye))
                {
                    _insideNow.Add(root);
                }
            }

            _drop.Clear();
            foreach (KeyValuePair<GameObject, Tree> pair in _trees)
            {
                if (pair.Key == null)
                {
                    _drop.Add(pair.Key); // felled / unloaded
                    continue;
                }

                if (pair.Value == null)
                {
                    continue; // looked at, not a tree
                }

                bool inside = _insideNow.Contains(pair.Key);
                if (inside != pair.Value.Hidden)
                {
                    SetHidden(pair.Value, inside);
                }
            }

            foreach (GameObject gone in _drop)
            {
                _trees.Remove(gone);
            }
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(CameraClearId, Vector4.zero);
            foreach (Tree tree in _trees.Values)
            {
                if (tree != null && tree.Hidden)
                {
                    SetHidden(tree, false);
                }
            }
        }

        // The object the tree's renderers hang under: the collider's own object when it carries the
        // tree (resource nodes: capsule on the root), else its parent.
        private static GameObject RootOf(Collider collider)
        {
            Transform t = collider.transform;
            return t.GetComponentInChildren<Renderer>() != null || t.parent == null ? t.gameObject : t.parent.gameObject;
        }

        private Tree TreeOf(GameObject root)
        {
            if (_trees.TryGetValue(root, out Tree known))
            {
                return known;
            }

            // Only trees: resource nodes or LOD-grouped vegetation, not walls or roofs.
            if (root.GetComponent<NAV.Gameplay.Items.ResourceNode>() == null && root.GetComponent<LODGroup>() == null)
            {
                _trees[root] = null;
                return null;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            bool tall = false;
            foreach (Renderer renderer in renderers)
            {
                if (HasDissolvingLeaves(renderer))
                {
                    _trees[root] = null;
                    return null;
                }

                if (renderer is MeshRenderer && renderer.bounds.size.y >= _minTreeHeight)
                {
                    tall = true;
                    break;
                }
            }

            Tree tree = null;
            if (tall)
            {
                tree = new Tree { Renderers = renderers, Original = new ShadowCastingMode[renderers.Length] };
                for (int i = 0; i < renderers.Length; i++)
                {
                    tree.Original[i] = renderers[i].shadowCastingMode;
                }
            }

            _trees[root] = tree; // null = looked at, not a tree
            return tree;
        }

        private static bool HasDissolvingLeaves(Renderer renderer)
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && material.IsKeywordEnabled("_NAV_LEAVES"))
                {
                    return true;
                }
            }

            return false;
        }

        private bool Inside(Tree tree, Vector3 point)
        {
            foreach (Renderer renderer in tree.Renderers)
            {
                if (renderer == null || !(renderer is MeshRenderer) || renderer.bounds.size.y < _minTreeHeight)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                Vector3 radii = bounds.extents * _crownScale;
                Vector3 d = point - bounds.center;
                float x = d.x / Mathf.Max(radii.x, 0.01f);
                float y = d.y / Mathf.Max(radii.y, 0.01f);
                float z = d.z / Mathf.Max(radii.z, 0.01f);
                if (x * x + y * y + z * z < 1f)
                {
                    return true;
                }
            }

            return false;
        }

        private static void SetHidden(Tree tree, bool hidden)
        {
            tree.Hidden = hidden;
            for (int i = 0; i < tree.Renderers.Length; i++)
            {
                Renderer renderer = tree.Renderers[i];
                if (renderer != null)
                {
                    renderer.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : tree.Original[i];
                }
            }
        }
    }
}
