using NAV.Gameplay.Building;
using NAV.Gameplay.Settlements;
using UnityEngine;

namespace NAV.Presentation.Settlements
{
    /// <summary>
    /// The village's future border while the chief's seat is being placed (VILLAGE_PLAN V9): a ring of the level-0
    /// radius round the build ghost, laid on the ground. Gone once it isn't the seat in hand. Purely visual.
    /// </summary>
    public class VillageRadiusRing : MonoBehaviour
    {
        private const int Points = 96;
        private const float Lift = 0.25f;

        private PlayerBuilding _building;
        private Settlement _settlement;
        private LineRenderer _line;
        private Vector3 _laidAt = new(float.MaxValue, 0f, 0f);

        private void Awake()
        {
            _settlement = GetComponent<Settlement>();
            _building = FindAnyObjectByType<PlayerBuilding>();
            _line = new GameObject("Village Radius Ring").AddComponent<LineRenderer>();
            _line.transform.SetParent(transform, false);
            _line.loop = true;
            _line.useWorldSpace = true;
            _line.positionCount = Points;
            _line.widthMultiplier = 0.2f;
            _line.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { name = "VillageRing (runtime)" };
            _line.startColor = _line.endColor = new Color(1f, 0.82f, 0.3f, 0.8f);
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.enabled = false;
        }

        private void LateUpdate()
        {
            Vector3? ghost = _building != null && _building.IsBuildModeActive ? _building.GhostPosition : null;
            BuildingPieceDefinition piece = ghost.HasValue ? _building.SelectedPiece : null;
            bool seat = piece != null && piece.Prefab != null && piece.Prefab.GetComponent<ChiefSeat>() != null
                && _settlement != null && _settlement.Definition != null && !_settlement.IsFounded;
            _line.enabled = seat;
            if (!seat || (ghost.Value - _laidAt).sqrMagnitude < 0.25f)
            {
                return;
            }

            _laidAt = ghost.Value;
            float radius = _settlement.Definition.Get(0).Radius;
            for (int i = 0; i < Points; i++)
            {
                float angle = i * Mathf.PI * 2f / Points;
                Vector3 point = _laidAt + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (Physics.Raycast(point + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                {
                    point.y = hit.point.y;
                }

                _line.SetPosition(i, point + Vector3.up * Lift);
            }
        }
    }
}
