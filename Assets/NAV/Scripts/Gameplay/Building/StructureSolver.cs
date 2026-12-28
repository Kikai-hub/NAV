using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>The four numbers of a building material - see StructureMaterial.</summary>
    public readonly struct StructureStrength
    {
        public readonly float Max;
        public readonly float Min;
        public readonly float LossSideways;
        public readonly float LossUpwards;

        public StructureStrength(float max, float min, float lossSideways, float lossUpwards)
        {
            Max = max;
            Min = min;
            LossSideways = lossSideways;
            LossUpwards = lossUpwards;
        }
    }

    /// <summary>A piece that touches the one being asked about: where its middle is and how well it is held.</summary>
    public readonly struct StructureNeighbour
    {
        public readonly Vector3 Centre;
        public readonly float Support;

        public StructureNeighbour(Vector3 centre, float support)
        {
            Centre = centre;
            Support = support;
        }
    }

    /// <summary>One piece of a building as the solver sees it.</summary>
    public class StructureNode
    {
        public Vector3 Centre;
        public StructureStrength Strength;
        public bool Grounded;
        public float Support;
        public readonly List<StructureNode> Neighbours = new();
        /// <summary>The list it was solved with: the same one for every piece of a building.</summary>
        public object Building;
        internal bool Queued;
    }

    /// <summary>
    /// The support of every piece of a building (B2, 2026-12-28) - numbers only, no scene, checked by NAV >
    /// Building > Run Structure Checks. No physics: support spreads from the ground through touching pieces,
    /// each taking the best it is offered:
    ///  - on the ground: its material's maximum;
    ///  - from one neighbour: what that has, less a share per metre between their middles - the upward share
    ///    from right below, the sideways one from beside or above, in between at a slant;
    ///  - between two neighbours on opposite sides: the average of both at the upward share, so a beam on two
    ///    posts reaches farther than one sticking out.
    /// It starts from nothing and only grows, so pieces can't hold each other up in a ring off the ground.
    /// </summary>
    public static class StructureSolver
    {
        private const float OppositeCosine = -0.1736f; // 100 degrees
        private const float MinFlatDistance = 0.1f;
        private const float Settled = 0.01f;

        private static readonly List<StructureNeighbour> Offers = new();

        /// <summary>What a piece here is held with, given its neighbours' support.</summary>
        public static float SupportAt(Vector3 centre, in StructureStrength strength, bool grounded, IReadOnlyList<StructureNeighbour> neighbours)
        {
            if (grounded)
            {
                return strength.Max;
            }

            float best = 0f;
            for (int i = 0; i < neighbours.Count; i++)
            {
                StructureNeighbour a = neighbours[i];
                if (a.Support <= 0f)
                {
                    continue;
                }

                Vector3 rise = centre - a.Centre;
                float distance = rise.magnitude;
                float upright = distance > 0.001f ? Mathf.Clamp01(rise.y / distance) : 0f;
                float loss = Mathf.Lerp(strength.LossSideways, strength.LossUpwards, upright);
                best = Mathf.Max(best, a.Support * Mathf.Max(0f, 1f - loss * distance));

                var flatA = new Vector2(-rise.x, -rise.z);
                if (flatA.sqrMagnitude < MinFlatDistance * MinFlatDistance)
                {
                    continue;
                }

                for (int j = i + 1; j < neighbours.Count; j++)
                {
                    StructureNeighbour b = neighbours[j];
                    var flatB = new Vector2(b.Centre.x - centre.x, b.Centre.z - centre.z);
                    if (b.Support <= 0f || flatB.sqrMagnitude < MinFlatDistance * MinFlatDistance
                        || Vector2.Dot(flatA.normalized, flatB.normalized) > OppositeCosine)
                    {
                        continue;
                    }

                    float fromA = a.Support * Mathf.Max(0f, 1f - strength.LossUpwards * distance);
                    float fromB = b.Support * Mathf.Max(0f, 1f - strength.LossUpwards * Vector3.Distance(centre, b.Centre));
                    best = Mathf.Max(best, (fromA + fromB) * 0.5f);
                }
            }

            return Mathf.Min(best, strength.Max);
        }

        /// <summary>Fills in Support for all nodes (a whole building: everything its pieces touch).</summary>
        public static void Solve(IReadOnlyList<StructureNode> nodes)
        {
            var queue = new Queue<StructureNode>();
            foreach (StructureNode node in nodes)
            {
                node.Support = 0f;
                node.Queued = false;
            }

            foreach (StructureNode node in nodes)
            {
                if (node.Grounded)
                {
                    node.Support = node.Strength.Max;
                    Enqueue(node, queue);
                }
            }

            while (queue.Count > 0)
            {
                StructureNode node = queue.Dequeue();
                node.Queued = false;
                if (node.Grounded)
                {
                    continue;
                }

                Offers.Clear();
                foreach (StructureNode neighbour in node.Neighbours)
                {
                    Offers.Add(new StructureNeighbour(neighbour.Centre, neighbour.Support));
                }

                float support = SupportAt(node.Centre, node.Strength, false, Offers);
                if (support > node.Support + Settled)
                {
                    node.Support = support;
                    Enqueue(node, queue);
                }
            }
        }

        // Its neighbours may now be held better.
        private static void Enqueue(StructureNode node, Queue<StructureNode> queue)
        {
            foreach (StructureNode neighbour in node.Neighbours)
            {
                if (!neighbour.Queued && !neighbour.Grounded)
                {
                    neighbour.Queued = true;
                    queue.Enqueue(neighbour);
                }
            }
        }
    }
}
