#if UNITY_EDITOR
// Scratch Assets/Scripts only. Recreates snapshot bursts in one rendered-frame time slice.
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
public static class LowFrameRateChecks
{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static int checks;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;Debug.Log("LOW_FPS_OK "+message);}
 static byte[] Capture(NorthPoleWorldSync w){using var s=new MemoryStream();using var b=new BinaryWriter(s);w.Capture(b);return s.ToArray();}
 static void Apply(NorthPoleWorldSync w,byte[] bytes){using var s=new MemoryStream(bytes);using var r=new BinaryReader(s);w.Apply(r);Check(s.Position==s.Length,"complete snapshot");}
 static void Tick(NorthPolePixieFlight flight,NorthPoleWorldSync client,float dt){typeof(NorthPolePixieFlight).GetMethod("Present",F).Invoke(flight,new object[]{Time.unscaledTime,dt});typeof(NorthPoleWorldSync).GetMethod("Interpolate",F,null,new[]{typeof(float)},null).Invoke(client,new object[]{dt});}
 public static void VerifyAll(){Verify();ClientPresentationChecks.Run();}
 public static void Reproduce()=>Run(false);
 public static void Verify()=>Run(true);
 static void Run(bool fixedCode)
 {
  var setup=EditorSceneManager.GetSceneManagerSetup();
  try
  {
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var pixie=Object.Instantiate(Resources.Load<GameObject>("Christmas/Pixie"));pixie.name="Roaming Pixie";pixie.transform.position=Vector3.zero;
   var mover=GameObject.CreatePrimitive(PrimitiveType.Cube);mover.name="Network test mover";
   using var host=new NorthPoleWorldSync(Resources.Load<NorthPoleNetworkAssets>("NorthPoleNetworkAssets"),false);
   var initial=Capture(host);var packets=new byte[6][];
   for(int i=0;i<packets.Length;i++)
   {
    foreach(var actor in new[]{pixie,mover}){actor.transform.position=Vector3.right*(i+1)*5;actor.transform.rotation=Quaternion.Euler(0,(i+1)*10,0);actor.transform.localScale=Vector3.one*(1+(i+1)*.1f);}
    packets[i]=Capture(host);
   }
   Object.DestroyImmediate(pixie);Object.DestroyImmediate(mover);
   using var client=new NorthPoleWorldSync(Resources.Load<NorthPoleNetworkAssets>("NorthPoleNetworkAssets"),true);
   Apply(client,initial);
   var flight=Object.FindAnyObjectByType<NorthPolePixieFlight>();var other=GameObject.Find("Network test mover");
   for(int frame=0;frame<3;frame++)
   {
    Apply(client,packets[frame*2]);Apply(client,packets[frame*2+1]);
    if(fixedCode){Tick(flight,client,1f/6);}
    else{typeof(NorthPolePixieFlight).GetMethod("LateUpdate",F).Invoke(flight,null);client.Interpolate();}
    float expected=fixedCode?(frame+1)*10:0;
    Check(Mathf.Abs(flight.transform.position.x-expected)<.001f,"pixie burst frame="+frame);
    Check(Mathf.Abs(other.transform.position.x-expected)<.001f,"generic mover burst frame="+frame);
    if(fixedCode)
    {
     Check(Quaternion.Angle(flight.transform.rotation,Quaternion.Euler(0,(frame+1)*20,0))<.01f,"pixie rotation");
     Check(Mathf.Abs(other.transform.localScale.x-(1+(frame+1)*.2f))<.001f,"generic scale");
    }
   }
   if(fixedCode)
   {
    Apply(client,packets[0]);Tick(flight,client,1f/60);
    Check(flight.transform.position.x>5 && flight.transform.position.x<30,"pixie high-FPS smoothing");
    Check(other.transform.position.x>5 && other.transform.position.x<30,"generic high-FPS smoothing");
   }
   Debug.Log((fixedCode?"LOW_FPS_FIXED":"LOW_FPS_FREEZE_REPRODUCED")+" assertions="+checks);
  }
  finally{if(Array.Exists(setup,s=>s.isLoaded && !string.IsNullOrEmpty(s.path)))EditorSceneManager.RestoreSceneManagerSetup(setup);}
 }
}
#endif

