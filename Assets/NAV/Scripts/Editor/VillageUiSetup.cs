using NAV.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>NAV > Settlement > Set Up Village UI (VILLAGE_PLAN V9): the village window next to the carpenter's panel
    /// (on "Story UI", with the same panel settings, style and input). Safe to run again.</summary>
    internal static class VillageUiSetup
    {
        [MenuItem("NAV/Settlement/Set Up Village UI")]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("VillageUiSetup: exit Play Mode first.");
                return;
            }

            CarpenterPanel carpenter = Object.FindAnyObjectByType<CarpenterPanel>(FindObjectsInactive.Include);
            if (carpenter == null)
            {
                Debug.LogError("VillageUiSetup: no CarpenterPanel in the open scene (NAV > Settlement > Set Up Housing first).");
                return;
            }

            VillagePanel panel = carpenter.GetComponent<VillagePanel>();
            if (panel == null)
            {
                panel = carpenter.gameObject.AddComponent<VillagePanel>();
            }

            var from = new SerializedObject(carpenter);
            var to = new SerializedObject(panel);
            foreach (string field in new[] { "_panelSettings", "_style", "_input" })
            {
                to.FindProperty(field).objectReferenceValue = from.FindProperty(field).objectReferenceValue;
            }

            to.ApplyModifiedPropertiesWithoutUndo();

            // The residents' menu (talk and orders) - the same settings.
            NpcMenuUI menu = carpenter.GetComponent<NpcMenuUI>();
            if (menu == null)
            {
                menu = carpenter.gameObject.AddComponent<NpcMenuUI>();
            }

            var toMenu = new SerializedObject(menu);
            foreach (string field in new[] { "_panelSettings", "_style", "_input" })
            {
                toMenu.FindProperty(field).objectReferenceValue = from.FindProperty(field).objectReferenceValue;
            }

            toMenu.ApplyModifiedPropertiesWithoutUndo();
            var settlement = Object.FindAnyObjectByType<NAV.Gameplay.Settlements.Settlement>(FindObjectsInactive.Include);
            if (settlement != null && settlement.GetComponent<NAV.Presentation.Settlements.VillageRadiusRing>() == null)
            {
                settlement.gameObject.AddComponent<NAV.Presentation.Settlements.VillageRadiusRing>();
                EditorSceneManager.MarkSceneDirty(settlement.gameObject.scene);
            }

            if (settlement != null && settlement.GetComponent<NAV.Presentation.Audio.VillageAudio>() == null)
            {
                settlement.gameObject.AddComponent<NAV.Presentation.Audio.VillageAudio>();
                EditorSceneManager.MarkSceneDirty(settlement.gameObject.scene);
            }

            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            EditorSceneManager.SaveScene(panel.gameObject.scene);
            Debug.Log("VillageUiSetup: the village window is on " + panel.gameObject.name + " (key V).");
        }
    }
}
