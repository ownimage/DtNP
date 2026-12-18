// Scratch Editor only. Reproduce simultaneous cannon/igloo work with real runtime workers.
using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class MixedConstructionChecks
{
 const string Active="MixedConstructionChecks.Active";
 const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static FortBaseSite site;static double started;static bool together, prepared;
 static MixedConstructionChecks(){EditorApplication.update+=Tick;}
 static object Field(object o,string n)=>o.GetType().GetField(n,Flags).GetValue(o);
 static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,Flags).Invoke(o,args);
 static void Check(bool pass,string name){if(!pass)throw new Exception(name);Debug.Log("MIXED_PLAY_OK "+name);}
 public static void Run(){SessionState.SetBool(Active,true);EditorSceneManager.OpenScene("Assets/Scenes/SantaExploration.unity");EditorApplication.EnterPlaymode();}
 static void Tick()
 {
  if(!SessionState.GetBool(Active,false)||!EditorApplication.isPlaying||Time.unscaledTime<2)return;
  try{
   if(started==0)started=EditorApplication.timeSinceStartup;
   if(EditorApplication.timeSinceStartup-started>110)throw new Exception("Mixed construction timeout "+site?.JobName+" crew="+site?.CrewCount+" working="+site?.WorkingCount);
   var game=BaseBuildingGame.Instance;
   if(!prepared){
    Call(Object.FindAnyObjectByType<NorthPoleHome>(),"Resume");Time.timeScale=4;
    Vector3 point=new Vector3(-68,0,0);Check(game.CanPlaceBase(point,out _,out _),"prepared clearing valid");
    var worker=game.GetComponentInChildren<ElfBuilder>();var cc=worker.GetComponent<CharacterController>();cc.enabled=false;worker.transform.position=SnowmanEnemyGame.Ground(point+Vector3.right*3)+Vector3.up*.1f;cc.enabled=true;
    Check((bool)Call(game,"SpawnHelper",point+Vector3.left*3,HelperRole.Builder),"second real builder spawned");
    site=game.CreateBase(point,2,1,false,new[]{4,1,1,1},false,false);Check(site!=null,"queued igloo and L4 cannon");
    var igloo=(GameObject)Call(site,"CreateIgloo",0,false);site.igloos.Add(igloo);
    var gun=((GameObject)Call(site,"CreateCannon",igloo)).GetComponent<FortCannon>();gun.Activate();((FortCannon[])Field(site,"cannons"))[0]=gun;
    prepared=true;return;
   }
   var jobs=(System.Collections.IList)Field(site,"cannonJobs");
   if((bool)Field(site,"sharedBusy") && jobs.Count>0 && site.WorkingCount==2 && !together){
    together=true;Check(true,"actual workers progressing on igloo and roof cannon simultaneously");
   }
   if(!site.Busy && site.IglooCount==2 && site.CannonLevel(0)==4){Check(together,"overlap observed before completion");Check(true,"both jobs completed without idle-builder stall");SessionState.SetBool(Active,false);Debug.Log("MIXED_PLAY_ALL_OK");EditorApplication.Exit(0);}
  }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Active,false);EditorApplication.Exit(1);}
 }
}
