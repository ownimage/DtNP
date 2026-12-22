// Scratch Assets/Editor only.
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class MirrorBuildChecks
{
    public static void BuildChecks()=>Build("Builds/MirrorChecks/MirrorChecks.exe",true);
    public static void BuildPlayer()=>Build("Builds/FactionChoice/DefendTheNorthPole.exe",false);
    static void Build(string path,bool checks)
    {
        NorthPoleNetworkBuild.Prepare();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/SantaExploration.unity","Assets/Scenes/NorthPoleBaseBuilding.unity"},locationPathName=path,target=BuildTarget.StandaloneWindows64,options=checks?BuildOptions.Development:BuildOptions.None,extraScriptingDefines=checks?new[]{"DTNP_MIRROR_CHECKS","DTNP_DUEL_CHECKS"}:new string[0]});
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Mirror build failed: "+report.summary.result);
        Debug.Log(checks?"MIRROR_CHECK_BUILD_OK":"MIRROR_PLAYER_BUILD_OK");
    }
}
