// Scratch Editor only. Copy alongside MirrorChecks, DuelChecks and PerformanceProbe.
using UnityEditor;
using UnityEditor.Build.Reporting;
public static class PerformanceBuild {public static void Build(){NorthPoleForestMeshes.Build(); NorthPoleNetworkBuild.Prepare();var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/SantaExploration.unity","Assets/Scenes/NorthPoleBaseBuilding.unity"},locationPathName="Builds/Probe/Game.exe",target=BuildTarget.StandaloneWindows64,extraScriptingDefines=new[]{"DTNP_MIRROR_CHECKS","DTNP_DUEL_CHECKS","DTNP_PERFORMANCE_CHECKS"}});if(r.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");}}


