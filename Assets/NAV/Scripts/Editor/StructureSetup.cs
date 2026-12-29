using System.Collections.Generic;
using NAV.Gameplay.Building;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Building > Set Up Structure (B2): the three building materials (ScriptableObjects/Building/Structure_*,
    /// made once - their numbers are then the Inspector's) and which piece is made of which. Furniture and
    /// stations get none.
    /// NAV > Building > Run Structure Checks: StructureSolver on made-up buildings (also on every recompile).
    /// </summary>
    [InitializeOnLoad]
    internal static class StructureSetup
    {
        private const string Folder = "Assets/NAV/ScriptableObjects/Building/";

        private static readonly StructureStrength Spruce = new(100f, 10f, 0.2f, 0.14f);
        private static readonly StructureStrength Oak = new(150f, 10f, 0.14f, 0.1f);
        private static readonly StructureStrength BogOak = new(220f, 10f, 0.1f, 0.07f);

        private static readonly Dictionary<string, string[]> Pieces = new()
        {
            { "Spruce", new[] { "WoodFoundationPiece", "WoodWallPiece", "WoodGablePiece", "WoodRoofPiece", "WoodDoorPiece", "WoodPalisadePiece", "WoodPorchPiece" } },
            { "Oak", new[] { "OakBeamPiece", "OakFloorPiece", "OakGatePiece", "OakPostPiece", "OakRidgePiece", "OakStairsPiece", "OakWallPiece",
                "OakWindowWallPiece", "CarvedArchPiece", "CarvedPillarPiece", "TentRoofPiece", "IronBoundGatePiece" } },
            { "BogOak", new[] { "BogOakWallPiece", "BlackGatePiece" } },
        };

        static StructureSetup()
        {
            RunChecks();
        }

        [MenuItem("NAV/Building/Set Up Structure")]
        private static void SetUp()
        {
            foreach (KeyValuePair<string, string[]> entry in Pieces)
            {
                string path = $"{Folder}Structure_{entry.Key}.asset";
                var material = AssetDatabase.LoadAssetAtPath<StructureMaterial>(path);
                if (material == null)
                {
                    StructureStrength strength = entry.Key == "Spruce" ? Spruce : entry.Key == "Oak" ? Oak : BogOak;
                    material = ScriptableObject.CreateInstance<StructureMaterial>();
                    AssetDatabase.CreateAsset(material, path);
                    var numbers = new SerializedObject(material);
                    numbers.FindProperty("_maxSupport").floatValue = strength.Max;
                    numbers.FindProperty("_minSupport").floatValue = strength.Min;
                    numbers.FindProperty("_lossSideways").floatValue = strength.LossSideways;
                    numbers.FindProperty("_lossUpwards").floatValue = strength.LossUpwards;
                    numbers.ApplyModifiedPropertiesWithoutUndo();
                }

                foreach (string name in entry.Value)
                {
                    var definition = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>($"{Folder}{name}.asset");
                    if (definition == null)
                    {
                        Debug.LogError($"StructureSetup: {Folder}{name}.asset not found.");
                        continue;
                    }

                    var serialized = new SerializedObject(definition);
                    serialized.FindProperty("_structureMaterial").objectReferenceValue = material;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("StructureSetup: done.");
        }

        [MenuItem("NAV/Building/Run Structure Checks")]
        private static void RunFromMenu() => Debug.Log($"Structure checks: {RunChecks()} failed.");

        private static int RunChecks()
        {
            int failures = 0;

            // A pole of 2 m pieces ends somewhere, oak higher than spruce.
            int spruce = Standing(Chain(20, Vector3.up * 2f, Spruce)), oak = Standing(Chain(20, Vector3.up * 2f, Oak));
            failures += Check(spruce >= 5 && spruce < 12, $"a spruce pole stands {spruce} pieces high");
            failures += Check(oak > spruce && oak < 20, $"an oak pole stands {oak} pieces high");

            // Sticking out it ends sooner than going up.
            int console = Standing(Chain(20, Vector3.right * 2f, Spruce));
            failures += Check(console >= 2 && console < spruce, $"a spruce console reaches {console} pieces");

            // A beam on two posts reaches farther than one on a single post.
            int single = Bridge(1), both = Bridge(2);
            failures += Check(both > single, $"a beam on two posts: {both} pieces, on one: {single}");

            // Nothing on the ground: nothing holds, however the pieces lean on each other.
            var ring = new List<StructureNode>();
            for (int i = 0; i < 6; i++)
            {
                ring.Add(Node(Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 2f, Spruce, false));
                if (i > 0) Link(ring[i], ring[i - 1]);
            }

            Link(ring[0], ring[5]);
            StructureSolver.Solve(ring);
            failures += Check(ring.TrueForAll(n => n.Support == 0f), "a ring in the air holds itself up");

            // Spruce on oak: never above its own best. A weaker way round never lowers a stronger one.
            StructureNode ground = Node(Vector3.zero, Oak, true), top = Node(Vector3.up, Spruce, false);
            Link(ground, top);
            StructureSolver.Solve(new List<StructureNode> { ground, top });
            failures += Check(top.Support == Spruce.Max, $"spruce on oak has {top.Support}");

            // The ground gone, all of it goes.
            List<StructureNode> pole = Chain(4, Vector3.up * 2f, Spruce);
            pole[0].Grounded = false;
            StructureSolver.Solve(pole);
            failures += Check(pole.TrueForAll(n => n.Support == 0f), "a pole off the ground stands");
            return failures;
        }

        private static List<StructureNode> Chain(int count, Vector3 step, StructureStrength strength)
        {
            var nodes = new List<StructureNode>();
            for (int i = 0; i < count; i++)
            {
                nodes.Add(Node(step * i, strength, i == 0));
                if (i > 0) Link(nodes[i], nodes[i - 1]);
            }

            StructureSolver.Solve(nodes);
            return nodes;
        }

        /// <summary>The longest unbroken row of 2 m beams between grounded posts at one or both ends.</summary>
        private static int Bridge(int posts)
        {
            int longest = 0;
            for (int length = 1; length <= 30; length++)
            {
                List<StructureNode> row = Chain(length + 1, Vector3.right * 2f, Spruce);
                if (posts == 2)
                {
                    StructureNode end = Node(Vector3.right * 2f * (length + 1), Spruce, true);
                    Link(end, row[length]);
                    row.Add(end);
                    StructureSolver.Solve(row);
                }

                if (Standing(row) == row.Count)
                {
                    longest = length;
                }
            }

            return longest;
        }

        private static StructureNode Node(Vector3 centre, StructureStrength strength, bool grounded) =>
            new() { Centre = centre, Strength = strength, Grounded = grounded };

        private static void Link(StructureNode a, StructureNode b)
        {
            a.Neighbours.Add(b);
            b.Neighbours.Add(a);
        }

        private static int Standing(List<StructureNode> nodes) => nodes.FindAll(n => n.Support >= n.Strength.Min).Count;

        private static int Check(bool condition, string description)
        {
            if (condition)
            {
                return 0;
            }

            Debug.LogError($"[StructureSetup] FAILED: {description}");
            return 1;
        }
    }
}
