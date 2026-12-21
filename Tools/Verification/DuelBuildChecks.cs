// Copy to scratch Assets/Editor only.
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class DuelBuildChecks
{
    public static void BuildChecks() => Build("Builds/DuelChecks/DuelChecks.exe",true);
    public static void BuildPlayer() => Build("Builds/CommanderDuel/DefendTheNorthPole.exe",false);
    static void Build(string output,bool checks)
    {
        NorthPoleNetworkBuild.Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[]{"Assets/Scenes/SantaExploration.unity","Assets/Scenes/NorthPoleBaseBuilding.unity"},
            locationPathName = output, target = BuildTarget.StandaloneWindows64,
            options = checks ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = checks ? new[]{"DTNP_DUEL_CHECKS"} : new string[0]
        });
        if(report.summary.result != BuildResult.Succeeded)throw new Exception("Duel build failed: "+report.summary.result);
        Debug.Log(checks ? "DUEL_CHECK_BUILD_OK" : "DUEL_PLAYER_BUILD_OK");
    }
}
