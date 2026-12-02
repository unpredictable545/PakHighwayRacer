using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// AndroidBuilder.cs — one-click APK build (menu: Pak Highway Racer → Build APK).
/// Applies all required player settings first:
///   • package id  com.myname.pakhighwayracer
///   • IL2CPP + ARM64 (per spec)
///   • landscape orientation, offline (no cloud services)
/// then builds Builds/PakHighwayRacer.apk.
/// </summary>
public static class AndroidBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string ApkPath = "Builds/PakHighwayRacer.apk";

    [MenuItem("Pak Highway Racer/Build APK")]
    public static void BuildApk()
    {
        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            Debug.LogError("[PakHighwayRacer] Could not switch build target to Android. " +
                           "Install Android Build Support via Unity Hub first.");
            return;
        }

        ApplyPlayerSettings();
        EnsureSceneExists();

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            string full = Path.GetFullPath(ApkPath);
            Debug.Log("[PakHighwayRacer] APK built OK → " + full +
                      "  (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
            EditorUtility.RevealInFinder(full);
        }
        else
        {
            Debug.LogError("[PakHighwayRacer] APK build FAILED: " + report.summary.result +
                           " — see the Console for compiler errors.");
        }
    }

    [MenuItem("Pak Highway Racer/Apply Player Settings Only")]
    public static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "MyName";
        PlayerSettings.productName = "Pak Highway Racer";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.myname.pakhighwayracer");

        // Spec: Unity 2022 LTS, IL2CPP, Android build.
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; // runs on Android 10+
        PlayerSettings.Android.bundleVersionCode = 1;

        // Landscape (racing game), fullscreen.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // Offline demo: no analytics packages are installed (see Packages/manifest.json).

        AssetDatabase.SaveAssets();
        Debug.Log("[PakHighwayRacer] Player settings applied " +
                  "(com.myname.pakhighwayracer, IL2CPP, ARM64, minSdk 24).");
    }

    public static void EnsureSceneExists()
    {
        if (!Directory.Exists("Assets/Scenes"))
            Directory.CreateDirectory("Assets/Scenes");

        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PakHighwayRacer] Created empty scene " + ScenePath +
                      " (Bootstrap builds everything at runtime).");
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    /// <summary>
    /// Materialise the five code defaults as ScriptableObject assets under
    /// Assets/Resources/Cars so designers can edit them in the Inspector
    /// (referenced by CarDatabase / CarProperties docs and the README).
    /// </summary>
    [MenuItem("Pak Highway Racer/Create Car Assets")]
    public static void CreateCarAssets()
    {
        const string dir = "Assets/Resources/Cars";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        int created = 0;
        foreach (CarProperties def in CarDatabase.DefaultCars())
        {
            string path = dir + "/" + def.carName.Replace(" ", "") + ".asset";
            CarProperties existing = AssetDatabase.LoadAssetAtPath<CarProperties>(path);
            if (existing != null)
            {
                Debug.Log("[PakHighwayRacer] Already exists: " + path);
                continue;
            }
            AssetDatabase.CreateAsset(def, path);
            created++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PakHighwayRacer] Created " + created + " car asset(s) in " + dir +
                  " — edit them in the Inspector; the garage loads them at runtime.");
    }
}
