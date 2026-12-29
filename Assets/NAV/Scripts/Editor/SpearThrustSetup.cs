using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// The spear's second thrust (2026-12-29) - NAV > Animation > Set Up Second Spear Thrust. The pack has one polearm
    /// clip, and mirrored it went 0.75 m wide, so the combo was thrust, the same thrust, slam. The second one is made
    /// out of the first, for both bodies: it starts from the drawn-back pose instead of winding up from the guard (a
    /// quick follow-up) and the body leans deeper into it, so it looks and reaches different while the spear goes
    /// along the same tested line. All its curves are cut and moved together, the contact window (HitActive) and the
    /// turn of the torso (AttackTwist) with them.
    /// </summary>
    internal static class SpearThrustSetup
    {
        internal const string ClipName = "AttackPolearm02";
        private const string Folder = "Assets/NAV/Animations/Player/Combat/";
        private const string ControllerPath = "Assets/NAV/Animations/Player/PlayerAnimatorController.controller";
        private const string FemalePath = "Assets/NAV/Animations/Player/PlayerAnimator_Female.overrideController";
        private const string StateName = "Polearm Thrust Other Side";
        // Share of the time before the blow that is left out.
        private const float CutShare = 0.45f;
        // Added to the spine's bend at the blow (muscle units, - = forward).
        private const float Lean = -0.28f;
        private const float SampleRate = 60f;

        [MenuItem("NAV/Animation/Set Up Second Spear Thrust")]
        internal static void Build()
        {
            AnimationClip male = Make(string.Empty);
            AnimationClip female = Make("F_");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                foreach (ChildAnimatorState child in layer.stateMachine.states)
                {
                    if (child.state.name == StateName)
                    {
                        child.state.motion = male;
                        child.state.mirror = false;
                        EditorUtility.SetDirty(child.state);
                    }
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            var women = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(FemalePath);
            if (women != null && female != null)
            {
                women[male] = female;
                EditorUtility.SetDirty(women);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"SpearThrustSetup: {male.length:0.00} s, the blow from {HitStart(male):0.00} s.");
        }

        internal static AnimationClip Make(string prefix)
        {
            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Folder}{prefix}AttackPolearm01.anim");
            if (source == null)
            {
                return null;
            }

            float hit = HitStart(source);
            float cut = hit * CutShare;
            float length = source.length - cut;
            AnimationClip clip = Object.Instantiate(source);
            clip.name = prefix + ClipName;
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve from = AnimationUtility.GetEditorCurve(source, binding);
                bool step = binding.propertyName == "HitActive";
                bool lean = binding.propertyName == "Spine Front-Back" || binding.propertyName == "Chest Front-Back";
                var curve = new AnimationCurve();
                if (step)
                {
                    foreach (Keyframe key in from.keys.Where(k => k.time >= cut))
                    {
                        curve.AddKey(new Keyframe(key.time - cut, key.value, 0f, 0f));
                    }

                    curve.AddKey(new Keyframe(0f, 0f, 0f, 0f));
                }
                else
                {
                    int frames = Mathf.CeilToInt(length * SampleRate);
                    for (int i = 0; i <= frames; i++)
                    {
                        float time = Mathf.Min(length, i / SampleRate);
                        float value = from.Evaluate(time + cut);
                        curve.AddKey(new Keyframe(time, lean ? value + Lean * LeanAt(time, hit - cut, length) : value));
                    }

                    for (int i = 0; i < curve.length; i++)
                    {
                        curve.SmoothTangents(i, 0f);
                    }
                }

                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0f;
            settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            string path = $"{Folder}{prefix}{ClipName}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }

            EditorUtility.CopySerialized(clip, existing);
            Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        // Grows until the blow, holds a moment, goes back by the end.
        private static float LeanAt(float time, float hit, float length)
        {
            float held = hit + 0.12f;
            return time < hit ? Mathf.SmoothStep(0f, 1f, time / Mathf.Max(0.01f, hit))
                : time < held ? 1f : Mathf.SmoothStep(1f, 0f, (time - held) / Mathf.Max(0.01f, length - held));
        }

        private static float HitStart(AnimationClip clip)
        {
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName == "HitActive")
                {
                    return AnimationUtility.GetEditorCurve(clip, binding).keys.First(key => key.value > 0.5f).time;
                }
            }

            return 0f;
        }
    }
}
