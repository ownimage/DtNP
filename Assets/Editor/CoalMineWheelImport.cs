using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Exact-source calibration: replace the fused, incomplete wheel with a closed
// matching wooden pulley, leaving the original source GLB available unchanged.
public static class CoalMineWheelImport
{
    public const string Root="Assets/Buildings/CoalMine";
    public static void Split(GameObject root,Transform model,Mesh body,Material material)
    {
        var pivot=new Vector3(.016f,.215f,.265f);
        var vertices=body.vertices;var triangles=body.triangles;var fixedTriangles=new List<int>();int removed=0;
        for(int i=0;i<triangles.Length;i+=3)
        {
            var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];var center=(a+b+c)/3;
            float radius=new Vector2(center.y-pivot.y,center.z-pivot.z).magnitude;
            bool partOfWheel=center.x>-.025f&&center.x<.055f&&radius<.103f;
            if(center.y<.16f)partOfWheel=false; // retain the fused tower braces below the sheave
            float ab=(a-b).magnitude,bc=(b-c).magnitude,ca=(c-a).magnitude;
            // Keep the narrow fixed cable where it crosses the wheel's silhouette.
            if(radius>.06f&&Mathf.Max(ab,Mathf.Max(bc,ca))>Mathf.Min(ab,Mathf.Min(bc,ca))*10)partOfWheel=false;
            if(partOfWheel)removed++;else{fixedTriangles.Add(triangles[i]);fixedTriangles.Add(triangles[i+1]);fixedTriangles.Add(triangles[i+2]);}
        }
        if(removed<100||removed>2000)throw new InvalidOperationException("Coal wheel source selection outside calibration");
        body.triangles=fixedTriangles.ToArray();EditorUtility.SetDirty(body);
        var points=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        var profile=new[]{new Vector2(-.012f,.075f),new Vector2(-.009f,.083f),new Vector2(-.003f,.083f),new Vector2(-.002f,.077f),new Vector2(.002f,.077f),new Vector2(.003f,.083f),new Vector2(.009f,.083f),new Vector2(.012f,.075f),new Vector2(.012f,.065f),new Vector2(-.012f,.065f)};
        const int segments=64;
        for(int angle=0;angle<segments;angle++)for(int edge=0;edge<profile.Length;edge++)
        {
            int next=(edge+1)%profile.Length;int start=points.Count;
            foreach(var sample in new[]{new Vector2Int(angle,edge),new Vector2Int(angle+1,edge),new Vector2Int(angle+1,next),new Vector2Int(angle,next)})
            {
                float theta=sample.x*Mathf.PI*2/segments;var p=profile[sample.y];points.Add(new Vector3(p.x,Mathf.Cos(theta)*p.y,Mathf.Sin(theta)*p.y));uv.Add(new Vector2(sample.x/(float)segments*8,sample.y/(float)profile.Length));
            }
            indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }
        // Eight solid spokes. The supplied metal axle and bearings remain fixed.
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);var cubeMesh=cube.GetComponent<MeshFilter>().sharedMesh;
        for(int spoke=0;spoke<8;spoke++)
        {
            float angle=spoke*45*Mathf.Deg2Rad;var direction=new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle));
            var matrix=Matrix4x4.TRS(direction*.043f,Quaternion.FromToRotation(Vector3.up,direction),new Vector3(.018f,.054f,.013f));int start=points.Count;
            foreach(var p in cubeMesh.vertices)points.Add(matrix.MultiplyPoint3x4(p));uv.AddRange(cubeMesh.uv);foreach(int t in cubeMesh.triangles)indices.Add(start+t);
        }
        UnityEngine.Object.DestroyImmediate(cube);
        string path=Root+"/CoalMineWheel.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null){mesh=new Mesh{name="Closed coal tower pulley"};AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var wheel=new GameObject("Turning tower wheel").transform;wheel.SetParent(model,false);wheel.localPosition=pivot;
        wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;wheel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Wood();
        var metal=Metal();
        var hub=GameObject.CreatePrimitive(PrimitiveType.Cylinder);hub.name="Fixed wheel axle cap";hub.transform.SetParent(model,false);
        hub.transform.localPosition=pivot+Vector3.left*.014f;hub.transform.localRotation=Quaternion.Euler(0,0,90);hub.transform.localScale=new Vector3(.049f,.018f,.049f);
        hub.GetComponent<MeshRenderer>().sharedMaterial=metal;UnityEngine.Object.DestroyImmediate(hub.GetComponent<Collider>());
        var cableStart=new Vector3(.00668f,.22703f,.17268f);var cableEnd=new Vector3(.00668f,.2343f,.1844f);
        var cable=GameObject.CreatePrimitive(PrimitiveType.Cylinder);cable.name="Fixed cable contact";cable.transform.SetParent(model,false);
        cable.transform.localPosition=(cableStart+cableEnd)*.5f;cable.transform.localRotation=Quaternion.FromToRotation(Vector3.up,cableEnd-cableStart);cable.transform.localScale=new Vector3(.002f,(cableEnd-cableStart).magnitude*.5f,.002f);
        cable.GetComponent<MeshRenderer>().sharedMaterial=metal;UnityEngine.Object.DestroyImmediate(cable.GetComponent<Collider>());
        var motion=root.AddComponent<CoalMineWheel>();motion.Wheel=wheel;
        Debug.Log($"COAL_WHEEL_BUILT: {removed} fused source triangles replaced; {fixedTriangles.Count/3} fixed triangles plus {indices.Count/3} closed pulley triangles; source textures retained on mine.");
    }
    static Material Wood()
    {
        var texture=new Texture2D(128,128,TextureFormat.RGB24,true);
        for(int y=0;y<128;y++)for(int x=0;x<128;x++)
        {
            float grain=.94f+.03f*Mathf.Sin(y*.9f+Mathf.Sin(x*.06f)*2)+.04f*Mathf.PerlinNoise(x*.05f,y*.8f);
            texture.SetPixel(x,y,new Color(.42f,.31f,.18f)*grain);
        }
        texture.Apply();string texturePath=Root+"/WheelWood.png";File.WriteAllBytes(texturePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.Refresh();
        string path=Root+"/WheelWood.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
        material.color=Color.white;material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));material.SetFloat("_Smoothness",.18f);EditorUtility.SetDirty(material);return material;
    }
    static Material Metal()
    {
        string path=Root+"/WheelMetal.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
        material.color=new Color(.25f,.28f,.3f);material.SetFloat("_Metallic",.65f);material.SetFloat("_Smoothness",.4f);EditorUtility.SetDirty(material);return material;
    }
}
