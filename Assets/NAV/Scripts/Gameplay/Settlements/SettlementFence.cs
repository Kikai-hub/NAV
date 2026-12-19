using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.Building;

namespace NAV.Gameplay.Settlements
{
    /// <summary>
    /// The village fence (VILLAGE_PLAN V3): a ring of posts with two rails between them around the
    /// settlement's centre, following the ground, with two gates - one towards where the player
    /// stood when founding, one opposite. Not saved piece by piece: Settlement rebuilds it from its
    /// centre, radius and gate direction on load and when the level (radius) changes. Posts are
    /// skipped under water and where a placed building piece stands on the line (the fence never
    /// cuts through the player's buildings). Each span between two posts has one box collider, so
    /// the fence is a real obstacle; the gates are BuildingDoors without a BuildingPiece (the
    /// hammer can't demolish them, E opens them). Placeholder look: the post and rail are the
    /// palisade stake's mesh until the fence model exists.
    /// </summary>
    public class SettlementFence : MonoBehaviour
    {
        private const float PostSink = 0.35f;
        private const float WaterMargin = 0.15f;
        private const float SpanThickness = 0.3f;
        // How deep a post starts under the ground when the fence grows (deeper than the gate is tall).
        private const float SinkDepth = 3.6f;

        private struct Post
        {
            public Transform Transform;
            public Vector3 Position;
            public float Delay;
        }

        private readonly List<Post> _posts = new();
        private readonly List<Transform> _risers = new();
        private float _growStarted;
        private float _growSeconds;
        private bool _growing;

        private readonly List<BuildingDoor> _gates = new();

        public int PostCount => _posts.Count;

        /// <summary>An open gate within this flat distance of the point - a way in.</summary>
        public bool OpenGateNear(Vector3 point, float distance)
        {
            foreach (BuildingDoor gate in _gates)
            {
                if (gate == null || !gate.IsOpen)
                {
                    continue;
                }

                Vector3 d = gate.transform.position - point;
                d.y = 0f;
                if (d.sqrMagnitude <= distance * distance)
                {
                    return true;
                }
            }

            return false;
        }
        public int GateCount { get; private set; }

