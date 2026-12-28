using System;
using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>
    /// Seats every stone of a place of interest on the ground under it (developer, 2026-12-28: "the ruins float"). A layout is made
    /// flat and stood at one height, so on the slightest slope the lower stones hung in the air. What lies (altars, ring stones)
    /// follows the slope; what stands keeps upright. Then each goes down until its whole foot is below the ground.
    /// WorldGenerator calls Settle right after spawning; the ground is a function of the seed, so all players see the same.
    /// </summary>
    public sealed class PoiGrounding : MonoBehaviour
    {
        [Tooltip("How deep (m) the highest corner of a standing stone's foot goes below the ground.")]
        [SerializeField, Min(0f)] private float _standingDepth = 0.12f;
        [Tooltip("The same for lying ones.")]
        [SerializeField, Min(0f)] private float _lyingDepth = 0.06f;
        [Tooltip("Lower than this share of its width - it lies.")]
        [SerializeField, Range(0.1f, 1f)] private float _lyingShare = 0.6f;
        [Tooltip("Lying stones lean at most this much (degrees).")]
        [SerializeField, Range(0f, 60f)] private float _maxLean = 35f;

        // Points across the foot, from edge to edge.
        private const int Samples = 4;

        public void Settle(Func<float, float, float> groundHeight)
        {
            foreach (MeshFilter piece in GetComponentsInChildren<MeshFilter>())
            {
                if (piece.sharedMesh != null)
                {
                    Settle(piece.transform, piece.sharedMesh.bounds, groundHeight);
                }
            }
        }

        private void Settle(Transform piece, Bounds mesh, Func<float, float, float> groundHeight)
        {
            Vector3 size = Vector3.Scale(mesh.size, piece.lossyScale);
            bool lies = size.y < Mathf.Max(size.x, size.z) * _lyingShare;
            if (lies)
            {
                Lean(piece, mesh, groundHeight);
            }

            // Down (or up) until the point of the foot that is highest above its ground is Depth below it.
            float above = float.MinValue;
            for (int i = 0; i <= Samples; i++)
            {
                for (int j = 0; j <= Samples; j++)
                {
                    Vector3 foot = Foot(piece, mesh, i / (float)Samples, j / (float)Samples);
                    above = Mathf.Max(above, foot.y - groundHeight(foot.x, foot.z));
                }
            }

            piece.position += Vector3.down * (above + (lies ? _lyingDepth : _standingDepth));
        }

        private void Lean(Transform piece, Bounds mesh, Func<float, float, float> groundHeight)
        {
            Vector3 OnGround(float u, float v)
            {
                Vector3 foot = Foot(piece, mesh, u, v);
                foot.y = groundHeight(foot.x, foot.z);
                return foot;
            }

            Vector3 along = OnGround(1f, 0.5f) - OnGround(0f, 0.5f);
            Vector3 across = OnGround(0.5f, 1f) - OnGround(0.5f, 0f);
            Vector3 normal = Vector3.Cross(across, along).normalized;
            if (normal.y < 0f)
            {
                normal = -normal;
            }

            float slope = Vector3.Angle(Vector3.up, normal);
            Quaternion lean = Quaternion.FromToRotation(Vector3.up, normal);
            piece.rotation = Quaternion.Slerp(Quaternion.identity, lean, slope > _maxLean ? _maxLean / slope : 1f) * piece.rotation;
        }

        private static Vector3 Foot(Transform piece, Bounds mesh, float u, float v) => piece.TransformPoint(new Vector3(
            Mathf.Lerp(mesh.min.x, mesh.max.x, u), mesh.min.y, Mathf.Lerp(mesh.min.z, mesh.max.z, v)));
    }
}
