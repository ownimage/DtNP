// Isolated Editor helper: run StoneShowreelChecks.Run with graphics enabled.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class StoneShowreelChecks
{
    const string Key="StoneShowreelChecks";
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static StoneShowreelChecks(){EditorApplication.update+=Update;}
    public static void Run(){SessionState.SetBool(Key,true);SessionState.SetInt(Key+"Scene",0);Next();}
    static void Next(){SessionState.SetBool(Key+"Done",false);SessionState.SetFloat(Key+"Start",(float)EditorApplication.timeSinceStartup);EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+".unity");EditorApplication.EnterPlaymode();}
    static object Field(object o,string name)=>o.GetType().GetField(name,Fields).GetValue(o);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Fields).Invoke(o,args);
    static T Property<T>(object o,string name)=>(T)o.GetType().GetProperty(name,Fields).GetValue(o);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("STONE_REEL_OK "+message);}
    static void Advance(object reel,float seconds){for(int i=0;i<Mathf.RoundToInt(seconds*100);i++)Call(reel,"Advance",.01f);}
    static void Update()
    {
        if(!SessionState.GetBool(Key,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"Start",0)>180)throw new Exception("Showreel check timeout");
            if(SessionState.GetBool(Key+"Done",false))
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                int n=SessionState.GetInt(Key+"Scene",0)+1;SessionState.SetInt(Key+"Scene",n);
                if(n<Scenes.Length)Next();else{SessionState.SetBool(Key,false);Debug.Log("STONE_SHOWREEL_ALL_OK");StoneSnowmanChecks.Run();}return;
            }
            if(!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            Check(NorthPoleHome.IsPaused&&Time.timeScale==0,"home keeps live level paused");
            var game=SnowmanEnemyGame.Instance;game.EnemiesPaused=true;
            int before=TopHatSnowmanSpawns.Instance.AliveCount;var santa=game.Player.transform.position;
            var home=UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>();var gallery=(NorthPoleShowreels)Field(home,"showreels");gallery.Update();
            object tile=null;
            foreach(var entry in (Array)Field(gallery,"tiles"))
            {
                var v=Field(entry,"Viewer");if(v==null)continue;
                var c=(Camera)Field(v,"camera");c.Render();
                if((string)Field(entry,"Name")=="Stone Snowman Spawn")tile=entry;
            }
            Check(tile!=null,"stone snowman tile registered");gallery.Update();
            var viewer=Field(tile,"Viewer");var reel=Field(viewer,"stoneSpawn");var camera=(Camera)Field(viewer,"camera");
            Check(Property<Texture>(viewer,"Portrait")!=null,"gallery portrait rendered");
            gallery.GetType().GetField("requested",Fields).SetValue(gallery,tile);gallery.Update();
            Check(gallery.ViewingCharacter&&Property<bool>(viewer,"CanRestart"),"tile opens full viewer with Restart");
            var actor=(Transform)Field(reel,"snowman");var stage=(Transform)Field(reel,"stage");
            Check(!actor.GetComponent<SnowmanPlayer>().enabled&&actor.GetComponent<SnowmanEnemy>()==null&&actor.GetComponent<SnowmanTarget>()==null,"preview excluded from input, AI and health registry");
            foreach(var c in ((GameObject)Field(reel,"run")).GetComponentsInChildren<Collider>())Check(!c.enabled,"preview collision isolated");
            Call(viewer,"Restart");Check(actor.position.y<stage.position.y-2.9f,"Restart begins underground");
            Advance(reel,.7f);Check(actor.position.y>stage.position.y-2.9f&&Quaternion.Angle(actor.rotation,stage.rotation)>60,"unscaled rise and spin while enemies paused");Render(camera,"rise");
            Advance(reel,2.1f);Check(Vector3.Distance(actor.position,stage.position+Vector3.up*.08f)<.002f,"rise reaches centre");Render(camera,"centre");
            Advance(reel,2);Check(actor.position.z>stage.position.z+2.7f,"walks through front tunnel");Render(camera,"walkout");
            Advance(reel,2);Check(Mathf.Abs(actor.position.z-stage.position.z-StoneSnowmanSpawn.ExitDistance)<.005f,"reaches live spawn outlet");
            Call(viewer,"ZoomBy",.8f);Call(viewer,"UpdateView");var cameraPosition=camera.transform.position;var rotation=camera.transform.rotation;
            gallery.GetType().GetField("restartRequested",Fields).SetValue(gallery,true);gallery.Update();
            Check(Vector3.Distance(camera.transform.position,cameraPosition)<.001f&&Quaternion.Angle(camera.transform.rotation,rotation)<.001f,"toolbar Restart preserves view");
            Call(viewer,"Restart");Advance(reel,10.1f);Check(!actor.gameObject.activeSelf,"outgoing snowman retires before next birth");Advance(reel,1.2f);
            Check(actor.gameObject.activeSelf&&actor.position.y<stage.position.y-2.8f,"loop starts next underground birth");
            Check(NorthPoleHome.IsPaused&&Time.timeScale==0&&game.EnemiesPaused&&game.Player.transform.position==santa&&TopHatSnowmanSpawns.Instance.AliveCount==before,"live session unchanged and paused");
            gallery.GetType().GetField("requested",Fields).SetValue(gallery,null);gallery.Update();
            Check(!gallery.ViewingCharacter&&!((GameObject)Field(reel,"run")).activeSelf,"Back hides preview");
            gallery.GetType().GetField("requested",Fields).SetValue(gallery,tile);gallery.Update();Check(actor.position.y<stage.position.y-2.8f,"reopening starts fresh sequence");
            gallery.Dispose();Check(!((GameObject)Field(viewer,"stage")).activeSelf,"gallery disposal removes stage");
            Debug.Log("STONE_SHOWREEL_SCENE_OK "+Scenes[SessionState.GetInt(Key+"Scene",0)]);SessionState.SetBool(Key+"Done",true);EditorApplication.ExitPlaymode();
        }
        catch(Exception ex){Debug.LogException(ex);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
    }
    static void Render(Camera camera,string phase)
    {
        ShaderUtil.allowAsyncCompilation=false;var previous=camera.targetTexture;var rt=new RenderTexture(1100,900,24);camera.targetTexture=rt;
        for(int i=0;i<8;i++)camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1100,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1100,900),0,0);tex.Apply();
        Directory.CreateDirectory("Logs/StoneShowreel");File.WriteAllBytes("Logs/StoneShowreel/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+"-"+phase+".png",tex.EncodeToPNG());
        RenderTexture.active=null;camera.targetTexture=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
}
