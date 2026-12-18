// Scratch Editor only. Render the native building materials under gameplay twilight.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class BuildingGlowChecks
{
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);Debug.Log("BUILDING_GLOW_OK "+label);}
 public static void Run()
 {
  try{
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   ShaderUtil.allowAsyncCompilation=false;
   string[] materials={"Assets/BaseBuilding/Frost/Igloo windows.mat","Assets/BaseBuilding/Frost/Igloo festive bulbs.mat","Assets/ImportedChristmas/Gingerbread_house/Gingerbread_house.mat","Assets/ImportedChristmas/Santas_Workshop/Santas_Workshop.mat"};
   foreach(var path in materials){var mat=AssetDatabase.LoadAssetAtPath<Material>(path);Check(mat!=null && mat.IsKeywordEnabled("_EMISSION") && mat.GetTexture("_EmissionMap")!=null && mat.GetColor("_EmissionColor").maxColorComponent>1,path);}
   var kit=Resources.Load<NorthPoleBaseKit>("NorthPoleBaseKit");
   var igloo=UnityEngine.Object.Instantiate(kit.igloo,new Vector3(-9,0,0),Quaternion.Euler(0,180,0));
   var house=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Christmas/Gingerbread_house"),Vector3.zero,Quaternion.Euler(0,180,0));
   var shop=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Christmas/Santas_Workshop"),new Vector3(10,0,0),Quaternion.Euler(0,180,0));
   foreach(var renderer in igloo.GetComponentsInChildren<MeshRenderer>())
    if(renderer.name=="Igloo dome course 2" || renderer.name=="Igloo dome course 4")Check(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"),renderer.name);
   var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.transform.localScale=Vector3.one*6;
   ground.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.85f,.92f,1)};
   var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;
   var camera=new GameObject("Camera").AddComponent<Camera>();camera.transform.position=new Vector3(23,22,-32);camera.transform.LookAt(new Vector3(1,2,0));camera.orthographic=true;camera.orthographicSize=18;camera.farClipPlane=500;
   NorthPoleTwilight.Apply(camera);
   var rt=new RenderTexture(1400,900,24,RenderTextureFormat.ARGBHalf);camera.targetTexture=rt;
   for(int i=0;i<8;i++)camera.Render();RenderTexture.active=rt;
   var png=new Texture2D(1400,900,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,1400,900),0,0);png.Apply();File.WriteAllBytes("building-glow.png",png.EncodeToPNG());
   Debug.Log("BUILDING_GLOW_ALL_OK");EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
}
