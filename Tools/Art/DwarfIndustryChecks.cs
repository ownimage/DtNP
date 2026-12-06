// Verification only: copy with DwarfWorkEvidence into a local scratch Assets/Editor.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class DwarfIndustryChecks
{
    static bool started;
    static double since;
    static float simulation;
    static int phase;
    static Vector3 pausedAt;
    static int madeAt;
    static DwarfIndustryChecks(){if(SessionState.GetBool("DwarfIndustryChecks.Pending",false)){since=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}}
    public static void Run(){Start("Assets/Scenes/SantaExploration.unity");}
    public static void RunBase(){Start("Assets/Scenes/NorthPoleBaseBuilding.unity");}
    static void Start(string scene)
    {
        EditorSceneManager.OpenScene(scene);
        SessionState.SetBool("DwarfIndustryChecks.Pending",true);since=EditorApplication.timeSinceStartup;
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
    }
    static void Require(bool value,string why){if(!value)throw new Exception(why);}
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup-since>240)throw new Exception("Timed out");
            if(!EditorApplication.isPlaying||Time.timeSinceLevelLoad<.3f)return;
            var elf=DarkElfIndustry.Instance;var game=SnowmanEnemyGame.Instance;
            Require(elf!=null&&game!=null,"Startup missing");
            if(!started)
            {
                Require(UnityEngine.Object.FindObjectsByType<SantaPlayer>().Length==1,"Santa startup count");
                Require(UnityEngine.Object.FindObjectsByType<DarkElfIndustry>().Length==1,"Dark Elf startup count");
                Require(UnityEngine.Object.FindObjectsByType<SnowmanTarget>().Length==0&&game.AliveCount==0,"Initial snowmen present");
                Require(UnityEngine.Object.FindObjectsByType<ElfBuilder>().Length==0,"Initial builders present");
                Require(game.SpawnPoints.Length==0&&!game.TryProduce()&&!game.TrySpawn(0),"Free spawn path available");
                Require(elf.Wood==0&&elf.Stone==0&&elf.Coal==0&&elf.StoneMine==null,"Starting resources/structures");
                TopHatSnowmanSpawns.Instance.PointCount=0;
                game.Player.enabled=false;game.Player.GetComponent<CharacterController>().enabled=false;
                game.Player.transform.position=SnowmanEnemyGame.Ground(new Vector3(-80,0,-80));game.Player.GetComponent<CharacterController>().enabled=true;
                var camera=Camera.main.GetComponent<NorthPoleRtsCamera>(); Require(camera.FollowEvilDwarf()&&camera.FollowingEvilDwarf,"Replacement camera target missing"); elf.enabled=false;started=true;
            }
            if(phase==0)
            {
                for(int i=0;i<60;i++)
                {
                    elf.Tick(.05f);Physics.SyncTransforms();DwarfWorkEvidence.Sample(elf);simulation+=.05f;
                    if(elf.CurrentTask==DarkElfIndustry.Task.FuelPress)break;
                }
                if(simulation>450)throw new Exception($"Chain stalled at {elf.CurrentTask}, position {elf.transform.position}, wood {elf.Wood}, stone {elf.Stone}, coal {elf.Coal}, trees {elf.TreesCut}, progress {elf.Progress}\n"+string.Join("\n",elf.History));
                if(elf.CurrentTask!=DarkElfIndustry.Task.FuelPress)return;
                Require(elf.TreesCut==7&&elf.Wood==0&&elf.Stone==0&&elf.Coal==0,"Resource costs not exact");
                Require(elf.StoneMine.Complete&&elf.CoalMine.Complete&&elf.Press.Complete,"Structure prerequisites");
                Require(game.SpawnPoints.Length==1&&game.AliveCount==0,"Snowman appeared without operating fuel");
                Require(game.Player.GetComponent<SantaResources>().Wood==0,"Dark Elf stole Santa's currency");
                Require(elf.History.IndexOf("Stone mine complete")<elf.History.IndexOf("Spent 40 wood on coal mine"),"Mine order");
                Require(elf.History.Count(h=>h=="Mined 10 stone")==4&&elf.History.Count(h=>h=="Mined 5 coal")==4,"Mining yields");
                phase=1;simulation=0;Time.captureDeltaTime=.05f;
            }
            if(phase==1)
            {
                elf.Tick(.05f);Physics.SyncTransforms();simulation+=.05f;
                if(simulation>100)throw new Exception("Press failed to manufacture three snowmen");
                if(elf.SnowmenMade<3)return;
                Require(game.AliveCount==elf.SnowmenMade,"Production counter");
                Require(!game.TrySpawn(10),"Free replacement bypass");
                int totalBefore=elf.SnowmenMade;
                game.PopulationLimit=1;elf.Tick(20);Require(game.AliveCount==1&&elf.SnowmenMade==totalBefore,"Population cap ignored");
                game.PopulationLimit=0;elf.Tick(20);Require(game.AliveCount==0&&elf.SnowmenMade==totalBefore,"Zero cap ignored");
                game.PopulationLimit=14;Require(game.AliveCount==0,"Increasing cap grants free snowmen");
                var obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);obstruction.name="Test blocked output";obstruction.transform.position=elf.Press.Output.position+Vector3.up*2;obstruction.transform.localScale=new Vector3(60,5,60);Physics.SyncTransforms();
                Require(!game.TryProduce(),"Snowman spawned in blocked output");
                int fuelBefore=elf.Coal;elf.Tick(.01f);Require(elf.Coal==fuelBefore&&elf.SnowmenMade==totalBefore,"Blocked production burned coal");
                UnityEngine.Object.DestroyImmediate(obstruction);Physics.SyncTransforms();
                game.EnemiesPaused=true;pausedAt=elf.transform.position;madeAt=elf.SnowmenMade;
                float progress=elf.Progress;int coal=elf.Coal;
                elf.Tick(5);Require(Vector3.ProjectOnPlane(elf.transform.position-pausedAt,Vector3.up).magnitude<.01f&&elf.SnowmenMade==madeAt&&elf.Coal==coal&&elf.Progress==progress,"Pause leaks work or coal");
                game.EnemiesPaused=false;
                var controller=game.Player.GetComponent<CharacterController>();controller.enabled=false;game.Player.transform.position=elf.transform.position+Vector3.left*3;controller.enabled=true;Physics.SyncTransforms();
                for(int i=0;i<15;i++){elf.Tick(.05f);Physics.SyncTransforms();}
                Require(elf.Evading&&elf.MovementSpeed>6,"Dark Elf cannot outpace Santa");
                Require(elf.GetComponent<SnowmanTarget>()==null&&elf.GetComponent<SantaHealth>()==null,"Dark Elf damage target");
                var blast=GameObject.CreatePrimitive(PrimitiveType.Sphere);var rocket=blast.AddComponent<SnowRocket>();rocket.Launch(Vector3.forward,game.Player.transform);rocket.SendMessage("Explode",elf.transform.position);
                Require(elf!=null&&elf.gameObject.activeInHierarchy,"Bazooka killed Dark Elf");
                // Stop the simulation at a safe inspection state and inspect real clip deformation.
                game.EnemiesPaused=true;game.SettingsTab=2;
                CheckAnimations();RenderCamp(elf);
                Finish("PASS: Santa + Dark Elf only at startup; no initial snowmen; independent portals disabled for chain isolation; actual seven-tree harvest; independent zero-start wallet; 30/40 wood mine costs; physically traveled, constructed and mined in order; four 10-stone batches and four 5-coal batches; 40 stone +20 coal press cost; coal-powered manufacture of three live snowmen; population/pause gates; >6m/s evasion and bazooka protection; generic running/building clips deform the imported skin; camp/animation previews rendered.\n"+string.Join("\n",elf.History),0);
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(e.ToString(),1);}
    }
    static void CheckAnimations()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(DarkElfIndustryAssets.Prefab);
        var model=UnityEngine.Object.Instantiate(prefab,new Vector3(-150,50,-150),Quaternion.identity);model.GetComponent<DarkElfIndustry>().enabled=false;
        var animator=model.GetComponent<Animator>();animator.enabled=false;
        var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();
        foreach(string name in new[]{"DarkElfRun","DarkElfBuildMine"})
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Characters/EvilDwarf/DarkElfAnimations/"+name+".anim");Require(clip!=null&&clip.isLooping,"Loop clip missing");
            clip.SampleAnimation(model,0);skin.BakeMesh(mesh);var first=mesh.vertices;
            clip.SampleAnimation(model,clip.length*.25f);skin.BakeMesh(mesh);var second=mesh.vertices;
            Require(first.Where((p,i)=>Vector3.Distance(p,second[i])>.02f).Count()>500,"Clip does not deform skin: "+name);
            mesh.RecalculateBounds();Require(mesh.bounds.size.y>.7f&&mesh.bounds.size.y<2.5f,"Animation mesh collapsed");
            var snapshot=new GameObject("Baked animation inspection pose");snapshot.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);snapshot.transform.localScale=skin.transform.lossyScale;
            var poseMesh=UnityEngine.Object.Instantiate(mesh);snapshot.AddComponent<MeshFilter>().sharedMesh=poseMesh;snapshot.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;skin.enabled=false;
            Render(model.transform.position+Vector3.up*.9f,new Vector3(0,.2f,4),1.25f,name+".png");
            skin.enabled=true;UnityEngine.Object.DestroyImmediate(snapshot);UnityEngine.Object.DestroyImmediate(poseMesh);
        }
        animator.enabled=true;animator.Rebind();animator.Update(0);
        animator.SetFloat("Speed",12);animator.Update(.2f);animator.Update(.2f);Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Running"),"Live run state transition");
        animator.SetBool("Working",true);animator.Update(.2f);animator.Update(.2f);Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Building and mining"),"Live build state transition");
        UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(model);
    }
    static void RenderCamp(DarkElfIndustry elf)
    {
        Render(DarkElfIndustry.PressSite+Vector3.up*2.1f,new Vector3(13,12,-18),7,"dark-elf-press.png");
        Render(DarkElfIndustry.StoneSite+Vector3.up*1.5f,new Vector3(9,7,-12),5,"dark-elf-mine.png");
    }
    static void Render(Vector3 focus,Vector3 offset,float zoom,string path)
    {
        var camera=new GameObject("Check camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=zoom;camera.transform.position=focus+offset;camera.transform.LookAt(focus);
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.17f,.22f);var target=new RenderTexture(960,800,24);camera.targetTexture=target;ShaderUtil.allowAsyncCompilation=false;
        for(int i=0;i<8;i++)camera.Render();RenderTexture.active=target;
        var image=new Texture2D(960,800,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,960,800),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
        RenderTexture.active=null;camera.targetTexture=null;target.Release();UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(camera.gameObject);
    }
    static void Finish(string report,int code){File.WriteAllText("dwarf-industry-checks.txt",report);Debug.Log(report);SessionState.SetBool("DwarfIndustryChecks.Pending",false);EditorApplication.update-=Tick;EditorApplication.Exit(code);}
}

