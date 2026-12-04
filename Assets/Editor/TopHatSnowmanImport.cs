using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit asset authoring only. Does not install enemies or modify scenes.
public static class TopHatSnowmanImport
{
    public const string Root = "Assets/Characters/TopHatSnowman";
    public const string PrefabPath = "Assets/Resources/Enemies/TopHatSnowman.prefab";
    const string Source = Root + "/Source";

    [MenuItem("Tools/Defend the North Pole/Import Top Hat Snowman")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play before importing Top Hat Snowman.");
        AssetDatabase.Refresh();
        GameObject root = new GameObject("Top Hat Snowman");
        try
        {
            var visual = new GameObject("Imported rig").transform;
            visual.SetParent(root.transform, false);
            using (var r = new BinaryReader(File.OpenRead(Source + "/TopHatSnowman.rigdata")))
            {
                if (r.ReadInt32() != 0x44574152) throw new InvalidDataException("Invalid Top Hat Snowman rig data");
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
                string meshPath = Root + "/TopHatSnowmanMesh.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null) { mesh = new Mesh { name = "Top Hat Snowman skinned mesh" }; AssetDatabase.CreateAsset(mesh, meshPath); }
                mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = vertices; mesh.normals = normals; mesh.uv = uv; mesh.triangles = indices;
                mesh.boneWeights = weights; mesh.bindposes = binds; mesh.RecalculateTangents(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                var renderer = nodes[meshNode].gameObject.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh; renderer.bones = bones; renderer.rootBone = nodes[meshNode].parent;
                renderer.quality = SkinQuality.Bone4; renderer.updateWhenOffscreen = true;
                renderer.sharedMaterial = BuildMaterial();
                // Keep all source transforms/bind matrices intact. Normalize only the wrapper.
                var baked = new Mesh(); renderer.BakeMesh(baked); baked.RecalculateBounds();
                Bounds bounds = baked.bounds;
                if (bounds.size.y <= 0) throw new InvalidDataException("Empty skinned bounds");
                float scale = 2.45f / bounds.size.y;
                visual.localScale = Vector3.one * scale;
                visual.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
                renderer.localBounds = bounds;
                // The supplied brim is tilted with the neck. Split in that plane,
                // retaining the source-pose surface, UVs and all body skin weights.
                var hatRotation=Quaternion.Euler(-12.2f,0,0);
                Vector3 up=hatRotation*Vector3.up;
                var bodyIndices=new List<int>();var hatIndices=new List<int>();
                var colors=new Texture2D(2,2,TextureFormat.RGBA32,false);colors.LoadImage(File.ReadAllBytes(Source+"/TopHatSnowman-BaseColor.png"));
                var skinColors=new bool[uv.Length];
                for(int v=0;v<uv.Length;v++){var color=colors.GetPixelBilinear(uv[v].x,uv[v].y);skinColors[v]=color.r>.4f&&color.g>.4f&&color.b>.4f&&color.r>color.b*.9f;}
                UnityEngine.Object.DestroyImmediate(colors);
                var bakedVertices=baked.vertices;
                for(int t=0;t<indices.Length;t+=3)
                {
                    Vector3 center=(bakedVertices[indices[t]]+bakedVertices[indices[t+1]]+bakedVertices[indices[t+2]])/3;
                    float plane=Vector3.Dot(center,up);
                    int skin=(skinColors[indices[t]]?1:0)+(skinColors[indices[t+1]]?1:0)+(skinColors[indices[t+2]]?1:0);
                    bool headSurface=plane<.27f&&skin>=2;
                    var list=plane>.21f&&!headSurface?hatIndices:bodyIndices;
                    list.Add(indices[t]);list.Add(indices[t+1]);list.Add(indices[t+2]);
                }
                if(hatIndices.Count<1000||hatIndices.Count>indices.Length/2)throw new InvalidDataException("Hat separation outside expected bounds");
                Vector3 pivot=new Vector3(.025f,0,-.025f);pivot+=up*(.21f-Vector3.Dot(pivot,up));
                var points=new List<Vector3>();var texcoords=new List<Vector2>();var directions=new List<Vector3>();var remap=new System.Collections.Generic.Dictionary<int,int>();var hatTriangles=new List<int>();
                var bakedNormals=baked.normals;var inverse=Quaternion.Inverse(hatRotation);
                foreach(int old in hatIndices)
                {
                    if(!remap.TryGetValue(old,out int id)){id=points.Count;remap.Add(old,id);points.Add(inverse*(bakedVertices[old]-pivot));texcoords.Add(uv[old]);directions.Add(inverse*bakedNormals[old]);}
                    hatTriangles.Add(id);
                }
                var hatMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/TopHat.asset");
                if(hatMesh==null){hatMesh=new Mesh{name="Supplied top hat"};AssetDatabase.CreateAsset(hatMesh,Root+"/TopHat.asset");}
                hatMesh.Clear();hatMesh.SetVertices(points);hatMesh.SetNormals(directions);hatMesh.SetUVs(0,texcoords);hatMesh.SetTriangles(hatTriangles,0);hatMesh.RecalculateTangents();hatMesh.RecalculateBounds();EditorUtility.SetDirty(hatMesh);
                mesh.triangles=bodyIndices.ToArray();EditorUtility.SetDirty(mesh);
                var hat=new GameObject("Top hat").transform;hat.SetParent(visual,false);hat.localPosition=pivot;hat.localRotation=hatRotation;
                hat.gameObject.AddComponent<MeshFilter>().sharedMesh=hatMesh;hat.gameObject.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
                var origin=new GameObject("Hat aim origin").transform;origin.SetParent(visual,false);origin.localPosition=pivot+up*.1f;
                var attack=root.AddComponent<TopHatAttack>();attack.Hat=hat;attack.AimOrigin=origin;attack.HatHeight=hatMesh.bounds.max.y*.94f;
                var cc=root.AddComponent<CharacterController>();cc.center=new Vector3(0,1.12f,0);cc.height=2.24f;cc.radius=.48f;cc.stepOffset=.3f;cc.minMoveDistance=0;
                root.AddComponent<SnowmanTarget>();
                Debug.Log("TOP_HAT_SPLIT: "+bodyIndices.Count/3+" body triangles + "+hatIndices.Count/3+" hat triangles; height "+attack.HatHeight);
                UnityEngine.Object.DestroyImmediate(baked);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"TOP_HAT_IMPORT_COMPLETE: {count} vertices, {indexCount / 3} triangles, {jointCount} joints, 2.45m tall; native body rig and separate animated hat.");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static Material BuildMaterial()
    {
        var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!raw.LoadImage(File.ReadAllBytes(Source + "/TopHatSnowman-MetallicRoughness.png"))) throw new InvalidDataException("Missing metallic/roughness image");
        var packed = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true, true);
        var pixels = raw.GetPixels();
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].b, 0, 0, 1 - pixels[i].g);
        packed.SetPixels(pixels); packed.Apply();
        string texturePath = Root + "/TopHatSnowman-MetallicSmoothness.png";
        File.WriteAllBytes(texturePath, packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(raw); UnityEngine.Object.DestroyImmediate(packed); AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.sRGBTexture = false; importer.SaveAndReimport();
        string path = Root + "/TopHatSnowman.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.shader = Shader.Find("Universal Render Pipeline/Lit"); material.color = Color.white;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "/TopHatSnowman-BaseColor.png"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1);
        material.EnableKeyword("_METALLICSPECGLOSSMAP"); material.enableInstancing = true;
        EditorUtility.SetDirty(material); return material;
    }

    public static void Preview()
    {
        Build();
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(35,145,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;RenderSettings.fog=false;
        var cam=new GameObject("Camera").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=1.6f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.08f,.12f,.18f);
        var rt=new RenderTexture(700,800,24);cam.targetTexture=rt;ShaderUtil.allowAsyncCompilation=false;
        for(int side=0;side<2;side++){
            cam.transform.position=new Vector3(0,1.3f,side==0?5:-5);cam.transform.LookAt(new Vector3(0,1.25f,0));
            for(int i=0;i<12;i++)cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(700,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,700,800),0,0);tex.Apply();File.WriteAllBytes("top-hat-"+side+".png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
        }
        RenderTexture.active=null;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);
    }
}
