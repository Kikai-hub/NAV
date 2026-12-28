using System.Collections.Generic;
using NAV.Gameplay.Combat;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>How well a piece is held where it stands (or would stand).</summary>
    public readonly struct StructureReading
    {
        /// <summary>False for furniture and stations: nothing to work out, it may stand anywhere.</summary>
        public readonly bool Matters;
        public readonly bool Grounded;
        /// <summary>It touches some other piece of a building.</summary>
        public readonly bool Attached;
        public readonly float Support;
        private readonly StructureStrength _strength;

        public StructureReading(bool grounded, bool attached, float support, StructureStrength strength)
        {
            Matters = true;
            Grounded = grounded;
            Attached = attached;
            Support = support;
            _strength = strength;
        }

        public bool Stands => !Matters || Support >= _strength.Min;

        /// <summary>0 = about to give way, 1 = as firm as on the ground.</summary>
        public float Share => !Matters ? 1f : Mathf.InverseLerp(_strength.Min, _strength.Max, Support);
    }

    /// <summary>
    /// Finds what the placed pieces touch and asks StructureSolver how well they are held (B2, 2026-12-28).
    /// Worked out only when somebody asks (the hammer), for the building asked about, and kept until a piece
    /// is built or removed anywhere. PlayerBuilding won't place a piece nothing holds up and colours the
    /// rest; StructureCollapse brings down what loses its hold.
    /// </summary>
    public static class StructureSystem
    {
        // Pieces this close (m) touch.
        private const float Touch = 0.06f;
        // A foundation on uneven ground needn't lie flat on it.
        private const float GroundReach = 0.2f;

        private readonly struct Box
        {
            public readonly Vector3 Centre;
            public readonly Vector3 HalfSize;
            public readonly Quaternion Rotation;

            public Box(Vector3 centre, Vector3 halfSize, Quaternion rotation)
            {
                Centre = centre;
                HalfSize = halfSize;
                Rotation = rotation;
            }
        }

        private class Shape
        {
            public readonly List<Box> Boxes = new();
            public Vector3 Centre;
        }

        private static readonly Dictionary<BuildingPieceDefinition, Shape> Shapes = new();
        private static readonly Dictionary<BuildingPiece, StructureNode> Nodes = new();
        private static readonly HashSet<BuildingPiece> Touching = new();
        private static readonly Collider[] Overlaps = new Collider[128];
        private static int _solvedVersion = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Shapes.Clear();
            Nodes.Clear();
            _solvedVersion = -1;
        }

        /// <summary>How a placed piece is held.</summary>
        public static StructureReading Read(BuildingPiece piece)
        {
            if (piece == null || !piece.IsPlaced || piece.Definition.StructureMaterial == null)
            {
                return default;
            }

            StructureNode node = Solved(piece);
            return new StructureReading(node.Grounded, node.Neighbours.Count > 0, node.Support, node.Strength);
        }

        /// <summary>Adds every piece of this one's building that stands as things are now.</summary>
        public static void CollectStanding(BuildingPiece piece, HashSet<BuildingPiece> standing)
        {
            if (piece == null || !piece.IsPlaced || piece.Definition.StructureMaterial == null)
            {
                return;
            }

            StructureNode first = Solved(piece);
            foreach (KeyValuePair<BuildingPiece, StructureNode> entry in Nodes)
            {
                if (entry.Value.Building == first.Building && entry.Value.Support >= entry.Value.Strength.Min)
                {
                    standing.Add(entry.Key);
                }
            }
        }

        /// <summary>How a piece would be held if it were built here.</summary>
        public static StructureReading ReadAt(BuildingPieceDefinition definition, Vector3 position, Quaternion rotation)
        {
            if (definition == null || definition.StructureMaterial == null)
            {
                return default;
            }

            Shape shape = ShapeOf(definition);
            bool grounded = FindTouching(shape, position, rotation, null);
            // Solving looks for touching pieces too, so take these out of the shared set first.
            var touching = new List<BuildingPiece>(Touching);
            var offers = new List<StructureNeighbour>(touching.Count);
            foreach (BuildingPiece piece in touching)
            {
                StructureNode node = Solved(piece);
                offers.Add(new StructureNeighbour(node.Centre, node.Support));
            }

            StructureStrength strength = definition.StructureMaterial.Strength;
            float support = StructureSolver.SupportAt(position + rotation * shape.Centre, strength, grounded, offers);
            return new StructureReading(grounded, touching.Count > 0, support, strength);
        }

        /// <summary>Blue on the ground, then green to red as the support runs out - for the see-through ghost.</summary>
        public static Color ColourOf(in StructureReading reading) => Pick(reading, new Color(0.4f, 0.65f, 1f),
            new Color(0.35f, 1f, 0.35f), new Color(1f, 0.85f, 0.25f), new Color(1f, 0.25f, 0.2f));

        /// <summary>The same for a piece that stands: the colour is multiplied by brown wood, so it has to be far
        /// brighter in what wood lacks to be seen at all.</summary>
        public static Color ColourOnWood(in StructureReading reading) => Pick(reading, new Color(0.3f, 1f, 4f),
            new Color(0.4f, 3f, 0.6f), new Color(1.8f, 2.3f, 0.3f), new Color(2.2f, 0.35f, 0.4f));

        private static Color Pick(in StructureReading reading, Color ground, Color firm, Color middling, Color weak)
        {
            if (reading.Grounded)
            {
                return ground;
            }

            float share = reading.Share;
            return share > 0.5f ? Color.Lerp(middling, firm, (share - 0.5f) * 2f) : Color.Lerp(weak, middling, share * 2f);
        }

        private static StructureNode Solved(BuildingPiece piece)
        {
            if (_solvedVersion != BuildingPiece.Version)
            {
                _solvedVersion = BuildingPiece.Version;
                Nodes.Clear();
            }

            if (Nodes.TryGetValue(piece, out StructureNode known))
            {
                return known;
            }

            // The whole building it belongs to: everything that touches, from piece to piece.
            var building = new List<StructureNode>();
            var open = new Queue<BuildingPiece>();
            StructureNode first = AddNode(piece, building, open);
            while (open.Count > 0)
            {
                BuildingPiece current = open.Dequeue();
                StructureNode node = Nodes[current];
                Transform at = current.transform;
                node.Grounded = FindTouching(ShapeOf(current.Definition), at.position, at.rotation, current);
                foreach (BuildingPiece other in Touching)
                {
                    if (!Nodes.TryGetValue(other, out StructureNode neighbour))
                    {
                        neighbour = AddNode(other, building, open);
                    }

                    // Both ways, whichever of the two found the other.
                    if (!node.Neighbours.Contains(neighbour))
                    {
                        node.Neighbours.Add(neighbour);
                    }

                    if (!neighbour.Neighbours.Contains(node))
                    {
                        neighbour.Neighbours.Add(node);
                    }
                }
            }

            foreach (StructureNode node in building)
            {
                node.Building = building;
            }

            StructureSolver.Solve(building);
            return first;
        }

        private static StructureNode AddNode(BuildingPiece piece, List<StructureNode> building, Queue<BuildingPiece> open)
        {
            var node = new StructureNode
            {
                Centre = piece.transform.TransformPoint(ShapeOf(piece.Definition).Centre),
                Strength = piece.Definition.StructureMaterial.Strength,
            };
            Nodes[piece] = node;
            building.Add(node);
            open.Enqueue(piece);
            return node;
        }

        /// <summary>Fills Touching with the structural pieces that touch this shape; true if the ground does.</summary>
        private static bool FindTouching(Shape shape, Vector3 position, Quaternion rotation, BuildingPiece self)
        {
            Touching.Clear();
            bool grounded = false;
            foreach (Box box in shape.Boxes)
            {
                Vector3 centre = position + rotation * box.Centre;
                Quaternion turn = rotation * box.Rotation;
                int count = Physics.OverlapBoxNonAlloc(centre, box.HalfSize + Vector3.one * Touch, Overlaps, turn, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    BuildingPiece other = Overlaps[i].GetComponentInParent<BuildingPiece>();
                    if (other != null)
                    {
                        if (other != self && other.IsPlaced && other.Definition.StructureMaterial != null)
                        {
                            Touching.Add(other);
                        }
                    }
                }

                if (!grounded)
                {
                    count = Physics.OverlapBoxNonAlloc(centre + Vector3.down * (GroundReach * 0.5f), box.HalfSize + Vector3.up * (GroundReach * 0.5f),
                        Overlaps, turn, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count && !grounded; i++)
                    {
                        grounded = IsGround(Overlaps[i]);
                    }
                }
            }

            return grounded;
        }

        /// <summary>Terrain, rocks and whatever else the world is made of - not what can walk off, be carried
        /// away or felled.</summary>
        private static bool IsGround(Collider collider)
        {
            if (collider is TerrainCollider)
            {
                return true;
            }

            if (collider is CharacterController || collider.attachedRigidbody != null
                || collider.GetComponentInParent<BuildingPiece>() != null || collider.GetComponentInParent<IDamageable>() != null)
            {
                return false;
            }

            IHitSurface surface = collider.GetComponentInParent<IHitSurface>();
            return surface != null ? surface.Surface == HitSurface.Stone : collider.GetComponentInParent<IMeleeHitReceiver>() == null;
        }

        /// <summary>The solid colliders of the piece's prefab as boxes (a mesh by its own bounds) - read from the
        /// prefab, so a ghost, whose colliders are off, has a shape too.</summary>
        private static Shape ShapeOf(BuildingPieceDefinition definition)
        {
            if (Shapes.TryGetValue(definition, out Shape shape))
            {
                return shape;
            }

            shape = new Shape();
            Transform root = definition.Prefab.transform;
            Quaternion toLocal = Quaternion.Inverse(root.rotation);
            float volume = 0f;
            foreach (Collider collider in definition.Prefab.GetComponentsInChildren<Collider>())
            {
                Bounds bounds;
                switch (collider)
                {
                    case { isTrigger: true }: continue;
                    case BoxCollider box: bounds = new Bounds(box.center, box.size); break;
                    case MeshCollider mesh when mesh.sharedMesh != null: bounds = mesh.sharedMesh.bounds; break;
                    default: continue;
                }

                Transform at = collider.transform;
                Vector3 size = Vector3.Scale(bounds.size, at.lossyScale);
                size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                var part = new Box(toLocal * (at.TransformPoint(bounds.center) - root.position), size * 0.5f, toLocal * at.rotation);
                shape.Boxes.Add(part);
                float share = Mathf.Max(0.0001f, size.x * size.y * size.z);
                shape.Centre += part.Centre * share;
                volume += share;
            }

            if (volume > 0f)
            {
                shape.Centre /= volume;
            }
            else
            {
                Debug.LogError($"{nameof(StructureSystem)}: '{definition.Id}' has a structure material but no solid colliders.", definition);
            }

            Shapes[definition] = shape;
            return shape;
        }
    }
}
