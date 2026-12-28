using NAV.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Player > Set Up Noise (A3): makes ScriptableObjects/Player/NoiseSettings if it isn't there (its numbers
    /// are then the Inspector's) and puts PlayerNoise on the open scene's player. Save the scene afterwards.
    /// </summary>
    internal static class NoiseSetup
    {
        private const string SettingsPath = "Assets/NAV/ScriptableObjects/Player/NoiseSettings.asset";

        [MenuItem("NAV/Player/Set Up Noise")]
        private static void SetUp()
        {
            var settings = AssetDatabase.LoadAssetAtPath<NoiseSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<NoiseSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                AssetDatabase.SaveAssets();
            }

            var motor = Object.FindAnyObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            if (motor == null)
            {
                Debug.LogWarning("NoiseSetup: no player in the open scene - open WorldGenTest and run it again.");
                return;
            }

            PlayerNoise noise = motor.GetComponent<PlayerNoise>();
            if (noise == null)
            {
                noise = Undo.AddComponent<PlayerNoise>(motor.gameObject);
            }

            var serialized = new SerializedObject(noise);
            serialized.FindProperty("_settings").objectReferenceValue = settings;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(motor.gameObject.scene);
            Debug.Log("NoiseSetup: done - save the scene.");
        }
    }
}
