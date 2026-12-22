// Copy into a scratch project's Assets/Editor only; never ship verification helpers.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CleanBuildChecks
{
    [Serializable] public class ImporterUpgrades { public List<string> paths = new List<string>(); }
    public static void UpgradeImporters()
    {
        var upgrades = new ImporterUpgrades();
        foreach (string path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/")))
        {
            if (!File.Exists(path + ".meta")) continue;
            string metadata = File.ReadAllText(path + ".meta");
            var model = Regex.Match(metadata, @"(?ms)^ModelImporter:.*?^  serializedVersion: (\d+)");
            var texture = Regex.Match(metadata, @"(?ms)^TextureImporter:.*?^  serializedVersion: (\d+)");
            if ((model.Success && int.Parse(model.Groups[1].Value) < 25)
                || (texture.Success && int.Parse(texture.Groups[1].Value) < 10)) upgrades.paths.Add(path);
        }
        AssetDatabase.ForceReserializeAssets(upgrades.paths, ForceReserializeAssetsOptions.ReserializeMetadata);
        File.WriteAllText("importer-upgrade.json", JsonUtility.ToJson(upgrades, true));
        Debug.Log("IMPORTER_UPGRADE_OK " + upgrades.paths.Count);
    }

    [Serializable] public class Message { public string type, text; }
    [Serializable] public class Result
    {
        public string result;
        public int warnings, errors;
        public int catalogAssets, colliderMeshes;
        public string fingerprint;
        public List<Message> diagnostics = new List<Message>();
        public List<string> changedAssets = new List<string>();
    }

    public static void Build()
    {
        var result = new Result();
        Application.LogCallback capture = (text, trace, type) =>
        {
            if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                result.diagnostics.Add(new Message { type = type.ToString(), text = text });
        };
        Application.logMessageReceived += capture;
        try
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string[] meshes = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(File.Exists).Distinct().ToArray();
            var before = meshes.ToDictionary(p => p, File.ReadAllBytes);
            var setup = EditorSceneManager.GetSceneManagerSetup();
            NorthPoleCollisionBuild.Prepare();
            Require(EditorSceneManager.GetSceneManagerSetup().Select(s => s.path)
                .SequenceEqual(setup.Select(s => s.path)), "Open scene setup changed");
            foreach (string path in meshes)
                if (!before[path].SequenceEqual(File.ReadAllBytes(path))) result.changedAssets.Add(path);
            var prepared = meshes.ToDictionary(p => p, File.ReadAllBytes);
            NorthPoleCollisionBuild.Prepare();
            Require(meshes.All(p => prepared[p].SequenceEqual(File.ReadAllBytes(p))), "Collision preparation is not idempotent");
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var collider in root.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (collider.sharedMesh == null || !AssetDatabase.GetAssetPath(collider.sharedMesh).StartsWith("Assets/")) continue;
                    Require(collider.sharedMesh.HasPreBakeCollisionMesh(collider.convex), "Collision flag missing: " + collider.name);
                    result.colliderMeshes++;
                }
            }
            NorthPoleNetworkBuild.Prepare();
            var catalog = AssetDatabase.LoadAssetAtPath<NorthPoleNetworkAssets>("Assets/Resources/NorthPoleNetworkAssets.asset");
            result.fingerprint = catalog.fingerprint;
            result.catalogAssets = catalog.assets.Length;
            Require(catalog.assets.All(a => a is Mesh || a is Material || a is Texture2D), "Unexpected catalog asset type");
            var catalogBytes = File.ReadAllBytes(AssetDatabase.GetAssetPath(catalog));
            NorthPoleNetworkBuild.Prepare();
            Require(catalogBytes.SequenceEqual(File.ReadAllBytes(AssetDatabase.GetAssetPath(catalog))), "Catalog is not stable");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = "Builds/Clean/DefendTheNorthPole.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            result.result = report.summary.result.ToString();
            result.warnings = report.summary.totalWarnings;
            result.errors = report.summary.totalErrors;
            Require(report.summary.result == BuildResult.Succeeded, "Player build failed");
            Require(result.warnings == 0 && result.errors == 0 && result.diagnostics.Count == 0, "Build has diagnostics");
            Debug.Log("CLEAN_BUILD_ALL_OK");
        }
        finally
        {
            Application.logMessageReceived -= capture;
            File.WriteAllText("clean-build-report.json", JsonUtility.ToJson(result, true));
        }
    }
    static void Require(bool valid, string message) { if (!valid) throw new Exception(message); }
}
