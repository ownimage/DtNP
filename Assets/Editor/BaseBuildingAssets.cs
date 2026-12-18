using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class BaseBuildingAssets
{
    const string Folder="Assets/BaseBuilding";
    static Material ice,iceBlue,wood,green,red,skin,cream,black,gold;
    static Material Mat(string name,Color color,bool unlit=false)
    {
        string path=Folder+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.22f);return m;
    }
    static Mesh SaveMesh(Mesh mesh,string name)
    {
        mesh.name=name;string path=Folder+"/Meshes/"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;
        old.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)old.SetTriangles(mesh.GetTriangles(i),i);
        if(mesh.boneWeights.Length>0){old.boneWeights=mesh.boneWeights;old.bindposes=mesh.bindposes;}
        old.RecalculateBounds();EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(mesh);return old;
    }
    static GameObject Shape(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material,Quaternion rotation=default)
    {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=scale;
        if(rotation!=default(Quaternion))g.transform.localRotation=rotation;
        UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=material;return g;
    }
    sealed class Geometry
    {
        public readonly List<Vector3> vertices=new List<Vector3>();
        public readonly List<Vector3> normals=new List<Vector3>();
        public readonly List<int> triangles=new List<int>();
        public readonly List<BoneWeight> weights=new List<BoneWeight>();
        public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int i=vertices.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            vertices.AddRange(new[]{a,b,c,d});normals.AddRange(new[]{n,n,n,n});triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        }
        public void Block(Vector3[] p)
        {
            // Bottom 0..3, top 4..7, in clockwise order viewed from above.
            Face(p[0],p[3],p[2],p[1]);Face(p[4],p[5],p[6],p[7]);
            Face(p[0],p[1],p[5],p[4]);Face(p[1],p[2],p[6],p[5]);
            Face(p[2],p[3],p[7],p[6]);Face(p[3],p[0],p[4],p[7]);
        }
        public Mesh Mesh()
        {
            var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(vertices);m.SetNormals(normals);m.SetTriangles(triangles,0);m.RecalculateBounds();return m;
        }
    }
    static void Row(GameObject root,string name,Geometry geometry,Material material,bool collision=true)
    {
        var mesh=SaveMesh(geometry.Mesh(),name);var child=new GameObject(name);child.transform.SetParent(root.transform,false);
        child.AddComponent<MeshFilter>().sharedMesh=mesh;child.AddComponent<MeshRenderer>().sharedMaterial=material;
        if(collision)child.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    static Vector3 Ring(float r,float angle,float y){return new Vector3(Mathf.Sin(angle)*r,y,Mathf.Cos(angle)*r);}
    static GameObject BuildIgloo()
    {
        var root=new GameObject("Ice-block igloo");
        for(int row=0;row<8;row++)
        {
            var geo=new Geometry();float lower=row*Mathf.PI/16,upper=(row+1)*Mathf.PI/16;
            float y0=Mathf.Sin(lower)*3.0f+.025f,y1=Mathf.Sin(upper)*3.0f-.012f;
            float r0=Mathf.Cos(lower)*2.12f,r1=Mathf.Max(.025f,Mathf.Cos(upper)*2.12f);
            int segments=24;
            for(int i=0;i<segments;i++)
            {
                float mid=(i+(row%2)*.5f)*Mathf.PI*2/segments;
                if((y0+y1)*.5f<2.48f&&Mathf.Abs(Mathf.DeltaAngle(mid*Mathf.Rad2Deg,0))<29)continue;
                float a=mid-.124f,b=mid+.124f;
                // Wedge has a real inner surface, so Santa can enter through the doorway.
                geo.Block(new[]{Ring(r0,a,y0),Ring(r0,b,y0),Ring(Mathf.Max(.01f,r0-.23f),b,y0),Ring(Mathf.Max(.01f,r0-.23f),a,y0),
                    Ring(r1,a,y1),Ring(r1,b,y1),Ring(Mathf.Max(.005f,r1-.23f),b,y1),Ring(Mathf.Max(.005f,r1-.23f),a,y1)});
            }
            Row(root,"Igloo dome course "+row,geo,row%2==0?ice:iceBlue);
        }
        // Door pillars and a hollow arched tunnel, open at both ends.
        for(int course=0;course<3;course++)
        {
            var geo=new Geometry();
            for(int s=-1;s<=1;s+=2)for(int z=0;z<3;z++)
            {
                Vector3 c=new Vector3(s*.94f,.26f+course*.52f,1.65f+z*.55f);
                AddBox(geo,c,new Vector3(.26f,.49f,.52f));
            }
            Row(root,"Igloo doorway pillar course "+course,geo,ice);
        }
        for(int depth=0;depth<3;depth++)
        {
            var geo=new Geometry();float z0=1.38f+depth*.55f,z1=z0+.52f;
            for(int segment=0;segment<10;segment++)
            {
                float a=segment*Mathf.PI/10+.012f,b=(segment+1)*Mathf.PI/10-.012f;
                Func<float,float,Vector3> arch=(angle,r)=>new Vector3(Mathf.Cos(angle)*r,1.55f+Mathf.Sin(angle)*r*1.15f,0);
                Vector3 ao=arch(a,1.07f),bo=arch(b,1.07f),ai=arch(a,.83f),bi=arch(b,.83f);
                geo.Block(new[]{ao+Vector3.forward*z0,bo+Vector3.forward*z0,bi+Vector3.forward*z0,ai+Vector3.forward*z0,
                    ao+Vector3.forward*z1,bo+Vector3.forward*z1,bi+Vector3.forward*z1,ai+Vector3.forward*z1});
            }
            Row(root,"Igloo arch ring "+depth,geo,depth%2==0?iceBlue:ice);
        }
        // Preserve the hollow collider meshes under the sculpted skin.
        foreach(var piece in root.GetComponentsInChildren<MeshFilter>()) ApplyFrost(piece);
        return SavePrefab(root,"Igloo");
    }
    static void AddBox(Geometry g,Vector3 c,Vector3 size)
    {
        Vector3 h=size*.5f;
        g.Block(new[]{c+new Vector3(-h.x,-h.y,-h.z),c+new Vector3(-h.x,-h.y,h.z),c+new Vector3(h.x,-h.y,h.z),c+new Vector3(h.x,-h.y,-h.z),
            c+new Vector3(-h.x,h.y,-h.z),c+new Vector3(-h.x,h.y,h.z),c+new Vector3(h.x,h.y,h.z),c+new Vector3(h.x,h.y,-h.z)});
    }
    static GameObject BuildWall()
    {
        var root=new GameObject("Snow fort wall segment");var geo=new Geometry();
        for(int row=0;row<3;row++)AddBox(geo,new Vector3(0,.24f+row*.47f,0),new Vector3(.77f,.44f,.54f));
        for(int i=-1;i<=1;i+=2)AddBox(geo,new Vector3(i*.22f,1.6f,0),new Vector3(.27f,.42f,.57f));
        Row(root,"Crenellated snow wall",geo,iceBlue,false);
        var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,.86f,0);collider.size=new Vector3(.77f,1.72f,.57f);
        return SavePrefab(root,"FortWall");
    }
    static void ApplyFrost(MeshFilter piece, string materialName = "Peppermint")
    {
        if (piece.name == "Igloo dome course 2") materialName = "Igloo windows";
        if (piece.name == "Igloo dome course 4") materialName = "Igloo festive bulbs";
        const string path = Folder + "/Frost/";
        piece.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path + piece.name + ".asset");
        var paint = AssetDatabase.LoadAssetAtPath<Material>(path + materialName + ".mat");
        if (!piece.sharedMesh || !paint)
            throw new Exception("Missing art for " + piece.name + ". Run Tools/Art/build_frost_fort.py in Blender.");
        piece.GetComponent<MeshRenderer>().sharedMaterial = paint;
    }
    static Transform FrostPart(Transform parent, string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.AddComponent<MeshRenderer>();
        ApplyFrost(child.AddComponent<MeshFilter>(), "Gilt steel");
        return child.transform;
    }
    static GameObject BuildCannon(Material shot)
    {
        var root = new GameObject("Igloo roof cannon");
        FrostPart(root.transform, "Turntable");
        var turret = new GameObject("Rotating turret").transform;
        turret.SetParent(root.transform, false);
        turret.localPosition = Vector3.up * 1.07f;
        FrostPart(turret, "Enamel carriage");
        var cannon = root.AddComponent<FortCannon>();
        cannon.turret = turret;
        FrostPart(turret, "Pivot drum");
        cannon.barrel = new GameObject("Elevating barrel").transform;
        cannon.barrel.SetParent(turret, false);
        cannon.firstBarrel = FrostPart(cannon.barrel, "Gilt barrel");
        cannon.muzzle = new GameObject("Muzzle").transform;
        cannon.muzzle.SetParent(cannon.barrel, false);
        cannon.muzzle.localPosition = Vector3.forward * 1.65f;
        cannon.projectileMaterial = shot;
        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0,.25f,0);
        collider.size = new Vector3(1.35f,.5f,1.35f);
        return SavePrefab(root,"RoofCannon");
    }
    static GameObject SavePrefab(GameObject root,string name)
    {
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Prefabs/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;
    }
    static AnimationClip Clip(string filename)
    {
        string path=AssetDatabase.FindAssets("t:Model",new[]{"Assets/Kevin Iglesias"}).Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p=>Path.GetFileName(p)==filename);
        if(path==null)throw new Exception("Missing imported animation: "+filename);
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        if(!clip.isHumanMotion)throw new Exception("Animation needs Humanoid import: "+filename);return clip;
    }
    static AnimatorController ElfController()
    {
        var idle=Clip("HumanM@Idle01.fbx");var walk=Clip("HumanM@Walk01_Forward.fbx");
        var begin=Clip("HumanM@HammeringGround01_R - Begin.fbx");var loop=Clip("HumanM@HammeringGround01_R - Loop.fbx");var stop=Clip("HumanM@HammeringGround01_R - Stop.fbx");
        string path=Folder+"/ElfCrafting.controller";
        if(AssetDatabase.LoadAssetAtPath<AnimatorController>(path)!=null)AssetDatabase.DeleteAsset(path);
        var controller=AnimatorController.CreateAnimatorControllerAtPath(path);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);controller.AddParameter("Working",AnimatorControllerParameterType.Bool);
        var sm=controller.layers[0].stateMachine;var moving=sm.AddState("Locomotion");sm.defaultState=moving;
        var blend=new BlendTree{name="Idle and walk",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(blend,controller);blend.AddChild(idle,0);blend.AddChild(walk,1);moving.motion=blend;
        var start=sm.AddState("Craft start");start.motion=begin;var working=sm.AddState("Craft loop");working.motion=loop;var ending=sm.AddState("Craft stop");ending.motion=stop;
        var t=moving.AddTransition(start);t.hasExitTime=false;t.duration=.12f;t.AddCondition(AnimatorConditionMode.If,0,"Working");
        t=start.AddTransition(working);t.hasExitTime=true;t.exitTime=.95f;t.duration=.08f;
        foreach(var state in new[]{start,working}){t=state.AddTransition(ending);t.hasExitTime=false;t.duration=.1f;t.AddCondition(AnimatorConditionMode.IfNot,0,"Working");}
        t=ending.AddTransition(moving);t.hasExitTime=true;t.exitTime=.95f;t.duration=.1f;
        return controller;
    }
    sealed class ElfMesh
    {
        readonly Transform[] bones;public readonly List<Material> materials=new List<Material>();
        readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
        readonly List<BoneWeight> weights=new List<BoneWeight>();readonly List<List<int>> indices=new List<List<int>>();
        public ElfMesh(Transform[] bones){this.bones=bones;}
        BoneWeight Weight(Vector3 p,string bone)
        {
            if(bone=="Body")bone=p.y<.9f?"Hips":p.y>1.25f?"Chest":"Spine";
            if(bone=="Arm")
            {
                string side=p.x<0?"Left":"Right";float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.78f,Mathf.Abs(p.x)));
                return new BoneWeight{boneIndex0=Array.FindIndex(bones,b=>b.name==side+"UpperArm"),weight0=1-blend,boneIndex1=Array.FindIndex(bones,b=>b.name==side+"LowerArm"),weight1=blend};
            }
            return new BoneWeight{boneIndex0=Array.FindIndex(bones,b=>b.name==bone),weight0=1};
        }
        public void Sphere(Vector3 center,Vector3 radii,Material material,string bone,int sides=12,int rings=8)
        {
            int index=materials.IndexOf(material);if(index<0){index=materials.Count;materials.Add(material);indices.Add(new List<int>());}
            Func<int,int,Vector3> point=(r,s)=>{float phi=-Mathf.PI/2+Mathf.PI*r/rings,a=s*Mathf.PI*2/sides;return center+Vector3.Scale(new Vector3(Mathf.Cos(phi)*Mathf.Cos(a),Mathf.Sin(phi),Mathf.Cos(phi)*Mathf.Sin(a)),radii);};
            for(int r=0;r<rings;r++)for(int s=0;s<sides;s++)
            {
                var a=point(r,s);var b=point(r,s+1);var c=point(r+1,s);var d=point(r+1,s+1);
                Triangle(c,d,a,index,bone);Triangle(d,b,a,index,bone);
            }
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c,int material,string bone)
        {
            int start=vertices.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            foreach(var v in new[]{a,b,c}){vertices.Add(v);normals.Add(n);weights.Add(Weight(v,bone));}
            indices[material].AddRange(new[]{start,start+1,start+2});
        }
        public void Cone(Vector3 start,Vector3 tip,float radius,Material material,string bone)
        {
            int index=materials.IndexOf(material);if(index<0){index=materials.Count;materials.Add(material);indices.Add(new List<int>());}
            var direction=(tip-start).normalized;var x=Vector3.Cross(direction,Vector3.forward).normalized;var y=Vector3.Cross(x,direction);
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;var p=start+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*radius;var q=start+(x*Mathf.Cos(b)+y*Mathf.Sin(b))*radius;Triangle(p,tip,q,index,bone);Triangle(start,p,q,index,bone);}
        }
        public Mesh Build(Transform rig)
        {
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.boneWeights=weights.ToArray();
            mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*rig.localToWorldMatrix).ToArray();mesh.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i);mesh.RecalculateBounds();return mesh;
        }
    }
    static GameObject BuildElf()
    {
        var root=PrefabUtility.LoadPrefabContents("Assets/Characters/Santa/FatherChristmas.prefab");
        try
        {
            root.name="Elf Builder";root.transform.localScale=Vector3.one*.70f;
            UnityEngine.Object.DestroyImmediate(root.GetComponent<SantaPlayer>());
            var cc=root.GetComponent<CharacterController>();cc.center=new Vector3(0,1.15f,0);cc.height=2.3f;cc.radius=.31f;cc.stepOffset=.3f;
            var animator=root.GetComponentInChildren<Animator>();animator.runtimeAnimatorController=ElfController();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var renderer=root.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new ElfMesh(renderer.bones);
            var hair=Mat("Elf hair",new Color(.26f,.09f,.025f));
            mesh.Sphere(new Vector3(0,1.13f,0),new Vector3(.36f,.42f,.245f),green,"Body");
            mesh.Sphere(new Vector3(0,.83f,0),new Vector3(.37f,.12f,.26f),green,"Hips");
            mesh.Sphere(new Vector3(0,.94f,0),new Vector3(.365f,.055f,.25f),black,"Body");
            mesh.Sphere(new Vector3(0,.94f,.255f),new Vector3(.095f,.07f,.02f),gold,"Body");
            for(int s=-1;s<=1;s+=2)
            {
                string side=s<0?"Left":"Right";
                mesh.Sphere(new Vector3(s*.24f,.53f,0),new Vector3(.13f,.23f,.14f),red,side+"UpperLeg");
                mesh.Sphere(new Vector3(s*.24f,.32f,.02f),new Vector3(.12f,.16f,.13f),red,side+"LowerLeg");
                mesh.Sphere(new Vector3(s*.24f,.14f,.12f),new Vector3(.16f,.12f,.27f),wood,side+"Foot");
                mesh.Cone(new Vector3(s*.24f,.16f,.30f),new Vector3(s*.24f,.22f,.47f),.11f,wood,side+"Foot");
                mesh.Sphere(new Vector3(s*.53f,1.37f,0),new Vector3(.20f,.13f,.14f),green,"Arm");
                mesh.Sphere(new Vector3(s*.75f,1.37f,0),new Vector3(.18f,.10f,.11f),green,"Arm");
                mesh.Sphere(new Vector3(s*.89f,1.37f,0),new Vector3(.05f,.115f,.12f),red,"Arm");
                mesh.Sphere(new Vector3(s*.98f,1.37f,.01f),new Vector3(.10f,.075f,.08f),skin,side+"Hand");
            }
            mesh.Sphere(new Vector3(0,1.72f,0),new Vector3(.275f,.30f,.24f),skin,"Head",16,10);
            mesh.Sphere(new Vector3(0,1.83f,-.06f),new Vector3(.28f,.21f,.21f),hair,"Head");
            for(int s=-1;s<=1;s+=2)
            {
                mesh.Cone(new Vector3(s*.26f,1.73f,0),new Vector3(s*.51f,1.87f,.015f),.10f,skin,"Head");
                mesh.Sphere(new Vector3(s*.105f,1.77f,.23f),new Vector3(.065f,.085f,.025f),cream,"Head",14,8);
                mesh.Sphere(new Vector3(s*.105f,1.765f,.252f),new Vector3(.042f,.059f,.025f),black,"Head",14,8);
                mesh.Sphere(new Vector3(s*.105f-.01f,1.79f,.274f),Vector3.one*.013f,cream,"Head",10,6);
                mesh.Sphere(new Vector3(s*.105f,1.87f,.225f),new Vector3(.075f,.02f,.025f),hair,"Head");
            }
            mesh.Sphere(new Vector3(0,1.68f,.27f),new Vector3(.068f,.06f,.075f),skin,"Head");
            mesh.Sphere(new Vector3(0,1.59f,.218f),new Vector3(.075f,.022f,.016f),red,"Head");
            mesh.Sphere(new Vector3(0,1.97f,0),new Vector3(.30f,.07f,.26f),red,"Head");
            mesh.Cone(new Vector3(0,2.0f,0),new Vector3(.20f,2.44f,-.025f),.28f,green,"Head");
            mesh.Sphere(new Vector3(.20f,2.44f,-.025f),Vector3.one*.055f,gold,"Head");
            renderer.sharedMesh=SaveMesh(mesh.Build(animator.transform),"Elf skinned mesh");renderer.sharedMaterials=mesh.materials.ToArray();renderer.localBounds=new Bounds(new Vector3(0,1.2f,0),new Vector3(3,3,3));
            var worker=root.AddComponent<ElfBuilder>();
            Transform hand=renderer.bones.First(b=>b.name=="RightHand");var tool=new GameObject("Builder hammer");tool.transform.SetParent(hand,false);tool.transform.localPosition=new Vector3(.045f,0,.055f);
            Shape(tool.transform,"Hammer handle",PrimitiveType.Cylinder,new Vector3(0,.10f,0),new Vector3(.045f,.22f,.045f),wood);
            Shape(tool.transform,"Hammer head",PrimitiveType.Cube,new Vector3(0,.31f,0),new Vector3(.23f,.12f,.12f),black);
            Shape(tool.transform,"Hammer brass faces",PrimitiveType.Cube,new Vector3(.13f,.31f,0),new Vector3(.04f,.13f,.13f),gold);
            worker.hammer=tool;tool.SetActive(false);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Prefabs/ElfBuilder.prefab");return prefab;
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    [MenuItem("Tools/Defend the North Pole/Build Base Building Assets")]
    public static void Build()
    {
        foreach(string path in new[]{Folder+"/Meshes",Folder+"/Materials",Folder+"/Prefabs","Assets/Resources"})Directory.CreateDirectory(path);
        AssetDatabase.Refresh();
        ice=Mat("Snow blocks",new Color(.86f,.95f,.99f));iceBlue=Mat("Blue ice blocks",new Color(.72f,.87f,.94f));wood=Mat("Warm timber",new Color(.25f,.10f,.04f));
        green=Mat("Elf evergreen",new Color(.055f,.34f,.15f));red=Mat("Elf crimson",new Color(.69f,.025f,.05f));skin=Mat("Elf skin",new Color(1,.62f,.40f));cream=Mat("Elf ivory",new Color(.97f,.98f,.92f));black=Mat("Dark iron",new Color(.035f,.045f,.06f));gold=Mat("Warm brass",new Color(.84f,.56f,.15f));
        string pathKit="Assets/Resources/NorthPoleBaseKit.asset";var kit=AssetDatabase.LoadAssetAtPath<NorthPoleBaseKit>(pathKit);
        if(kit==null){kit=ScriptableObject.CreateInstance<NorthPoleBaseKit>();AssetDatabase.CreateAsset(kit,pathKit);}
        kit.marker=Mat("Amber site markers",new Color(1,.66f,.12f),true);kit.foundation=Mat("Foundation ice",new Color(.38f,.64f,.73f));kit.projectile=Mat("Cannon snowball",new Color(.9f,.98f,1));
        kit.igloo=BuildIgloo();kit.wall=BuildWall();kit.cannon=BuildCannon(kit.projectile);kit.elf=BuildElf();EditorUtility.SetDirty(kit);AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/SantaExploration.unity");EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Scenes/NorthPoleBaseBuilding.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/NorthPoleBaseBuilding.unity",true)};
        Debug.Log("DTNP_BASE_BUILDING_ASSETS_COMPLETE");
        PreviewElf();
    }
    public static void PreviewElf()
    {
        Directory.CreateDirectory("Logs");bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        try{foreach(bool crafting in new[]{false,true})for(int pass=0;pass<2;pass++)
        {
            var preview=new PreviewRenderUtility();try
            {
                var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Prefabs/ElfBuilder.prefab"));preview.AddSingleGO(instance);
                var elf=instance.GetComponent<ElfBuilder>();elf.enabled=false;var animator=instance.GetComponentInChildren<Animator>();animator.Rebind();animator.Update(0);animator.Update(.1f);
                if(crafting){animator.Play("Craft loop",0,.4f);animator.Update(.001f);elf.hammer.SetActive(true);}
                preview.camera.fieldOfView=30;preview.camera.transform.position=new Vector3(1.7f,1.4f,3.4f);preview.camera.transform.LookAt(Vector3.up*.85f);
                preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.10f,.16f,.20f);preview.camera.nearClipPlane=.05f;preview.camera.farClipPlane=20;
                preview.lights[0].intensity=1.3f;preview.lights[0].transform.rotation=Quaternion.Euler(35,-35,0);preview.lights[1].intensity=.8f;preview.lights[1].transform.rotation=Quaternion.Euler(20,140,0);preview.ambientColor=new Color(.4f,.43f,.46f);
                preview.BeginStaticPreview(new Rect(0,0,720,900));preview.Render(true);var image=preview.EndStaticPreview();File.WriteAllBytes(crafting?"Logs/ElfCrafting.png":"Logs/ElfBuilder.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }finally{preview.Cleanup();}
        }}finally{ShaderUtil.allowAsyncCompilation=async;}
    }
}
