using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit authoring tool; retains generated GUIDs and never regenerates scenes.
public static class StoneMineImport
{
    public const float FoundationDepth = .12f;
    public const string Root = "Assets/Buildings/StoneMine";
    public const string PrefabPath = "Assets/Resources/Buildings/StoneMine.prefab";
    [MenuItem("Tools/Defend the North Pole/Import Stone Mine")]
    public static void Build()
    {
        BuildMine(Root, "StoneMine", false);
    }
    public static void BuildMine(string assetRoot, string assetName, bool limitFootprint)
    {
        string prefabPath="Assets/Resources/Buildings/"+assetName+".prefab";
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory("Assets/Resources/Buildings"); AssetDatabase.Refresh();
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetRoot + "/" + assetName + ".asset");
        if (mesh == null) { mesh = new Mesh { name = "Supplied " + assetName }; AssetDatabase.CreateAsset(mesh, assetRoot + "/" + assetName + ".asset"); }
        using (var r = new BinaryReader(File.OpenRead(assetRoot + "/Source/" + assetName + ".meshdata")))
        {
            if (r.ReadInt32() != 0x4D494E45) throw new InvalidDataException("Invalid mine mesh data");
            int count = r.ReadInt32(), indexCount = r.ReadInt32();
            var p = new Vector3[count]; var n = new Vector3[count]; var uv = new Vector2[count]; var indices = new int[indexCount];
            for (int i = 0; i < count; i++) { p[i] = V3(r); n[i] = V3(r); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
            for (int i = 0; i < indexCount; i++) indices[i] = r.ReadInt32();
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing mine data");
            mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32; mesh.vertices = p; mesh.normals = n; mesh.uv = uv; mesh.triangles = indices;
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); EditorUtility.SetDirty(mesh);
        }
        var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!raw.LoadImage(File.ReadAllBytes(assetRoot + "/Source/MetallicRoughness.png"))) throw new InvalidDataException("Missing mine texture");
        var packed = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true, true);
        var pixels = raw.GetPixels();
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].b, 0, 0, 1 - pixels[i].g);
        packed.SetPixels(pixels); packed.Apply();
        string texturePath = assetRoot + "/MetallicSmoothness.png";
        File.WriteAllBytes(texturePath, packed.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(raw); UnityEngine.Object.DestroyImmediate(packed);
        AssetDatabase.Refresh(); var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath); importer.sRGBTexture = false; importer.SaveAndReimport();
        var material = AssetDatabase.LoadAssetAtPath<Material>(assetRoot + "/" + assetName + ".mat");
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, assetRoot + "/" + assetName + ".mat"); }
        material.shader = Shader.Find("Universal Render Pipeline/Lit"); material.color = Color.white;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(assetRoot + "/Source/BaseColor.png"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1); material.EnableKeyword("_METALLICSPECGLOSSMAP"); EditorUtility.SetDirty(material);
        const string dustPath = "Assets/Resources/Buildings/ConstructionDust.mat";
        var dust = AssetDatabase.LoadAssetAtPath<Material>(dustPath);
        if (dust == null) { dust = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(dust, dustPath); }
        dust.SetFloat("_Surface", 1); dust.SetFloat("_Blend", 0);
        dust.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); dust.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        dust.SetFloat("_ZWrite", 0); dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); dust.renderQueue = 3000;
        EditorUtility.SetDirty(dust);
        var root = new GameObject(assetName);
        try
        {
            var model = new GameObject("Supplied mesh"); model.transform.SetParent(root.transform, false);
            model.AddComponent<MeshFilter>().sharedMesh = mesh; model.AddComponent<MeshRenderer>().sharedMaterial = material;
            float scale = 4.2f / mesh.bounds.size.y;
            if(limitFootprint)scale=Mathf.Min(scale,5f/Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.z));
            model.transform.localScale = Vector3.one * scale;
            // The supplied coal entrance faces -X; turn it toward the fixed south work point.
            var facing=assetName=="CoalMine"?Quaternion.Euler(0,-90,0):Quaternion.identity;
            model.transform.localRotation=facing;
            model.transform.localPosition = facing * (new Vector3(-mesh.bounds.center.x, -mesh.bounds.min.y, -mesh.bounds.center.z) * scale) - Vector3.up * FoundationDepth;
            var box = root.AddComponent<BoxCollider>(); box.center = Vector3.up * (mesh.bounds.size.y * scale * .5f - FoundationDepth);
            box.size = (assetName=="CoalMine"?new Vector3(mesh.bounds.size.z,mesh.bounds.size.y,mesh.bounds.size.x):mesh.bounds.size)*scale;
            if(assetName=="CoalMine")CoalMineWheelImport.Split(root,model.transform,mesh,material);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath); AssetDatabase.SaveAssets();
            Debug.Log(assetName+"_IMPORT_COMPLETE: " + mesh.vertexCount + " vertices, " + mesh.triangles.Length / 3 + " triangles, grounded height " + mesh.bounds.size.y * scale);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
}
