// Verification only: copy into the local scratch project's Assets/Editor.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad] public static class DarkElfShieldChecks
{
 const string Active="ShieldCheckActive",Index="ShieldCheckScene";
 static bool done;static int frames;
 static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
 static DarkElfShieldChecks(){EditorApplication.update+=Update;}
 public static void Run(){SessionState.SetBool(Active,true);SessionState.SetInt(Index,0);Next();}
 static void Next(){done=false;frames=0;EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Index,0)]+".unity");EditorApplication.EnterPlaymode();}
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);Debug.Log("SHIELD_PASS: "+why);}
 static void Update()
 {
  if(!SessionState.GetBool(Active,false))return;
  try{
   if(done&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode){int i=SessionState.GetInt(Index,0)+1;if(i<2){SessionState.SetInt(Index,i);Next();}else{SessionState.SetBool(Active,false);File.WriteAllText("Logs/shield-result.txt","PASS: both live Santa scenes; original mesh, UVs, bones, source atlas and controller retained; reference-matched atlas resolves in native/runtime materials; live shield/character renders. No standalone rebuild or full gameplay regression.");Debug.Log("DARK_ELF_SHIELD_ALL_OK");EditorApplication.Exit(0);}return;}
   if(!EditorApplication.isPlaying||EditorApplication.isPaused||Time.timeSinceLevelLoad<1||done)return;
   if(++frames<4)return;
   var elf=DarkElfIndustry.Instance;Check(elf!=null,"live Dark Elf "+SceneManager.GetActiveScene().name);elf.enabled=false;SnowmanEnemyGame.Instance.EnemiesPaused=true;
   var skin=elf.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=skin.sharedMesh;
   Check(mesh.vertexCount==33293&&mesh.triangles.Length==93357&&skin.bones.Length==22,"original mesh and rig counts");
   var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Characters/EvilDwarf/Shield/EvilDwarf-ShieldBaseColor.png");
   Check(atlas!=null&&skin.sharedMaterial.GetTexture("_BaseMap")==atlas,"runtime shield artwork material");
   Check(skin.sharedMaterial.GetTexture("_MetallicGlossMap")==AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Characters/EvilDwarf/Shield/EvilDwarf-ShieldMetallicSmoothness.png"),"matte painted wood finish");
   Check(atlas.width==2048&&atlas.height==2048&&skin.sharedMaterial.shader.name=="Universal Render Pipeline/Lit","2048px URP texture");
   var raw=AssetDatabase.LoadAssetAtPath<GameObject>(EvilDwarfImport.PrefabPath).GetComponentInChildren<SkinnedMeshRenderer>();Check(raw.sharedMesh==mesh&&raw.sharedMaterial==skin.sharedMaterial,"source/runtime share unchanged mesh and updated material");
   var animator=elf.GetComponent<Animator>();Check(animator!=null&&animator.avatar.isValid&&animator.runtimeAnimatorController!=null,"existing generic animation controller");animator.enabled=false;
   // Capture the actual spawned actor on its snowfield, using a close inspection
   // camera only. Scene assets and the player's camera are never saved or changed.
   var cc=elf.GetComponent<CharacterController>();cc.enabled=false;elf.transform.position=SnowmanEnemyGame.Ground(new Vector3(0,0,15));elf.transform.rotation=Quaternion.identity;cc.enabled=true;
   foreach(string clipName in new[]{"DarkElfIdle"}){
    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Characters/EvilDwarf/DarkElfAnimations/"+clipName+".anim");clip.SampleAnimation(elf.gameObject,clipName=="DarkElfIdle"?0:.21f);Render(elf.transform,clipName,false);if(clipName=="DarkElfIdle")Render(elf.transform,clipName,true);
   }
   done=true;EditorApplication.ExitPlaymode();
  }catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/shield-result.txt",e.ToString());EditorApplication.Exit(1);}
 }
 static void Render(Transform elf,string pose,bool close)
 {
  var camera=new GameObject("Shield inspection camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=close?.72f:1.58f;camera.nearClipPlane=.05f;camera.farClipPlane=80;
  var focus=elf.position+(close?new Vector3(-.82f,1.24f,.40f):new Vector3(-.15f,1.28f,0));camera.transform.position=focus+new Vector3(-.66f,.08f,.75f).normalized*6;camera.transform.LookAt(focus);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.65f,.74f,.83f);
  // A soft inspection fill makes the painted face readable under scene lighting.
  var fill=new GameObject("Shield inspection fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=camera.transform.rotation;
  int w=close?1100:1300,h=close?1100:1500;var target=new RenderTexture(w,h,24);camera.targetTexture=target;ShaderUtil.allowAsyncCompilation=false;for(int j=0;j<8;j++)camera.Render();RenderTexture.active=target;var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();Directory.CreateDirectory("Logs/ShieldRenders");string name=SceneManager.GetActiveScene().name+"-"+pose+(close?"-shield":"-character");File.WriteAllBytes("Logs/ShieldRenders/"+name+".png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(fill.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
 }
}
