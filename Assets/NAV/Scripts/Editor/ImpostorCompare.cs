using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using NAV.World.Generation;
using NAV.World.TimeOfDay;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Dev > Compare Impostors (Play Mode, 2026-12-28): every tree with an impostor is put on the sky 100 m from a
    /// camera, first as its LOD2 mesh, then as its impostor, at three times of day and from four sides of the sun. Writes the
    /// brightness of both to Temp/ImpostorCompare.txt and pictures of the 13:00 pairs (mesh above, impostor below) to
    /// Temp/ImpostorCompare.png. With calibrate the mean ratio goes into each material's _Brightness.
    /// The game's weather and fog are left on - that is how both are seen.
    /// </summary>
    internal static class ImpostorCompare
    {
        private const string SetPath = "Assets/NAV/ScriptableObjects/World/TreeImpostors.asset";
        private const string ReportPath = "Temp/ImpostorCompare.txt";
        private const int Size = 128;
        private const int Layer = 31;
        private const float Distance = 100f;
        private static readonly float[] Hours = { 13f, 8f, 18f };

        [MenuItem("NAV/Dev/Compare Impostors (Play Mode)")]
        private static void Compare() => Run(false);

        [MenuItem("NAV/Dev/Calibrate Impostor Brightness (Play Mode)")]
        private static void Calibrate() => Run(true);

        private static void Run(bool calibrate)
        {
            var clock = Object.FindAnyObjectByType<WorldClock>();
            var set = AssetDatabase.LoadAssetAtPath<ImpostorSet>(SetPath);
            if (!EditorApplication.isPlaying || clock == null || Camera.main == null || set == null)
            {
                Debug.LogError("ImpostorCompare: needs Play Mode in the world scene.");
                return;
            }

            File.WriteAllText(ReportPath, string.Empty);
            var holder = new GameObject("Impostor Compare");
            var camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask = 1 << Layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.farClipPlane = Distance * 4f;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var trees = new List<ImpostorSet.Entry>();
            foreach (ImpostorSet.Entry entry in set.Entries)
            {
                if (entry.Prefab != null && entry.Prefab.TryGetComponent(out LODGroup group) && group.lodCount > 3)
                {
                    trees.Add(entry);
                }
            }

            var sheet = new Texture2D(Size * trees.Count, Size * 2, TextureFormat.RGBA32, false);
            var sums = new Vector2[trees.Count];
            Vector3 place = Camera.main.transform.position + Vector3.up * 60f;
            int hour = -1, tree = 0;
            double wait = 0;

            Color32[] Shoot()
            {
                camera.Render();
                RenderTexture.active = target;
                read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                RenderTexture.active = null;
                return read.GetPixels32();
            }

            void Finish()
            {
                EditorApplication.update -= Step;
                if (!EditorApplication.isPlaying)
                {
                    return;
                }

                for (int i = 0; calibrate && i < trees.Count; i++)
                {
                    Material material = trees[i].Material;
                    float ratio = sums[i].x / Mathf.Max(1f, sums[i].y);
                    material.SetFloat("_Brightness", Mathf.Clamp(material.GetFloat("_Brightness") * ratio, 0.2f, 4f));
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                }

                sheet.Apply();
                File.WriteAllBytes("Temp/ImpostorCompare.png", sheet.EncodeToPNG());
                File.AppendAllText(ReportPath, "done\n");
                Object.Destroy(holder);
                target.Release();
            }

            void Step()
            {
                if (!EditorApplication.isPlaying || hour >= Hours.Length)
                {
                    Finish();
                    return;
                }

                if (EditorApplication.timeSinceStartup < wait)
                {
                    return;
                }

                if (hour < 0 || tree >= trees.Count)
                {
                    hour++;
                    tree = 0;
                    if (hour < Hours.Length)
                    {
                        clock.SetTime(1, Hours[hour]);
                        wait = EditorApplication.timeSinceStartup + 1.5; // the sky and the ambient light follow
                    }

                    return;
                }

                Vector3 toSun = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.forward;
                toSun.y = 0f;
                GameObject instance = Object.Instantiate(trees[tree].Prefab, place, Quaternion.identity);
                foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer = Layer;
                }

                var lods = instance.GetComponent<LODGroup>();
                float height = lods.size;
                Vector3 centre = place + Vector3.up * height * 0.5f;
                camera.fieldOfView = 2f * Mathf.Atan(height * 0.6f / Distance) * Mathf.Rad2Deg;
                var line = new StringBuilder($"{Hours[hour]:00}\t{trees[tree].Prefab.name}");
                // The first picture of a new object can come out empty.
                camera.transform.position = centre + toSun.normalized * Distance;
                camera.transform.LookAt(centre);
                lods.ForceLOD(2);
                Shoot();
                for (int side = 0; side < 4; side++)
                {
                    camera.transform.position = centre + Quaternion.Euler(0f, side * 90f, 0f) * toSun.normalized * Distance;
                    camera.transform.LookAt(centre);
                    instance.SetActive(false);
                    Color32[] empty = Shoot();
                    instance.SetActive(true);
                    var light = new float[2];
                    for (int k = 0; k < 2; k++)
                    {
                        lods.ForceLOD(2 + k);
                        Color32[] pixels = Shoot();
                        light[k] = Brightness(pixels, empty);
                        if (hour == 0 && side == 0)
                        {
                            sheet.SetPixels32(tree * Size, (1 - k) * Size, Size, Size, pixels);
                        }
                    }

                    if (light[0] > 0f && light[1] > 0f)
                    {
                        sums[tree] += new Vector2(light[0], light[1]);
                    }

                    line.Append($"\t{light[0]:0}/{light[1]:0} x{light[1] / Mathf.Max(1f, light[0]):0.00}");
                }

                File.AppendAllText(ReportPath, line + "\n");
                instance.SetActive(false);
                Object.Destroy(instance);
                tree++;
            }

            EditorApplication.update += Step;
        }

        /// <summary>Mean brightness (0-255) of the pixels that differ from the empty picture.</summary>
        private static float Brightness(Color32[] pixels, Color32[] empty)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i], e = empty[i];
                if (Mathf.Abs(p.r - e.r) + Mathf.Abs(p.g - e.g) + Mathf.Abs(p.b - e.b) < 9)
                {
                    continue;
                }

                sum += p.r * 0.3f + p.g * 0.59f + p.b * 0.11f;
                count++;
            }

            return sum / Mathf.Max(1, count);
        }
    }
}
