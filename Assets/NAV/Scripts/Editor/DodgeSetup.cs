using NAV.Gameplay.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// NAV > Animation > Set Up Dodge Rolls (C6): the developer's three Mixamo clips (Animations/Player/Movement/Roll*.fbx) cut
    /// down to the roll itself and kept in place (PlayerMotor does the travelling), three states on the player's Base Layer,
    /// ScriptableObjects/Player/DodgeSettings and PlayerDodge on the open scene's player. Save the scene afterwards.
    /// Re-runnable; the numbers in DodgeSettings stay, only the clips' lengths are filled in.
    /// </summary>
    internal static class DodgeSetup
    {
        private const string ControllerPath = "Assets/NAV/Animations/Player/PlayerAnimatorController.controller";
        private const string ClipFolder = "Assets/NAV/Animations/Player/Movement/";
        private const string SettingsPath = "Assets/NAV/ScriptableObjects/Player/DodgeSettings.asset";
        private const string RollParameter = "Roll";
        private const string StyleParameter = "RollStyle";
        private const string SpeedParameter = "RollSpeed";

        // File, state, the part of it (frames at 30 fps) that is the roll, the settings field.
        private static readonly (string File, string State, int First, int Last, string Field)[] Rolls =
        {
            ("RollStand", "Roll Stand", 17, 58, "_stand"),
            ("RollRun", "Roll Run", 13, 61, "_run"),
            ("RollSprint", "Roll Sprint", 0, 35, "_sprint"),
        };

        [MenuItem("NAV/Animation/Set Up Dodge Rolls")]
        private static void SetUp()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"DodgeSetup: no controller at {ControllerPath}.");
                return;
            }

            var settings = AssetDatabase.LoadAssetAtPath<DodgeSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DodgeSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            AddParameter(controller, RollParameter, AnimatorControllerParameterType.Trigger);
            AddParameter(controller, StyleParameter, AnimatorControllerParameterType.Int);
            AddParameter(controller, SpeedParameter, AnimatorControllerParameterType.Float);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState locomotion = Find(machine, "Locomotion");
            var serialized = new SerializedObject(settings);
            for (int i = 0; i < Rolls.Length; i++)
            {
                AnimationClip clip = Import(ClipFolder + Rolls[i].File + ".fbx", Rolls[i].State, Rolls[i].First, Rolls[i].Last);
                if (clip == null || locomotion == null)
                {
                    Debug.LogError($"DodgeSetup: {Rolls[i].File} or the Locomotion state is missing.");
                    return;
                }

                AnimatorState old = Find(machine, Rolls[i].State);
                if (old != null)
                {
                    machine.RemoveState(old);
                }

                AnimatorState state = machine.AddState(Rolls[i].State, new Vector3(520f, 120f + i * 60f, 0f));
                state.motion = clip;
                state.speedParameter = SpeedParameter;
                state.speedParameterActive = true;
                state.iKOnFeet = false;
                AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0.07f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, RollParameter);
                enter.AddCondition(AnimatorConditionMode.Equals, i, StyleParameter);
                AnimatorStateTransition exit = state.AddTransition(locomotion);
                exit.hasExitTime = true;
                exit.exitTime = 0.88f;
                exit.hasFixedDuration = true;
                exit.duration = 0.15f;
                serialized.FindProperty(Rolls[i].Field + ".ClipSeconds").floatValue = clip.length;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            var motor = Object.FindAnyObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            if (motor == null)
            {
                Debug.LogWarning("DodgeSetup: no player in the open scene - open WorldGenTest and run it again.");
                return;
            }

            PlayerDodge dodge = motor.GetComponent<PlayerDodge>();
            if (dodge == null)
            {
                dodge = Undo.AddComponent<PlayerDodge>(motor.gameObject);
            }

            var player = new SerializedObject(dodge);
            player.FindProperty("_settings").objectReferenceValue = settings;
            player.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(motor.gameObject.scene);
            Debug.Log("DodgeSetup: done - save the scene.");
        }

        private static AnimationClip Import(string path, string name, int first, int last)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            {
                return null;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            ModelImporterClipAnimation clip = importer.defaultClipAnimations[0];
            clip.name = name;
            clip.firstFrame = first;
            clip.lastFrame = last;
            clip.loopTime = false;
            // Turn and height belong to the pose; the way forward is thrown away (no root motion).
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = false;
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip made && made.name == name)
                {
                    return made;
                }
            }

            return null;
        }

        private static void AddParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                if (parameter.name == name)
                {
                    return;
                }
            }

            controller.AddParameter(name, type);
        }

        private static AnimatorState Find(AnimatorStateMachine machine, string name)
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name == name)
                {
                    return child.state;
                }
            }

            return null;
        }
    }
}
