using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class CiBuild
{
    public static void BuildIOS()
    {
        var bundleIdentifier = Environment.GetEnvironmentVariable("IOS_BUNDLE_ID");
        if (string.IsNullOrWhiteSpace(bundleIdentifier))
        {
            bundleIdentifier = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.iOS);
        }
        if (string.IsNullOrWhiteSpace(bundleIdentifier))
        {
            bundleIdentifier = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
        }
        if (string.IsNullOrWhiteSpace(bundleIdentifier))
        {
            throw new InvalidOperationException(
                "Set IOS_BUNDLE_ID to a bundle identifier authorized by your signing profile.");
        }

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, bundleIdentifier);

        var scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();
        if (scenes.Length == 0)
        {
            throw new InvalidOperationException("No enabled scenes were found in Build Settings.");
        }

        var outputPath = Path.GetFullPath("build/ios-project");
        Directory.CreateDirectory(outputPath);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"iOS export failed: {report.summary.result} ({report.summary.totalErrors} errors).");
        }
    }
}
