using System;
using System.Reflection;
using System.IO;
using UnityEditor;
using UnityEngine;
public static class PixieChecks
{
 static void Check(bool ok,string name) { if (!ok) throw new Exception(name); Debug.Log("PIXIE_CHECK " + name); }
 static object Call(object o,string method, params object[] args) => o.GetType().GetMethod(method).Invoke(o,args);
 static object Field(object o,string name) => o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
 public static void Run()
 {
  ChristmasModelImport.BuildPixie();
  var prefab=Resources.Load<GameObject>("Christmas/Pixie");Check(prefab!=null,"native prefab");
  Check(prefab.GetComponentsInChildren<MeshCollider>().Length>0,"supplied collision");
  var type=typeof(NorthPoleHome).Assembly.GetType("NorthPoleCharacterViewer");
  var viewer=Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.Public,null,new object[]{null,null,new Material(Shader.Find("Universal Render Pipeline/Lit")),0,null,prefab,false,null,false,false,true},null);
  Call(viewer,"Open"); var reel=Field(viewer,"christmas");var model=(GameObject)Field(reel,"model");
  var left=model.transform.Find("Model/LeftWing");var right=model.transform.Find("Model/RightWing");
  Call(reel,"Advance",.07f);Check(Quaternion.Angle(left.localRotation,Quaternion.identity)>10,"left wing beat");Check(Quaternion.Angle(right.localRotation,Quaternion.identity)>10,"right wing beat");
  var pos=model.transform.localPosition;var rot=left.localRotation;
  type.GetProperty("Frozen").SetValue(viewer,true);
  for(int i=0;i<30;i++)Call(reel,"Advance",.1f);
  Check(model.transform.localPosition==pos && left.localRotation==rot,"freeze pose and translation");
  var cam=(Camera)Field(viewer,"camera");var before=cam.transform.position;
  Call(viewer,"ZoomBy",.8f);Call(viewer,"Recenter");Call(viewer,"UpdateView");
  Check(cam.transform.position!=before && left.localRotation==rot,"camera moves while frozen");
  foreach(var c in model.GetComponentsInChildren<Collider>())Check(!c.enabled,"preview collision disabled");
  type.GetProperty("Frozen").SetValue(viewer,false);Call(reel,"Advance",.07f);Check(left.localRotation!=rot,"resume flight");
  Call(viewer,"Restart");Check(!(bool)type.GetProperty("Frozen").GetValue(viewer),"restart unfreezes");
  type.GetField("portraitReady",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(viewer,true);
  Call(viewer,"Close");Check(!model.activeSelf,"close hides model");Call(viewer,"Open");Check(model.activeSelf,"reopen restores model");
  var rt=new RenderTexture(900,900,24);cam.targetTexture=rt;
  for(int i=0;i<4;i++)cam.Render();RenderTexture.active=rt;var tex=new Texture2D(900,900);tex.ReadPixels(new Rect(0,0,900,900),0,0);tex.Apply();File.WriteAllBytes("pixie-unity.png",tex.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;
  Call(viewer,"Dispose");Debug.Log("PIXIE_ALL_OK");
 }
}

