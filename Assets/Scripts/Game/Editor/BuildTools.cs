using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    public static class BuildTools
    {
        [MenuItem("Tools/Build/Android Test APK")]
        public static void BuildAndroidTest()
        {
            string outputPath = "Builds/Android/MergeShooter_Test.apk";
            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                scenes = new[] { "Assets/Scenes/Trail.unity" };
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            Debug.Log($"[BuildTools] Starting Android Test Build -> {outputPath} (Scenes: {string.Join(", ", scenes)})");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildTools] Android Test Build SUCCEEDED: {summary.outputPath}, Size: {summary.totalSize / (1024f * 1024f):F2} MB, Duration: {summary.totalTime.TotalSeconds:F1}s");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            else
            {
                Debug.LogError($"[BuildTools] Android Test Build FAILED: {summary.result}, Errors: {summary.totalErrors}, Warnings: {summary.totalWarnings}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
