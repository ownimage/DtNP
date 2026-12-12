// Copy to isolated Assets/Editor only. No scenes/assets are saved.
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
[InitializeOnLoad] public static class EvilDwarfRotationChecks
{
    const string Key="DwarfRotationChecks";
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static EvilDwarfRotationChecks(){EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Key,true);SessionState.SetInt(Key+"Scene",0);Next();}
    static void Next(){SessionState.SetBool(Key+"Done",false);SessionState.SetFloat(Key+"Start",(float)EditorApplication.timeSinceStartup);EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);Debug.Log("ROTATION_OK "+text);}
    static object Field(object obj,string name)=>obj.GetType().GetField(name,Flags).GetValue(obj);
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,Flags).SetValue(obj,value);
    static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
    static void Balance(DarkElfIndustry dwarf,string name,int amount)=>typeof(DarkElfIndustry).GetField("<"+name+">k__BackingField",Flags).SetValue(dwarf,amount);
    static object Support(EvilDwarfBuilding.Choice choice,Vector3 point,Quaternion rotation)=>typeof(EvilDwarfBuilding).GetMethod("Support",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{choice,point,rotation});
    static bool Needed(object pad)=>(bool)pad.GetType().GetField("needed").GetValue(pad);
    static float Number(object pad,string field)=>(float)pad.GetType().GetField(field).GetValue(pad);
    static Vector3 Site(EvilDwarfBuilding build,EvilDwarfBuilding.Choice choice,Quaternion rotation,bool needsPad=false)
    {
        for(int z=-120;z<=120;z+=6)for(int x=-120;x<=120;x+=6)
        {
            var p=SnowmanEnemyGame.Ground(new Vector3(x,0,z));
            if(needsPad&&!Needed(Support(choice,p,rotation)))continue;
            if(build.CanPlace(choice,p,rotation,out _))return p;
        }
        throw new Exception("No test site for "+choice);
    }
    static void Capture(Vector3 point,string suffix)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        var cam=Camera.main;cam.transform.position=point+new Vector3(15,17,-21);cam.transform.LookAt(point+Vector3.up*2);cam.orthographicSize=11;
        var rt=new RenderTexture(1280,960,24);cam.targetTexture=rt;for(int i=0;i<3;i++)cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1280,960,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,960),0,0);tex.Apply();
        Directory.CreateDirectory("Logs/DwarfRotation");File.WriteAllBytes("Logs/DwarfRotation/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+"-"+suffix+".png",tex.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
    static void InputUpdate()=>typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});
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
                if(n<Scenes.Length)Next();else{SessionState.SetBool(Key,false);Debug.Log("DWARF_ROTATION_ALL_OK");EditorApplication.Exit(0);}return;
            }
            if(!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            var home=UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>();Call(home,"Resume");
            typeof(NorthPoleHome).GetProperty("PlayingEvilDwarf").SetValue(null,true);
            var dwarf=DarkElfIndustry.Instance;dwarf.enabled=false;var build=dwarf.GetComponent<EvilDwarfBuilding>();build.enabled=false;
            var game=SnowmanEnemyGame.Instance;game.Player.enabled=false;game.MoveSpeed=0;game.FireRange=0;game.ShowSettings=false;
            TopHatSnowmanSpawns.Instance.ConfigurePlayerMode();TopHatSnowmanSpawns.Instance.enabled=false;
            Balance(dwarf,"Wood",1000);Balance(dwarf,"Stone",1000);Balance(dwarf,"Coal",1000);
            var rotation=Quaternion.Euler(0,63,0);
            foreach(EvilDwarfBuilding.Choice choice in Enum.GetValues(typeof(EvilDwarfBuilding.Choice)))
            {
                var point=Site(build,choice,rotation,choice==EvilDwarfBuilding.Choice.SnowmanPress);
                Set(build,"selected",(EvilDwarfBuilding.Choice?)choice);Set(build,"site",point);Set(build,"hasSite",true);Set(build,"yaw",63f);Call(build,"DrawRing");
                var preview=(GameObject)Field(build,"preview");Check(preview!=null&&preview.activeSelf,"full final model preview "+choice);
                Check(Quaternion.Angle(preview.transform.rotation,rotation)<.01f,"preview rotation "+choice);
                foreach(var collider in preview.GetComponentsInChildren<Collider>(true))Check(!collider.enabled,"preview collider disabled");
                foreach(var behaviour in preview.GetComponentsInChildren<Behaviour>(true))Check(!behaviour.enabled,"preview behaviour disabled");
                Check(build.CanPlace(choice,point,rotation,out _),"preview does not block placement "+choice);
                var outline=(LineRenderer)Field(build,"ring");var bounds=EvilDwarfBuilding.Footprint(choice);
                var expected=point+rotation*new Vector3(bounds.min.x,0,bounds.min.z);expected=SnowmanEnemyGame.Ground(expected)+Vector3.up*.12f;
                Check(Vector3.Distance(outline.GetPosition(0),expected)<.01f,"outline follows same rotation "+choice);
                Capture(point,choice+"-preview");
                Check(build.TryBuild(choice,point,rotation,out var reason),"rotated build "+choice+" "+reason);
                if(choice==EvilDwarfBuilding.Choice.SpawnPoint)
                {
                    var statue=TopHatSnowmanSpawns.Instance.Points[0];Check(Quaternion.Angle(statue.rotation,rotation)<.01f,"spawn rotation committed");
                    Check(Vector3.Dot((statue.GetComponent<StoneSnowmanSpawn>().Exit-statue.position).normalized,statue.forward)>.98f,"spawn route follows orientation");
                }
                else
                {
                    var structure=choice==EvilDwarfBuilding.Choice.StoneMine?dwarf.StoneMine:choice==EvilDwarfBuilding.Choice.CoalMine?dwarf.CoalMine:dwarf.Press;
                    Check(Quaternion.Angle(structure.transform.rotation,rotation)<.01f,"building rotation committed "+choice);
                    Check(Vector3.Distance(preview.transform.position,structure.transform.position)<.001f,"preview final height matches constructed root "+choice);
                    if(choice!=EvilDwarfBuilding.Choice.SnowmanPress)
                    {
                        var local=Quaternion.Inverse(rotation)*(structure.MiningPoint-structure.MiningTarget);
                        Check(choice==EvilDwarfBuilding.Choice.CoalMine?local.x>.5f:local.z<-.7f,"mining access rotates "+choice);
                    }
                    else
                    {
                        var pad=structure.transform.Find("White levelling foundation");Check(pad!=null,"white cylinder created on uneven snow");
                        var support=Support(choice,point,rotation);float height=Number(support,"top")-Number(support,"bottom");
                        Check(height>.14f&&height<=1.5f,"foundation height is bounded");
                        Check(pad.GetComponent<MeshCollider>()!=null,"foundation has flat cylinder collision");
                        Check(((GameObject)Field(build,"previewPad")).activeSelf,"foundation visible in preview");
                        var localOutput=structure.Output.localPosition;Check(localOutput.z<-4.9f,"outlet extended beyond foundation edge");
                        Check(Vector3.Dot((structure.Output.position-structure.transform.position).normalized,-structure.transform.forward)>.99f,"outlet rotates with press");
                        Debug.Log("FOUNDATION_HEIGHT "+height+" at "+point+" rotation 63");
                    }
                }
                Call(build,"Close");Check(!preview.activeSelf,"close hides preview");
            }
            Call(build,"TickBuildings",12f);var press=dwarf.Press;Capture(press.transform.position,"press-complete");
            var machine=press.GetComponentInChildren<SnowmanFactoryMachine>();
            game.Player.Teleport(SnowmanEnemyGame.Ground(new Vector3(180,0,180)));
            Call(build,"TickBuildings",60f);Check(game.AliveCount==1&&machine.Busy,"raised rotated press starts real delivery");
            machine.Tick(3.1f);var actor=game.GetComponentInChildren<SnowmanEnemy>();
            Check(actor!=null&&Quaternion.Angle(actor.transform.rotation,rotation*Quaternion.Euler(0,180,0))<3,"real delivery orientation follows press");
            for(int i=0;i<140;i++)machine.Tick(.05f);
            Check(!actor.FactoryExiting,"delivery exits raised rotated press");
            Check(Vector3.Distance(actor.transform.position,SnowmanEnemyGame.Ground(press.Output.position)+Vector3.up*.08f)<.02f,"same actor reaches correct rotated outlet");
            // Simulated right-click locks a location; mouse motion changes yaw,
            // and the release does not cancel the placement.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse=InputSystem.AddDevice<Mouse>();var free=Site(build,EvilDwarfBuilding.Choice.StoneMine,Quaternion.Euler(0,45,0));
            Set(build,"selected",(EvilDwarfBuilding.Choice?)EvilDwarfBuilding.Choice.StoneMine);Set(build,"site",free);Set(build,"hasSite",true);Set(build,"yaw",0f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(500,350)}.WithButton(MouseButton.Right));InputUpdate();Call(build,"Update");
            Check((bool)Field(build,"rotating"),"right click enters rotation");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(590,350)});InputUpdate();Call(build,"Update");
            Check(Mathf.Abs((float)Field(build,"yaw")-45)<.01f&&(Vector3)Field(build,"site")==free,"mouse rotates 45 degrees without moving anchor");
            Check(Field(build,"selected")!=null,"right release does not cancel");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(590,350)}.WithButton(MouseButton.Left));InputUpdate();Call(build,"Update");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(590,350)});InputUpdate();Call(build,"Update");
            Check(Field(build,"selected")==null&&Quaternion.Angle(dwarf.StoneMine.transform.rotation,Quaternion.Euler(0,45,0))<.01f,"left click commits the locked rotated preview");
            Check(Vector3.Distance(dwarf.StoneMine.transform.position,free)<.01f,"left click preserves the rotation anchor");
            InputSystem.RemoveDevice(mouse);
            Set(build,"selected",(EvilDwarfBuilding.Choice?)EvilDwarfBuilding.Choice.StoneMine);Set(build,"site",free);Set(build,"hasSite",true);
            var touch=InputSystem.AddDevice<Touchscreen>();
            var left=(Rect)typeof(EvilDwarfBuilding).GetProperty("RotateLeft",Flags).GetValue(build);
            var pos=new Vector2(left.center.x*NorthPoleGui.Scale,Screen.height-left.center.y*NorthPoleGui.Scale);
            InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Began,position=pos});InputUpdate();Call(build,"Update");
            InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Ended,position=pos});InputUpdate();Call(build,"Update");
            Check(Mathf.Abs(Mathf.DeltaAngle((float)Field(build,"yaw"),345))<.01f,"touch rotation button changes yaw by fifteen degrees");
            var keyboard=InputSystem.AddDevice<Keyboard>();
            foreach(var alt in new[]{UnityEngine.InputSystem.Key.LeftAlt,UnityEngine.InputSystem.Key.RightAlt})
            {
                float beforeYaw=(float)Field(build,"yaw");var anchor=(Vector3)Field(build,"site");int wood=dwarf.Wood;
                var camera=Camera.main.GetComponent<NorthPoleRtsCamera>();float cameraYaw=camera.Yaw,pitch=camera.Pitch;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(alt));
                InputSystem.QueueStateEvent(touch,new TouchState{touchId=2,phase=UnityEngine.InputSystem.TouchPhase.Began,position=new Vector2(500,350)});InputUpdate();Call(build,"Update");
                Check(EvilDwarfBuilding.CapturesTouchRotation,"Alt touch captures building rotation "+alt);
                InputSystem.QueueStateEvent(touch,new TouchState{touchId=2,phase=UnityEngine.InputSystem.TouchPhase.Moved,position=new Vector2(590,350)});InputUpdate();Call(build,"Update");Call(camera,"LateUpdate");
                Check(Mathf.Abs(Mathf.DeltaAngle((float)Field(build,"yaw"),beforeYaw+45))<.01f,"Alt touch rotates building forty-five degrees "+alt);
                Check((Vector3)Field(build,"site")==anchor&&camera.Yaw==cameraYaw&&camera.Pitch==pitch,"Alt touch preserves anchor and camera "+alt);
                float turned=(float)Field(build,"yaw");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.QueueStateEvent(touch,new TouchState{touchId=2,phase=UnityEngine.InputSystem.TouchPhase.Moved,position=new Vector2(680,350)});InputUpdate();Call(build,"Update");
                Check((float)Field(build,"yaw")==turned,"releasing Alt stops turning and still consumes gesture");
                InputSystem.QueueStateEvent(touch,new TouchState{touchId=2,phase=UnityEngine.InputSystem.TouchPhase.Ended,position=new Vector2(680,350)});InputUpdate();Call(build,"Update");
                Check(Field(build,"selected")!=null&&dwarf.Wood==wood&&EvilDwarfBuilding.CapturesTouchRotation,"rotation release neither builds nor releases camera mid-frame");
            }
            float finalYaw=(float)Field(build,"yaw");var confirmSite=Site(build,EvilDwarfBuilding.Choice.StoneMine,Quaternion.Euler(0,finalYaw,0));Set(build,"site",confirmSite);
            int beforeConfirm=dwarf.Wood;
            InputSystem.QueueStateEvent(touch,new TouchState{touchId=3,phase=UnityEngine.InputSystem.TouchPhase.Began,position=new Vector2(500,350)});InputUpdate();Call(build,"Update");
            InputSystem.QueueStateEvent(touch,new TouchState{touchId=3,phase=UnityEngine.InputSystem.TouchPhase.Ended,position=new Vector2(500,350)});InputUpdate();Call(build,"Update");
            Check(Field(build,"selected")==null&&dwarf.Wood==beforeConfirm-30&&Quaternion.Angle(dwarf.StoneMine.transform.rotation,Quaternion.Euler(0,finalYaw,0))<.01f,"separate ordinary touch confirms Alt-rotated building exactly once");
            InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(touch);Call(build,"Close");
            SessionState.SetBool(Key+"Done",true);EditorApplication.ExitPlaymode();
        }
        catch(Exception error){Debug.LogException(error);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
    }
}
