using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit authoring command only: never rebuild imported art automatically at startup.
public static class SnowmanTexturedImport
{
    const string Root="Assets/Characters/SnowmanTextured";
    const string Source=Root+"/Source";
    public const string PrefabPath="Assets/Resources/Enemies/TexturedSnowman.prefab";
    static Vector3[] vertices,normals;
    static Vector2[] uv;
    static int[] triangles;

    [MenuItem("Tools/Defend the North Pole/Import Textured Snowman")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before importing the snowman.");
        Directory.CreateDirectory(Root);Directory.CreateDirectory("Assets/Resources/Enemies");AssetDatabase.Refresh();
        using(var reader=new BinaryReader(File.OpenRead(Source+"/Snowman.meshdata")))
        {
            if(reader.ReadInt32()!=0x534E4F57)throw new InvalidDataException("Invalid snowman mesh input");
            int count=reader.ReadInt32(),indices=reader.ReadInt32();
            vertices=new Vector3[count];normals=new Vector3[count];uv=new Vector2[count];triangles=new int[indices];
            for(int i=0;i<count;i++){vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());}
            for(int i=0;i<indices;i++)triangles[i]=reader.ReadInt32();
        }
        Vector3 low=vertices[0],high=vertices[0];foreach(var p in vertices){low=Vector3.Min(low,p);high=Vector3.Max(high,p);}
        float scale=2.45f/(high.y-low.y);Vector3 offset=new Vector3((low.x+high.x)/2,low.y,(low.z+high.z)/2);
        for(int i=0;i<vertices.Length;i++)vertices[i]=(vertices[i]-offset)*scale;
        var colors=new Texture2D(2,2,TextureFormat.RGBA32,false);colors.LoadImage(File.ReadAllBytes(Source+"/Snowman-BaseColor.png"));
        var orange=new List<int>();Vector3 average=Vector3.zero,minimum=Vector3.one*100,maximum=Vector3.one*-100;
        for(int i=0;i<vertices.Length;i++)
        {
            var c=colors.GetPixelBilinear(uv[i].x,uv[i].y);var p=vertices[i];
            if(p.y<1.5f||p.y>1.9f||Mathf.Abs(p.x)>.17f||Mathf.Abs(p.z)<.3f||c.r<.45f||c.g<.16f||c.g>.74f||c.b>.28f||c.r<c.g*1.25f)continue;
            orange.Add(i);average+=p;minimum=Vector3.Min(minimum,p);maximum=Vector3.Max(maximum,p);
        }
        if(orange.Count==0)throw new InvalidDataException("Could not locate the textured carrot nose");
        average/=orange.Count;
        File.WriteAllText("snowman-orange.json",JsonUtility.ToJson(new NoseInfo{count=orange.Count,average=average,minimum=minimum,maximum=maximum},true));
        float facing=average.z>=0?1:-1;
        for(int i=0;i<vertices.Length;i++){vertices[i].x*=facing;vertices[i].z*=facing;normals[i].x*=facing;normals[i].z*=facing;}
        minimum=Vector3.one*100;maximum=Vector3.one*-100;
        foreach(int index in orange){minimum=Vector3.Min(minimum,vertices[index]);maximum=Vector3.Max(maximum,vertices[index]);}
        float noseBase=minimum.z-.025f;
        var bodyTriangles=new List<int>();var noseTriangles=new List<int>();
        for(int i=0;i<triangles.Length;i+=3)
        {
            Vector3 center=(vertices[triangles[i]]+vertices[triangles[i+1]]+vertices[triangles[i+2]])/3;
            bool isNose=center.z>noseBase&&center.x>minimum.x-.05f&&center.x<maximum.x+.05f&&center.y>minimum.y-.05f&&center.y<maximum.y+.05f;
            var part=isNose?noseTriangles:bodyTriangles;part.Add(triangles[i]);part.Add(triangles[i+1]);part.Add(triangles[i+2]);
        }
        if(noseTriangles.Count<30||noseTriangles.Count>triangles.Length/15)throw new InvalidDataException("Carrot separation was outside the expected size");
        Vector3 nosePivot=new Vector3((minimum.x+maximum.x)*.5f,(minimum.y+maximum.y)*.5f,noseBase);
        Quaternion noseRotation=Quaternion.Euler(90,0,0);
        UnityEngine.Object.DestroyImmediate(colors);

