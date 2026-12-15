using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The developer's Tripo models of ruins, shrine, boss arena stones, bed and swamp props
    /// (2026-12-11, made from the prompt pages "руины и святилища" and "оставшиеся заглушки").
    /// Each is Art/Models/Props/NAV_&lt;Key&gt;.fbx with its base-colour texture NAV_&lt;Key&gt;.png
    /// beside it; Tripo exports them normalised to a 1 m box with the pivot at the base centre,
    /// so callers size them here. Materials (URP Lit) go to Materials/Props.
    /// Keys: Menhir_A/B, StandingStone_A/B, Trilith_A (whole) / _B (half fallen), Altar_A (whole) /
    /// _B (split), RingStone_A (low) / _B (taller), Idol_A (one face) / _B (four faces),
    /// WoodBed_A (carved birds, fur) / _B (sun sign), DeadTree, Hummock_A (sedge) / _B (moss),
    /// ChiefSeat (the village chief's throne with bear heads, 2026-12-11).
    /// Menu NAV > World > Apply Tripo Props rebuilds every prefab that uses them.
    /// </summary>
    internal static class TripoProps
    {
        private const string ModelFolder = "Assets/NAV/Art/Models/Props/";
        private const string MaterialFolder = "Assets/NAV/Materials/Props";

        public static bool Has(string key) => GetMesh(key) != null;

        public static Mesh GetMesh(string key) => AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelFolder}NAV_{key}.fbx");

        public static Material GetMaterial(string key)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/Materials", "Props");
            }

            string path = $"{MaterialFolder}/NAV_{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "NAV_" + key };
                AssetDatabase.CreateAsset(material, path);
            }

            // Hand-painted colour only: no metal, little shine (wood a touch more than stone).
            bool wood = key.StartsWith("Idol") || key.StartsWith("WoodBed") || key.StartsWith("DeadTree") || key.StartsWith("ChiefSeat");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ModelFolder}NAV_{key}.png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", wood ? 0.2f : 0.12f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Adds the model as a child, uniformly scaled so it is height metres tall, its
        /// base centre at position. collider: a MeshCollider of the model itself.</summary>
        public static GameObject AddByHeight(Transform parent, string key, Vector3 position, float yaw, float height, bool collider = true, Vector3 tilt = default)
        {
            Mesh mesh = GetMesh(key);
            float scale = height / Mathf.Max(0.001f, mesh.bounds.size.y);
            return Add(parent, key, position, Quaternion.Euler(tilt.x, yaw, tilt.z), Vector3.one * scale, collider);
        }

        /// <summary>Adds the model as a child with an explicit scale (1 = Tripo's 1 m box).</summary>
        public static GameObject Add(Transform parent, string key, Vector3 position, Quaternion rotation, Vector3 scale, bool collider)
        {
            Mesh mesh = GetMesh(key);
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = GetMaterial(key);
            if (collider)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            return go;
        }

        /// <summary>Yaw that turns a model's broad +Z face towards the centre from a point on a
        /// circle at angle (radians).</summary>
        public static float FacingCentre(float angle) => Mathf.Atan2(-Mathf.Cos(angle), -Mathf.Sin(angle)) * Mathf.Rad2Deg;

        [MenuItem("NAV/World/Apply Tripo Props")]
        private static void Apply()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("TripoProps: exit Play Mode first.");
                return;
            }

            foreach (string id in new[] { "Ruins", "Shrine", "BossArenaSlot" })
            {
                HybridWorldSetup.BuildPoiPrefab(id);
            }

            BedSetup.RebuildPrefabAndIcon();
            SettlementSetup.RebuildSeatPrefabAndIcon();
            SwampSetup.ApplyTripoModels();
            EditorApplication.ExecuteMenuItem("NAV/Visual/Set Up Tree Wind");
            AssetDatabase.SaveAssets();
            Debug.Log("TripoProps: ruins, shrine, boss arena slot, bed, chief's seat, dead trees and hummocks rebuilt from the Tripo models.");
        }
    }
}
