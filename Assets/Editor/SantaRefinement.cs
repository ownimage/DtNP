using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Rebuilds only the mesh. The validated humanoid skeleton, avatar and controller are retained.
public static class SantaRefinement
{
    const string Folder = "Assets/Characters/Santa";
    readonly struct Section
    {
        public readonly float y, x, z;
        public Section(float height, float width, float depth) { y=height; x=width; z=depth; }
    }

    sealed class Builder
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<List<int>> triangles = new List<List<int>>();
        public readonly List<Material> materials = new List<Material>();
        readonly Transform[] bones;
        public Builder(Transform[] bones) { this.bones=bones; }

        public BoneWeight Weight(string first, string second=null, float blend=0)
        {
            int a=Array.FindIndex(bones,b=>b.name==first);
            int b=second==null?a:Array.FindIndex(bones,t=>t.name==second);
            if(a<0||b<0) throw new Exception("Missing rig bone: "+first+" / "+second);
            return new BoneWeight{boneIndex0=a,weight0=1-blend,boneIndex1=b,weight1=blend};
        }
        public BoneWeight Body(Vector3 p)
        {
            if(p.y<.94f) return Weight("Hips","Spine",Mathf.InverseLerp(.78f,.94f,p.y));
            return Weight("Spine","Chest",Mathf.InverseLerp(1.12f,1.4f,p.y));
        }
        public BoneWeight Arm(Vector3 p)
        {
            string side=p.x<0?"Left":"Right";
            float x=Mathf.Abs(p.x);
            if(x>.89f) return Weight(side+"LowerArm",side+"Hand",Mathf.InverseLerp(.89f,.95f,x));
            return Weight(side+"UpperArm",side+"LowerArm",Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,.78f,x)));
        }
        public BoneWeight Leg(Vector3 p)
        {
            string side=p.x<0?"Left":"Right";
            return Weight(side+"UpperLeg",side+"LowerLeg",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.48f,p.y)));
        }
        int MaterialIndex(Material m)
        {
            int index=materials.IndexOf(m);
            if(index<0){index=materials.Count;materials.Add(m);triangles.Add(new List<int>());}
            return index;
        }
        void Vertex(Vector3 p,Vector3 n,Vector2 uv,Func<Vector3,BoneWeight> weight)
        {
            vertices.Add(p);normals.Add(n.normalized);uvs.Add(uv);weights.Add(weight(p));
        }
        void GridQuad(int start,int row,int column,int stride,int material)
        {
            int a=start+row*stride+column, b=a+1, c=a+stride, d=c+1;
            // Surface parameter is bottom-to-top, with positive angle around the Y axis.
            triangles[material].AddRange(new[]{c,d,a,d,b,a});
        }
        public void Ellipsoid(Vector3 center,Vector3 radii,Material material,
            Func<Vector3,BoneWeight> weight,int segments=20,int rings=12,Quaternion rotation=default)
        {
            if(rotation==default(Quaternion))rotation=Quaternion.identity;
            int start=vertices.Count,index=MaterialIndex(material);
            for(int j=0;j<=rings;j++)
            {
                float phi=-Mathf.PI/2+Mathf.PI*j/rings;
                for(int i=0;i<=segments;i++)
                {
                    float a=i*Mathf.PI*2/segments;
                    var v=new Vector3(Mathf.Cos(phi)*Mathf.Cos(a),Mathf.Sin(phi),Mathf.Cos(phi)*Mathf.Sin(a));
                    var p=center+rotation*Vector3.Scale(v,radii);
                    var n=rotation*new Vector3(v.x/radii.x,v.y/radii.y,v.z/radii.z);
                    Vertex(p,n,new Vector2((float)i/segments,(float)j/rings),weight);
                    if(j<rings&&i<segments)GridQuad(start,j,i,segments+1,index);
                }
            }
        }
        public void Profile(Section[] sections,Vector3 center,Material material,
            Func<Vector3,BoneWeight> weight,int segments=32)
        {
            int start=vertices.Count,index=MaterialIndex(material);
            for(int j=0;j<sections.Length;j++)
            {
                var s=sections[j];var prev=sections[Mathf.Max(0,j-1)];var next=sections[Mathf.Min(sections.Length-1,j+1)];
                for(int i=0;i<=segments;i++)
                {
                    float a=i*Mathf.PI*2/segments,cos=Mathf.Cos(a),sin=Mathf.Sin(a);
                    Vector3 tangent=new Vector3(-s.x*sin,0,s.z*cos);
                    Vector3 up=new Vector3((next.x-prev.x)*cos,next.y-prev.y,(next.z-prev.z)*sin);
                    Vector3 normal=Vector3.Cross(up,tangent).normalized;
                    Vertex(center+new Vector3(s.x*cos,s.y,s.z*sin),normal,new Vector2((float)i/segments,(float)j/(sections.Length-1)),weight);
                    if(j<sections.Length-1&&i<segments)GridQuad(start,j,i,segments+1,index);
                }
            }
        }
        public void Box(Vector3 center,Vector3 scale,Material material,Func<Vector3,BoneWeight> weight)
        {
            int index=MaterialIndex(material);
            var directions=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var normal in directions)
            {
                var up=Mathf.Abs(normal.y)>.5f?Vector3.forward:Vector3.up;
                var right=Vector3.Cross(up,normal);int start=vertices.Count;
                foreach(var xy in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1)})
                    Vertex(center+Vector3.Scale((normal+right*xy.x+up*xy.y)*.5f,scale),normal,(xy+Vector2.one)*.5f,weight);
                triangles[index].AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
        }
        public void Sweep(Vector3[] centers,Vector2[] radii,Material material,
            Func<Vector3,BoneWeight> weight,int segments=28)
        {
            int start=vertices.Count,index=MaterialIndex(material);
            var right=new Vector3[centers.Length];
            for(int j=0;j<centers.Length;j++)
            {
                var tangent=(centers[Mathf.Min(j+1,centers.Length-1)]-centers[Mathf.Max(0,j-1)]).normalized;
                right[j]=Vector3.Cross(tangent,Vector3.forward).normalized;
            }
            for(int j=0;j<centers.Length;j++)
            {
                for(int i=0;i<=segments;i++)
                {
                    float a=i*Mathf.PI*2/segments,cos=Mathf.Cos(a),sin=Mathf.Sin(a);
                    var p=centers[j]+right[j]*(radii[j].x*cos)+Vector3.forward*(radii[j].y*sin);
                    int previous=Mathf.Max(0,j-1),next=Mathf.Min(centers.Length-1,j+1);
                    var pp=centers[previous]+right[previous]*(radii[previous].x*cos)+Vector3.forward*(radii[previous].y*sin);
                    var pn=centers[next]+right[next]*(radii[next].x*cos)+Vector3.forward*(radii[next].y*sin);
                    var alongAngle=right[j]*(-Mathf.Max(.001f,radii[j].x)*sin)+Vector3.forward*(Mathf.Max(.001f,radii[j].y)*cos);
                    Vertex(p,Vector3.Cross(pn-pp,alongAngle),new Vector2((float)i/segments,(float)j/(centers.Length-1)),weight);
                    if(j<centers.Length-1&&i<segments)GridQuad(start,j,i,segments+1,index);
                }
            }
        }
        public Mesh Finish(Transform rig)
        {
            var mesh=new Mesh{name="Refined Santa — no baked weapon",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);mesh.boneWeights=weights.ToArray();
            mesh.bindposes=bones.Select(t=>t.worldToLocalMatrix*rig.localToWorldMatrix).ToArray();
            mesh.subMeshCount=triangles.Count;for(int i=0;i<triangles.Count;i++)mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateBounds();return mesh;
        }
    }
    static Material Mat(string name,Color color,float gloss=.18f,float metal=0)
    {
        string path=Folder+"/Refined/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
        material.color=color;material.SetFloat("_Smoothness",gloss);material.SetFloat("_Metallic",metal);EditorUtility.SetDirty(material);return material;
    }

    [MenuItem("Tools/Defend the North Pole/Refine Santa Mesh")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play mode before refining Santa.");
        Directory.CreateDirectory(Folder+"/Refined");AssetDatabase.Refresh();
        var root=PrefabUtility.LoadPrefabContents(Folder+"/FatherChristmas.prefab");
        try
        {
            var animator=root.GetComponentInChildren<Animator>();
            if(animator.avatar==null||!animator.avatar.isHuman||!animator.avatar.isValid)throw new Exception("Santa needs his valid humanoid avatar.");
            var renderer=root.GetComponentInChildren<SkinnedMeshRenderer>();var bones=renderer.bones;
            var rig=animator.transform;int oldTriangles=renderer.sharedMesh.triangles.Length/3;
            var builder=new Builder(bones);
            var red=Mat("Velvet red",new Color(.70f,.018f,.027f));
            var redLight=Mat("Hat red",new Color(.85f,.035f,.027f));
            var seam=Mat("Coat piping",new Color(.45f,.008f,.02f));
            var fur=Mat("Ivory fur",new Color(.94f,.93f,.85f));
            var beard=Mat("Beard white",new Color(.98f,.98f,.96f));
            var skin=Mat("Warm skin",new Color(1,.57f,.34f),.25f);
            var cheek=Mat("Rosy cheeks",new Color(.96f,.32f,.23f),.22f);
            var boots=Mat("Boot leather",new Color(.035f,.026f,.042f),.28f);
            var sole=Mat("Boot soles",new Color(.018f,.017f,.023f));
            var gold=Mat("Antique brass",new Color(.79f,.51f,.15f),.4f,.5f);
            var eye=Mat("Eyes",new Color(.012f,.021f,.032f),.7f);
            var pack=Mat("Backpack leather",new Color(.31f,.13f,.055f));
            Func<Vector3,BoneWeight> head=p=>builder.Weight("Head");
            Func<Vector3,BoneWeight> body=builder.Body;

            // Tailored coat profile: continuous surface rather than overlapping body spheres.
            builder.Profile(new[]{new Section(.66f,0,0),new Section(.66f,.32f,.26f),new Section(.69f,.4f,.31f),
                new Section(.78f,.46f,.35f),new Section(.92f,.49f,.38f),new Section(1.07f,.47f,.36f),
                new Section(1.22f,.42f,.31f),new Section(1.36f,.36f,.265f),new Section(1.43f,.28f,.22f),
                new Section(1.46f,.17f,.17f),new Section(1.46f,0,0)},Vector3.zero,red,body);
            builder.Profile(new[]{new Section(.67f,.36f,.28f),new Section(.69f,.405f,.32f),new Section(.73f,.42f,.33f),
                new Section(.77f,.42f,.33f),new Section(.79f,.405f,.32f)},Vector3.zero,fur,body);
            builder.Profile(new[]{new Section(.89f,.494f,.385f),new Section(.91f,.50f,.39f),new Section(.99f,.49f,.38f),new Section(1.01f,.485f,.375f)},Vector3.zero,boots,body);
            builder.Box(new Vector3(0,.95f,.393f),new Vector3(.225f,.145f,.04f),gold,body);
            builder.Box(new Vector3(0,.95f,.418f),new Vector3(.144f,.075f,.018f),boots,body);
            builder.Box(new Vector3(.014f,.95f,.43f),new Vector3(.025f,.08f,.018f),gold,body);
            builder.Ellipsoid(new Vector3(0,1.22f,.31f),new Vector3(.025f,.16f,.018f),seam,body,12,8);
            foreach(float y in new[]{1.09f,1.22f,1.34f})builder.Ellipsoid(new Vector3(.055f,y,y<1.2f?.356f:.30f),Vector3.one*.025f,gold,body,12,8);
            builder.Ellipsoid(new Vector3(0,1.45f,0),new Vector3(.25f,.07f,.22f),fur,body,24,10);

            // Face, eyelids, eyebrows and a connected tapered beard silhouette.
            builder.Ellipsoid(new Vector3(0,1.7f,0),new Vector3(.305f,.325f,.265f),skin,head,32,20);
            builder.Ellipsoid(new Vector3(0,1.64f,.29f),new Vector3(.103f,.084f,.105f),skin,head,24,14);
            builder.Ellipsoid(new Vector3(0,1.525f,.258f),new Vector3(.07f,.027f,.018f),cheek,head,16,10);
            builder.Profile(new[]{new Section(1.20f,.018f,.015f),new Section(1.24f,.095f,.053f),new Section(1.31f,.19f,.09f),
                new Section(1.41f,.255f,.113f),new Section(1.51f,.279f,.12f),new Section(1.61f,.27f,.10f),
                new Section(1.68f,.228f,.075f),new Section(1.68f,0,0)},new Vector3(0,0,.182f),beard,head,28);
            for(int s=-1;s<=1;s+=2)
            {
                builder.Ellipsoid(new Vector3(s*.305f,1.7f,0),new Vector3(.068f,.10f,.066f),skin,head,16,12);
                builder.Ellipsoid(new Vector3(s*.334f,1.7f,.036f),new Vector3(.028f,.055f,.024f),cheek,head,12,10);
                builder.Ellipsoid(new Vector3(s*.205f,1.635f,.218f),new Vector3(.064f,.035f,.022f),cheek,head,16,10);
                builder.Ellipsoid(new Vector3(s*.121f,1.765f,.237f),new Vector3(.069f,.092f,.029f),fur,head,20,12);
                builder.Ellipsoid(new Vector3(s*.121f,1.758f,.26f),new Vector3(.051f,.068f,.026f),eye,head,24,14);
                builder.Ellipsoid(new Vector3(s*.121f-.016f,1.781f,.284f),Vector3.one*.015f,beard,head,12,8);
                builder.Ellipsoid(new Vector3(s*.121f+.015f,1.737f,.283f),Vector3.one*.006f,beard,head,8,6);
                builder.Ellipsoid(new Vector3(s*.12f,1.87f,.235f),new Vector3(.093f,.027f,.035f),beard,head,20,10,Quaternion.Euler(0,0,-s*9));
                builder.Ellipsoid(new Vector3(s*.115f,1.571f,.31f),new Vector3(.153f,.051f,.069f),beard,head,24,12,Quaternion.Euler(0,0,s*13));
                builder.Ellipsoid(new Vector3(s*.232f,1.56f,.192f),new Vector3(.058f,.14f,.075f),beard,head,18,12,Quaternion.Euler(0,0,-s*12));
            }
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*.067f;
                builder.Ellipsoid(new Vector3(x,1.28f+Mathf.Abs(x)*.6f,.215f),new Vector3(.056f,.081f,.048f),beard,head,14,10,Quaternion.Euler(0,0,-x*70));
            }
            // Fur band and a curved, tapering hat with a drooping end.
            builder.Profile(new[]{new Section(1.91f,.29f,.258f),new Section(1.93f,.335f,.291f),
                new Section(2.00f,.34f,.294f),new Section(2.045f,.32f,.28f),new Section(2.065f,.29f,.255f)},Vector3.zero,fur,head,32);
            for(int i=0;i<18;i++)
            {
                float a=i*Mathf.PI*2/18;
                builder.Ellipsoid(new Vector3(Mathf.Cos(a)*.31f,1.99f+Mathf.Sin(a*3)*.006f,Mathf.Sin(a)*.269f),new Vector3(.048f,.057f,.045f),fur,head,12,8);
            }
            var hatCenters=new[]{new Vector3(0,2.02f,0),new Vector3(0,2.10f,0),new Vector3(.01f,2.18f,0),new Vector3(.035f,2.25f,0),new Vector3(.08f,2.31f,0),new Vector3(.14f,2.35f,0),new Vector3(.20f,2.36f,0),new Vector3(.26f,2.33f,0),new Vector3(.31f,2.28f,0),new Vector3(.34f,2.21f,0)};
            builder.Sweep(hatCenters,new[]{new Vector2(.29f,.25f),new Vector2(.28f,.24f),new Vector2(.255f,.225f),new Vector2(.215f,.19f),new Vector2(.17f,.15f),new Vector2(.125f,.115f),new Vector2(.09f,.085f),new Vector2(.063f,.06f),new Vector2(.035f,.035f),new Vector2(.005f,.005f)},redLight,head,32);
            builder.Ellipsoid(new Vector3(.345f,2.13f,0),Vector3.one*.115f,fur,head,24,16);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;builder.Ellipsoid(new Vector3(.345f+Mathf.Cos(a)*.071f,2.13f+Mathf.Sin(a)*.071f,.045f),Vector3.one*.04f,fur,head,12,8);}

            for(int s=-1;s<=1;s+=2)
            {
                string side=s<0?"Left":"Right";
                Func<Vector3,BoneWeight> hand=p=>builder.Weight(side+"Hand");
                Func<Vector3,BoneWeight> foot=p=>builder.Weight(side+"Foot");
                // Arms are modelled in the avatar's T pose; elbow weights blend over a broad band.
                builder.Sweep(new[]{new Vector3(s*.32f,1.37f,0),new Vector3(s*.33f,1.37f,0),new Vector3(s*.36f,1.37f,0),new Vector3(s*.4f,1.37f,0),new Vector3(s*.49f,1.37f,0),new Vector3(s*.59f,1.37f,0),new Vector3(s*.66f,1.37f,0),new Vector3(s*.72f,1.37f,0),new Vector3(s*.8f,1.37f,0),new Vector3(s*.9f,1.37f,0)},
                    new[]{Vector2.zero,new Vector2(.08f,.085f),new Vector2(.135f,.14f),new Vector2(.17f,.175f),new Vector2(.16f,.17f),new Vector2(.145f,.15f),new Vector2(.13f,.14f),new Vector2(.125f,.135f),new Vector2(.12f,.13f),new Vector2(.115f,.12f)},red,builder.Arm,28);
                builder.Ellipsoid(new Vector3(s*.89f,1.37f,0),new Vector3(.065f,.139f,.145f),fur,builder.Arm,20,12);
                builder.Ellipsoid(new Vector3(s*.977f,1.37f,.005f),new Vector3(.11f,.087f,.094f),skin,hand,24,14);
                builder.Ellipsoid(new Vector3(s*.947f,1.319f,.073f),new Vector3(.065f,.044f,.045f),skin,hand,16,10);
                for(int i=0;i<3;i++)builder.Ellipsoid(new Vector3(s*1.048f,1.334f+i*.027f,.055f),new Vector3(.027f,.014f,.025f),skin,hand,12,8);
                builder.Profile(new[]{new Section(.24f,.145f,.15f),new Section(.3f,.15f,.158f),new Section(.37f,.154f,.16f),new Section(.43f,.16f,.165f),new Section(.5f,.168f,.17f),new Section(.6f,.175f,.175f),new Section(.71f,.16f,.16f)},new Vector3(s*.24f,0,.01f),red,builder.Leg,28);
                builder.Ellipsoid(new Vector3(s*.24f,.265f,.055f),new Vector3(.171f,.061f,.177f),fur,foot,24,12);
                builder.Ellipsoid(new Vector3(s*.24f,.137f,.095f),new Vector3(.177f,.125f,.255f),boots,foot,28,16);
                builder.Ellipsoid(new Vector3(s*.24f,.057f,.10f),new Vector3(.181f,.042f,.264f),sole,foot,28,12);
                builder.Ellipsoid(new Vector3(s*.24f,.16f,.27f),new Vector3(.145f,.052f,.067f),boots,foot,24,12);
                builder.Box(new Vector3(s*.24f,.225f,.205f),new Vector3(.20f,.035f,.035f),gold,foot);
            }
            // Retain the reference backpack, with leather edging and brass straps. No weapon on it.
            builder.Ellipsoid(new Vector3(0,1.15f,-.405f),new Vector3(.325f,.35f,.17f),red,body,28,18);
            for(int s=-1;s<=1;s+=2)
            {
                builder.Ellipsoid(new Vector3(s*.305f,1.15f,-.405f),new Vector3(.035f,.32f,.14f),pack,body,20,14);
                builder.Ellipsoid(new Vector3(s*.22f,1.15f,-.548f),new Vector3(.037f,.31f,.026f),gold,body,16,14);
                builder.Box(new Vector3(s*.22f,1.08f,-.575f),new Vector3(.085f,.075f,.025f),gold,body);
                builder.Box(new Vector3(s*.22f,1.08f,-.59f),new Vector3(.045f,.035f,.012f),pack,body);
            }
            var mesh=builder.Finish(rig);
            string meshPath=Folder+"/Refined/SantaRefinedMesh.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(existing==null)AssetDatabase.CreateAsset(mesh,meshPath);
            else
            {
                // Mesh native buffers must be replaced explicitly; CopySerialized leaves stale vertex data.
                existing.Clear();existing.indexFormat=mesh.indexFormat;
                existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.uv=mesh.uv;
                existing.boneWeights=mesh.boneWeights;existing.bindposes=mesh.bindposes;
                existing.subMeshCount=mesh.subMeshCount;
                for(int i=0;i<mesh.subMeshCount;i++)existing.SetTriangles(mesh.GetTriangles(i),i);
                existing.bounds=mesh.bounds;EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;
            }
            renderer.sharedMesh=mesh;renderer.sharedMaterials=builder.materials.ToArray();
            renderer.localBounds=new Bounds(new Vector3(0,1.2f,0),new Vector3(3.1f,3,2));
            PrefabUtility.SaveAsPrefabAsset(root,Folder+"/FatherChristmas.prefab");AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            string report="Avatar valid: "+animator.avatar.isValid+"\nHumanoid: "+animator.avatar.isHuman+
                "\nController preserved: "+AssetDatabase.GetAssetPath(animator.runtimeAnimatorController)+
                "\nPrevious triangles: "+oldTriangles+"\nRefined triangles: "+mesh.triangles.Length/3+
                "\nVertices: "+mesh.vertexCount+"\nBones: "+bones.Length+"\nBaked weapons: 0\n";
            File.WriteAllText("Logs/SantaRefinement.txt",report);
            Debug.Log("DTNP_SANTA_REFINED\n"+report);
        }
        finally {PrefabUtility.UnloadPrefabContents(root);}
        RenderPreview();
    }

    public static void RenderPreview()
    {
        Directory.CreateDirectory("Logs");
        bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        bool batching=GraphicsSettings.useScriptableRenderPipelineBatching;GraphicsSettings.useScriptableRenderPipelineBatching=false;
        try {
        // The first headless preview warms URP's per-material buffers; overwrite it with a second pass.
        foreach(bool back in new[]{false,false,true})
        {
            var preview=new PreviewRenderUtility();
            try
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/FatherChristmas.prefab");
                var instance=UnityEngine.Object.Instantiate(prefab);preview.AddSingleGO(instance);
                instance.transform.rotation=Quaternion.Euler(0,SantaWeaponPose.StanceYaw,0);
                var player=instance.GetComponent<SantaPlayer>();if(player!=null)player.enabled=false;
                var animator=instance.GetComponentInChildren<Animator>();animator.Rebind();animator.Update(0);animator.Update(.25f);
                BazookaVisual.Create(instance.transform);
                preview.camera.fieldOfView=30;
                preview.camera.transform.position=back?new Vector3(3,2.15f,-4.3f):new Vector3(1.2f,2.15f,5f);
                preview.camera.transform.LookAt(new Vector3(0,1.2f,0));
                preview.camera.nearClipPlane=.05f;preview.camera.farClipPlane=30;
                preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.12f,.17f,.22f);
                preview.lights[0].intensity=1.4f;preview.lights[0].transform.rotation=Quaternion.Euler(35,-35,0);
                preview.lights[1].intensity=.8f;preview.lights[1].transform.rotation=Quaternion.Euler(20,145,0);
                preview.ambientColor=new Color(.42f,.44f,.48f);
                preview.BeginStaticPreview(new Rect(0,0,800,1000));preview.Render(true);
                var image=preview.EndStaticPreview();File.WriteAllBytes("Logs/SantaRefined"+(back?"Back":"Front")+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }
            finally {preview.Cleanup();}
        }
        } finally {ShaderUtil.allowAsyncCompilation=async;GraphicsSettings.useScriptableRenderPipelineBatching=batching;}
    }
}
