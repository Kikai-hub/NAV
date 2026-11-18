using NAV.Presentation.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Visual > Set Up Tenkoku Clouds (2026-11-18): the developer's TENKOKU Dynamic Sky pack's
    /// ray-marched clouds instead of the Perlin cloud layer.
    ///   - FS003SkyboxSet's Cloud Noise is cleared, so DayNightLighting draws no Perlin layer (it sets
    ///     the coverage to 0 then); the noise texture asset stays in the project;
    ///   - a "TenkokuClouds" object (<see cref="TenkokuClouds"/>) with the pack's dome mesh and cloud
    ///     material goes into the open scene (WorldGenTest - the game world).
    /// The rest of Tenkoku (its sky, sun, fog, image effects) isn't used: it is built for the built-in
    /// pipeline and would fight NAV's own day/night, weather and fog.
    /// </summary>
    public static class TenkokuCloudsSetup
    {
        private const string Pack = "Assets/TENKOKU - DYNAMIC SKY";
        private const string SkyboxSetPath = "Assets/NAV/ScriptableObjects/World/FS003SkyboxSet.asset";
        private const string CleanSkyboxSetPath = "Assets/NAV/ScriptableObjects/World/CleanSkyboxSet.asset";

        [MenuItem("NAV/Visual/Set Up Tenkoku Clouds")]
        public static void Run()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "/PREFABS/Tenkoku DynamicSky.prefab");
            Transform cloudSphere = null;
            if (prefab != null)
            {
                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "fxCloudSphere")
                    {
                        cloudSphere = t;
                    }
                }
            }

            if (cloudSphere == null)
            {
                Debug.LogError($"TenkokuCloudsSetup: {Pack}/PREFABS/Tenkoku DynamicSky.prefab or its fxCloudSphere not found - is the pack imported?");
                return;
            }

            Mesh mesh = cloudSphere.GetComponent<MeshFilter>().sharedMesh;
            Material material = cloudSphere.GetComponent<MeshRenderer>().sharedMaterial;

            var sky = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SkyboxSetPath);
            if (sky != null)
            {
                var skySo = new SerializedObject(sky);
                skySo.FindProperty("_cloudNoise").objectReferenceValue = null;
                skySo.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "WorldGenTest")
            {
                Debug.LogWarning("TenkokuCloudsSetup: open WorldGenTest and run again to add the clouds to the game world (the Perlin layer is already off).");
                AssetDatabase.SaveAssets();
                return;
            }

            var clouds = Object.FindAnyObjectByType<TenkokuClouds>(FindObjectsInactive.Include);
            if (clouds == null)
            {
                clouds = new GameObject("TenkokuClouds").AddComponent<TenkokuClouds>();
            }

            var so = new SerializedObject(clouds);
            so.FindProperty("_domeMesh").objectReferenceValue = mesh;
            so.FindProperty("_cloudMaterial").objectReferenceValue = material;
            so.FindProperty("_screenSkyMaterial").objectReferenceValue = ScreenSkyMaterial();
            so.ApplyModifiedPropertiesWithoutUndo();

            // The painted FS003 panoramas have their own clouds, which fought Tenkoku's: the game world
            // uses CleanSkyboxSet (the same sky colours with the clouds removed, Art/Sky/Clean).
            var clean = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CleanSkyboxSetPath);
            var lighting = Object.FindAnyObjectByType<DayNightLighting>(FindObjectsInactive.Include);
            if (clean != null && lighting != null)
            {
                var lightingSo = new SerializedObject(lighting);
                lightingSo.FindProperty("_skyboxSet").objectReferenceValue = clean;
                lightingSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("TenkokuCloudsSetup: Tenkoku clouds in WorldGenTest, Perlin cloud layer off.");
        }

        /// <summary>Materials/Environment/NAV_ScreenSky.mat (NAV/ScreenSky) - referenced by the scene,
        /// so the shader is in builds.</summary>
        private static Material ScreenSkyMaterial()
        {
            const string path = "Assets/NAV/Materials/Environment/NAV_ScreenSky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("NAV/ScreenSky"));
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }
    }
}
