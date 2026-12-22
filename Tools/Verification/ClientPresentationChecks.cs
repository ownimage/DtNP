#if UNITY_EDITOR
// Scratch Assets/Scripts only. No release-player build is required.
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
public static class ClientPresentationChecks
{
 const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static int checks;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;Debug.Log("CLIENT_PRESENTATION_OK "+name);}
 static void Set(object o,string name,object value)=>o.GetType().GetProperty(name,Flags).SetValue(o,value);
 static byte[] Capture(NorthPoleWorldSync world){using var s=new MemoryStream();using var w=new BinaryWriter(s);world.Capture(w);return s.ToArray();}
 static void Apply(NorthPoleWorldSync world,byte[] bytes){using var s=new MemoryStream(bytes);using var r=new BinaryReader(s);world.Apply(r);Check(s.Position==s.Length,"snapshot fully consumed");}
 public static void Run()
 {
  var setup=EditorSceneManager.GetSceneManagerSetup();
  try
  {
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var catalog=Resources.Load<NorthPoleNetworkAssets>("NorthPoleNetworkAssets");
   var source=Object.Instantiate(Resources.Load<GameObject>("Christmas/Pixie"));source.name="Roaming Pixie";
   source.transform.position=new Vector3(10,9,12);
   using var host=new NorthPoleWorldSync(catalog,false);
   var initial=Capture(host);
   source.transform.position=new Vector3(18,11,22);source.GetComponent<NorthPolePixieFlight>().Sample(.04f);
   var next=Capture(host);Object.DestroyImmediate(source);
   using var client=new NorthPoleWorldSync(catalog,true);
   Apply(client,initial);
   var replica=Object.FindAnyObjectByType<NorthPolePixieFlight>();
   Check(replica!=null && replica.enabled,"replicated pixie has enabled presentation driver");
   Check(replica.transform.position==new Vector3(10,9,12),"first host position");
   Apply(client,next);
   typeof(NorthPolePixieFlight).GetField("received",Flags).SetValue(replica,Time.unscaledTime-.1f);
   typeof(NorthPolePixieFlight).GetMethod("LateUpdate",Flags).Invoke(replica,null);
   Check(replica.transform.position==new Vector3(18,11,22),"client flight reaches next host position");
   var wing=replica.transform.Find("Model/LeftWing");
   var expected=Quaternion.Euler(0,30*Mathf.Sin(Time.unscaledTime*Mathf.PI*7),-5*Mathf.Sin(Time.unscaledTime*Mathf.PI*7));
   Check(Quaternion.Angle(wing.localRotation,expected)<.1f,"client wing pose sampled locally");
   Check(replica.GetComponent<NorthPolePixies>()==null,"presentation has no dust simulation");
   Object.DestroyImmediate(replica.gameObject);
   var networkObject=new GameObject("test network");networkObject.SetActive(false);var network=networkObject.AddComponent<NorthPoleNetwork>();
   typeof(NorthPoleNetwork).GetField("instance",Flags).SetValue(null,network);
   var cameraObject=new GameObject("camera");cameraObject.SetActive(false);cameraObject.AddComponent<Camera>();var camera=cameraObject.AddComponent<NorthPoleRtsCamera>();
   for(int pair=0;pair<4;pair++)
   {
    for(int slot=0;slot<2;slot++)
    {
     var go=new GameObject("team");go.SetActive(false);var team=go.AddComponent<NorthPoleTeam>();NorthPoleTeam.Players[slot]=team;Set(team,"Slot",slot);
     bool dwarf=(pair & (1<<slot))!=0;
     if(dwarf)Set(team,"Dwarf",go.AddComponent<DarkElfIndustry>());else Set(team,"Santa",go.AddComponent<SantaPlayer>());
    }
    for(int local=0;local<2;local++)
    {
     var role=typeof(NorthPoleNetwork).GetField("role",Flags);role.SetValue(network,Enum.Parse(role.FieldType,local==0?"Host":"Client"));
     camera.FollowLocalCommander();Check((Transform)typeof(NorthPoleRtsCamera).GetField("followedTarget",Flags).GetValue(camera)==NorthPoleTeam.Players[local].Commander,"follow me pair="+pair+" slot="+local);
     camera.FollowOpponent();Check((Transform)typeof(NorthPoleRtsCamera).GetField("followedTarget",Flags).GetValue(camera)==NorthPoleTeam.Players[1-local].Commander,"follow opponent pair="+pair+" slot="+local);
    }
    foreach(var team in NorthPoleTeam.Players)Object.DestroyImmediate(team.gameObject);
   }
   typeof(NorthPoleNetwork).GetField("instance",Flags).SetValue(null,null);NorthPoleTeam.Players[0]=NorthPoleTeam.Players[1]=null;
   Object.DestroyImmediate(networkObject);Object.DestroyImmediate(cameraObject);
   Debug.Log("CLIENT_PRESENTATION_ALL_OK assertions="+checks);
  }
  catch(Exception error){Debug.LogException(error);throw;}
  finally{if(Array.Exists(setup,s=>s.isLoaded && !string.IsNullOrEmpty(s.path)))EditorSceneManager.RestoreSceneManagerSetup(setup);}
 }
}
#endif

