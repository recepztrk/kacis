using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class HorrorDesktopBuildTool
{
    private const string WindowsOutputPath = "Builds/Windows/FpsHorrorKit.exe";
    private const string MacOutputPath = "Builds/macOS/FpsHorrorKit.app";

    [MenuItem("Tools/Horror Kit/Build/Windows 64-bit")]
    public static void BuildWindows()
    {
        BuildStandalone(BuildTarget.StandaloneWindows64, WindowsOutputPath);
    }

    [MenuItem("Tools/Horror Kit/Build/macOS")]
    public static void BuildMacOS()
    {
        BuildStandalone(BuildTarget.StandaloneOSX, MacOutputPath);
    }

    [MenuItem("Tools/Horror Kit/Build/Windows + macOS")]
    public static void BuildWindowsAndMacOS()
    {
        if (BuildStandalone(BuildTarget.StandaloneWindows64, WindowsOutputPath))
            BuildStandalone(BuildTarget.StandaloneOSX, MacOutputPath);
    }

    private static bool BuildStandalone(BuildTarget target, string outputPath)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
        {
            Debug.LogError($"{target} build support is not installed. Install the matching module from Unity Hub.");
            EditorUtility.DisplayDialog(
                "Build module missing",
                $"{target} build support is not installed.\n\nOpen Unity Hub > Installs > Unity 6000.3.9f1 > Add modules, then install the required desktop build support.",
                "OK");
            return false;
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("No enabled scenes found in Build Settings.");
            EditorUtility.DisplayDialog("Build failed", "No enabled scenes found in Build Settings.", "OK");
            return false;
        }

        string outputDirectory = Path.GetDirectoryName(outputPath);

        if (!string.IsNullOrEmpty(outputDirectory))
            Directory.CreateDirectory(outputDirectory);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = target,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"{target} build succeeded: {summary.totalSize} bytes at {outputPath}");
            return true;
        }

        Debug.LogError($"{target} build failed with result: {summary.result}");
        EditorUtility.DisplayDialog("Build failed", $"{target} build failed. Check the Console for details.", "OK");
        return false;
    }
}
