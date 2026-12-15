using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>
    /// One prefab, several looks: the children named "Variant…" are alternative layouts of a
    /// point of interest (e.g. ruins with and without a trilith); on Awake every one but a single
    /// child is removed. The choice comes from the world position, so every player of the same
    /// seed sees the same layout and nothing needs saving. Children with other names stay.
    /// </summary>
    public sealed class PoiVariants : MonoBehaviour
    {
        private void Awake()
        {
            int count = 0;
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith("Variant"))
                {
                    count++;
                }
            }

            if (count < 2)
            {
                return;
            }

            Vector3 p = transform.position;
            unchecked
            {
                uint h = (uint)Mathf.RoundToInt(p.x) * 73856093u ^ (uint)Mathf.RoundToInt(p.z) * 19349663u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                int pick = (int)(h % (uint)count);

                int index = 0;
                for (int i = transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = transform.GetChild(i);
                    if (!child.name.StartsWith("Variant"))
                    {
                        continue;
                    }

                    // Children are walked backwards, so count down to match the forward index.
                    if (count - 1 - index != pick)
                    {
                        child.gameObject.SetActive(false);
                        Destroy(child.gameObject);
                    }

                    index++;
                }
            }
        }
    }
}
