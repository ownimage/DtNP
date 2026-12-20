// Copy into an isolated project's Assets/Editor and run FreeBaseChecks.Run.
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class FreeBaseChecks
{
    const string Active="FreeBaseChecks.Active",Index="FreeBaseChecks.Scene";
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static int phase, peakCrew;
    static double started;
    static FortBaseSite full,open;
    static Vector3 first,second;
    static FreeBaseChecks(){EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Active,true);SessionState.SetInt(Index,0);Next();}
    static void Next(){phase=0;started=EditorApplication.timeSinceStartup;EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Index,0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);Debug.Log("FREE_BASE_OK: "+message);}
    static bool Clear(BaseBuildingGame game,Vector3 p)=>game.CanPlaceBase(p,out _,out _);
    static Vector3 Find(BaseBuildingGame game)
    {
        for(int z=-190;z<190;z+=5)for(int x=-190;x<190;x+=5)
        {var p=new Vector3(x,0,z);if(Clear(game,p))return SnowmanEnemyGame.Ground(p);}
        throw new Exception("No clear base footprint found");
    }
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Field(object target,string name)=>target.GetType().GetField(name,Fields).GetValue(target);
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,Fields).Invoke(target,args);
    static void CheckLots(FortBaseSite site)
    {
        int houses = 0, workshops = 0;
        foreach (var mesh in site.GetComponentsInChildren<MeshCollider>(true))
        {
            if (mesh.name != "Supplied collision 0") continue;
            Check(mesh.enabled && mesh.gameObject.activeInHierarchy, "completed building is solid");
            var offset = mesh.transform.position - site.transform.position;
            Check(offset.z > 0 && Mathf.Abs(new Vector2(offset.x,offset.z).magnitude - 8.7f) < .05f, "building on northern diagonal");
            if (offset.x > 0) workshops++;
            else houses++;
        }
        Check(houses == 1 && workshops == 1, "one house and one workshop per fort");
    }
    static void Render(Camera camera,string label)
    {
        ShaderUtil.allowAsyncCompilation=false;var previous=camera.targetTexture;var rt=new RenderTexture(1400,1000,24);camera.targetTexture=rt;
        for(int i=0;i<8;i++)camera.Render();RenderTexture.active=rt;var png=new Texture2D(1400,1000,TextureFormat.RGB24,false);
        png.ReadPixels(new Rect(0,0,1400,1000),0,0);png.Apply();System.IO.File.WriteAllBytes(label+"-"+SessionState.GetInt(Index,0)+".png",png.EncodeToPNG());
        RenderTexture.active=null;camera.targetTexture=previous;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(png);
    }
    static void CheckVolley()
    {
        var kit = Resources.Load<NorthPoleBaseKit>("NorthPoleBaseKit");
        var point = Vector3.up * 100;
        var dummy = new GameObject("Isolated volley target");
        dummy.transform.position = point + Vector3.forward * 12;
        dummy.AddComponent<SnowmanTarget>();
        var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.transform.SetParent(dummy.transform, false);
        body.transform.localPosition = Vector3.up * 1.1f;
        for (int level = 1; level <= 4; level++)
        {
            var gun = Object.Instantiate(kit.cannon, point, Quaternion.identity).GetComponent<FortCannon>();
            gun.Activate();
            while (gun.Level < level)
            {
                int before = gun.Level;
                var part = (GameObject)Call(gun, "BeginUpgrade");
                var reveal = part.AddComponent<ConstructionReveal>();
                reveal.Begin();
                reveal.Reveal(.5f);
                Check(gun.Level == before && Call(gun, "BeginUpgrade") == null, "pending barrel cannot shoot or duplicate");
                reveal.Reveal(1);
                Call(gun, "FinishUpgrade");
                Check(gun.Level == before + 1, "one barrel per job");
            }
            Physics.SyncTransforms();
            Call(gun, "Update");
            Check(gun.ShotsFired == level, "one volley at L" + level);
            var origins = new System.Collections.Generic.HashSet<Vector3>();
            foreach (var shot in Object.FindObjectsByType<SnowRocket>())
            {
                if (Vector3.Distance(point, shot.transform.position) > 4) continue;
                origins.Add(shot.transform.position);
                Object.DestroyImmediate(shot.gameObject);
            }
            Check(origins.Count == level, "distinct live projectile origins at L" + level);
            for (int i = 0; i < level; i++)
                Check(origins.Contains((Vector3)Call(gun, "Origin", i)), "shot leaves its own barrel");
            Call(gun, "AnimateVolley", .15f);
            Check(gun.barrel.localPosition.z < 0, "barrels recoil");
            Call(gun, "AnimateVolley", .4f);
            Check(gun.barrel.localPosition.sqrMagnitude < .00001f, "volley animation settles");
            Call(gun, "Update");
            Check(gun.ShotsFired == level, "cooldown holds after volley");
            if (level == 4) Check(Call(gun, "BeginUpgrade") == null, "no fifth barrel");
            Object.DestroyImmediate(gun.gameObject);
        }
        Object.DestroyImmediate(dummy);
    }

    static void CheckBaseShowreel(BaseBuildingGame game)
    {
        var gallery=new NorthPoleShowreels(game.Player);gallery.Update();object tile=null;
        foreach(var entry in (Array)Field(gallery,"tiles"))if((string)Field(entry,"Name")=="Igloo Base")tile=entry;
        var viewer=Field(tile,"Viewer");Check(viewer!=null,"base showreel available without a live site");
        var reel=Field(viewer,"fort");var site=(FortBaseSite)Field(reel,"site");
        var igloos=(System.Collections.Generic.List<GameObject>)Field(reel,"igloos");
        Check(igloos.Count==4,"showreel portrait has four igloos");
        foreach(var igloo in igloos)
        {
            Check(Mathf.Abs(igloo.transform.localScale.y-1.18f)<.001f,"showreel uses resized igloo");
            var cannon=igloo.GetComponentInChildren<FortCannon>();
            Check(cannon!=null&&cannon.Level==4&&Mathf.Abs(cannon.transform.position.y-igloo.transform.TransformPoint(Vector3.up*3.02f).y)<.001f&&Mathf.Abs(cannon.transform.lossyScale.y-1)<.001f,"showreel cannon matches raised roof without stretching");
        }
        CheckLots(site);
        Render((Camera)Field(viewer,"camera"),"base-showreel");
        Call(reel,"Restart");for(int i=0;i<650;i++)Call(reel,"Advance",.1f);
        igloos=(System.Collections.Generic.List<GameObject>)Field(reel,"igloos");
        Check(igloos.Count==4&&Mathf.Abs(igloos[3].transform.localScale.y-1.18f)<.001f,"showreel construction sequence also uses resized igloos");
        foreach (var igloo in igloos)
            Check(igloo.GetComponentInChildren<FortCannon>().Level == 4, "reel finishes with four barrels per roof");
        CheckLots((FortBaseSite)Field(reel,"site"));
        // Stress the crowd without cannon deaths removing congestion.
        ((System.Collections.IList)Field(reel,"cannons")).Clear();
        for(int frame=0;frame<1200;frame++)
        {
            Call(reel,"Advance",.1f);
            var crowd=(System.Collections.IList)Field(reel,"attackers");
            for(int a=0;a<crowd.Count;a++)for(int b=a+1;b<crowd.Count;b++)
            {
                var left=(Transform)Field(crowd[a],"Body");var right=(Transform)Field(crowd[b],"Body");
                float spacing=(float)Field(crowd[a],"Radius")+(float)Field(crowd[b],"Radius")+.16f;
                if(Vector3.ProjectOnPlane(left.position-right.position,Vector3.up).magnitude<spacing-.002f)
                    throw new Exception("Showreel snowmen overlap at frame "+frame);
            }
        }
        var actors=(System.Collections.IList)Field(reel,"attackers");
        Check(actors.Count>=6&&actors.Count<=10,"showreel crowd fills without overlapping capsules over 120 seconds");
        foreach(var actor in actors)Check((bool)Call(reel,"CanOccupy",actor,((Transform)Field(actor,"Body")).position),"showreel actor clear of fort solids and neighbours");
        CheckLots(site);
        Render((Camera)Field(viewer,"camera"),"base-showreel-crowd");
        gallery.Dispose();Check(game.Sites.Length==0&&NorthPoleHome.IsPaused,"showreel leaves live base list and home pause unchanged");
        Debug.Log("BASE_SHOWREEL_RESIZE_OK");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup-started>240)throw new Exception("Free base timeout, phase "+phase+" full: "+full?.JobName+" open: "+open?.JobName);
            if(phase==3&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                int next=SessionState.GetInt(Index,0)+1;SessionState.SetInt(Index,next);
                if(next<Scenes.Length)Next();else{SessionState.SetBool(Active,false);Debug.Log("FREE_BASE_ALL_OK");EditorApplication.Exit(0);}return;
            }
            if(!EditorApplication.isPlaying||Time.unscaledTime<2||phase==3)return;
            var game=BaseBuildingGame.Instance;
            if(phase==0)
            {
                Check(game.Sites.Length==0,"no predefined bases");
                Check(game.HelperCount == 1 && game.Inventory.Wood == 0, "one initial helper, empty wood store");
                var starter = game.GetComponentInChildren<ElfBuilder>();
                Check(starter.Role == HelperRole.WoodGatherer && game.BuilderCount == 0, "starter collects wood");
                Physics.SyncTransforms();
                Call(game, "SelectAtRay", new Ray(starter.transform.position + Vector3.up * 5, Vector3.down));
                Check(game.SelectedHelper == starter && game.ConsumingGroundClick, "helper click selects without firing");
                starter.SetRole(HelperRole.WoodGatherer);
                Check(game.BuilderCount == 0, "switch to gathering");
                starter.SetRole(HelperRole.Builder);
                CheckBaseShowreel(game);
                Check(game.HelperCount == 1 && game.Inventory.Wood == 0, "preview isolated from live economy");
                var home=Object.FindAnyObjectByType<NorthPoleHome>();typeof(NorthPoleHome).GetMethod("Resume",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(home,null);
                CheckVolley();
                Check(!Clear(game,new Vector3(219,0,0)),"edge rejected");
                Check(!Clear(game,DarkElfIndustry.PressSite)&&!Clear(game,DarkElfIndustry.StoneSite)&&!Clear(game,DarkElfIndustry.CoalSite),"future industry and exit reserved");
                int plots = 0;
                foreach (var plot in NorthPoleLandscape.FortClearings)
                    if (Clear(game,new Vector3(plot.x,0,plot.y))) plots++;
                Check(plots >= 3, "at least three usable prepared plots");
                first=Find(game);
                Check(game.CreateBase(first,-1,0,false)==null,"negative igloo plan rejected");
                Check(FortBaseSite.ValidPlan(0,0,null) && !FortBaseSite.ValidPlan(0,1,null), "zero igloo plan permits no roof cannons");
                // Reserve a temporarily felled tree's mature footprint.
                var treeRoot=new GameObject("Verification regrowing tree");treeRoot.transform.position=first;
                treeRoot.AddComponent<BoxCollider>().size=new Vector3(2,6,2);
                var testTree=treeRoot.AddComponent<HarvestableTree>();testTree.Fell(first+Vector3.right);
                Check(!Clear(game,first),"felled tree still reserves mature footprint");Object.DestroyImmediate(treeRoot);Physics.SyncTransforms();
                Check(Clear(game,first),"removing test obstruction restores valid ground");
                var camera=Camera.main;var rts=camera.GetComponent<NorthPoleRtsCamera>();rts.enabled=false;
                camera.transform.position=first+new Vector3(0,40,-25);camera.transform.LookAt(first);
                var cursor=camera.WorldToScreenPoint(first);
                var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));InputSystem.Update();
                typeof(BaseBuildingGame).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
                Debug.Log("INPUT_DIAGNOSTIC focus="+Application.isFocused+" pressed="+NorthPoleInput.MousePressed(0)+" cursor="+cursor+" screen="+Screen.width+"x"+Screen.height+" overUI="+SnowmanEnemyGame.PointerOverPanel());
                if(!Application.isFocused)typeof(BaseBuildingGame).GetMethod("SelectAtRay",Fields).Invoke(game,new object[]{camera.ScreenPointToRay(cursor)});
                Check(game.ConsumingGroundClick,"ground selection ray consumed before bazooka");
                Check((Vector3?)typeof(BaseBuildingGame).GetField("candidate",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game)!=null,"ground selection ray opens candidate planner");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});InputSystem.Update();rts.enabled=true;
                var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.transform.position=first+Vector3.up;Physics.SyncTransforms();
                Check(!Clear(game,first),"solid obstruction rejected");Object.DestroyImmediate(cube);Physics.SyncTransforms();
                Check(game.CreateBase(first,4,4,true)==null && game.Sites.Length==0, "cannot order unpaid house");
                game.Inventory.AddWood(20);
                full=game.CreateBase(first,4,4,true);Check(full!=null,"clear distant ground accepts four-igloo four-cannon wall plan");
                Check(game.Inventory.Wood==0 && game.HelperCount==1, "exact house payment, no free worker");
                Check(full.SetPlan(4,4,true,house:true) && game.Inventory.Wood==0, "repeat plan costs nothing");
                game.Inventory.AddWood(10);
                Check(game.CreateBase(first+Vector3.right*10,1,0,false)==null,"overlapping base rejected");
                Check(game.CreateBase(first,1,2,false)==null,"too many cannons rejected");
                second=Find(game);open=game.CreateBase(second,3,1,false,house:false,workshop:false);Check(open!=null,"second independent unwalled plan accepted");
                Check(!open.SetPlan(4,2,true,house:true) && !open.PlannedHouse && open.PlannedIgloos==3 && game.Inventory.Wood==10, "unaffordable extension atomic");
                Check(game.HelperCount==1, "second base does not mint a worker");
                Check(Vector3.Distance(game.Player.transform.position,first)>10,"remote automatic plan");
                Time.timeScale=20;phase=1;return;
            }
            if(phase==1)
            {
                if(full.Busy||open.Busy||full.IglooCount<4||full.CannonCount<4||!full.HasHouse||!full.HasWorkshop||!full.HasWalls||open.IglooCount<3||open.CannonCount<1)return;
                if (game.HelperCount < 2 || game.Inventory.Wood < 20) return;
                Check(!open.PlannedHouse && !open.PlannedWorkshop && !open.HasHouse && !open.HasWorkshop,"both lots optional");
                Check(!open.HasWalls,"three igloos built without walls prerequisite");
                full.Heating = false;
                Check(game.BuilderCount == 1 && full.OutputRole == HelperRole.WoodGatherer, "starting builder retained and house defaults to gatherers");
                Call(game, "CycleHelper", HelperRole.WoodGatherer);
                var gatherer = game.SelectedHelper;
                Check(gatherer != null && gatherer.Role == HelperRole.WoodGatherer, "select a distant gatherer");
                gatherer.SetRole(HelperRole.Builder);
                Check(game.BuilderCount == 2 && gatherer.Tree == null, "switch to builder releases tree");
                Physics.SyncTransforms();
                Call(game, "SelectAtRay", new Ray(full.House.position + Vector3.up * 10, Vector3.down));
                Check(game.Selected == full && game.SelectedHelper == null && (bool)Field(game,"managingHouse"), "house click opens production settings");
                full.OutputRole = HelperRole.Builder;
                Check(open.OutputRole == HelperRole.WoodGatherer, "per-house choice");
                Check(full.GetComponentsInChildren<FortCannon>().Length==4,"no duplicate cannons");
                Check(game.TryRespawnPoint(out var respawn)&&game.Player.TryGroundPosition(respawn,out _),"dynamic bases supply clear respawn courtyard");
                Check(full.CannonLevel(3)==1,"ordinary plan defaults to L1");
                Check(!full.SetPlan(4,4,true,new[]{4,3,2,5})&&!full.SetPlan(4,4,true,new[]{0,2,3,4})&&full.PlannedLevel(0)==1,"invalid level plans rejected atomically");
                int[] levels={1,2,3,4};
                Check(full.SetPlan(4,4,true,levels),"independent planned levels");
                levels[3]=1;
                Check(full.SetPlan(4,4,true,levels)&&full.PlannedLevel(3)==4,"no plan aliasing or downgrades");
                int balance = game.Inventory.Wood;
                Check(open.SetPlan(4,2,true,house:true,workshop:true),"existing base accepts extension and late walls");
                Check(game.Inventory.Wood==balance-20,"extension paid once");
                Check(!open.SetPlan(5,2,true)&&!open.SetPlan(4,5,true),"invalid extension rejected");
                phase=2;return;
            }
            if(phase==2)
            {
                if(full.Busy||full.CannonLevel(3)<4||open.Busy||open.IglooCount<4||open.CannonCount<2||!open.HasHouse||!open.HasWorkshop||!open.HasWalls)return;
                for(int i=0;i<4;i++)Check(full.CannonLevel(i)==i+1,"requested cannon level on roof "+i);
                Check(full.CannonCount==4&&!full.UpgradeCannon(3)&&full.GetComponentsInChildren<FortCannon>().Length==4,"L4 cap with no extra turret");
                CheckLots(full); CheckLots(open);
                Check(open.CannonCount==2&&open.IglooCount==4,"extension completes exactly requested plan");
                // Put extra builders near the finished fort and extend just its roofs.
                for (int i = 0; i < 4; i++)
                    Check((bool)Call(game, "SpawnHelper", full.transform.position, HelperRole.Builder), "add test builder");
                Check(full.SetPlan(4, 4, true, new[]{4,4,4,4}), "multi-builder roof extension");
                peakCrew = 0;
                phase = 4;
                return;
            }
            if (phase == 4)
            {
                peakCrew = Mathf.Max(peakCrew, full.WorkingCount);
                if (full.Busy || full.NeedsBuilders || full.CrewCount != 0) return;
                Check(peakCrew >= 4, "at least four builders hammered the same extension");
                Check(full.GetComponentsInChildren<FortCannon>().Length == 4, "crew never duplicates roofs");
                for (int i = 0; i < 4; i++) Check(full.CannonLevel(i) == 4, "crew completes each roof once");
                Physics.SyncTransforms();
                var player=game.Player;
                var renderCamera=new GameObject("Verification camera").AddComponent<Camera>();
                renderCamera.transform.position=open.transform.position+new Vector3(15,21,-22);
                renderCamera.transform.LookAt(open.transform.position+Vector3.up);
                renderCamera.orthographic=true;renderCamera.orthographicSize=19;
                Render(renderCamera,"base-complete");Object.Destroy(renderCamera.gameObject);
                // Traverse the same gate and arched entrances with the actual player capsule.
                var body=player.GetComponent<CharacterController>();
                for(int slot=0;slot<4;slot++)
                {
                    var radial=Quaternion.Euler(0,slot*90,0)*Vector3.forward;
                    player.Teleport(open.transform.position+radial*(FortBaseSite.Radius-3.9f)+Vector3.up*.1f);
                    for(int step=0;step<180;step++)body.Move(radial*.02f+Vector3.down*.02f);
                    Debug.Log("TRAVERSE slot="+slot+" base="+open.transform.position+" player="+player.transform.position+" cc="+body.height+"/"+body.radius+" scale="+player.transform.lossyScale);
                    Check(Vector3.Dot(player.transform.position-open.transform.position,radial)>FortBaseSite.Radius-.8f,"igloo entrance traversable "+slot);
                }
                var gate=Quaternion.Euler(0,135,0)*Vector3.forward;
                player.Teleport(open.transform.position+gate*(FortBaseSite.Radius-1.6f)+Vector3.up*.1f);
                for(int step=0;step<180;step++)body.Move(gate*.02f+Vector3.down*.02f);
                Check(Vector3.Dot(player.transform.position-open.transform.position,gate)>FortBaseSite.Radius+1.4f,"permanent fort gate traversable");
                player.Teleport(open.transform.position+Quaternion.Euler(0,225,0)*Vector3.forward*(FortBaseSite.Radius-1.6f)+Vector3.up*.1f);
                var wallDirection=Quaternion.Euler(0,225,0)*Vector3.forward;
                for(int step=0;step<180;step++)body.Move(wallDirection*.02f+Vector3.down*.02f);
                Check(Vector3.Dot(player.transform.position-open.transform.position,wallDirection)<FortBaseSite.Radius,"finished wall blocks player");
                Time.timeScale=1;
                Debug.Log("FREE_BASE_SCENE_OK: "+Scenes[SessionState.GetInt(Index,0)]);
                phase=3;EditorApplication.ExitPlaymode();
            }
        }
        catch(Exception e){Debug.LogException(e);SessionState.SetBool(Active,false);EditorApplication.Exit(1);}
    }
}
