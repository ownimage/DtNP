// Scratch Editor only; check-only scripts must not be present in a release build.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class MenuBuildChecks
{
    public static void BuildChecks() => Build("Builds/MenuChecks/MenuChecks.exe", true);
    public static void BuildPlayer() => Build("Builds/DefendTheNorthPole/DefendTheNorthPole.exe", false);
    static void Build(string output, bool checks)
    {
        NorthPoleNetworkBuild.Prepare();
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SantaExploration.unity", "Assets/Scenes/NorthPoleBaseBuilding.unity" },
            target = BuildTarget.StandaloneWindows64, locationPathName = output,
            options = checks ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = checks ? new[] { "DTNP_NETWORK_CHECKS", "DTNP_TOUCH_CHECKS" } : new string[0]
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Menu player build failed: " + report.summary.result);
        Debug.Log(checks ? "MENU_CHECK_BUILD_OK" : "MENU_PLAYER_BUILD_OK");
    }
}
