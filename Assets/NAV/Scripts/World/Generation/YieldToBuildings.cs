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
        private const float Margin = 0.4f;

        private int _seen = -1;
        private float _until;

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
                if (piece == null || (piece.position - here).sqrMagnitude > Reach * Reach)
                {
                    continue;
                }

                foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
                {
                    Bounds box = collider.bounds;
                    if (!collider.isTrigger && here.x > box.min.x - Margin && here.x < box.max.x + Margin
                        && here.z > box.min.z - Margin && here.z < box.max.z + Margin && box.min.y < here.y + 4f && box.max.y > here.y - 1f)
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