        var raw=new Texture2D(2,2,TextureFormat.RGBA32,false,true);raw.LoadImage(File.ReadAllBytes(Source+"/Snowman-MetallicRoughness.png"));
        var packed=new Texture2D(raw.width,raw.height,TextureFormat.RGBA32,true,true);var pixels=raw.GetPixels();
        for(int i=0;i<pixels.Length;i++){var c=pixels[i];pixels[i]=new Color(c.b,0,0,1-c.g);}
        packed.SetPixels(pixels);packed.Apply();File.WriteAllBytes(Root+"/Snowman-MetallicSmoothness.png",packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(raw);UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.Refresh();
        var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/Snowman-MetallicSmoothness.png");importer.sRGBTexture=false;importer.SaveAndReimport();
        var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/SnowmanTextured.mat");
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,Root+"/SnowmanTextured.mat");}
        material.shader=Shader.Find("Universal Render Pipeline/Lit");material.color=Color.white;material.enableInstancing=true;
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"/Snowman-BaseColor.png"));
        material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Snowman-MetallicSmoothness.png"));
        material.SetFloat("_Metallic",1);material.SetFloat("_Smoothness",1);material.EnableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(material);

        var mesh=StoreMesh("Body",bodyTriangles.ToArray(),Vector3.zero,Quaternion.identity);
        var carrot=StoreMesh("Carrot",noseTriangles.ToArray(),nosePivot,noseRotation);
        var root=new GameObject("Textured Snowman");root.layer=2;
        var visual=new GameObject("Imported snowman visual");visual.transform.SetParent(root.transform,false);visual.layer=2;
        var body=new GameObject("Textured body");body.layer=2;body.transform.SetParent(visual.transform,false);
        body.AddComponent<MeshFilter>().sharedMesh=mesh;body.AddComponent<MeshRenderer>().sharedMaterial=material;
        var nose=new GameObject("Carrot nose");nose.layer=2;nose.transform.SetParent(visual.transform,false);nose.transform.localPosition=nosePivot;nose.transform.localRotation=noseRotation;
        nose.AddComponent<MeshFilter>().sharedMesh=carrot;nose.AddComponent<MeshRenderer>().sharedMaterial=material;
        var cc=root.AddComponent<CharacterController>();cc.center=new Vector3(0,1.12f,0);cc.height=2.24f;cc.radius=.48f;cc.stepOffset=.3f;cc.minMoveDistance=0;
        root.AddComponent<SnowmanPlayer>().visual=visual.transform;
        PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);UnityEngine.Object.DestroyImmediate(root);AssetDatabase.SaveAssets();
        Debug.Log("SNOWMAN_NATIVE_IMPORT_COMPLETE: "+vertices.Length+" vertices, "+triangles.Length/3+" triangles; facing="+facing+"; orange="+orange.Count+"; carrot triangles="+noseTriangles.Count/3);
    }
    [Serializable]class NoseInfo{public int count;public Vector3 average,minimum,maximum;}
    static Mesh StoreMesh(string name,int[] sourceIndices,Vector3 pivot,Quaternion localRotation)
    {
        var map=new Dictionary<int,int>();var points=new List<Vector3>();var directions=new List<Vector3>();var tex=new List<Vector2>();var indices=new List<int>();
        Quaternion inverse=Quaternion.Inverse(localRotation);
        foreach(int old in sourceIndices)
        {
            if(!map.TryGetValue(old,out int index)){index=points.Count;map.Add(old,index);points.Add(inverse*(vertices[old]-pivot));directions.Add(inverse*normals[old]);tex.Add(uv[old]);}
            indices.Add(index);
        }
        string path=Root+"/Snowman"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null){mesh=new Mesh{name="Textured Snowman "+name};AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();mesh.SetVertices(points);mesh.SetNormals(directions);mesh.SetUVs(0,tex);mesh.SetTriangles(indices,0);mesh.RecalculateTangents();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;
    }
    public static void Preview()
    {
        Build();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        var light=new GameObject("Preview sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(35,145,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.7f,.7f,.7f);RenderSettings.fog=false;
        var camera=new GameObject("Preview camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.45f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.09f,.14f,.2f);
        var target=new RenderTexture(640,800,24);camera.targetTexture=target;ShaderUtil.allowAsyncCompilation=false;
        foreach(var direction in new[]{Vector3.forward,Vector3.back})
        {
            camera.transform.position=new Vector3(0,1.3f,0)+direction*5;camera.transform.LookAt(new Vector3(0,1.23f,0));
            for(int i=0;i<8;i++)camera.Render();RenderTexture.active=target;var png=new Texture2D(640,800,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,640,800),0,0);png.Apply();
            File.WriteAllBytes(direction.z>0?"snowman-front.png":"snowman-back.png",png.EncodeToPNG());UnityEngine.Object.DestroyImmediate(png);
        }
        RenderTexture.active=null;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);
    }
}