        /// <summary>Builds the ring. groundHeight(x, z) is the terrain height; waterHeight the sea
        /// level (posts below it are skipped). grow = the posts rise one after another.</summary>
        public void Build(SettlementDefinition rules, GameObject postPrefab, GameObject gatePrefab,
            Vector3 centre, float radius, float gateYaw, System.Func<float, float, float> groundHeight, float waterHeight, bool grow)
        {
            Clear();

            float circumference = 2f * Mathf.PI * radius;
            int count = Mathf.Max(8, Mathf.RoundToInt(circumference / rules.PostSpacing));
            float step = 360f / count;
            float gateHalfAngle = rules.GateWidth * 0.5f / radius * Mathf.Rad2Deg;
            float[] gateYaws = { gateYaw, gateYaw + 180f };

            // Evenly spaced yaws round the ring, except inside a gate gap; each gap's two edges get
            // posts of their own, so the gate stands between two posts.
            var yaws = new List<float>();
            for (int i = 0; i < count; i++)
            {
                float yaw = gateYaw + i * step;
                if (!InsideGate(yaw, gateYaws, gateHalfAngle + step * 0.25f))
                {
                    yaws.Add(yaw);
                }
            }

            foreach (float gate in gateYaws)
            {
                yaws.Add(gate - gateHalfAngle);
                yaws.Add(gate + gateHalfAngle);
            }

            yaws.Sort((a, b) => Mathf.Repeat(a - gateYaw, 360f).CompareTo(Mathf.Repeat(b - gateYaw, 360f)));

            Transform postRoot = new GameObject("Posts").transform;
            postRoot.SetParent(transform, false);
            var placed = new List<Vector3?>();
            for (int i = 0; i < yaws.Count; i++)
            {
                Vector3 position = PointOnRing(centre, radius, yaws[i], groundHeight);
                if (position.y < waterHeight + WaterMargin || HitsBuilding(position, rules.FenceHeight))
                {
                    placed.Add(null);
                    continue;
                }

                placed.Add(position);
                Transform post = SpawnVisual(postPrefab, postRoot, "Post");
                // The stake's mesh is 2 m tall around its pivot: stretched to the fence height plus
                // the part in the ground, its foot PostSink under the ground.
                float length = rules.FenceHeight + PostSink;
                post.localScale = new Vector3(1.1f, length / 2f, 1.1f);
                post.position = position + Vector3.up * (length * 0.5f - PostSink);
                post.rotation = Quaternion.Euler(0f, yaws[i], 0f);
                _posts.Add(new Post { Transform = post, Position = post.position, Delay = (float)i / yaws.Count });
            }

            // Rails and one collider per span, between neighbouring posts that both exist and are
            // not the two edges of one gate gap.
            for (int i = 0; i < yaws.Count; i++)
            {
                int next = (i + 1) % yaws.Count;
                if (placed[i] == null || placed[next] == null)
                {
                    continue;
                }

                float mid = yaws[i] + Mathf.DeltaAngle(yaws[i], yaws[next]) * 0.5f;
                if (InsideGate(mid, gateYaws, gateHalfAngle * 0.9f))
                {
                    continue;
                }

                AddSpan(postRoot, postPrefab, rules, placed[i].Value, placed[next].Value, (float)i / yaws.Count);
            }

            Transform gateRoot = new GameObject("Gates").transform;
            gateRoot.SetParent(transform, false);
            GateCount = 0;
            foreach (float gate in gateYaws)
            {
                Vector3 position = PointOnRing(centre, radius, gate, groundHeight);
                if (gatePrefab == null || position.y < waterHeight + WaterMargin)
                {
                    continue;
                }

                // The gate model is wide along its X: its front (Z) faces out of the village.
                Transform gateTransform = SpawnVisual(gatePrefab, gateRoot, "Gate");
                if (gateTransform.TryGetComponent(out BuildingDoor door))
                {
                    // Its leaves leave the NavMesh by themselves (BuildingDoor.Awake, plan 12.1).
                    door.DisplayNameOverride = "gate";
                    _gates.Add(door);
                }

                gateTransform.SetPositionAndRotation(position, Quaternion.LookRotation(position - new Vector3(centre.x, position.y, centre.z)));
                _posts.Add(new Post { Transform = gateTransform, Position = gateTransform.position, Delay = Mathf.Repeat(gate - gateYaw, 360f) / 360f });
                GateCount++;
            }

            _growSeconds = grow ? rules.FenceGrowSeconds : 0f;
            _growing = _growSeconds > 0f;
            _growStarted = Time.time;
            if (_growing)
            {
                foreach (Post post in _posts)
                {
                    post.Transform.position = post.Position + Vector3.down * SinkDepth;
                }
            }
        }

