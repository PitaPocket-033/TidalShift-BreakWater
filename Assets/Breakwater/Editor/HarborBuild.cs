using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class HarborBuild
{
    [MenuItem("Breakwater/Build Windows EXE")]
    public static void Windows()
    {
        EnsureSceneAndSettings();

        string dir = Path.Combine(Directory.GetCurrentDirectory(), "Submission", "5A_241976_PROJECT", "Build_Windows");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        string dest = Path.Combine(dir, "TidalShiftBreakwater.exe");

        var report = BuildPipeline.BuildPlayer(
            new[] { "Assets/Scenes/SampleScene.unity" },
            dest,
            BuildTarget.StandaloneWindows64,
            BuildOptions.None);

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception("Windows build failed: " + report.summary.result);
        }
        Debug.Log($"[Breakwater] Windows build succeeded: {dest} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
    }

    [MenuItem("Breakwater/Build Android APK")]
    public static void Android()
    {
        EnsureSceneAndSettings();

        string dest = System.Environment.GetEnvironmentVariable("BREAKWATER_APK");
        if (string.IsNullOrEmpty(dest)) dest = "Submission/5A_241976_PROJECT/5A_241976_PROJECT.apk";
        string dir = Path.GetDirectoryName(dest);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

        var report = BuildPipeline.BuildPlayer(
            new[] { "Assets/Scenes/SampleScene.unity" },
            dest,
            BuildTarget.Android,
            BuildOptions.None);

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception("Android build failed: " + report.summary.result);
        }
        Debug.Log($"[Breakwater] Android build succeeded: {dest}");
    }

    [MenuItem("Breakwater/Build WebGL")]
    public static void WebGL()
    {
        EnsureSceneAndSettings();
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;

        string dest = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "WebGL");
        if (!Directory.Exists(dest)) Directory.CreateDirectory(dest);

        var report = BuildPipeline.BuildPlayer(
            new[] { "Assets/Scenes/SampleScene.unity" },
            dest,
            BuildTarget.WebGL,
            BuildOptions.None);

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new System.Exception("WebGL build failed: " + report.summary.result);
        }
        Debug.Log($"[Breakwater] WebGL build succeeded: {dest}");
    }

    private static void EnsureSceneAndSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };
        PlayerSettings.companyName = "AirUniversity_CG223";
        PlayerSettings.productName = "Tidal Shift Breakwater";
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
    }
}
