// Verification-only helper: copy to an isolated project Assets/Editor, then execute CameraInputChecks.Run.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad] public static class CameraInputChecks
{
    const string Active="CameraInputChecksActive", Index="CameraInputScene";
    static bool done; static double start;
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding","SnowmanExploration"};
    static CameraInputChecks(){EditorApplication.update+=Tick;}
    public static void Run(){ShaderUtil.allowAsyncCompilation=false;SessionState.SetBool(Active,true);SessionState.SetInt(Index,0);Next();}
    static void Next(){done=false;start=EditorApplication.timeSinceStartup;EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Index,0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("CAMERA_INPUT_PASS: "+message);}
    static void Late(NorthPoleRtsCamera c)=>typeof(NorthPoleRtsCamera).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);
    static void Send(Keyboard keyboard,Mouse mouse,Vector2 position,bool middle,params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.QueueStateEvent(mouse,new MouseState{position=position}.WithButton(MouseButton.Middle,middle));typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});}
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false))return;
        try {
            if(EditorApplication.timeSinceStartup-start>180)throw new Exception("timeout");
            if(done&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode){int i=SessionState.GetInt(Index,0)+1;if(i<Scenes.Length){SessionState.SetInt(Index,i);Next();}else{SessionState.SetBool(Active,false);Debug.Log("CAMERA_INPUT_ALL_OK");EditorApplication.Exit(0);}return;}
            if(done||!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            Check(new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]).FindProperty("activeInputHandler").intValue==2,"both input backends configured for IMGUI touch compatibility");
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;var keyboard=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();
            var pos=new Vector2(Screen.width*.5f,Screen.height*.5f);
            Send(keyboard,mouse,pos,false,Key.W,Key.LeftShift,Key.Space,Key.F,Key.F2,Key.M,Key.R);
            Check(NorthPoleInput.Movement==Vector2.up&&NorthPoleInput.Held(Key.LeftShift)&&NorthPoleInput.Pressed(Key.Space)&&NorthPoleInput.Pressed(Key.F)&&NorthPoleInput.Pressed(Key.F2)&&NorthPoleInput.Pressed(Key.M)&&NorthPoleInput.Held(Key.R),"movement/run/jump/construction/settings/map/harvest polling");
            Send(keyboard,mouse,pos,false,Key.LeftArrow,Key.DownArrow);Check(NorthPoleInput.Movement==new Vector2(-1,-1),"arrow bindings");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=pos,scroll=new Vector2(0,1)}.WithButton(MouseButton.Left).WithButton(MouseButton.Right));typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});
            Check(NorthPoleInput.MouseHeld(0)&&NorthPoleInput.MouseHeld(1)&&Mathf.Approximately(NorthPoleInput.Scroll,1),"fire/aim and wheel normalization");
            Send(keyboard,mouse,pos,false);
            var c=Camera.main.GetComponent<NorthPoleRtsCamera>();
            if(SessionState.GetInt(Index,0)<2){
                var home=UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>();
                if(NorthPoleHome.IsPaused)
                    typeof(NorthPoleHome).GetMethod("Resume",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(home,null);
                Check(c!=null&&c.FollowingSanta&&Mathf.Approximately(c.Pitch,55),"Santa startup follow/default pitch");
                c.SetZoom(-100);Late(c);Check(c.Zoom==2&&Camera.main.orthographicSize==2,"close zoom 2 applied");c.SetZoom(999);Check(c.Zoom==80,"wide zoom clamp");c.SetZoom(4);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pos,scroll=new Vector2(0,1)});typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});Late(c);Check(Mathf.Abs(c.Zoom-3.52f)<.001f,"injected wheel proportional close zoom");
                var panel=NorthPoleMinimap.Instance.Controls.center;var ui=new Vector2(panel.x*NorthPoleGui.Scale,Screen.height-panel.y*NorthPoleGui.Scale);float uiZoom=c.Zoom;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=ui,scroll=new Vector2(0,1)});typeof(InputSystem).GetMethod("Update",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(InputUpdateType)},null).Invoke(null,new object[]{InputUpdateType.Dynamic});Late(c);Check(c.Zoom==uiZoom,"UI scrolling does not zoom world");
                float uiYaw=c.Yaw;Send(keyboard,mouse,ui,true,Key.LeftAlt);Late(c);Send(keyboard,mouse,ui+new Vector2(5,5),true,Key.LeftAlt);Late(c);Check(c.Yaw==uiYaw,"UI drag does not start orbit");Send(keyboard,mouse,pos,false);Late(c);
                float yaw=c.Yaw;Send(keyboard,mouse,pos,true,Key.LeftAlt);Late(c);Send(keyboard,mouse,pos+new Vector2(120,80),true,Key.LeftAlt);Late(c);
                Check(Mathf.Abs(Mathf.DeltaAngle(yaw,c.Yaw)-30)<.01f&&Mathf.Abs(c.Pitch-35)<.01f&&c.FollowingSanta,"injected Alt-middle drag yaw/tilt retains follow yaw="+c.Yaw+" initial="+yaw+" pitch="+c.Pitch+" follow="+c.FollowingSanta+" ui="+SnowmanEnemyGame.PointerOverPanel()+" mouse="+NorthPoleInput.MousePosition+" alt="+NorthPoleInput.OrbitModifier);
                c.Orbit(new Vector2(2880,10000));Check(c.Pitch==20&&c.Yaw>=0&&c.Yaw<360,"full orbit wraps and shallow tilt clamps");c.Orbit(new Vector2(0,-10000));Check(c.Pitch==85,"overhead tilt clamp");
                Send(keyboard,mouse,pos,false);Late(c);Send(keyboard,mouse,pos,true);Late(c);Send(keyboard,mouse,pos+new Vector2(60,0),true);Late(c);Check(!c.FollowingSanta,"plain middle drag pans out of follow");
                Send(keyboard,mouse,pos,false,Key.Home);Late(c);Check(c.FollowingSanta,"injected Home recentres");
                Send(keyboard,mouse,pos,false);c.Orbit(new Vector2(0,120));Late(c);
            }else Check(Camera.main.GetComponent<SnowmanFollowCamera>()!=null&&UnityEngine.Object.FindAnyObjectByType<SnowmanPlayer>()!=null,"preserved snowman scene startup");
            InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);done=true;EditorApplication.ExitPlaymode();
        }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Active,false);EditorApplication.Exit(1);}
    }
}
