using System.Collections.Generic;
using System.IO;
using System.Linq;
using NAV.Presentation.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The wolf on the developer's own rig (2026-12-18, "gray wolf (1)-rigged.fbx": the same Tripo wolf with a
    /// proper skeleton - root, Hips, Spine_1..4, Head, Tail_*, Back_/Front_Leg_* - and its own skin weights,
    /// no clips). Until now the mesh sat on the ithappy Dog_001 skeleton fitted by fit_animal.py (automatic
    /// weights), which bent it badly. NAV > Creatures > Rebuild Wolf On New Rig:
    /// <list type="bullet">
    /// <item>Art/Models/Creatures/Wolf/Wolf_Rigged.fbx: Generic, scaled to the old wolf's length, its embedded
    /// texture extracted (RiggedTextures/), material Wolf_Rigged.mat (URP Lit);</item>
    /// <item>the old clips (the dog pack's idle / walk / run, rotation-only copies in Clips/) retargeted onto the
    /// new skeleton frame by frame: each mapped bone gets the old bone's rotation away from its rest pose, in
    /// world space (so differing bone rolls don't matter) -> ClipsRigged/Wolf_&lt;clip&gt;.anim;</item>
    /// <item>Wolf_Rigged.overrideController (the same creature controller, the new clips) and ForestWolf.prefab's
    /// Model replaced by the new body, its ragdoll rebuilt (RagdollSetup knows the new bone names).</item>
    /// </list>
    /// Re-run to rebuild in place. The old Wolf_NAV files are left as they were.
    /// </summary>
    internal static class WolfRigSetup
    {
        private const string Folder = "Assets/NAV/Art/Models/Creatures/Wolf";
        private const string NewFbx = Folder + "/Wolf_Rigged.fbx";
        private const string OldFbx = Folder + "/Wolf_NAV.fbx";
        private const string OldOverride = Folder + "/Wolf_NAV.overrideController";
        private const string NewOverride = Folder + "/Wolf_Rigged.overrideController";
        private const string TextureFolder = Folder + "/RiggedTextures";
        private const string MaterialPath = Folder + "/Wolf_Rigged.mat";
        private const string ClipFolder = Folder + "/ClipsRigged";
        private const string PrefabPath = "Assets/NAV/Prefabs/Creatures/ForestWolf.prefab";
        private const float WolfMass = 45f;
        private const float FramesPerSecond = 30f;

        // Old (ithappy Dog_001) bone -> new bone. Bones of the new rig not listed keep their rest pose under
        // their parent (Spine_2, the foot tips, the nose...).
        private static readonly (string Old, string New)[] Map =
        {
            ("Root", "root"),
            ("spine.004", "Hips"),
            ("spine.005", "Spine_1"),
            ("spine.006", "Spine_2001"),
            ("spine.007", "Spine_3"),
            ("spine.008", "Spine_4"),
            ("scull", "Head"),
            ("jaw", "Chin"),
            ("ear.L", "Ear_L"),
            ("ear.R", "Ear_R"),
            ("spine.003", "Tail_Base"),
            ("spine.002", "Tail_Mid"),
            ("spine.001", "Tail_Mid001"),
            ("spine", "Tail_End"),
            ("shoulder.L", "Back_Leg_Pelvis_L"),
            ("thigh.L", "Back_Leg_Upper_L"),
            ("shin.L", "Back_Leg_Lower_L"),
            ("foot.L", "Back_Leg_Ankle_L"),
            ("toe.L", "Back_Leg_Foot_L"),
            ("shoulder.R", "Back_Leg_Pelvis_R"),
            ("thigh.R", "Back_Leg_Upper_R"),
            ("shin.R", "Back_Leg_Lower_R"),
            ("foot.R", "Back_Leg_Ankle_R"),
            ("toe.R", "Back_Leg_Foot_R"),
            ("front_shoulder.L", "Front_Leg_Shoulder_L"),
            ("front_thigh.L", "Front_Leg_Upper_L"),
            ("front_shin.L", "Front_Leg_Lower_L"),
            ("front_foot.L", "Front_Leg_Ankle_L"),
            ("front_toe.L", "Front_Leg_Foot_L"),
            ("front_shoulder.R", "Front_Leg_Shoulder_R"),
            ("front_thigh.R", "Front_Leg_Upper_R"),
            ("front_shin.R", "Front_Leg_Lower_R"),
            ("front_foot.R", "Front_Leg_Ankle_R"),
            ("front_toe.R", "Front_Leg_Foot_R"),
        };

        [MenuItem("NAV/Creatures/Rebuild Wolf On New Rig")]
        private static void Rebuild()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("WolfRigSetup: exit Play Mode first.");
                return;
            }

            if (!ImportNewModel(out Material material))
            {
                return;
            }

            var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OldOverride);
            if (overrides == null)
            {
                Debug.LogError($"WolfRigSetup: {OldOverride} not found.");
                return;
            }

            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(overrides.overridesCount);
            overrides.GetOverrides(pairs);
            Directory.CreateDirectory(ClipFolder);
            var retargeted = new Dictionary<AnimationClip, AnimationClip>();
            foreach (KeyValuePair<AnimationClip, AnimationClip> pair in pairs)
            {
                AnimationClip oldClip = pair.Value != null ? pair.Value : pair.Key;
                if (oldClip != null && !retargeted.ContainsKey(oldClip))
                {
                    retargeted[oldClip] = Retarget(oldClip);
                }
            }

            var newOverride = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(NewOverride);
            if (newOverride == null)
            {
                newOverride = new AnimatorOverrideController(overrides.runtimeAnimatorController);
                AssetDatabase.CreateAsset(newOverride, NewOverride);
            }

            newOverride.runtimeAnimatorController = overrides.runtimeAnimatorController;
            var newPairs = pairs.Select(p => new KeyValuePair<AnimationClip, AnimationClip>(p.Key,
                retargeted.TryGetValue(p.Value != null ? p.Value : p.Key, out AnimationClip clip) ? clip : p.Value)).ToList();
            newOverride.ApplyOverrides(newPairs);
            EditorUtility.SetDirty(newOverride);
            AssetDatabase.SaveAssets();

            if (!SwapPrefabModel(newOverride, material))
            {
                return;
            }

            bool ragdoll = RagdollSetup.BuildCreature(PrefabPath, WolfMass);
            AssetDatabase.SaveAssets();
            Debug.Log($"WolfRigSetup: {retargeted.Count} clips retargeted ({string.Join(", ", retargeted.Values.Select(c => c.name))}), ForestWolf on the new rig, ragdoll {(ragdoll ? "rebuilt" : "NOT rebuilt")}.");
        }

        private static bool ImportNewModel(out Material material)
        {
            material = null;
            if (AssetImporter.GetAtPath(NewFbx) is not ModelImporter importer)
            {
                Debug.LogError($"WolfRigSetup: {NewFbx} not found.");
                return false;
            }

            if (!AssetDatabase.IsValidFolder(TextureFolder))
            {
                AssetDatabase.CreateFolder(Folder, "RiggedTextures");
            }

            // The embedded base map, once.
            if (AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }).Length == 0)
            {
                importer.ExtractTextures(TextureFolder);
                AssetDatabase.Refresh();
            }

            // Length like the old wolf (its FBX bounds x the prefab's Model scale), measured at scale 1 first.
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.useFileScale = true;
            importer.globalScale = 1f;
            importer.SaveAndReimport();
            float wanted = OldWolfLength();
            float length = BodyLength(AssetDatabase.LoadAssetAtPath<GameObject>(NewFbx));
            if (wanted <= 0f || length <= 0f)
            {
                Debug.LogError($"WolfRigSetup: can't measure the wolves (old {wanted:0.00}, new {length:0.00}).");
                return false;
            }

            importer.globalScale = wanted / length;
            importer.SaveAndReimport();

            Texture2D baseMap = AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderByDescending(t => t.width * t.height).FirstOrDefault();
            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.SetTexture("_BaseMap", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.2f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            Debug.Log($"WolfRigSetup: new wolf {length:0.00} -> {wanted:0.00} m long (scale {importer.globalScale:0.####}), base map {(baseMap != null ? baseMap.name : "NONE")}.");
            return true;
        }

        // The old wolf: Wolf_NAV.fbx under a Model scaled 1.3 in ForestWolf.prefab (2026-12-05).
        private const float OldModelScale = 1.3f;

        private static float OldWolfLength() => BodyLength(AssetDatabase.LoadAssetAtPath<GameObject>(OldFbx)) * OldModelScale;

        private static float BodyLength(GameObject model)
        {
            GameObject instance = Object.Instantiate(model);
            try
            {
                var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                return skin != null ? skin.bounds.size.z : 0f;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // ---- retargeting ----

        private static AnimationClip Retarget(AnimationClip oldClip)
        {
            GameObject oldBody = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(OldFbx));
            GameObject newBody = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(NewFbx));
            try
            {
                Dictionary<string, Transform> oldBones = oldBody.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                Dictionary<string, Transform> newBones = newBody.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                var mapped = new List<(Transform Old, Transform New, Quaternion OldRest, Quaternion NewRest)>();
                foreach ((string oldName, string newName) in Map)
                {
                    if (oldBones.TryGetValue(oldName, out Transform o) && newBones.TryGetValue(newName, out Transform n))
                    {
                        mapped.Add((o, n, o.rotation, n.rotation));
                    }
                    else
                    {
                        Debug.LogWarning($"WolfRigSetup: bone pair {oldName} -> {newName} not found - left at rest.");
                    }
                }

                // Parents before children, so each world rotation is set over its parent's new pose.
                Transform[] order = newBody.GetComponentsInChildren<Transform>();
                mapped.Sort((a, b) => System.Array.IndexOf(order, a.New).CompareTo(System.Array.IndexOf(order, b.New)));

                int frames = Mathf.Max(2, Mathf.RoundToInt(oldClip.length * FramesPerSecond) + 1);
                var curves = mapped.ToDictionary(m => m.New, _ => new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() });
                for (int f = 0; f < frames; f++)
                {
                    float time = Mathf.Min(oldClip.length, f / FramesPerSecond);
                    oldClip.SampleAnimation(oldBody, time);
                    foreach (var m in mapped)
                    {
                        Quaternion delta = m.Old.rotation * Quaternion.Inverse(m.OldRest);
                        m.New.rotation = delta * m.NewRest;
                        Quaternion local = m.New.localRotation;
                        AnimationCurve[] c = curves[m.New];
                        c[0].AddKey(time, local.x);
                        c[1].AddKey(time, local.y);
                        c[2].AddKey(time, local.z);
                        c[3].AddKey(time, local.w);
                    }
                }

                string path = $"{ClipFolder}/Wolf_{oldClip.name.Replace("Dog_001_", string.Empty)}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, path);
                }

                clip.ClearCurves();
                clip.frameRate = FramesPerSecond;
                foreach (var m in mapped)
                {
                    string bonePath = AnimationUtility.CalculateTransformPath(m.New, newBody.transform);
                    AnimationCurve[] c = curves[m.New];
                    clip.SetCurve(bonePath, typeof(Transform), "localRotation.x", c[0]);
                    clip.SetCurve(bonePath, typeof(Transform), "localRotation.y", c[1]);
                    clip.SetCurve(bonePath, typeof(Transform), "localRotation.z", c[2]);
                    clip.SetCurve(bonePath, typeof(Transform), "localRotation.w", c[3]);
                }

                clip.EnsureQuaternionContinuity();
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(oldClip);
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
                return clip;
            }
            finally
            {
                Object.DestroyImmediate(oldBody);
                Object.DestroyImmediate(newBody);
            }
        }

        // ---- prefab ----

        private static bool SwapPrefabModel(AnimatorOverrideController controller, Material material)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Transform oldModel = root.transform.Find("Model");
                var creatureAnimator = root.GetComponent<CreatureAnimator>();
                if (oldModel == null || creatureAnimator == null)
                {
                    Debug.LogError($"WolfRigSetup: {PrefabPath} has no Model child or CreatureAnimator.");
                    return false;
                }

                Animator oldAnimator = oldModel.GetComponent<Animator>();
                AnimatorCullingMode culling = oldAnimator != null ? oldAnimator.cullingMode : AnimatorCullingMode.CullUpdateTransforms;
                Vector3 position = oldModel.localPosition;
                Quaternion rotation = oldModel.localRotation;
                int index = oldModel.GetSiblingIndex();
                Object.DestroyImmediate(oldModel.gameObject);

                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NewFbx), root.transform);
                model.name = "Model";
                model.transform.SetSiblingIndex(index);
                model.transform.localPosition = position;
                model.transform.localRotation = rotation;
                model.transform.localScale = Vector3.one;
                Animator animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = culling;
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                }

                var serialized = new SerializedObject(creatureAnimator);
                serialized.FindProperty("_animator").objectReferenceValue = animator;
                serialized.FindProperty("_model").objectReferenceValue = model.transform;
                serialized.FindProperty("_ragdoll").objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
