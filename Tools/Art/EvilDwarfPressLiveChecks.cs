// Verification-only helper. Copy into isolated Assets/Editor. Drives normal frame updates.
using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
[InitializeOnLoad] public static class EvilDwarfPressLiveChecks
{
    const string Key="DwarfPressLive";
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static GameObject blocker;
    static SnowmanEnemy first, second;
    static Vector3 firstStart, secondStart;
    static void Place(SnowmanEnemy actor, Vector3 position)
    {
        var body = actor.GetComponent<CharacterController>();
        body.enabled = false;
        actor.transform.position = SnowmanEnemyGame.Ground(position) + Vector3.up * .08f;
        body.enabled = true;
    }
    static EvilDwarfPressLiveChecks(){EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Key,true);SessionState.SetInt(Key+"Scene",0);Next();}
    static void Next(){SessionState.SetInt(Key+"Phase",0);SessionState.SetFloat(Key+"Start",(float)EditorApplication.timeSinceStartup);EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Key+"Scene",0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);Debug.Log("PRESS_LIVE_OK "+text);}
    static void Balance(DarkElfIndustry owner,string name,int value)=>typeof(DarkElfIndustry).GetField("<"+name+">k__BackingField",Flags).SetValue(owner,value);
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false))return;
        try
        {
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"Start",0)>180)throw new Exception("Live press check timeout");
            int phase=SessionState.GetInt(Key+"Phase",0);
            if(phase==4)
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                int next=SessionState.GetInt(Key+"Scene",0)+1;SessionState.SetInt(Key+"Scene",next);
                if(next<Scenes.Length)Next();else{SessionState.SetBool(Key,false);Debug.Log("DWARF_PRESS_LIVE_ALL_OK");EditorApplication.Exit(0);}return;
            }
            if(!EditorApplication.isPlaying||Time.unscaledTime<2)return;
            var owner=DarkElfIndustry.Instance;var game=SnowmanEnemyGame.Instance;
            if(phase==0)
            {
                UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>().GetType().GetMethod("Resume",Flags).Invoke(UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>(),null);
                typeof(NorthPoleHome).GetProperty("PlayingEvilDwarf").SetValue(null,true);
                TopHatSnowmanSpawns.Instance.ConfigurePlayerMode();game.Player.enabled=false;
                game.Player.Teleport(SnowmanEnemyGame.Ground(new Vector3(-180,0,-180)));game.Tracking=1;game.MoveSpeed=3;game.FireRange=0;game.EnemiesPaused=false;
                Balance(owner,"Stone",40);Balance(owner,"Coal",20);
                var build=owner.GetComponent<EvilDwarfBuilding>();Vector3 site=default;bool found=false;var rotation=Quaternion.Euler(0,63,0);
                for(int z=-120;z<=120&&!found;z+=6)for(int x=-120;x<=120;x+=6)
                {
                    var candidate=SnowmanEnemyGame.Ground(new Vector3(x,0,z));
                    if(build.CanPlace(EvilDwarfBuilding.Choice.SnowmanPress,candidate,rotation,out _)){site=candidate;found=true;break;}
                }
                Check(found&&build.TryBuild(EvilDwarfBuilding.Choice.SnowmanPress,site,rotation,out _),"real press built with exactly the advertised cost");
                Check(owner.Coal==0,"20 construction coal leaves zero fuel");
                SessionState.SetFloat(Key+"At",Time.time);SessionState.SetInt(Key+"Phase",1);Time.timeScale=15;return;
            }
            var press=owner.Press;float elapsed=Time.time-SessionState.GetFloat(Key+"At",0);
            if(phase==1&&elapsed>27)
            {
                Check(press.Complete&&game.AliveCount==0&&owner.Coal==0,"normal updates finish construction then hold without fuel");
                Check(press.ProductionStatus.Contains("Needs 2 coal"),"missing fuel explained visibly");
                blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Exit obstruction test";blocker.transform.position=SnowmanEnemyGame.Ground(press.Output.position)+Vector3.up;blocker.transform.localScale=new Vector3(2,2,2);Physics.SyncTransforms();
                owner.AddMineral(true);Check(owner.Coal==5,"mine-yield refuel adds five coal");
                SessionState.SetFloat(Key+"At",Time.time);SessionState.SetInt(Key+"Phase",2);return;
            }
            if(phase==2&&elapsed>15)
            {
                Check(game.AliveCount==0&&owner.Coal==5&&press.ProductionStatus.Contains("Exit blocked"),"blocked output holds without charge and shows reason");
                blocker.SetActive(false);UnityEngine.Object.Destroy(blocker);SessionState.SetFloat(Key+"At",Time.time);SessionState.SetInt(Key+"Phase",3);return;
            }
            if(phase==3)
            {
                if(elapsed>90)throw new Exception("Repeated production stalled: "+press.ProductionStatus+" alive="+game.AliveCount+" coal="+owner.Coal);
                if(owner.SnowmenMade<2||press.GetComponentInChildren<SnowmanFactoryMachine>().Busy)return;
                Check(game.AliveCount==2&&owner.Coal==1,"normal frames produce two coal-paid snowmen and spend four coal");
                Check(press.ProductionStatus.Contains("Needs 2 coal"),"press explains depleted fuel after two outputs");
                foreach(var enemy in game.GetComponentsInChildren<SnowmanEnemy>())Check(!enemy.FactoryExiting,"real output exits native delivery");
                var pair = game.GetComponentsInChildren<SnowmanEnemy>();
                first = pair[0]; second = pair[1];
                // Both controllers start inside the old 0.58 m steering probe.
                Vector3 outward = -press.Output.forward;
                Place(first, press.Output.position + outward * .3f);
                Place(second, press.Output.position + outward * 1.28f);
                firstStart = first.transform.position;
                secondStart = second.transform.position;
                game.Player.Teleport(SnowmanEnemyGame.Ground(press.Output.position + outward * 14));
                Physics.SyncTransforms();
                Time.timeScale = 1;
                game.MoveSpeed = 1.1f;
                game.EnemiesPaused = true;
                SessionState.SetFloat(Key+"At",Time.time);
                SessionState.SetInt(Key+"Phase",5);
                return;
            }
            if (phase == 5 && elapsed > .5f)
            {
                Check(first.transform.position == firstStart && second.transform.position == secondStart, "pause freezes touching pair");
                game.EnemiesPaused = false;
                SessionState.SetFloat(Key+"At",Time.time);
                SessionState.SetInt(Key+"Phase",6);
                return;
            }
            if (phase == 6)
            {
                if (elapsed > 5) throw new Exception("Touching pair failed to clear rotated outlet");
                Vector3 a = first.transform.position, b = second.transform.position;
                if (Vector3.Distance(a,b) < 1.4f || Vector3.Distance(a,firstStart) < 1 || Vector3.Distance(b,secondStart) < 1) return;
                Check(first.GetComponent<CharacterController>().enabled && second.GetComponent<CharacterController>().enabled,
                    "both actors separated and moved with physical collision enabled");
                Check(game.AliveCount == 2 && owner.Coal == 1, "recovery preserves actors and fuel");
                SessionState.SetInt(Key+"Phase",4);EditorApplication.ExitPlaymode();
            }
        }
        catch(Exception error){Debug.LogException(error);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
    }
}
