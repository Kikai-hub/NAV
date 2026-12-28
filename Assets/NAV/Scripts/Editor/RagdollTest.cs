using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using NAV.Gameplay.AI;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Presentation.Animation;
using NAV.World.Generation;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Dev > Test Ragdolls (Play Mode, 2026-12-28): ten of every beast die - five on the flattest ground near the player,
    /// five on a slope, every other one at a run, blows from all sides - and six seconds later each carcass is judged:
    ///   folded   - the chest turned against the pelvis by more than FoldedDegrees since the moment of death;
    ///   standing - its back still points up and it is nearly as high as it was alive;
    ///   stretched - its skin reaches more than StretchedTimes as far from the pelvis as when it died;
    ///   torn     - a joint came apart by more than TornMetres;
    ///   restless - a part still moves faster than RestlessSpeed.
    /// Temp/RagdollTest.txt has the numbers, Temp/Ragdoll_&lt;beast&gt;.png the pictures (flat above, slope below).
    /// </summary>
    internal static class RagdollTest
    {
        private const string Folder = "Assets/NAV/Prefabs/Creatures/";
        private const string ReportPath = "Temp/RagdollTest.txt";
        private const int PerPlace = 5;
        private const float Spacing = 4f;
        private const float LieSeconds = 6f;
        private const float RunSpeed = 6f;
        private const float FoldedDegrees = 60f;
        private const float TornMetres = 0.08f;
        private const float StretchedTimes = 1.4f;
        private const float RestlessSpeed = 0.25f;
        private static readonly string[] Beasts = { "Deer", "ForestWolf", "WildBoar", "BogLurker", "SnowLeopard", "Volkolak" };

        private sealed class Body
        {
            public GameObject Root;
            public Ragdoll Ragdoll;
            public Transform Pelvis, Chest;
            public Quaternion Bend;
            public Vector3 PelvisUp;
            public float Height;
            public float Reach;
            public bool Measured;
        }

        [MenuItem("NAV/Dev/Test Ragdolls (Play Mode)")]
        private static void Run()
        {
            var world = Object.FindAnyObjectByType<WorldGenerator>();
            if (!EditorApplication.isPlaying || world == null || Camera.main == null)
            {
                Debug.LogError("RagdollTest: needs Play Mode in the world scene.");
                return;
            }

            File.WriteAllText(ReportPath, string.Empty);
            Vector3 around = Camera.main.transform.position;
            Vector3 flat = FindGround(world, around, 0f), slope = FindGround(world, around, 0.4f);
            var camera = new GameObject("Ragdoll Test Camera").AddComponent<Camera>();
            camera.enabled = false;
            var target = new RenderTexture(1500, 340, 24);
            camera.targetTexture = target;
            camera.fieldOfView = 24f;
            FieldInfo velocity = typeof(CreatureAnimator).GetField("_lastVelocity", BindingFlags.NonPublic | BindingFlags.Instance);
            var bodies = new List<Body>();
            var pickups = new HashSet<ItemPickup>(Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None));
            int beast = 0, stage = 0;
            float next = 0f;

            void Step()
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.update -= Step;
                    return;
                }

                foreach (Body body in bodies)
                {
                    if (!body.Measured && body.Ragdoll != null && body.Ragdoll.IsActive)
                    {
                        Measure(body, world);
                    }
                }

                if (Time.time < next)
                {
                    return;
                }

                if (stage == 0)
                {
                    if (beast == Beasts.Length)
                    {
                        File.AppendAllText(ReportPath, "done\n");
                        Object.Destroy(camera.gameObject);
                        EditorApplication.update -= Step;
                        return;
                    }

                    bodies.Clear();
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + Beasts[beast] + ".prefab");
                    for (int i = 0; i < PerPlace * 2; i++)
                    {
                        Vector3 at = (i < PerPlace ? flat : slope) + Vector3.right * ((i % PerPlace - (PerPlace - 1) * 0.5f) * Spacing);
                        at.y = world.GroundHeight(at.x, at.z) + 0.05f;
                        GameObject one = Object.Instantiate(prefab, at, Quaternion.Euler(0f, 60f + i * 77f, 0f));
                        // Only its body is tested - it neither walks off nor bites.
                        one.GetComponent<NavMeshAgent>().enabled = false;
                        one.GetComponent<Creature>().enabled = false;
                        bodies.Add(new Body { Root = one, Ragdoll = one.GetComponentInChildren<Ragdoll>() });
                    }

                    stage = 1;
                    next = Time.time + 0.6f;
                }
                else if (stage == 1)
                {
                    for (int i = 0; i < bodies.Count; i++)
                    {
                        Vector3 blow = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                        if (i % 2 == 1)
                        {
                            velocity.SetValue(bodies[i].Root.GetComponent<CreatureAnimator>(), bodies[i].Root.transform.forward * RunSpeed);
                        }

                        var creature = bodies[i].Root.GetComponent<Creature>();
                        creature.TakeHit(HitInfo.Untyped(100000f));
                        creature.ReactToHit(blow);
                    }

                    stage = 2;
                    next = Time.time + LieSeconds;
                }
                else
                {
                    Report(Beasts[beast], bodies, world);
                    Shoot(camera, target, world, flat, slope, Beasts[beast]);
                    foreach (Body body in bodies)
                    {
                        Object.Destroy(body.Root);
                    }

                    // Their loot too, or the next ones fall on it.
                    foreach (ItemPickup drop in Object.FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
                    {
                        if (!pickups.Contains(drop) && Vector3.Distance(drop.transform.position, flat) < 150f)
                        {
                            Object.Destroy(drop.gameObject);
                        }
                    }

                    beast++;
                    stage = 0;
                    next = Time.time + 0.1f;
                }
            }

            EditorApplication.update += Step;
        }

        // Part 0 is the pelvis; the chest is the part the front legs hang from: the last spine part with two limbs under it.
        private static void Measure(Body body, WorldGenerator world)
        {
            IReadOnlyList<RagdollPart> parts = body.Ragdoll.Parts;
            body.Pelvis = parts[0].Bone;
            int chest = Enumerable.Range(1, parts.Count - 1).OrderByDescending(i => parts.Count(p => p.Parent == i)).First();
            body.Chest = parts[chest].Bone;
            body.Bend = Quaternion.Inverse(body.Pelvis.rotation) * body.Chest.rotation;
            body.PelvisUp = body.Pelvis.InverseTransformDirection(Vector3.up);
            body.Height = Top(body, world);
            body.Reach = Reach(body);
            body.Measured = true;
        }

        private static float Reach(Body body)
        {
            var skin = body.Ragdoll.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            float reach = 0f;
            foreach (Vector3 vertex in baked.vertices)
            {
                reach = Mathf.Max(reach, Vector3.Distance(skin.transform.TransformPoint(vertex), body.Pelvis.position));
            }

            Object.Destroy(baked);
            return reach;
        }

        private static float Top(Body body, WorldGenerator world) => body.Ragdoll.Parts.Max(p =>
        {
            Vector3 centre = p.Bone.TransformPoint(p.Center);
            return centre.y - world.GroundHeight(centre.x, centre.z);
        });

        private static void Report(string beast, List<Body> bodies, WorldGenerator world)
        {
            int folded = 0, standing = 0, torn = 0, restless = 0, stretched = 0;
            var lines = new List<string>();
            foreach (Body body in bodies)
            {
                if (!body.Measured)
                {
                    lines.Add("no ragdoll");
                    continue;
                }

                float bend = Quaternion.Angle(body.Bend, Quaternion.Inverse(body.Pelvis.rotation) * body.Chest.rotation);
                float up = Vector3.Angle(body.Pelvis.TransformDirection(body.PelvisUp), Vector3.up);
                float height = Top(body, world) / Mathf.Max(0.01f, body.Height);
                float stretch = Reach(body) / Mathf.Max(0.01f, body.Reach);
                bool isStretched = stretch > StretchedTimes;
                stretched += isStretched ? 1 : 0;
                float gap = 0f, speed = 0f;
                foreach (RagdollPart part in body.Ragdoll.Parts)
                {
                    speed = Mathf.Max(speed, part.Bone.GetComponent<Rigidbody>().linearVelocity.magnitude);
                    if (part.Bone.TryGetComponent(out CharacterJoint joint) && joint.connectedBody != null)
                    {
                        gap = Mathf.Max(gap, Vector3.Distance(part.Bone.TransformPoint(joint.anchor), joint.connectedBody.transform.TransformPoint(joint.connectedAnchor)));
                    }
                }

                bool isFolded = bend > FoldedDegrees, isStanding = up < 45f && height > 0.7f, isTorn = gap > TornMetres, isRestless = speed > RestlessSpeed;
                folded += isFolded ? 1 : 0;
                standing += isStanding ? 1 : 0;
                torn += isTorn ? 1 : 0;
                restless += isRestless ? 1 : 0;
                lines.Add($"bend {bend:0} up {up:0} height {height:0.00} stretch {stretch:0.00} gap {gap:0.00} speed {speed:0.00}{(isFolded ? " FOLDED" : "")}{(isStanding ? " STANDING" : "")}{(isTorn ? " TORN" : "")}{(isStretched ? " STRETCHED" : "")}{(isRestless ? " RESTLESS" : "")}");
            }

            File.AppendAllText(ReportPath, $"== {beast}: of {bodies.Count} folded {folded}, standing {standing}, stretched {stretched}, torn {torn}, restless {restless}\n   {string.Join("\n   ", lines)}\n");
        }

        private static void Shoot(Camera camera, RenderTexture target, WorldGenerator world, Vector3 flat, Vector3 slope, string beast)
        {
            var sheet = new Texture2D(target.width, target.height * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < 2; i++)
            {
                Vector3 centre = i == 0 ? flat : slope;
                centre.y = world.GroundHeight(centre.x, centre.z) + 0.3f;
                camera.transform.position = centre + new Vector3(0f, 6f, -12f);
                camera.transform.LookAt(centre);
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, target.width, target.height), 0, (1 - i) * target.height);
                RenderTexture.active = null;
            }

            sheet.Apply();
            File.WriteAllBytes($"Temp/Ragdoll_{beast}.png", sheet.EncodeToPNG());
            Object.Destroy(sheet);
        }

        /// <summary>The spot within 90 m whose steepness is nearest to the wanted one over the whole row of beasts.</summary>
        private static Vector3 FindGround(WorldGenerator world, Vector3 around, float steepness)
        {
            Vector3 best = around;
            float bestError = float.MaxValue;
            for (float dx = -90f; dx <= 90f; dx += 6f)
            {
                for (float dz = -90f; dz <= 90f; dz += 6f)
                {
                    float x = around.x + dx, z = around.z + dz, error = 0f;
                    if (world.GroundHeight(x, z) < 1f || Physics.CheckBox(new Vector3(x, world.GroundHeight(x, z) + 2f, z), new Vector3(Spacing * 3f, 1.2f, 2.5f)))
                    {
                        continue;
                    }

                    for (int i = -2; i <= 2; i++)
                    {
                        float px = x + i * Spacing;
                        float gx = (world.GroundHeight(px + 1f, z) - world.GroundHeight(px - 1f, z)) * 0.5f;
                        float gz = (world.GroundHeight(px, z + 1f) - world.GroundHeight(px, z - 1f)) * 0.5f;
                        error += Mathf.Abs(Mathf.Sqrt(gx * gx + gz * gz) - steepness);
                    }

                    if (error < bestError)
                    {
                        bestError = error;
                        best = new Vector3(x, 0f, z);
                    }
                }
            }

            return best;
        }
    }
}
