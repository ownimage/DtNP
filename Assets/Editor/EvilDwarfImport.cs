using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit asset authoring only. Does not install enemies or modify scenes.
public static class EvilDwarfImport
{
    public const string Root = "Assets/Characters/EvilDwarf";
    public const string PrefabPath = Root + "/Evil Dwarf.prefab";
    const string Source = Root + "/Source";

    [MenuItem("Tools/Defend the North Pole/Import Evil Dwarf")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play before importing Evil Dwarf.");
        AssetDatabase.Refresh();
        GameObject root = new GameObject("Evil Dwarf");
        try
        {
            var visual = new GameObject("Imported rig").transform;
            visual.SetParent(root.transform, false);
            using (var r = new BinaryReader(File.OpenRead(Source + "/EvilDwarf.rigdata")))
            {
                if (r.ReadInt32() != 0x44574152) throw new InvalidDataException("Invalid Evil Dwarf rig data");
                int count = r.ReadInt32(), indexCount = r.ReadInt32(), nodeCount = r.ReadInt32(), jointCount = r.ReadInt32(), meshNode = r.ReadInt32();
                var vertices = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count]; var weights = new BoneWeight[count];
                var indices = new int[indexCount];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = V3(r); normals[i] = V3(r); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    weights[i] = new BoneWeight { boneIndex0 = r.ReadInt32(), boneIndex1 = r.ReadInt32(), boneIndex2 = r.ReadInt32(), boneIndex3 = r.ReadInt32(),
                        weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
                }
                for (int i = 0; i < indexCount; i++) indices[i] = r.ReadInt32();
                var nodes = new Transform[nodeCount]; var parents = new int[nodeCount];
                for (int i = 0; i < nodeCount; i++)
                {
                    parents[i] = r.ReadInt32(); int length = r.ReadInt32();
                    nodes[i] = new GameObject(Encoding.UTF8.GetString(r.ReadBytes(length))).transform;
                    nodes[i].SetParent(visual, false);
                    nodes[i].localPosition = V3(r);
                    nodes[i].localRotation = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    nodes[i].localScale = V3(r);
                }
                for (int i = 0; i < nodeCount; i++)
                    if (parents[i] >= 0) nodes[i].SetParent(nodes[parents[i]], false);
                var bones = new Transform[jointCount]; var binds = new Matrix4x4[jointCount];
                for (int i = 0; i < jointCount; i++)
                {
                    bones[i] = nodes[r.ReadInt32()];
                    var matrix = new Matrix4x4();
                    for (int c = 0; c < 4; c++) for (int row = 0; row < 4; row++) matrix[row, c] = r.ReadSingle();
                    binds[i] = matrix;
                }
                if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing rig data");
                string meshPath = Root + "/EvilDwarfMesh.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null) { mesh = new Mesh { name = "Evil Dwarf skinned mesh" }; AssetDatabase.CreateAsset(mesh, meshPath); }
                mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = vertices; mesh.normals = normals; mesh.uv = uv; mesh.triangles = indices;
                mesh.boneWeights = weights; mesh.bindposes = binds; mesh.RecalculateTangents(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                var renderer = nodes[meshNode].gameObject.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh; renderer.bones = bones; renderer.rootBone = nodes[meshNode].parent;
                renderer.quality = SkinQuality.Bone4; renderer.updateWhenOffscreen = true;
                renderer.sharedMaterial = BuildMaterial();
                EvilDwarfRigRepair.Apply(renderer);
                // Keep all source transforms/bind matrices intact. Normalize only the wrapper.
                var baked = new Mesh(); renderer.BakeMesh(baked); baked.RecalculateBounds();
                Bounds bounds = baked.bounds;
                if (bounds.size.y <= 0) throw new InvalidDataException("Empty skinned bounds");
                float scale = 1.8f / bounds.size.y;
                visual.localScale = Vector3.one * scale;
                visual.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
                renderer.localBounds = bounds;
                UnityEngine.Object.DestroyImmediate(baked);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"EVIL_DWARF_IMPORT_COMPLETE: {count} vertices, {indexCount / 3} triangles, {jointCount} joints, 1.8m tall; no gameplay/animation assigned.");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static Material BuildMaterial()
    {
        var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!raw.LoadImage(File.ReadAllBytes(Source + "/EvilDwarf-MetallicRoughness.png"))) throw new InvalidDataException("Missing metallic/roughness image");
        var packed = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true, true);
        var pixels = raw.GetPixels();
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].b, 0, 0, 1 - pixels[i].g);
        packed.SetPixels(pixels); packed.Apply();
        string texturePath = Root + "/EvilDwarf-MetallicSmoothness.png";
        File.WriteAllBytes(texturePath, packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(raw); UnityEngine.Object.DestroyImmediate(packed); AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.sRGBTexture = false; importer.SaveAndReimport();
        string path = Root + "/EvilDwarf.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.shader = Shader.Find("Universal Render Pipeline/Lit"); material.color = Color.white;
        // Keep the supplied atlas untouched; use the reference-matched shield bake when present.
        var shieldAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Shield/EvilDwarf-ShieldBaseColor.png");
        material.SetTexture("_BaseMap", shieldAtlas != null ? shieldAtlas : AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "/EvilDwarf-BaseColor.png"));
        var shieldFinish = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Shield/EvilDwarf-ShieldMetallicSmoothness.png");
        material.SetTexture("_MetallicGlossMap", shieldFinish != null ? shieldFinish : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1);
        material.EnableKeyword("_METALLICSPECGLOSSMAP"); material.enableInstancing = true;
        EditorUtility.SetDirty(material); return material;
    }
}
