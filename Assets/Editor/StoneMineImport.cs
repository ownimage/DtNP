using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit authoring tool; retains generated GUIDs and never regenerates scenes.
public static class StoneMineImport
{
    public const string Root = "Assets/Buildings/StoneMine";
    public const string PrefabPath = "Assets/Resources/Buildings/StoneMine.prefab";
    [MenuItem("Tools/Defend the North Pole/Import Stone Mine")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory("Assets/Resources/Buildings"); AssetDatabase.Refresh();
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/StoneMine.asset");
        if (mesh == null) { mesh = new Mesh { name = "Supplied stone mine" }; AssetDatabase.CreateAsset(mesh, Root + "/StoneMine.asset"); }
        using (var r = new BinaryReader(File.OpenRead(Root + "/Source/StoneMine.meshdata")))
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
        if (!raw.LoadImage(File.ReadAllBytes(Root + "/Source/MetallicRoughness.png"))) throw new InvalidDataException("Missing mine texture");
        var packed = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true, true);
        var pixels = raw.GetPixels();
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].b, 0, 0, 1 - pixels[i].g);
        packed.SetPixels(pixels); packed.Apply();
        string texturePath = Root + "/MetallicSmoothness.png";
        File.WriteAllBytes(texturePath, packed.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(raw); UnityEngine.Object.DestroyImmediate(packed);
        AssetDatabase.Refresh(); var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath); importer.sRGBTexture = false; importer.SaveAndReimport();
        var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/StoneMine.mat");
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, Root + "/StoneMine.mat"); }
        material.shader = Shader.Find("Universal Render Pipeline/Lit"); material.color = Color.white;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Source/BaseColor.png"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1); material.EnableKeyword("_METALLICSPECGLOSSMAP"); EditorUtility.SetDirty(material);
        const string dustPath = "Assets/Resources/Buildings/ConstructionDust.mat";
        var dust = AssetDatabase.LoadAssetAtPath<Material>(dustPath);
        if (dust == null) { dust = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(dust, dustPath); }
        dust.SetFloat("_Surface", 1); dust.SetFloat("_Blend", 0);
        dust.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); dust.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        dust.SetFloat("_ZWrite", 0); dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); dust.renderQueue = 3000;
        EditorUtility.SetDirty(dust);
        var root = new GameObject("Stone mine");
        try
        {
            var model = new GameObject("Supplied mesh"); model.transform.SetParent(root.transform, false);
            model.AddComponent<MeshFilter>().sharedMesh = mesh; model.AddComponent<MeshRenderer>().sharedMaterial = material;
            float scale = 4.2f / mesh.bounds.size.y;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(-mesh.bounds.center.x, -mesh.bounds.min.y, -mesh.bounds.center.z) * scale;
            var box = root.AddComponent<BoxCollider>(); box.center = Vector3.up * 2.1f; box.size = mesh.bounds.size * scale;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); AssetDatabase.SaveAssets();
            Debug.Log("STONE_MINE_IMPORT_COMPLETE: " + mesh.vertexCount + " vertices, " + mesh.triangles.Length / 3 + " triangles, 4.2m grounded height");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
}
