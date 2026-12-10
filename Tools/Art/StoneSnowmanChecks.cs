// Copy to an isolated project's Assets/Editor; execute StoneSnowmanChecks.Run.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StoneSnowmanChecks
{
    const string Key="StoneSnowmanChecks";
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static StoneSnowmanChecks(){EditorApplication.update+=Update;}
    public static void Run(){StoneSnowmanImport.Build();SessionState.SetBool(Key,true);SessionState.SetInt(Key+"Scene",0);Next();}
    static void Next(){SessionState.SetBool(Key+"Done",false);SessionState.SetFloat(Key+"Start",(float)EditorApplication.timeSinceStartup);EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("STONE_CHECK_OK "+message);}
    static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"Start",0)>200)throw new Exception("Stone checks timed out");
            if(SessionState.GetBool(Key+"Done",false))
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                int n=SessionState.GetInt(Key+"Scene",0)+1;SessionState.SetInt(Key+"Scene",n);
                if(n<Scenes.Length)Next();else{SessionState.SetBool(Key,false);Debug.Log("STONE_SNOWMAN_ALL_OK");EditorApplication.Exit(0);}return;
            }
            if(!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            var home=UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>();typeof(NorthPoleHome).GetMethod("Resume",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(home,null);
            var portals=TopHatSnowmanSpawns.Instance;var game=SnowmanEnemyGame.Instance;
            Check(portals!=null&&portals.Points.Count==3,"three stone spawn points placed in "+SceneManager.GetActiveScene().name);
            portals.enabled=false;game.MoveSpeed=0;game.FireRange=2;game.Player.Teleport(new Vector3(0,0,-90));
            var point=portals.Points[0];var spawn=point.GetComponent<StoneSnowmanSpawn>();
            Check(point.GetComponent<MeshCollider>()!=null&&point.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap")!=null,"textured native stone and static mesh collision");
            Check(point.GetComponent<Renderer>().bounds.size.y>8.8f,"giant regular snowman height");
            var stoneMesh=point.GetComponent<MeshFilter>().sharedMesh;var vertices=stoneMesh.vertices;var normals=stoneMesh.normals;var triangles=stoneMesh.triangles;
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];var cross=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
                if(cross.sqrMagnitude>1e-10f&&Vector3.Dot(cross.normalized,normals[a])<.9f)throw new Exception("Stone winding disagrees with outward face normal at "+i);
            }
            Check(true,"all stone triangles agree with outward normals");
            Physics.SyncTransforms();
            // Mesh collider must have a real route, not an ignored solid body.
            for(int i=0;i<=100;i++)
            {
                var p=Vector3.Lerp(spawn.Centre,spawn.Exit,i/100f);
                var blockers=Physics.OverlapCapsule(p+Vector3.up*.6f,p+Vector3.up*1.9f,.55f,~(1<<2),QueryTriggerInteraction.Ignore);
                Check(!blockers.Any(c=>c.transform.IsChildOf(point)),"physical tunnel capsule clearance "+i);
            }
            var solid=point.GetComponent<MeshCollider>();
            Check(solid.Raycast(new Ray(point.TransformPoint(new Vector3(2.2f,1.5f,8)), -point.forward),out var wall,15),"stone beside entrance is solid");
            portals.Tick(19);Check(portals.AliveCount==0,"full initial interval");portals.Tick(1);
            Check(portals.AliveCount==3,"one regular birth per ready point");
            var actor=portals.GetComponentsInChildren<SnowmanEnemy>().OrderBy(e=>Vector3.Distance(e.transform.position,spawn.Centre)).First();
            Check(actor.GetComponent<TopHatAttack>()==null&&!actor.GetComponent<SnowmanPlayer>().enabled&&actor.GetComponent<SnowmanTarget>()!=null,"normal carrot actor, health and disabled player input");
            Check(actor.FactoryExiting&&!actor.GetComponent<CharacterController>().enabled&&actor.transform.position.y<spawn.Centre.y-2.9f,"real actor starts underground with AI held");
            var start=actor.transform.position;spawn.Tick(.7f);Check(actor.transform.position.y>start.y&&Quaternion.Angle(actor.transform.rotation,point.rotation)>60,"rise and spin");Render(point,"rise");
            game.EnemiesPaused=true;var held=actor.transform.position;var rotation=actor.transform.rotation;portals.Tick(10);Check(actor.transform.position==held&&actor.transform.rotation==rotation,"pause freezes birth and timers");game.EnemiesPaused=false;
            spawn.Tick(2.1f);Check(Vector3.Distance(actor.transform.position,spawn.Centre)<.01f&&actor.FactoryExiting&&actor.GetComponent<CharacterController>().enabled,"rise finishes in centre with live capsule");Render(point,"centre");
            Check(!portals.TrySpawnAt(0),"busy chamber cannot create duplicate");
            var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.position=Vector3.Lerp(spawn.Centre,spawn.Exit,.3f)+Vector3.up;obstacle.transform.localScale=Vector3.one;Physics.SyncTransforms();
            held=actor.transform.position;spawn.Tick(2);Check(actor.transform.position==held&&portals.AliveCount==3,"blocked tunnel holds same actor");UnityEngine.Object.DestroyImmediate(obstacle);Physics.SyncTransforms();
            spawn.Tick(2);Check(actor.FactoryExiting&&Vector3.Distance(actor.transform.position,spawn.Centre)>2,"walks down front tunnel");Render(point,"walkout");
            spawn.Tick(2);Check(!actor.FactoryExiting&&!spawn.Busy&&Vector3.Distance(actor.transform.position,spawn.Exit)<.01f,"same actor at exit with AI and collision restored");Render(point,"exit");
            // Physical entry for Santa through the opening, and physical wall blocking.
            game.Player.Teleport(spawn.Exit);var cc=game.Player.GetComponent<CharacterController>();
            for(int i=0;i<100;i++)cc.Move(-point.forward*.04f+Vector3.down*.01f);
            Check(Vector3.Dot(game.Player.transform.position-point.position,point.forward)<2,"Santa traverses actual tunnel");
            game.Player.Teleport(new Vector3(0,0,-90));
            actor.GetComponent<SnowmanTarget>().Damage(40);actor.GetComponent<SnowmanTarget>().Damage(40);actor.GetComponent<SnowmanTarget>().Damage(20);
            Check(portals.AliveCount==3,"damage scheduled on real delivery actor");
            portals.PopulationLimit=0;Check(!portals.TrySpawnAt(0),"zero cap blocks birth");
            portals.PopulationLimit=14;
            // Other two points still own deliveries; shrinking removes these safely.
            portals.PointCount=0;Check(portals.Points.Count==0,"zero points removes statues and in-flight deliveries safely");
            Check(Resources.Load<GameObject>("Enemies/TopHatSnowman").GetComponent<TopHatAttack>()!=null&&Resources.Load<GameObject>("Buildings/SnowmanFactory")!=null,"top hat factory assets preserved");
            Debug.Log("STONE_SCENE_OK "+SceneManager.GetActiveScene().name);SessionState.SetBool(Key+"Done",true);EditorApplication.ExitPlaymode();
        }
        catch(Exception ex){Debug.LogException(ex);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
    }
    static void Render(Transform point,string phase)
    {
        var cam=Camera.main;cam.GetComponent<NorthPoleRtsCamera>().enabled=false;cam.orthographic=true;cam.orthographicSize=7;
        cam.transform.position=point.TransformPoint(new Vector3(11,10,16));cam.transform.LookAt(point.position+Vector3.up*3.5f);RenderSettings.fog=false;ShaderUtil.allowAsyncCompilation=false;
        var rt=new RenderTexture(1000,1000,24);cam.targetTexture=rt;for(int k=0;k<8;k++)cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1000,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,1000),0,0);tex.Apply();Directory.CreateDirectory("Logs/StoneChecks");
        File.WriteAllBytes("Logs/StoneChecks/"+SceneManager.GetActiveScene().name+"-"+phase+".png",tex.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
}
