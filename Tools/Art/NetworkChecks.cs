// Copy to the isolated project's Assets/Editor. Never ship verification helpers.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class NetworkChecks
{
    public static void Build()
    {
        NorthPoleNetworkBuild.Prepare();
        string output = Path.GetFullPath("Builds/NetworkCheck.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SantaExploration.unity", "Assets/Scenes/NorthPoleBaseBuilding.unity" },
            target = BuildTarget.StandaloneWindows64,
            locationPathName = output,
            options = BuildOptions.Development,
            extraScriptingDefines = new[] { "DTNP_NETWORK_CHECKS" }
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Network check player build failed: " + report.summary.result);
        Debug.Log("NETWORK_CHECK_BUILD_OK " + output);
    }
    public static void BuildPlayer()
    {
        NorthPoleNetworkBuild.Prepare();
        string output = Path.GetFullPath("Builds/DefendTheNorthPole/DefendTheNorthPole.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SantaExploration.unity", "Assets/Scenes/NorthPoleBaseBuilding.unity" },
            target = BuildTarget.StandaloneWindows64,
            locationPathName = output,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Player build failed: " + report.summary.result);
        Debug.Log("NETWORK_PLAYER_BUILD_OK " + output);
    }
}