        public void Clear()
        {
            _growing = false;
            _posts.Clear();
            _gates.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private void Update()
        {
            if (!_growing)
            {
                return;
            }

            float elapsed = Time.time - _growStarted;
            const float RiseSeconds = 0.6f;
            bool done = true;
            foreach (Post post in _posts)
            {
                float start = post.Delay * Mathf.Max(0f, _growSeconds - RiseSeconds);
                float t = Mathf.Clamp01((elapsed - start) / RiseSeconds);
                if (t < 1f)
                {
                    done = false;
                }

                // Rises with a little overshoot, as if pushed up out of the earth.
                float eased = 1f - Mathf.Pow(1f - t, 3f) + Mathf.Sin(t * Mathf.PI) * 0.06f;
                Vector3 below = post.Position + Vector3.down * SinkDepth;
                post.Transform.position = Vector3.LerpUnclamped(below, post.Position, eased);
            }

            _growing = !done;
            if (done)
            {
                Grown?.Invoke();
            }
        }

        /// <summary>The posts have risen (only after a Build with grow) - the fence now stands
        /// where the NavMesh should see it.</summary>
        public event System.Action Grown;

        public bool IsGrowing => _growing;

        private void AddSpan(Transform parent, GameObject postPrefab, SettlementDefinition rules, Vector3 a, Vector3 b, float delay)
        {
            // Post positions are their mid-height; back down to the ground points.
            float postLift = (rules.FenceHeight + PostSink) * 0.5f - PostSink;
            Vector3 groundA = a - Vector3.up * postLift;
            Vector3 groundB = b - Vector3.up * postLift;
            Vector3 along = groundB - groundA;
            float length = along.magnitude;
            if (length < 0.1f)
            {
                return;
            }

            var span = new GameObject("Span").transform;
            span.SetParent(parent, false);
            Vector3 flat = new Vector3(along.x, 0f, along.z);
            span.SetPositionAndRotation((groundA + groundB) * 0.5f, Quaternion.LookRotation(flat.sqrMagnitude > 0.0001f ? flat : Vector3.forward));

            // One collider for the span, tall enough to cover the slope between the two posts.
            var box = span.gameObject.AddComponent<BoxCollider>();
            float rise = Mathf.Abs(groundB.y - groundA.y);
            box.center = new Vector3(0f, rules.FenceHeight * 0.5f, 0f);
            box.size = new Vector3(SpanThickness, rules.FenceHeight + rise, flat.magnitude);

            // Two rails: the stake mesh laid along the span (its long axis is Y, 2 m).
            foreach (float height in new[] { rules.FenceHeight * 0.4f, rules.FenceHeight * 0.82f })
            {
                Transform rail = SpawnVisual(postPrefab, span, "Rail");
                rail.position = (groundA + groundB) * 0.5f + Vector3.up * height;
                rail.rotation = Quaternion.LookRotation(along.normalized) * Quaternion.Euler(90f, 0f, 0f);
                rail.localScale = new Vector3(0.55f, length * 0.5f + 0.1f, 0.55f);
            }

            _posts.Add(new Post { Transform = span, Position = span.position, Delay = delay });
        }

        /// <summary>A copy of prefab's visuals only (and, for a gate, its door): no BuildingPiece,
        /// no snap points, so nothing treats it as a placed piece. Spawned inactive and cleaned
        /// before its components wake.</summary>
        private static Transform SpawnVisual(GameObject prefab, Transform parent, string name)
        {
            bool wasActive = prefab.activeSelf;
            GameObject copy;
            var holder = new GameObject("_spawn");
            holder.SetActive(false);
            copy = Instantiate(prefab, holder.transform);
            copy.name = name;

            foreach (BuildingPiece piece in copy.GetComponentsInChildren<BuildingPiece>(true))
            {
                DestroyImmediate(piece);
            }

            foreach (BuildingSnapPoint snap in copy.GetComponentsInChildren<BuildingSnapPoint>(true))
            {
                DestroyImmediate(snap.gameObject);
            }

            // A post/rail's own collider is replaced by the span's box; a gate keeps its own.
            if (copy.GetComponent<BuildingDoor>() == null)
            {
                foreach (Collider collider in copy.GetComponentsInChildren<Collider>(true))
                {
                    DestroyImmediate(collider);
                }
            }

            copy.transform.SetParent(parent, false);
            copy.SetActive(wasActive);
            Destroy(holder);
            return copy.transform;
        }

        private static Vector3 PointOnRing(Vector3 centre, float radius, float yaw, System.Func<float, float, float> groundHeight)
        {
            Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 point = centre + direction * radius;
            point.y = groundHeight(point.x, point.z);
            return point;
        }

        private static bool InsideGate(float yaw, float[] gateYaws, float halfAngle)
        {
            foreach (float gate in gateYaws)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, gate)) < halfAngle)
                {
                    return true;
                }
            }

            return false;
        }

        private static readonly Collider[] Overlaps = new Collider[16];

        private static bool HitsBuilding(Vector3 groundPoint, float height)
        {
            Vector3 centre = groundPoint + Vector3.up * (height * 0.5f + 0.2f);
            int count = Physics.OverlapBoxNonAlloc(centre, new Vector3(0.3f, height * 0.5f, 0.3f), Overlaps, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                BuildingPiece piece = Overlaps[i].GetComponentInParent<BuildingPiece>();
                if (piece != null && piece.IsPlaced)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
