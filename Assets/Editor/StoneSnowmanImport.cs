using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit asset authoring; never changes scenes or build settings.
public static class StoneSnowmanImport
{
    const string Root="Assets/Buildings/StoneSnowman";
    [MenuItem("Tools/Defend the North Pole/Import Stone Snowman Spawn Point")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before importing.");
        AssetDatabase.Refresh();
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/StoneSnowman.asset");
        if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Root+"/StoneSnowman.asset");}
        mesh.Clear();mesh.name="Carved regular snowman with open front tunnel";mesh.indexFormat=IndexFormat.UInt32;
        using(var r=new BinaryReader(File.OpenRead(Root+"/StoneSnowman.meshdata")))
        {
            if(r.ReadInt32()!=0x534e4f57)throw new InvalidDataException("Invalid stone snowman mesh");
            int n=r.ReadInt32(),count=r.ReadInt32();var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var indices=new int[count];
            for(int i=0;i<n;i++){v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());normals[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
            for(int i=0;i<count;i++)indices[i]=r.ReadInt32();
            mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();
        }
        EditorUtility.SetDirty(mesh);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Granite.mat");
        if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Root+"/Granite.mat");}
        mat.color=Color.white;mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Granite.png"));mat.SetFloat("_Smoothness",.035f);mat.SetFloat("_Metallic",0);mat.enableInstancing=true;EditorUtility.SetDirty(mat);
        var root=new GameObject("Stone Snowman Spawn Point");
        root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=mat;
        root.AddComponent<MeshCollider>().sharedMesh=mesh;
        Directory.CreateDirectory("Assets/Resources/Buildings");
        PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Buildings/StoneSnowman.prefab");
        UnityEngine.Object.DestroyImmediate(root);AssetDatabase.SaveAssets();
        Debug.Log("STONE_SNOWMAN_IMPORT_OK "+mesh.vertexCount+" vertices");
    }
}
