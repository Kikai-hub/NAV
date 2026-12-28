using System.Collections.Generic;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Stats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Stats > Build Stat Definitions (MODIFIER_PIPELINE_PLAN step P3): writes the stat
    /// limits asset (ScriptableObjects/Stats/StatDefinitions - starting values, tune in play) and
    /// puts a PlayerStats with it on the player (on its prefab when the scene's player is a
    /// prefab instance). Safe to re-run: the asset's list is rewritten, an existing component kept.
    /// </summary>
    internal static class StatSetup
    {
        private const string Folder = "Assets/NAV/ScriptableObjects/Stats";
        private const string AssetPath = Folder + "/StatDefinitions.asset";

        [MenuItem("NAV/Stats/Build Stat Definitions")]
        internal static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/NAV/ScriptableObjects", "Stats");
            }

            var set = AssetDatabase.LoadAssetAtPath<StatDefinitionSet>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<StatDefinitionSet>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }

            const float none = float.MaxValue;
            set.EditorAssign(new List<StatDefinition>
            {
                new(StatId.Damage, 0f, none),
                new(StatId.AttackSpeed, 0.5f, 2f),
                new(StatId.AttackStamina, 0f, none),
                new(StatId.Range, 0f, 6f),
                // No stack of perks blocks everything or parries forever.
                new(StatId.BlockReduction, 0f, 0.9f),
                new(StatId.BlockStamina, 0f, none),
                new(StatId.ParryWindow, 0f, 0.6f),
                new(StatId.Armor, 0f, none),
                new(StatId.MaxHealth, 1f, none),
                new(StatId.MaxStamina, 1f, none),
                new(StatId.StaminaRegen, 0f, none),
                new(StatId.HealthRegen, 0f, none),
                new(StatId.SprintSpeed, 0.1f, none),
                new(StatId.SprintStamina, 0f, none),
                new(StatId.JumpHeight, 0f, none),
                new(StatId.JumpStamina, 0f, none),
                new(StatId.CrouchSpeed, 0.1f, none),
                new(StatId.Stealth, 0.2f, 2f),
                new(StatId.SwimSpeed, 0.1f, none),
                new(StatId.SwimStamina, 0f, none),
                new(StatId.GatherDamage, 0f, none),
                new(StatId.DrawTime, 0.1f, none),
                new(StatId.ProjectileSpeed, 1f, none),
            });
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            Debug.Log($"StatSetup: {AssetPath} written; {AddToPlayer(set)}");
        }

        private static string AddToPlayer(StatDefinitionSet set)
        {
            PlayerCombat combat = Object.FindAnyObjectByType<PlayerCombat>(FindObjectsInactive.Include);
            if (combat == null)
            {
                return "no player (PlayerCombat) in the open scene - PlayerStats NOT added.";
            }

            if (PrefabUtility.IsPartOfPrefabInstance(combat.gameObject))
            {
                string path = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(combat.gameObject));
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                PlayerCombat inPrefab = contents.GetComponentInChildren<PlayerCombat>(true);
                Assign(inPrefab.gameObject, set);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
                return $"PlayerStats on the player prefab {path}.";
            }

            Assign(combat.gameObject, set);
            EditorSceneManager.MarkSceneDirty(combat.gameObject.scene);
            return $"PlayerStats on '{combat.name}' in the scene - save the scene.";
        }

        private static void Assign(GameObject player, StatDefinitionSet set)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            if (stats == null)
            {
                stats = player.AddComponent<PlayerStats>();
            }

            var serialized = new SerializedObject(stats);
            serialized.FindProperty("_definitions").objectReferenceValue = set;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
