using NAV.Gameplay.Items;
using NAV.Gameplay.Survival;
using UnityEngine;

namespace NAV.Presentation.Building
{
    /// <summary>Hangs the real look of what a CookingStation cooks from its bar, a hook for each place: raw while it
    /// cooks, the roast once it is done.</summary>
    public class CookingRackView : MonoBehaviour
    {
        // Every kind is shown about this big (m): the pickups' own sizes differ from 0.1 to 0.35.
        private const float ShownSize = 0.27f;

        [SerializeField] private CookingStation _station;
        [Tooltip("One per place: where the food's top goes. Its first child is the hook, shown while something hangs there.")]
        [SerializeField] private Transform[] _hooks;

        private ItemDefinition[] _shown;
        private GameObject[] _food;

        private void Awake()
        {
            if (_station == null || _hooks == null || _hooks.Length < _station.PlaceCount)
            {
                Debug.LogError($"{nameof(CookingRackView)} on '{name}' needs its Station and a hook for each of its places.", this);
                enabled = false;
                return;
            }

            _shown = new ItemDefinition[_station.PlaceCount];
            _food = new GameObject[_station.PlaceCount];
        }

        private void OnEnable() => _station.Changed += Refresh;

        private void OnDisable() => _station.Changed -= Refresh;

        private void Refresh()
        {
            for (int i = 0; i < _shown.Length; i++)
            {
                ItemDefinition item = _station.ItemAt(i);
                if (item == _shown[i])
                {
                    continue;
                }

                _shown[i] = item;
                if (_food[i] != null)
                {
                    Destroy(_food[i]);
                }

                _food[i] = item != null ? Hang(item, _hooks[i]) : null;
                _hooks[i].GetChild(0).gameObject.SetActive(item != null);
            }
        }

        /// <summary>The item's model alone (no body, no pickup), its longest side down, its top at the hook.</summary>
        public static GameObject Hang(ItemDefinition item, Transform hook)
        {
            var food = new GameObject(item.Id);
            food.transform.SetParent(hook, false);
            Matrix4x4 toRoot = item.WorldPrefab.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            bool any = false;
            foreach (MeshRenderer source in item.WorldPrefab.GetComponentsInChildren<MeshRenderer>())
            {
                if (!source.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                {
                    continue;
                }

                Matrix4x4 local = toRoot * source.transform.localToWorldMatrix;
                var part = new GameObject(source.name);
                part.transform.SetParent(food.transform, false);
                part.transform.SetLocalPositionAndRotation(local.GetPosition(), local.rotation);
                part.transform.localScale = local.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 at = local.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1)));
                    if (any)
                    {
                        bounds.Encapsulate(at);
                    }
                    else
                    {
                        bounds = new Bounds(at, Vector3.zero);
                        any = true;
                    }
                }
            }

            Vector3 size = bounds.size;
            float longest = Mathf.Max(size.x, size.y, size.z, 0.01f);
            Quaternion turn = size.x >= longest ? Quaternion.Euler(0f, 0f, 90f) : size.z >= longest ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            float scale = ShownSize / longest;
            food.transform.localRotation = turn;
            food.transform.localScale = Vector3.one * scale;
            food.transform.localPosition = Vector3.down * (ShownSize * 0.5f) - turn * (bounds.center * scale);
            return food;
        }

        public void EditorConfigure(CookingStation station, Transform[] hooks)
        {
            _station = station;
            _hooks = hooks;
        }
    }
}
