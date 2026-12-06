// Verification only. Samples native blade surfaces in the actual working scene.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class DwarfWorkEvidence
{
 static readonly HashSet<DarkElfIndustry.Task> checkedTasks=new HashSet<DarkElfIndustry.Task>();
 static readonly List<string> results=new List<string>();
 static void Require(bool value,string why){if(!value)throw new Exception(why);}
 public static void Sample(DarkElfIndustry elf)
 {
  if(elf.Progress<.22f||checkedTasks.Contains(elf.CurrentTask))return;
  if(elf.CurrentTask!=DarkElfIndustry.Task.GatherWood&&elf.CurrentTask!=DarkElfIndustry.Task.MineStone&&elf.CurrentTask!=DarkElfIndustry.Task.MineCoal)return;
  var body=elf.GetComponent<CharacterController>();Vector3 target;
  if(elf.CurrentTask==DarkElfIndustry.Task.GatherWood)
  {
   var tree=(HarvestableTree)typeof(DarkElfIndustry).GetField("tree",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(elf);
   Require(tree!=null,"Working tree missing");target=tree.transform.position;
   float distance=Vector3.ProjectOnPlane(elf.transform.position-target,Vector3.up).magnitude;
   Require(distance<2.2f,"Tree work still too far away: "+distance);
   var trunk=tree.GetComponent<CapsuleCollider>();Require(!Physics.GetIgnoreCollision(body,trunk),"Worker ignores trunk");Require(!Physics.ComputePenetration(body,body.transform.position,body.transform.rotation,trunk,trunk.transform.position,trunk.transform.rotation,out var _,out var _),"Worker embedded in trunk");
   foreach(var branch in tree.transform.Find("Branch collisions").GetComponentsInChildren<Collider>())
   {Require(Physics.GetIgnoreCollision(body,branch),"Target foliage blocks close work");Require(!Physics.GetIgnoreCollision(SnowmanEnemyGame.Instance.Player.GetComponent<CharacterController>(),branch),"Santa foliage collision changed");}
   results.Add("Tree root distance "+distance+"; trunk/Santa collisions retained");
  }
  else
  {
   var mine=elf.CurrentTask==DarkElfIndustry.Task.MineStone?elf.StoneMine:elf.CoalMine;
   target=mine.MiningTarget;
   float distance=Vector3.ProjectOnPlane(elf.transform.position-target,Vector3.up).magnitude;
   Require(distance<1,"Mine work still too far from facade: "+distance);
   var box=mine.GetComponentInChildren<BoxCollider>();
   Require(!Physics.ComputePenetration(body,body.transform.position,body.transform.rotation,box,box.transform.position,box.transform.rotation,out var _,out var _),"Worker embedded in mine");
   results.Add(elf.CurrentTask+" facade gap "+distance+"; completed collision retained");
  }
  checkedTasks.Add(elf.CurrentTask);RenderWork(elf,target,elf.CurrentTask.ToString());
  if(elf.CurrentTask==DarkElfIndustry.Task.GatherWood)EscapeFromTree(elf);
  File.WriteAllText("dwarf-work-evidence.txt",string.Join("\n",results));
 }
 static void EscapeFromTree(DarkElfIndustry elf)
 {
  var tree=(HarvestableTree)typeof(DarkElfIndustry).GetField("tree",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(elf);
  var branches=tree.transform.Find("Branch collisions").GetComponentsInChildren<Collider>();
  var player=SnowmanEnemyGame.Instance.Player;var controller=player.GetComponent<CharacterController>();var saved=player.transform.position;
  controller.enabled=false;player.transform.position=elf.transform.position+Vector3.left*3;controller.enabled=true;Physics.SyncTransforms();
  bool released=false;
  for(int i=0;i<150&&Vector3.ProjectOnPlane(elf.transform.position-player.transform.position,Vector3.up).magnitude<16;i++)
  {elf.Tick(.05f);Physics.SyncTransforms();if(branches.All(c=>!Physics.GetIgnoreCollision(elf.GetComponent<CharacterController>(),c)))released=true;}
  Require(Vector3.ProjectOnPlane(elf.transform.position-player.transform.position,Vector3.up).magnitude>=16,"Close-tree evasion trapped worker");
  Require(released,"Target foliage collision not restored after leaving tree");
  controller.enabled=false;player.transform.position=saved;controller.enabled=true;Physics.SyncTransforms();
  results.Add("Escaped from close tree work; target foliage collision restored after leaving its bounds");
 }
 static void RenderWork(DarkElfIndustry elf,Vector3 target,string name)
 {
  var raw=AssetDatabase.LoadAssetAtPath<GameObject>(EvilDwarfImport.PrefabPath);var model=UnityEngine.Object.Instantiate(raw,elf.transform.position,elf.transform.rotation);model.transform.localScale=elf.transform.localScale;
  var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Characters/EvilDwarf/DarkElfAnimations/DarkElfBuildMine.anim");
  var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();var baked=new Mesh();
  var original=elf.GetComponentInChildren<SkinnedMeshRenderer>();original.enabled=false;
  var headIds=new List<int>();var idsLeft=new List<int>();var idsRight=new List<int>();var shaftTop=new List<int>();var shaftBottom=new List<int>();var weights=skin.sharedMesh.boneWeights;
  using(var r=new BinaryReader(File.OpenRead("Assets/Characters/EvilDwarf/Source/EvilDwarf.restpose")))
   for(int i=0;i<r.BaseStream.Length/12;i++){float x=r.ReadSingle(),y=r.ReadSingle(),z=r.ReadSingle();if(weights[i].boneIndex0==21&&weights[i].weight0>.98f){var p=new Vector3(x,y,z);if(y>.20f&&(y>.285f||Vector3.ProjectOnPlane(p-new Vector3(.269f,.28f,.087f),EvilDwarfRigRepair.ShaftAxis).magnitude>.03f))headIds.Add(i);if(y>.34f&&y<.46f&&x>.17f){if(x<.25f)idsLeft.Add(i);if(x>.31f)idsRight.Add(i);}if(y>.22f&&y<.26f&&x>.25f&&x<.31f)shaftTop.Add(i);if(y>-.15f&&y<-.05f&&x>.3f)shaftBottom.Add(i);}}
  Vector3[] points=new Vector3[2];Vector3 width=Vector3.zero,shaft=Vector3.zero;
  for(int sample=0;sample<2;sample++)
  {
   clip.SampleAnimation(model,clip.length*(.10f+sample*.02f));skin.BakeMesh(baked,true);var vertices=baked.vertices;
   Func<List<int>,Vector3> average=ids=>ids.Aggregate(Vector3.zero,(sum,i)=>sum+skin.transform.TransformPoint(vertices[i]))/ids.Count;
   var left=average(idsLeft);var right=average(idsRight);points[sample]=(left+right)*.5f;
   if(sample==0){width=(right-left).normalized;shaft=(average(shaftTop)-average(shaftBottom)).normalized;}
  }
  var velocity=(points[1]-points[0]).normalized;float flat=Mathf.Abs(Vector3.Dot(Vector3.Cross(shaft,width).normalized,velocity));
  results.Add(name+" blade-face normal vs swing "+flat+" (0=edge-leading, 1=flat-face leading)");Require(flat<.35f,"Axe still leads with broad face "+flat);
  Transform targetRoot;
  if(elf.CurrentTask==DarkElfIndustry.Task.GatherWood)targetRoot=((HarvestableTree)typeof(DarkElfIndustry).GetField("tree",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(elf)).transform;
  else targetRoot=(elf.CurrentTask==DarkElfIndustry.Task.MineStone?elf.StoneMine:elf.CoalMine).transform;
  var surfaces=new List<MeshCollider>();
  foreach(var filter in targetRoot.GetComponentsInChildren<MeshFilter>())
  {
   if(filter.name!="Trunk"&&filter.name!="Supplied mesh")continue;
   var surface=new GameObject("Inspection surface");surface.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);surface.transform.localScale=filter.transform.lossyScale;var collider=surface.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;surfaces.Add(collider);
  }
  Require(surfaces.Count>0,"No real target surface to inspect");
  Physics.SyncTransforms();float minRadius=float.PositiveInfinity;Vector3 closest=Vector3.zero;int contacts=0;var edgeIds=headIds.ToArray();Vector3[] previous=null;
  for(int sample=0;sample<=64;sample++)
  {
   clip.SampleAnimation(model,clip.length*sample/64f);skin.BakeMesh(baked,true);var vertices=baked.vertices;var current=edgeIds.Select(i=>skin.transform.TransformPoint(vertices[i])).ToArray();
   foreach(var point in current){float radius=Vector3.ProjectOnPlane(point-target,Vector3.up).magnitude;if(radius<minRadius){minRadius=radius;closest=point;}}
   if(previous!=null)for(int i=0;i<current.Length;i++)
   {
    var delta=current[i]-previous[i];if(delta.sqrMagnitude<.0000001f)continue;
    if(surfaces.Any(surface=>surface.Raycast(new Ray(previous[i],delta.normalized),out var _,delta.magnitude+.005f)))contacts++;
   }
   previous=current;
  }
  if(contacts==0){
   var upper=skin.bones.First(b=>b.name=="mixamorig:RightArm");var fore=skin.bones.First(b=>b.name=="mixamorig:RightForeArm");
   foreach(float arm in new[]{-20f,-10f,0f,10f,20f})foreach(float elbow in new[]{-20f,-10f,0f,10f,20f}){
    Vector3[] last=null;int hits=0;float closestRadius=float.PositiveInfinity;
    for(int sample=0;sample<=64;sample++){
     clip.SampleAnimation(model,clip.length*sample/64f);upper.rotation=Quaternion.AngleAxis(arm,model.transform.right)*upper.rotation;fore.rotation=Quaternion.AngleAxis(elbow,model.transform.right)*fore.rotation;
     skin.BakeMesh(baked,true);var verts=baked.vertices;var current=edgeIds.Select(i=>skin.transform.TransformPoint(verts[i])).ToArray();
     foreach(var point in current)closestRadius=Mathf.Min(closestRadius,Vector3.ProjectOnPlane(point-target,Vector3.up).magnitude);
     if(last!=null)for(int i=0;i<current.Length;i++){var delta=current[i]-last[i];if(delta.sqrMagnitude>.0000001f&&surfaces.Any(s=>s.Raycast(new Ray(last[i],delta.normalized),out var _,delta.magnitude+.005f)))hits++;}
     last=current;
    }
    results.Add($"SCAN arm {arm}, elbow {elbow}, hits {hits}, closest {closestRadius}");
   }
  }
  foreach(var surface in surfaces)UnityEngine.Object.DestroyImmediate(surface.gameObject);
  results.Add(name+" actual blade-edge / visible target-mesh sweep contacts "+contacts+"; closest head to target horizontal "+minRadius+"; relative "+(closest-target)+"; actor-local "+elf.transform.InverseTransformPoint(closest)+"; facing "+elf.transform.eulerAngles);
  File.WriteAllText("dwarf-work-evidence.txt",string.Join("\n",results));
  Require(contacts>0,"Axe misses actual visible surface: "+name);
  var foliage=HarvestableTree.Trees.Where(t=>t!=null).SelectMany(t=>t.GetComponentsInChildren<Renderer>()).Where(r=>r.name!="Trunk").Select(r=>(renderer:r,wasEnabled:r.enabled)).ToArray();
  foreach(var part in foliage)part.renderer.enabled=false;
  foreach(float phase in new[]{0f,.25f,.75f})
  {
   clip.SampleAnimation(model,clip.length*phase);skin.BakeMesh(baked,true);
   var pose=new GameObject("Frozen working pose");pose.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);pose.transform.localScale=skin.transform.lossyScale;pose.AddComponent<MeshFilter>().sharedMesh=baked;pose.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;skin.enabled=false;
   var focus=(elf.transform.position+target)*.5f+Vector3.up*1.25f;
   foreach(int view in new[]{0,1})
   {
    var camera=new GameObject("Work check camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=2.6f;camera.transform.position=focus+elf.transform.rotation*(view==0?new Vector3(6,3,-4):new Vector3(5,2,3));camera.transform.LookAt(focus);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.17f,.22f);var rt=new RenderTexture(1100,900,24);camera.targetTexture=rt;ShaderUtil.allowAsyncCompilation=false;for(int i=0;i<8;i++)camera.Render();RenderTexture.active=rt;var image=new Texture2D(1100,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1100,900),0,0);image.Apply();Directory.CreateDirectory("CloseWorkPreviews");File.WriteAllBytes("CloseWorkPreviews/"+name+"-"+phase+"-"+view+".png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(camera.gameObject);
   }
   skin.enabled=true;UnityEngine.Object.DestroyImmediate(pose);
  }
  foreach(var part in foliage)part.renderer.enabled=part.wasEnabled;
  original.enabled=true;UnityEngine.Object.DestroyImmediate(baked);UnityEngine.Object.DestroyImmediate(model);
 }
}

