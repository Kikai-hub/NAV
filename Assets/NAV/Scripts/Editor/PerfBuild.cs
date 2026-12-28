using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// Builds for tests and measurements (2026-12-28): the demo with frame timings on. Demo mode and the timing switch are on for the build only and
    /// put back after it. The cache is cleaned: a release right after a development build came out with a corrupted globalgamemanagers.assets. Results go to Builds/&lt;name&gt;, one line to Builds/&lt;name&gt;_result.txt.
    /// </summary>
    internal static class PerfBuild
    {
        [MenuItem("NAV/Dev/Build For Measuring (release)")]
        private static void Release() => Build("Perf", false);

        [MenuItem("NAV/Dev/Build For Profiling (development)")]
        private static void Development() => Build("PerfDev", true);

        internal static string Build(string name, bool development)
        {
            var demo = Resources.Load<ScriptableObject>("DemoConfig");
            var serialized = new SerializedObject(demo);
            SerializedProperty enabled = serialized.FindProperty("_enabled");
            bool demoWas = enabled.boolValue, timingWas = PlayerSettings.enableFrameTimingStats;
            string result;
            try
            {
                enabled.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(demo);
                PlayerSettings.enableFrameTimingStats = true;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = $"Builds/{name}/NAV.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = (development ? BuildOptions.Development : BuildOptions.None) | BuildOptions.CleanBuildCache,
                });
                result = $"{report.summary.result} errors {report.summary.totalErrors} seconds {report.summary.totalTime.TotalSeconds:0} MB {report.summary.totalSize / 1048576}";
            }
            catch (Exception e)
            {
                result = "Failed " + e.Message;
            }
            finally
            {
                serialized.Update();
                enabled.boolValue = demoWas;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(demo);
                PlayerSettings.enableFrameTimingStats = timingWas;
            }

            File.WriteAllText($"Builds/{name}_result.txt", result);
            Debug.Log($"{nameof(PerfBuild)}: {name} {result}");
            return result;
        }
    }
}
