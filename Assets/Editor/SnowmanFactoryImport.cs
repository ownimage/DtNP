using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit native authoring; preserves generated asset GUIDs, never saves scenes.
public static class SnowmanFactoryImport
{
    const string Root="Assets/Buildings/SnowmanFactory";
    [Serializable] public class Node {public int id,parent,mesh;public string name;public float[] p,q,s;}
    [Serializable] public class MeshInfo {public int id,material;}
    [Serializable] public class MatInfo {public string name;public float[] color;public float metallic,roughness;public bool gameTexture;}
    [Serializable] public class Track {public int node;public string property;public float[] times,values;}
    [Serializable] public class Manifest {public string sha256;public Node[] nodes;public MeshInfo[] meshes;public MatInfo[] materials;public Track[] tracks;}
    static Vector3 V(float[] a)=>new Vector3(a[0],a[1],a[2]);
    [MenuItem("Tools/Defend the North Pole/Import Snowman Factory")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
        var data=JsonUtility.FromJson<Manifest>(File.ReadAllText(Root+"/Source/Factory.json"));
        var materials=new Material[data.materials.Length];
        for(int i=0;i<materials.Length;i++)
        {
            var info=data.materials[i];
            if(info.gameTexture){materials[i]=AssetDatabase.LoadAssetAtPath<Material>("Assets/Characters/TopHatSnowman/TopHatSnowman.mat");continue;}
            string path=Root+"/Materials/Material"+i.ToString("D2")+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.name=Path.GetFileNameWithoutExtension(path);m.color=new Color(info.color[0],info.color[1],info.color[2],info.color[3]).gamma;
            m.SetFloat("_Metallic",info.metallic);m.SetFloat("_Smoothness",1-info.roughness);m.enableInstancing=true;EditorUtility.SetDirty(m);materials[i]=m;
        }
        var meshes=new Dictionary<int,Mesh>();var materialIds=new Dictionary<int,int>();
        foreach(var info in data.meshes)
        {
            string path=Root+"/Meshes/Mesh"+info.id.ToString("D3")+".asset";var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(m==null){m=new Mesh();AssetDatabase.CreateAsset(m,path);}
            using(var r=new BinaryReader(File.OpenRead(Root+"/Source/Mesh"+info.id.ToString("D3")+".meshdata")))
            {
                if(r.ReadInt32()!=0x4d494e45)throw new InvalidDataException();int nv=r.ReadInt32(),ni=r.ReadInt32();
                var p=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ids=new int[ni];
                for(int k=0;k<nv;k++){p[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());n[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());}
                for(int k=0;k<ni;k++)ids[k]=r.ReadInt32();
                m.Clear();m.indexFormat=IndexFormat.UInt32;m.vertices=p;m.normals=n;m.uv=uv;m.triangles=ids;m.RecalculateBounds();m.RecalculateTangents();EditorUtility.SetDirty(m);
            }
            meshes[info.id]=m;materialIds[info.id]=info.material;
        }
        var root=new GameObject("Snowman Factory");
        try
        {
            // Convert authored +Z output to the game's south-facing production lane.
            var facing=new GameObject("South-facing model").transform;facing.SetParent(root.transform,false);facing.localRotation=Quaternion.Euler(0,180,0);
            var nodes=new Dictionary<int,Transform>();
            foreach(var info in data.nodes){var t=new GameObject(info.name).transform;nodes[info.id]=t;t.SetParent(facing,false);t.localPosition=V(info.p);t.localRotation=new Quaternion(info.q[0],info.q[1],info.q[2],info.q[3]);t.localScale=V(info.s);}
            foreach(var info in data.nodes)
            {
                var t=nodes[info.id];if(info.parent>=0)t.SetParent(nodes[info.parent],false);
                if(info.mesh>=0){t.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[info.mesh];t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=materials[materialIds[info.mesh]];}
            }
            string clipPath=Root+"/ProductionCycle.anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,clipPath);}clip.ClearCurves();clip.legacy=true;clip.frameRate=30;clip.wrapMode=WrapMode.ClampForever;
            foreach(var track in data.tracks)
            {
                var t=nodes[track.node];string path=AnimationUtility.CalculateTransformPath(t,root.transform);
                string property=track.property=="translation"?"localPosition":track.property=="rotation"?"localRotation":"localScale";int width=track.property=="rotation"?4:3;
                for(int axis=0;axis<width;axis++)
                {
                    var keys=new Keyframe[track.times.Length];for(int k=0;k<keys.Length;k++)keys[k]=new Keyframe(track.times[k],track.values[k*width+axis]);
                    var curve=new AnimationCurve(keys);for(int k=0;k<keys.Length;k++){AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Linear);}
                    clip.SetCurve(path,typeof(Transform),property+"."+"xyzw"[axis],curve);
                }
            }
            clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);
            var machine=root.AddComponent<SnowmanFactoryMachine>();machine.Cycle=clip;
            // Solid main housing and low foundation; the output conveyor apron stays open.
            var foundation=root.AddComponent<BoxCollider>();foundation.center=new Vector3(0,.16f,-.3f);foundation.size=new Vector3(8.7f,.32f,5.9f);
            var housing=root.AddComponent<BoxCollider>();housing.center=new Vector3(0,2.15f,0);housing.size=new Vector3(3.12f,3.1f,2.65f);
            var wheel=root.AddComponent<BoxCollider>();wheel.center=new Vector3(-3.08f,2.1f,.25f);wheel.size=new Vector3(2.9f,2.85f,.55f);
            var corner=root.AddComponent<BoxCollider>();corner.center=new Vector3(-2.125f,2.1f,1.1f);corner.size=new Vector3(1.15f,3.0f,1.0f);
            clip.SampleAnimation(root,0);
            FactorySurfaceDetails.Build(root);
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Buildings/SnowmanFactory.prefab");AssetDatabase.SaveAssets();
            Debug.Log("SNOWMAN_FACTORY_IMPORT_OK "+data.sha256+"; "+nodes.Count+" nodes, "+data.tracks.Length+" baked tracks; display enemy excluded.");
        }
        finally {UnityEngine.Object.DestroyImmediate(root);}
    }
}
