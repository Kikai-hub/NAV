using NAV.Core;
using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>
    /// On nodes added to worlds that already have saves (young spruces, 2026-12-27): one that would stand inside
    /// something the player had built there steps aside. Buildings and chunks load in no fixed order, so it looks
    /// again whenever pieces were added during its first seconds. Hidden, not gathered: nothing is saved.
    /// </summary>
    public class YieldToBuildings : MonoBehaviour
    {
        private const float WatchSeconds = 12f;
        private const float Reach = 8f;

        private float _margin = 0.4f;

        private int _seen = -1;
        private float _until;

        /// <summary>For something larger than a tree (ruins): how near its middle a building may stand.</summary>
        public void Watch(float margin) => _margin = margin;

        private void Start()
        {
            _until = Time.time + WatchSeconds;
            InvokeRepeating(nameof(Look), 0f, 1f);
        }

        private void Look()
        {
            if (Time.time > _until)
            {
                CancelInvoke();
                return;
            }

            if (_seen == GrassBlockers.Version)
            {
                return;
            }

            _seen = GrassBlockers.Version;
            Vector3 here = transform.position;
            foreach (Transform piece in GrassBlockers.All)
            {
                if (piece == null || (piece.position - here).sqrMagnitude > (Reach + _margin) * (Reach + _margin))
                {
                    continue;
                }

                foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
                {
                    Bounds box = collider.bounds;
                    if (!collider.isTrigger && here.x > box.min.x - _margin && here.x < box.max.x + _margin
                        && here.z > box.min.z - _margin && here.z < box.max.z + _margin && box.min.y < here.y + 4f && box.max.y > here.y - 1f)
                    {
                        CancelInvoke();
                        gameObject.SetActive(false);
                        return;
                    }
                }
            }
        }
    }
}
