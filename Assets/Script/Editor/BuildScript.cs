using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One-click multi-platform builds. Menu: Build > Build All Platforms.
// Each target is skipped with a warning if its build-support module isn't installed.
public static class BuildScript
{
    private static string[] EnabledScenes =>
        EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

    [MenuItem("Build/Build All Platforms")]
    public static void BuildAll()
    {
        BuildWindows();
        BuildMac();
        BuildLinux();
        BuildWebGL();
        Debug.Log("[BuildScript] Build All finished — see per-target results above and the Builds/ folder.");
    }

    [MenuItem("Build/Windows (x64)")]
    public static void BuildWindows() =>
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/BelowHell.exe");

    [MenuItem("Build/macOS")]
    public static void BuildMac() =>
        Build(BuildTarget.StandaloneOSX, "Builds/macOS/BelowHell.app");

    [MenuItem("Build/Linux (x64)")]
    public static void BuildLinux() =>
        Build(BuildTarget.StandaloneLinux64, "Builds/Linux/BelowHell.x86_64");

    [MenuItem("Build/WebGL")]
    public static void BuildWebGL() =>
        Build(BuildTarget.WebGL, "Builds/WebGL");

    private static void Build(BuildTarget target, string locationPathName)
    {
        BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);

        if (!BuildPipeline.IsBuildTargetSupported(group, target))
        {
            Debug.LogWarning($"[BuildScript] Skipping {target}: build-support module not installed (add it via the Unity Hub).");
            return;
        }

        string[] scenes = EnabledScenes;
        if (scenes.Length == 0)
        {
            Debug.LogError("[BuildScript] No enabled scenes in Build Settings — nothing to build.");
            return;
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = locationPathName,
            target = target,
            targetGroup = group,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
            Debug.Log($"[BuildScript] {target} succeeded ({summary.totalSize} bytes) -> {locationPathName}");
        else
            Debug.LogError($"[BuildScript] {target} FAILED with {summary.totalErrors} error(s).");
    }
}
