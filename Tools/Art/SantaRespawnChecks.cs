// Copy into an isolated verification project's Assets/Editor; run SantaRespawnChecks.Run.
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SantaRespawnChecks
{
    const string Active="SantaRespawnChecks.Active", Index="SantaRespawnChecks.Scene";
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static double started { get => SessionState.GetFloat(Active+".Started",0); set => SessionState.SetFloat(Active+".Started",(float)value); }
    static bool done { get => SessionState.GetBool(Active+".Done",false); set => SessionState.SetBool(Active+".Done",value); }
    static SantaRespawnChecks(){EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Active,true);SessionState.SetInt(Index,0);Next();}
    static void Next()
    {
        done=false;started=EditorApplication.timeSinceStartup;
        EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Index,0)]+".unity");
        EditorApplication.EnterPlaymode();
    }
    static void Check(bool condition,string message)
    {
        if(!condition)throw new Exception(message);
        Debug.Log("RESPAWN_OK: "+message);
    }
    static void Set(object target,string name,object value) => target.GetType()
        .GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    static GameObject Create(FortBaseSite site,string method,params object[] args) => (GameObject)typeof(FortBaseSite)
        .GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(site,args);
    static void Knockout(SantaHealth health)
    {
        Set(health,"protectedUntil",0f);health.Damage(100);
        Check(health.Health==100&&health.DisplayHealth==100&&health.Invulnerable,"full health and protection restored");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup-started>240)throw new Exception("Respawn check timeout");
            if(done&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                int next=SessionState.GetInt(Index,0)+1;SessionState.SetInt(Index,next);
                if(next<Scenes.Length)Next();
                else{SessionState.SetBool(Active,false);Debug.Log("SANTA_RESPAWN_ALL_OK");EditorApplication.Exit(0);}
                return;
            }
            if(done||!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            var home=UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>();
            typeof(NorthPoleHome).GetMethod("Resume",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(home,null);
            var game=BaseBuildingGame.Instance;var player=game.Player;
            var health=player.GetComponent<SantaHealth>();var body=player.GetComponent<CharacterController>();
            var camera=Camera.main.GetComponent<NorthPoleRtsCamera>();
            var site=game.Sites[0];
            player.Teleport(new Vector3(0,8,-14));Knockout(health);
            Check(Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(0,-14))<.01f,
                "no buildings: nearest base clearing centre");
            for(int i=0;i<4;i++)site.igloos.Add(Create(site,"CreateIgloo",i,false));
            Create(site,"CreateWalls");Physics.SyncTransforms();
            // Reproduce the old saved spawn becoming occupied by a completed igloo.
            Set(health,"start",site.igloos[0].transform.position);
            player.Teleport(new Vector3(14,8,13));Set(player,"verticalVelocity",-100f);
            camera.LookAtWorld(new Vector3(150,0,150));Knockout(health);
            Check(Vector3.ProjectOnPlane(player.transform.position-site.transform.position,Vector3.up).magnitude<.01f,
                "built base preferred over closer empty site; respawn in courtyard, away from saved igloo position");
            Check(camera.FollowingSanta,"respawn resumes camera follow after panning");
            Check((float)typeof(SantaPlayer).GetField("verticalVelocity",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(player)==0,
                "fall speed reset before first movement");
            Check(player.TryGroundPosition(player.transform.position,out var ground)&&Mathf.Abs(ground.y-player.transform.position.y)<.001f,
                "scaled capsule fully clear of completed four-igloo fort and above ground");
            var landed=player.transform.position;
            player.Move(Vector2.zero,false,false,1f/60);
            Check(player.transform.position.y>-.05f&&Vector3.Distance(landed,player.transform.position)<.1f,"first movement cannot carry old falling speed underground");
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position=site.transform.position+Vector3.up;
            blocker.transform.localScale=new Vector3(.7f,2,.7f);Physics.SyncTransforms();
            player.Teleport(new Vector3(20,1,0));Knockout(health);
            float distance=Vector3.ProjectOnPlane(player.transform.position-site.transform.position,Vector3.up).magnitude;
            Check(distance>.5f&&distance<=2.26f&&player.TryGroundPosition(player.transform.position,out ground),
                "occupied exact centre chooses clear ground inside courtyard");
            UnityEngine.Object.DestroyImmediate(blocker);
            var second=game.Sites[1];second.igloos.Add(Create(second,"CreateIgloo",0,false));Physics.SyncTransforms();
            player.Teleport(second.transform.position+Vector3.right*8);camera.FollowEvilDwarf();Knockout(health);
            Check(Vector3.ProjectOnPlane(player.transform.position-second.transform.position,Vector3.up).magnitude<.01f&&camera.FollowingSanta,
                "nearest established base selected; dwarf follow switches back to Santa");
            Check(site.IglooCount==4&&second.IglooCount==1&&body.enabled,"construction preserved and controller enabled");
            Debug.Log("SANTA_RESPAWN_SCENE_OK: "+Scenes[SessionState.GetInt(Index,0)]);
            done=true;EditorApplication.ExitPlaymode();
        }
        catch(Exception error){SessionState.SetBool(Active,false);Debug.LogException(error);EditorApplication.Exit(1);}
    }
}
