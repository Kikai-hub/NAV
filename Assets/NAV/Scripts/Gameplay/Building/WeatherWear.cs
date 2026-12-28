using NAV.World.Weather;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// Rain wears down wood that stands in the open (B4, 2026-12-28): every minute of rain a share of the health of
    /// each piece that rots (BuildingPieceDefinition Rots In Rain) with nothing built above it - never below half, so
    /// rain alone breaks nothing. Roofs, fences and bog oak don't rot. Makes itself; does its round a few pieces a
    /// frame.
    /// </summary>
    public class WeatherWear : MonoBehaviour
    {
        public const float RainSeconds = 60f;
        public const float WearShare = 0.05f;
        public const float LeastShare = 0.5f;
        private const int PiecesPerFrame = 30;
        private const float CoverHeight = 25f;

        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private WeatherSystem _weather;
        private float _rained;
        private int _next = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var host = new GameObject(nameof(WeatherWear));
            DontDestroyOnLoad(host);
            host.AddComponent<WeatherWear>();
        }

        private void Update()
        {
            if (_next >= 0)
            {
                WearSome();
                return;
            }

            if (BuildingPiece.AllPieces.Count == 0)
            {
                return;
            }

            if (_weather == null && (Time.frameCount % 60 != 0 || (_weather = FindAnyObjectByType<WeatherSystem>()) == null))
            {
                return;
            }

            if (_weather.Current == null || _weather.Current.RainRate <= 0f)
            {
                return;
            }

            _rained += Time.deltaTime;
            if (_rained >= RainSeconds)
            {
                _rained = 0f;
                _next = 0;
            }
        }

        private void WearSome()
        {
            for (int i = 0; i < PiecesPerFrame; i++)
            {
                if (_next >= BuildingPiece.AllPieces.Count)
                {
                    _next = -1;
                    return;
                }

                BuildingPiece piece = BuildingPiece.AllPieces[_next++];
                if (piece != null && piece.Definition.RotsInRain && piece.HealthShare > LeastShare && !IsCovered(piece))
                {
                    piece.Wear(WearShare, LeastShare);
                }
            }
        }

        /// <summary>Some other piece is built above it.</summary>
        public static bool IsCovered(BuildingPiece piece)
        {
            Bounds bounds = default;
            bool any = false;
            foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
            {
                if (collider.isTrigger)
                {
                    continue;
                }

                if (any)
                {
                    bounds.Encapsulate(collider.bounds);
                }
                else
                {
                    bounds = collider.bounds;
                    any = true;
                }
            }

            if (!any)
            {
                return true;
            }

            // From inside its own top, so a roof resting on it is met too.
            var start = new Vector3(bounds.center.x, bounds.max.y - 0.05f, bounds.center.z);
            int count = Physics.RaycastNonAlloc(start, Vector3.up, Hits, CoverHeight, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                BuildingPiece above = Hits[i].collider.GetComponentInParent<BuildingPiece>();
                if (above != null && above != piece && above.IsPlaced)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
