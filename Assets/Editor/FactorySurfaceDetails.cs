using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Native model detailing: rigid rivets/bands follow their original moving panels.
public static class FactorySurfaceDetails
{
    const string Root="Assets/Buildings/SnowmanFactory";
    static Transform Find(Transform root,string name){foreach(var t in root.GetComponentsInChildren<Transform>())if(t.name==name)return t;return null;}
    public static void Build(GameObject root)
    {
        var brass=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Material03.mat");
        // The manifest retains descriptive names; native object names match their filenames.
        var data=JsonUtility.FromJson<SnowmanFactoryImport.Manifest>(File.ReadAllText(Root+"/Source/Factory.json"));
        for(int i=0;i<data.materials.Length;i++)
        {
            var info=data.materials[i];if(info.gameTexture)continue;
            var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Material"+i.ToString("D2")+".mat");
            if(info.name=="Aged brass")brass=m;
            if(info.name.Contains("enamel")||info.name=="Aged brass")Wear(m);
        }
        string path=Root+"/Meshes/Rivet.asset";var rivet=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(rivet==null)
        {
            rivet=new Mesh{name="Low polygon domed rivet"};var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int ring=0;ring<=4;ring++)for(int i=0;i<12;i++)
            {float a=i*Mathf.PI/6,b=ring*Mathf.PI/8;vertices.Add(new Vector3(Mathf.Cos(a)*Mathf.Sin(b),Mathf.Sin(a)*Mathf.Sin(b),-Mathf.Cos(b)*.55f));}
            for(int r=0;r<4;r++)for(int i=0;i<12;i++){int a=r*12+i,b=r*12+(i+1)%12,c=a+12,d=b+12;triangles.AddRange(new[]{a,c,b,b,c,d});}
            rivet.SetVertices(vertices);rivet.SetTriangles(triangles,0);rivet.RecalculateNormals();rivet.RecalculateBounds();AssetDatabase.CreateAsset(rivet,path);
        }
        foreach(string name in new[]{"Door_L_Hinge","Door_R_Hinge"})
        {
            var hinge=Find(root.transform,name);float centre=name.Contains("_L_")?-.64f:.64f;
            // In Unity the imported X coordinates are mirrored.
            foreach(float x in new[]{centre-.51f,centre+.51f})Band(hinge,new Vector3(x,0,.105f),new Vector3(.055f,2.35f,.04f),brass);
            foreach(float y in new[]{-.99f,0,.99f})
            {
                Band(hinge,new Vector3(centre,y,.11f),new Vector3(1.11f,.07f,.045f),brass);
                for(int i=0;i<7;i++)Rivet(hinge,new Vector3(centre-.46f+i*.153f,y,.15f),.038f,brass,rivet,true);
            }
        }
        var facing=Find(root.transform,"South-facing model");
        // These positions use the native reflected model coordinates (+Z front).
        foreach(float y in new[]{.6f,3.43f})
        {
            // Set the upper strap behind the door leaves' closed back face.
            float depth=y>3f?1.10f:1.32f;
            Band(facing,new Vector3(0,y,depth),new Vector3(3.1f,.12f,.055f),brass);
            for(int i=0;i<17;i++)Rivet(facing,new Vector3(-1.43f+i*.179f,y,depth+.04f),.046f,brass,rivet,true);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Band(facing,new Vector3(side*1.56f,2.1f,0),new Vector3(.045f,.12f,2.4f),brass);
            for(int i=0;i<13;i++)
            {
                var o=Rivet(facing,new Vector3(side*1.6f,2.1f,-1.05f+i*.175f),.044f,brass,rivet,false);
                o.localRotation=Quaternion.Euler(0,side<0?90:-90,0);
            }
        }
        var rail=Find(root.transform,"Green press crosshead");
        if(rail!=null)for(int i=0;i<9;i++)Rivet(rail,new Vector3(-.93f+i*.2325f,0,.33f),.05f,brass,rivet,true);
    }
    static void Wear(Material m)
    {
        var random=new System.Random(9301);const int n=256;var pixels=new Color[n*n];
        for(int i=0;i<pixels.Length;i++){float v=.91f+(float)random.NextDouble()*.09f;pixels[i]=new Color(v,v*.99f,v*.96f);}
        // Fine scored lines, paired light edges and scattered paint chips.
        for(int k=0;k<95;k++)
        {
            int x=random.Next(n),y=random.Next(n),length=random.Next(2,19),slope=random.Next(-1,2);
            for(int j=0;j<length;j++){int xx=(x+j)%n,yy=(y+j*slope+n)%n;pixels[yy*n+xx]=new Color(.39f,.34f,.26f);pixels[((yy+1)%n)*n+xx]=new Color(1,.94f,.8f);}
        }
        var t=new Texture2D(n,n,TextureFormat.RGB24,false);t.SetPixels(pixels);t.Apply();string path=Root+"/EnamelWear.png";
        File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));EditorUtility.SetDirty(m);
    }
    static void Band(Transform parent,Vector3 pos,Vector3 scale,Material mat)
    {var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name="Riveted brass strap";o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;Object.DestroyImmediate(o.GetComponent<Collider>());o.GetComponent<Renderer>().sharedMaterial=mat;}
    static Transform Rivet(Transform parent,Vector3 pos,float radius,Material mat,Mesh mesh,bool front)
    {var o=new GameObject("Domed panel rivet");o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=Vector3.one*radius;if(front)o.transform.localRotation=Quaternion.Euler(0,180,0);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o.transform;}
}
