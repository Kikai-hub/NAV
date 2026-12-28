using System.Collections.Generic;
using NAV.Gameplay.Building;
using NAV.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Building > Set Up Comfort (B3): makes ScriptableObjects/Building/ComfortSettings if it isn't there
    /// (its numbers are then the Inspector's), gives the furniture its comfort and puts PlayerRest on the open
    /// scene's player. Save the scene afterwards. Re-running resets the furniture's comfort to this table.
    /// </summary>
    internal static class ComfortSetup
    {
        private const string Folder = "Assets/NAV/ScriptableObjects/Building/";
        private const string SettingsPath = Folder + "ComfortSettings.asset";

        private static readonly Dictionary<string, (ComfortGroup Group, int Comfort)> Table = new()
        {
            { "CampfirePiece", (ComfortGroup.Fire, 1) },
            { "WoodBedPiece", (ComfortGroup.Bed, 1) },
            { "CarvedTablePiece", (ComfortGroup.Table, 2) },
            { "ChiefSeatPiece", (ComfortGroup.Seat, 2) },
            { "WoodChestPiece", (ComfortGroup.Storage, 1) },
            { "CommunityChestPiece", (ComfortGroup.Storage, 1) },
            { "LoomPiece", (ComfortGroup.Craft, 1) },
            { "HerbTablePiece", (ComfortGroup.Craft, 1) },
            { "CarvedPillarPiece", (ComfortGroup.Decor, 1) },
            { "CarvedArchPiece", (ComfortGroup.Decor, 2) },
        };

        [MenuItem("NAV/Building/Set Up Comfort")]
        private static void SetUp()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ComfortSettings>(SettingsPath);
            var bed = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>(Folder + "WoodBedPiece.asset");
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<ComfortSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                var serialized = new SerializedObject(settings);
                serialized.FindProperty("_icon").objectReferenceValue = bed != null ? bed.Icon : null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (KeyValuePair<string, (ComfortGroup Group, int Comfort)> entry in Table)
            {
                var definition = AssetDatabase.LoadAssetAtPath<BuildingPieceDefinition>($"{Folder}{entry.Key}.asset");
                if (definition == null)
                {
                    Debug.LogError($"ComfortSetup: {Folder}{entry.Key}.asset not found.");
                    continue;
                }

                var serialized = new SerializedObject(definition);
                serialized.FindProperty("_comfortGroup").intValue = (int)entry.Value.Group;
                serialized.FindProperty("_comfort").intValue = entry.Value.Comfort;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();

            var motor = Object.FindAnyObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            if (motor == null)
            {
                Debug.LogWarning("ComfortSetup: no player in the open scene - open WorldGenTest and run it again.");
                return;
            }

            PlayerRest rest = motor.GetComponent<PlayerRest>();
            if (rest == null)
            {
                rest = Undo.AddComponent<PlayerRest>(motor.gameObject);
            }

            var player = new SerializedObject(rest);
            player.FindProperty("_settings").objectReferenceValue = settings;
            player.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(motor.gameObject.scene);
            Debug.Log("ComfortSetup: done - save the scene.");
        }
    }
}
