using UnityEngine;

namespace NAV.Gameplay.Items
{
    /// <summary>
    /// A world-generated pickup that is sometimes a different item (2026-11-18): a loose stone that
    /// with a small chance is a flint instead - so flint can be found before the stone pickaxe
    /// (which needs the Leshy's heartwood), as the Tanning Rack in the first-steps hints needs one.
    /// The pick is a stable hash of where the pickup lies, so the same stone is a flint every time
    /// the world is built (world generation, node ids and saves are unchanged - the spawn list is
    /// not touched). The variant takes the look and collider of the item's own world prefab.
    /// </summary>
    [RequireComponent(typeof(ItemPickup))]
    public class LooseItemVariant : MonoBehaviour
    {
        [Tooltip("The item this pickup becomes (its World Prefab gives the mesh and material).")]
        [SerializeField] private ItemDefinition _item;
        [SerializeField, Min(1)] private int _quantity = 1;
        [Tooltip("Chance (0-1) that a given pickup is the variant.")]
        [SerializeField, Range(0f, 1f)] private float _chance = 0.15f;
        [Tooltip("Scale of the variant's mesh on this pickup.")]
        [SerializeField, Min(0.01f)] private float _scale = 0.8f;
        [Tooltip("Euler rotation added to the variant's mesh (e.g. lay a tall flint on its side).")]
        [SerializeField] private Vector3 _rotation = new(80f, 0f, 0f);

        private bool _applied;

        private void Start()
        {
            // Start, not Awake: the generator has put the pickup at its place by now.
            if (_applied || _item == null || Unit(transform.position) >= _chance)
            {
                return;
            }

            _applied = true;
            GetComponent<ItemPickup>().Configure(_item, _quantity);
            GameObject look = _item.WorldPrefab;
            if (look == null)
            {
                return;
            }

            var sourceFilter = look.GetComponentInChildren<MeshFilter>();
            var sourceRenderer = look.GetComponentInChildren<MeshRenderer>();
            if (sourceFilter == null || sourceRenderer == null || !TryGetComponent(out MeshFilter filter) || !TryGetComponent(out MeshRenderer meshRenderer))
            {
                return;
            }

            filter.sharedMesh = sourceFilter.sharedMesh;
            meshRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            if (TryGetComponent(out MeshCollider meshCollider))
            {
                meshCollider.sharedMesh = sourceFilter.sharedMesh;
            }

            transform.localScale *= _scale;
            transform.rotation *= Quaternion.Euler(_rotation);
        }

        private static float Unit(Vector3 position)
        {
            unchecked
            {
                uint h = (uint)Mathf.RoundToInt(position.x * 10f) * 0x9E3779B1u;
                h ^= (uint)Mathf.RoundToInt(position.z * 10f) * 0x85EBCA77u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
