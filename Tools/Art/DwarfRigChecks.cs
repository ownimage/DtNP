// Verification only. Copy into a local scratch project's Assets/Editor.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class DwarfRigChecks
{
 public static void Before(){Inspect(false);}
 public static void Build(){EvilDwarfImport.Build();DarkElfIndustryAssets.Build();Inspect(true);}
 static void Inspect(bool repaired)
 {
  try {
   Directory.CreateDirectory("Logs/RigRenders");
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(DarkElfIndustryAssets.Prefab));
   actor.GetComponent<DarkElfIndustry>().enabled=false;actor.GetComponent<Animator>().enabled=false;
   actor.transform.localScale=Vector3.one*(2.55f/1.8f);
   var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
   var hand=skin.bones.First(b=>b.name=="mixamorig:RightHand");
   var forearm=skin.bones.First(b=>b.name=="mixamorig:RightForeArm");
   if(repaired)CheckRig(actor,skin,hand);
   Debug.Log("HAND "+hand.position+" FOREARM "+forearm.position+" local "+hand.localRotation+" hand axes "+hand.right+" "+hand.up+" "+hand.forward);
   var light=new GameObject("Light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(35,-35,0);
   RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.68f,.75f);
   string prefix=repaired?"after":"before";
   for(int i=0;i<4;i++)Render(prefix+"-hand-"+i,hand.position+Vector3.down*.08f,Quaternion.Euler(0,i*90+30,0)*new Vector3(0,.3f,4),.36f);
   Render(prefix+"-body",Vector3.up*1.3f,new Vector3(-3,.5f,6),1.6f);
   foreach(string name in new[]{"DarkElfIdle","DarkElfRun","DarkElfBuildMine"}){
    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Characters/EvilDwarf/DarkElfAnimations/"+name+".anim");
    for(int i=0;i<4;i++){
     clip.SampleAnimation(actor,clip.length*i/4f);
     if(name=="DarkElfBuildMine"){
      Render(prefix+"-work-"+i,Vector3.up*1.3f,new Vector3(3,.5f,6),1.9f);
      Render(prefix+"-work-hand-"+i,hand.position,new Vector3(3,1,4),.42f);
     }
    }
   }
   AssetDatabase.SaveAssets();Debug.Log("DWARF_RIG_INSPECTION_OK");EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
 static void Require(bool value,string why){if(!value)throw new Exception(why);Debug.Log("RIG_PASS: "+why);}
 static void CheckRig(GameObject actor,SkinnedMeshRenderer skin,Transform hand)
 {
  var mesh=skin.sharedMesh;var weights=mesh.boneWeights;var left=skin.bones.First(b=>b.name=="mixamorig:LeftHand");
  Require(mesh.vertexCount==33653 && mesh.triangles.Length==95469,"source geometry plus four closed fingers");
  Require(weights.All(w=>Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)<.0001f),"normalized skin weights");
  var ids=new System.Collections.Generic.List<int>();
  using(var r=new BinaryReader(File.OpenRead("Assets/Characters/EvilDwarf/Source/EvilDwarf.restpose")))
   for(int i=0;i<33293;i++){var p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());if(EvilDwarfRigRepair.IsShield(p))ids.Add(i);}
  Require(ids.All(i=>weights[i].boneIndex0==15&&weights[i].weight0==1),"complete calibrated shield uses a single rigid attachment");
  Require(Enumerable.Range(33293,360).All(i=>weights[i].boneIndex0==21&&weights[i].weight0==1),"four fingers rigidly follow the closed grip");
  Require(skin.bones.Length==22 && skin.bones.All(b=>b!=null&&b.IsChildOf(actor.transform)),"22 valid original bones");
  var baked=new Mesh();skin.BakeMesh(baked,true);var reference=baked.vertices;
  var expected=ids.Select(i=>left.InverseTransformPoint(skin.transform.TransformPoint(reference[i]))).ToArray();
  var wrist=hand.localRotation;float maxError=0,maxWrist=0;
  foreach(string name in new[]{"DarkElfIdle","DarkElfRun","DarkElfBuildMine"}){
   var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Characters/EvilDwarf/DarkElfAnimations/"+name+".anim");
   Require(AnimationUtility.GetCurveBindings(clip).All(b=>actor.transform.Find(b.path)!=null),"valid animation paths "+name);
   for(int sample=0;sample<=96;sample++){
    clip.SampleAnimation(actor,clip.length*sample/96f);skin.BakeMesh(baked,true);var points=baked.vertices;
    RequireFinite(points);
    for(int j=0;j<ids.Count;j++)maxError=Mathf.Max(maxError,Vector3.Distance(expected[j],left.InverseTransformPoint(skin.transform.TransformPoint(points[ids[j]]))));
    maxWrist=Mathf.Max(maxWrist,Quaternion.Angle(wrist,hand.localRotation));
   }
  }
  Require(maxError<.00001f,"rigid shield through 291 idle/run/chop samples; maximum bone-local error "+maxError);
  Require(maxWrist<.06f,"source wrist-to-forearm rotation retained in every pose; maximum angle "+maxWrist);
  var animator=actor.GetComponent<Animator>();animator.enabled=true;animator.Rebind();animator.Update(0);animator.SetFloat("Speed",12);animator.Update(.2f);animator.Update(.2f);Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Running"),"live run transition");animator.SetBool("Working",true);animator.Update(.2f);animator.Update(.2f);Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Building and mining"),"live work transition");animator.enabled=false;
  AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Characters/EvilDwarf/DarkElfAnimations/DarkElfIdle.anim").SampleAnimation(actor,0);
  UnityEngine.Object.DestroyImmediate(baked);
  File.WriteAllText("Logs/rig-result.txt",$"PASS: four closed fingers and retained thumb; 22 bones; normalized weights; 291 clip poses; rigid shield maximum bone-local error {maxError}; source wrist angle maximum {maxWrist}; live run/work transitions. Direct renders saved separately. No standalone build.");
 }
 static void RequireFinite(Vector3[] points){if(points.Any(p=>!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z)))throw new Exception("Non-finite posed mesh");}
 static void Render(string name,Vector3 focus,Vector3 offset,float size)
 {
  var camera=new GameObject("Preview camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=size;camera.nearClipPlane=.01f;camera.farClipPlane=50;camera.transform.position=focus+offset;camera.transform.LookAt(focus);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.2f,.25f,.32f);
  var target=new RenderTexture(1000,1000,24);camera.targetTexture=target;ShaderUtil.allowAsyncCompilation=false;for(int i=0;i<8;i++)camera.Render();RenderTexture.active=target;var image=new Texture2D(1000,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1000,1000),0,0);image.Apply();File.WriteAllBytes("Logs/RigRenders/"+name+".png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(camera.gameObject);
 }
}
