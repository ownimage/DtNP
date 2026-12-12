// Verification helper: copy into isolated Assets/Editor only.
using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
[InitializeOnLoad] public static class EvilDwarfBuildingChecks
{
    const string Key="DwarfBuildChecks";
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static EvilDwarfBuildingChecks(){EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Key,true);SessionState.SetInt(Key+"Scene",0);Next();}
    static void Next(){SessionState.SetBool(Key+"Done",false);SessionState.SetFloat(Key+"Start",(float)EditorApplication.timeSinceStartup);EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);Debug.Log("DWARF_BUILD_OK "+text);}
    static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
    static void Balance(DarkElfIndustry dwarf,string name,int amount)=>typeof(DarkElfIndustry).GetField("<"+name+">k__BackingField",Flags).SetValue(dwarf,amount);
    static Vector3 Site(EvilDwarfBuilding build,EvilDwarfBuilding.Choice choice)
    {
        for(int z=-100;z<=100;z+=8)for(int x=-100;x<=100;x+=8)
        {var p=SnowmanEnemyGame.Ground(new Vector3(x,0,z));if(build.CanPlace(choice,p,out _))return p;}
        throw new Exception("No suitable test site");
    }
    static void InputUpdate()=>typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});
    static void Touch(EvilDwarfBuilding build,Touchscreen device,Vector2 position)
    {
        InputSystem.QueueStateEvent(device,new TouchState{touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Began,position=position});InputUpdate();Debug.Log("TOUCH_CHECK phase="+device.primaryTouch.phase.ReadValue()+" held="+device.primaryTouch.press.isPressed+" down="+device.primaryTouch.press.wasPressedThisFrame+" up="+device.primaryTouch.press.wasReleasedThisFrame+" focus="+Application.isFocused+" position="+NorthPoleInput.PointerPosition);Call(build,"Update");
        InputSystem.QueueStateEvent(device,new TouchState{touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Ended,position=position});InputUpdate();Debug.Log("TOUCH_CHECK phase="+device.primaryTouch.phase.ReadValue()+" held="+device.primaryTouch.press.isPressed+" down="+device.primaryTouch.press.wasPressedThisFrame+" up="+device.primaryTouch.press.wasReleasedThisFrame+" focus="+Application.isFocused+" position="+NorthPoleInput.PointerPosition);Call(build,"Update");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"Start",0)>240)throw new Exception("Timeout");
            if(SessionState.GetBool(Key+"Done",false))
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                int n=SessionState.GetInt(Key+"Scene",0)+1;SessionState.SetInt(Key+"Scene",n);
                if(n<Scenes.Length)Next();else{SessionState.SetBool(Key,false);Debug.Log("DWARF_BUILD_ALL_OK");EditorApplication.Exit(0);}return;
            }
            if(!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            var home=UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>();Call(home,"Resume");
            typeof(NorthPoleHome).GetProperty("PlayingEvilDwarf").SetValue(null,true);
            var dwarf=DarkElfIndustry.Instance;dwarf.enabled=false;
            var game=SnowmanEnemyGame.Instance;game.Player.enabled=false;game.ShowSettings=false;game.MoveSpeed=0;game.FireRange=0;
            var build=dwarf.GetComponent<EvilDwarfBuilding>();build.enabled=false;
            var spawns=TopHatSnowmanSpawns.Instance;spawns.enabled=false;spawns.ConfigurePlayerMode();
            Check(spawns.PointCount==0&&spawns.Points.Count==0,"zero starting player spawn points");
            spawns.PointCount=3;Check(spawns.PointCount==0,"settings cannot add free spawn points");
            foreach(var item in new[]{EvilDwarfBuilding.Choice.StoneMine,EvilDwarfBuilding.Choice.CoalMine,EvilDwarfBuilding.Choice.SnowmanPress})
            {
                var bodyBounds=EvilDwarfBuilding.Footprint(item);var accessBounds=EvilDwarfBuilding.Access(item);
                Debug.Log("FOOTPRINT_SIZE "+item+" center="+bodyBounds.center+" size="+bodyBounds.size+" access="+accessBounds);
                Check(bodyBounds.size.x<(item==EvilDwarfBuilding.Choice.SnowmanPress?12:6)&&bodyBounds.size.z<(item==EvilDwarfBuilding.Choice.SnowmanPress?12:6),"model-sized footprint "+item);
                var clear=Site(build,item);
                var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Footprint test obstacle";blocker.transform.localScale=new Vector3(.3f,2,.3f);
                blocker.transform.position=clear+new Vector3(bodyBounds.min.x-.5f,1,bodyBounds.center.z);Physics.SyncTransforms();
                Check(build.CanPlace(item,clear,out var why),"nearby obstacle outside model no longer rejects "+item+" "+why);
                blocker.transform.position=clear+new Vector3(bodyBounds.max.x-.1f,1,bodyBounds.center.z);Physics.SyncTransforms();
                Check(!build.CanPlace(item,clear,out _),"real model overlap rejected "+item);
                blocker.transform.position=clear+new Vector3(accessBounds.center.x,1,accessBounds.center.z);Physics.SyncTransforms();
                Check(!build.CanPlace(item,clear,out _),"working or output corridor protected "+item);
                blocker.SetActive(false);UnityEngine.Object.Destroy(blocker);
            }
            var choice=EvilDwarfBuilding.Choice.SpawnPoint;
            var site=Site(build,choice);Balance(dwarf,"Wood",0);
            Check(!build.TryBuild(choice,site,out _)&&dwarf.Wood==0&&spawns.Points.Count==0,"unaffordable build makes no object and charges nothing");
            Balance(dwarf,"Wood",20);
            Check(build.TryBuild(choice,site,out _)&&dwarf.Wood==0&&spawns.Points.Count==1,"spawn point costs exactly two trees / 20 wood");
            typeof(EvilDwarfBuilding).GetField("selected",Flags).SetValue(build,(EvilDwarfBuilding.Choice?)choice);
            typeof(EvilDwarfBuilding).GetField("hasSite",Flags).SetValue(build,true);
            typeof(EvilDwarfBuilding).GetField("site",Flags).SetValue(build,site);Call(build,"DrawRing");
            var material=(Material)typeof(EvilDwarfBuilding).GetField("ringMaterial",Flags).GetValue(build);
            Check(material.color==Color.red,"blocked placement circle is red");
            var clearSite=Site(build,choice);typeof(EvilDwarfBuilding).GetField("site",Flags).SetValue(build,clearSite);Call(build,"DrawRing");
            Check(material.color==Color.green,"clear placement circle is green even before resources are earned");Call(build,"Close");
            Balance(dwarf,"Wood",500);
            Check(!build.TryBuild(choice,site,out _)&&dwarf.Wood==500,"occupied footprint refuses without charge");
            Check(!build.CanPlace(choice,new Vector3(219,0,219),out _),"outside map rejected");
            // A tap must open the menu, choose an item, and require another tap.
            site=Site(build,choice);
            var camera=Camera.main;camera.transform.position=site+Vector3.up*60;camera.transform.rotation=Quaternion.Euler(90,0,0);camera.orthographicSize=30;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var touchscreen=InputSystem.AddDevice<Touchscreen>();
            var screen=(Vector2)camera.WorldToScreenPoint(site);
            Touch(build,touchscreen,screen);
            Check((bool)typeof(EvilDwarfBuilding).GetField("menu",Flags).GetValue(build),"touch ground opens menu");
            var rect=(Rect)typeof(EvilDwarfBuilding).GetMethod("Option",Flags).Invoke(build,new object[]{0});
            Touch(build,touchscreen,new Vector2(rect.center.x*NorthPoleGui.Scale,Screen.height-rect.center.y*NorthPoleGui.Scale));
            Check(typeof(EvilDwarfBuilding).GetField("selected",Flags).GetValue(build)!=null&&spawns.Points.Count==1,"touch selects without premature construction");
            Touch(build,touchscreen,screen);
            Check(spawns.Points.Count==2&&dwarf.Wood==480,"second touch confirms and charges once");
            InputSystem.RemoveDevice(touchscreen);
            foreach(var item in new[]{EvilDwarfBuilding.Choice.StoneMine,EvilDwarfBuilding.Choice.CoalMine,EvilDwarfBuilding.Choice.SnowmanPress})
            {
                site=Site(build,item);Balance(dwarf,"Wood",500);Balance(dwarf,"Stone",100);Balance(dwarf,"Coal",100);
                Check(build.TryBuild(item,site,out _),"build "+item);
                EvilDwarfBuilding.Cost(item,out int w,out int s,out int c);
                Check(dwarf.Wood==500-w&&dwarf.Stone==100-s&&dwarf.Coal==100-c,"exact resource deduction "+item);
                Check(EvilDwarfBuilding.ReservesGround(site,1),"unfinished footprint reserved "+item);
            }
            game.EnemiesPaused=true;Call(build,"TickBuildings",20f);
            foreach(var structure in UnityEngine.Object.FindObjectsByType<DarkElfStructure>())Check(!structure.Complete,"enemy pause freezes construction");
            game.EnemiesPaused=false;Call(build,"TickBuildings",7f);
            foreach(var structure in UnityEngine.Object.FindObjectsByType<DarkElfStructure>())Check(!structure.Complete,"seven seconds is unfinished");
            Call(build,"TickBuildings",1f);
            foreach(var structure in UnityEngine.Object.FindObjectsByType<DarkElfStructure>())Check(structure.Complete==(structure.Type!=DarkElfStructure.Kind.SnowmanPress),"eight-second mines / twelve-second press");
            Call(build,"TickBuildings",4f);
            DarkElfStructure press=null;
            foreach(var structure in UnityEngine.Object.FindObjectsByType<DarkElfStructure>())
            {Check(structure.Complete,"construction finishes "+structure.Type);if(structure.Type==DarkElfStructure.Kind.SnowmanPress)press=structure;}
            var keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.R));InputUpdate();
            foreach(var structure in UnityEngine.Object.FindObjectsByType<DarkElfStructure>())
            {
                if(structure.Type==DarkElfStructure.Kind.SnowmanPress)continue;
                var body=dwarf.GetComponent<CharacterController>();body.enabled=false;
                dwarf.transform.position=SnowmanEnemyGame.Ground(structure.MiningPoint)+Vector3.up*.12f;body.enabled=true;
                body.Move(Vector3.down*.3f);Physics.SyncTransforms();
                int before=structure.Type==DarkElfStructure.Kind.CoalMine?dwarf.Coal:dwarf.Stone;
                build.StopMining();Debug.Log("MINE_CHECK "+structure.Type+" grounded="+body.isGrounded+" position="+dwarf.transform.position+" work="+structure.MiningTarget);Check(build.Mine(2,out _),"reachable mine work "+structure.Type);
                build.StopMining();Check(build.Mine(3,out _),"mining restarts after movement");
                int unchanged=structure.Type==DarkElfStructure.Kind.CoalMine?dwarf.Coal:dwarf.Stone;Check(before==unchanged,"interrupted mining grants nothing");
                Check(build.Mine(2,out _),"five seconds continuous mine work");
                int after=structure.Type==DarkElfStructure.Kind.CoalMine?dwarf.Coal:dwarf.Stone;
                Check(after==before+(structure.Type==DarkElfStructure.Kind.CoalMine?5:10),"correct mineral yield "+structure.Type);
            }
            InputSystem.RemoveDevice(keyboard);
            Check(press!=null,"native press exists");
            Balance(dwarf,"Coal",0);Call(build,"TickBuildings",60f);Check(game.AliveCount==0,"press without coal produces nothing");
            Balance(dwarf,"Coal",10);game.Player.Teleport(SnowmanEnemyGame.Ground(new Vector3(150,0,150)));
            Call(build,"TickBuildings",60f);Check(game.AliveCount==1&&dwarf.Coal==8,"press produces one real coal-paid actor");
            var machine=press.GetComponentInChildren<SnowmanFactoryMachine>();Check(machine.Busy,"real factory delivery started");
            Call(build,"TickBuildings",60f);Check(game.AliveCount==1&&dwarf.Coal==8,"busy delivery cannot double charge");
            SessionState.SetBool(Key+"Done",true);EditorApplication.ExitPlaymode();
        }
        catch(Exception error){Debug.LogException(error);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
    }
}

