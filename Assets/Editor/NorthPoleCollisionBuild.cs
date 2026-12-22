using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Persist Unity 6.6's explicit collision baking flags before collecting build assets.
public sealed class NorthPoleCollisionBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;
    public void OnPreprocessBuild(BuildReport report) => Prepare();

    [MenuItem("Tools/Defend the North Pole/Prepare Collision Assets")]
    public static void Prepare()
    {
        var meshes = new Dictionary<Mesh, int>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            Collect(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)), meshes);

        // Preview scenes do not replace, dirty or save the user's open scenes.
        foreach (var entry in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            var scene = EditorSceneManager.OpenPreviewScene(entry.path);
            try
            {
                foreach (var root in scene.GetRootGameObjects()) Collect(root, meshes);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        var models = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in meshes)
        {
            string path = AssetDatabase.GetAssetPath(pair.Key);
            // Built-in and runtime-generated meshes are managed by Unity/runtime cooking.
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
            if (AssetImporter.GetAtPath(path) is ModelImporter)
            {
                models.TryGetValue(path, out int modes);
                models[path] = modes | pair.Value;
                continue;
            }
            bool changed = false;
            for (int mode = 0; mode < 2; mode++)
            {
                bool convex = mode == 1;
                if ((pair.Value & (1 << mode)) == 0 || pair.Key.HasPreBakeCollisionMesh(convex)) continue;
                pair.Key.SetPreBakeCollisionMesh(convex, true);
                changed = true;
            }
            if (changed)
            {
                EditorUtility.SetDirty(pair.Key);
                AssetDatabase.SaveAssetIfDirty(pair.Key);
            }
        }
        foreach (var pair in models)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(pair.Key);
            bool changed = false;
            for (int mode = 0; mode < 2; mode++)
            {
                bool convex = mode == 1;
                if ((pair.Value & (1 << mode)) == 0 || importer.HasPreBakeCollisionMesh(convex)) continue;
                importer.SetPreBakeCollisionMesh(convex, true);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }
    }

    static void Collect(GameObject root, Dictionary<Mesh, int> meshes)
    {
        if (root == null) return;
        foreach (var collider in root.GetComponentsInChildren<MeshCollider>(true))
        {
            var mesh = collider.sharedMesh;
            if (mesh == null) continue;
            meshes.TryGetValue(mesh, out int modes);
            meshes[mesh] = modes | (collider.convex ? 2 : 1);
        }
    }
}
