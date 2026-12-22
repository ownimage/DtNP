using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Object = UnityEngine.Object;

// Keep networking assets and the content handshake identical in Editor and player builds.
public sealed class NorthPoleNetworkBuild : IPreprocessBuildWithReport
{
    const string Path = "Assets/Resources/NorthPoleNetworkAssets.asset";
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) => Prepare();

    [InitializeOnLoadMethod]
    static void Install()
    {
        EditorApplication.playModeStateChanged -= PlayModeChanged;
        EditorApplication.playModeStateChanged += PlayModeChanged;
    }
    static void PlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) Prepare();
    }

    [MenuItem("Tools/Defend the North Pole/Prepare Network Assets")]
    public static void Prepare()
    {
        var all = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)
            && p != Path && !AssetDatabase.IsValidFolder(p)).OrderBy(p => p, StringComparer.Ordinal).ToArray();
        var roots = all.Where(p => p.Contains("/Resources/") || p == "Assets/Scenes/SantaExploration.unity"
            || p == "Assets/Scenes/NorthPoleBaseBuilding.unity").ToArray();
        var references = new Dictionary<string, Object>(StringComparer.Ordinal);
        foreach (var path in AssetDatabase.GetDependencies(roots, true))
        {
            // Scenes contribute dependencies, but cannot be loaded as ordinary asset containers.
            if (path == Path || path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Mesh || asset is Material || asset is Texture2D) Add(asset, references);
        }
        foreach (PrimitiveType type in Enum.GetValues(typeof(PrimitiveType)))
        {
            var primitive = GameObject.CreatePrimitive(type);
            Add(primitive.GetComponent<MeshFilter>().sharedMesh, references);
            Add(primitive.GetComponent<Renderer>().sharedMaterial, references);
            Object.DestroyImmediate(primitive);
        }
        var contents = new StringBuilder("DtNP direct protocol 1\n");
        foreach (var path in all.Where(p => !p.StartsWith("Assets/Editor/", StringComparison.Ordinal)))
            contents.Append(path).Append(':').Append(AssetDatabase.GetAssetDependencyHash(path)).Append('\n');
        string fingerprint;
        using (var hash = SHA256.Create())
            fingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(contents.ToString()))).Replace("-", "");
        var catalog = AssetDatabase.LoadAssetAtPath<NorthPoleNetworkAssets>(Path);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<NorthPoleNetworkAssets>();
            AssetDatabase.CreateAsset(catalog, Path);
        }
        var assets = references.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Value).ToArray();
        if (catalog.fingerprint == fingerprint && catalog.assets != null && catalog.assets.SequenceEqual(assets)) return;
        catalog.fingerprint = fingerprint;
        catalog.assets = assets;
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
        Debug.Log("NETWORK_ASSETS_OK " + catalog.assets.Length + " assets; " + fingerprint);
    }

    static void Add(Object asset, Dictionary<string, Object> references)
    {
        if (asset != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id))
            references[guid + ":" + id.ToString(System.Globalization.CultureInfo.InvariantCulture)] = asset;
    }
}
