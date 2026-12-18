// Scratch Editor only. Run GingerbreadRoleChecks.Run in an isolated project.
using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class GingerbreadRoleChecks
{
 const string Active="WorkerChecks.Active";
 static int phase;
 static float began;
 static double started;
 static ElfBuilder helper;
 static NorthPolePixies pixies;
 static int before;
 static GingerbreadRoleChecks(){EditorApplication.update+=Tick;}
 static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(o,args);
 static void Check(bool pass,string message){if(!pass)throw new Exception(message);Debug.Log("WORKER_CHECK_OK "+message);}
 public static void Run(){SessionState.SetBool(Active,true);EditorSceneManager.OpenScene("Assets/Scenes/SantaExploration.unity");EditorApplication.EnterPlaymode();}
 static void Tick()
 {
  if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||Time.unscaledTime<2)return;
  try{
   if(started==0)started=EditorApplication.timeSinceStartup;
   if(EditorApplication.timeSinceStartup-started>100)throw new Exception("Timeout phase "+phase);
   var game=BaseBuildingGame.Instance;
   if(phase==0){
    var home=Object.FindAnyObjectByType<NorthPoleHome>();Call(home,"Resume");
    helper=game.GetComponentInChildren<ElfBuilder>();
    pixies=Object.FindAnyObjectByType<NorthPolePixies>();pixies.enabled=false;
    foreach(var d in Object.FindObjectsByType<PixieDustClump>())Object.Destroy(d.gameObject);
    helper.SetRole(HelperRole.PixieDustCollector);
    Call(pixies,"Deposit",helper.transform.position);
    Check(PixieDustClump.Clumps.Count>0,"dust registered");
    before=game.Inventory.PixieDust;began=Time.time;phase=1;
   }else if(phase==1 && game.Inventory.PixieDust>before){
    Check(game.Inventory.PixieDust==before+5,"specialist credited once");
    Check(Time.time-began>=1.9f,"specialist work duration");
    helper.SetRole(HelperRole.Gatherer);
    Check(Mathf.Abs(helper.GatheringEfficiency-.8f)<.001f,"gatherer 80 percent rate");
    Call(pixies,"Deposit",helper.transform.position);
    before=game.Inventory.PixieDust;began=Time.time;phase=2;
   }else if(phase==2 && game.Inventory.PixieDust>before){
    Check(game.Inventory.PixieDust==before+5,"gatherer credited full clump");
    Check(Time.time-began>=2.45f,"gatherer slower work duration");
    Call(pixies,"Deposit",helper.transform.position);
    Call(helper,"FindResource");
    Check(helper.Dust!=null && helper.Dust.ClaimedBy==helper,"nearest dust claimed");
    var dust=helper.Dust;
    helper.SetRole(HelperRole.Builder);
    Check(helper.Dust==null && dust.ClaimedBy==null,"role switch releases claim");
    Check(!dust.Collect(game.Inventory,helper),"unclaimed dust cannot pay");
    foreach(HelperRole role in Enum.GetValues(typeof(HelperRole))) { helper.SetRole(role);Check(helper.Role==role,"role switch "+role); }
    helper.SetRole(HelperRole.Builder);
    Debug.Log("WORKER_ALL_OK");SessionState.SetBool(Active,false);EditorApplication.Exit(0);
   }
  }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Active,false);EditorApplication.Exit(1);}
 }
}
