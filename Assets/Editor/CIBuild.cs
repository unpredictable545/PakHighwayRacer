using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// CIBuild.cs — entry point for GitHub Actions (game-ci/unity-builder).
/// Applies the same player settings as the local menu build, then builds
/// the APK to a fixed path the workflow uploads as an artifact.
/// </summary>
public static class CIBuild
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string OutputPath = "build/Android/PakHighwayRacer.apk";

    public static void BuildAndroid()
    {
        AndroidBuilder.ApplyPlayerSettings();
        AndroidBuilder.EnsureSceneExists();

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[CIBuild] APK OK → " + OutputPath +
                      " (" + (summary.totalSize / (1024 * 1024)) + " MB)");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError("[CIBuild] FAILED: " + summary.result +
                           " errors=" + summary.totalErrors);
            EditorApplication.Exit(1);
        }
    }
}
