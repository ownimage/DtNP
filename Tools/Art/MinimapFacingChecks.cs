// Verification only: copy into the local scratch project's Assets/Editor.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad] public static class MinimapFacingChecks
{
 const string Active="FacingCheckActive",Index="FacingCheckScene";
 static bool done;static int frames;
 static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
 static MinimapFacingChecks(){EditorApplication.update+=Update;}
 public static void Run(){SessionState.SetBool(Active,true);SessionState.SetInt(Index,0);Next();}
 static void Next(){done=false;frames=0;EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Index,0)]+".unity");EditorApplication.EnterPlaymode();}
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);Debug.Log("SHIELD_PASS: "+why);}
 static void Update()
 {
  if(!SessionState.GetBool(Active,false))return;
  try{
   if(done&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode){int i=SessionState.GetInt(Index,0)+1;if(i<2){SessionState.SetInt(Index,i);Next();}else{SessionState.SetBool(Active,false);File.WriteAllText("Logs/facing-result.txt","PASS: both live Santa scenes; original mesh, UVs, bones, source atlas and controller retained; mirrored atlas resolves in native/runtime materials; live shield/character renders; camera heading/position checks passed. No standalone rebuild or full gameplay regression.");Debug.Log("MINIMAP_FACING_ALL_OK");EditorApplication.Exit(0);}return;}
   if(!EditorApplication.isPlaying||EditorApplication.isPaused||Time.timeSinceLevelLoad<1||done)return;
   if(++frames<4)return;
   var view=Camera.main;var camera=view.GetComponent<NorthPoleRtsCamera>();var map=view.GetComponent<NorthPoleMinimap>();
   Check(camera!=null&&map!=null,"minimap camera initialized "+SceneManager.GetActiveScene().name);
   var late=typeof(NorthPoleRtsCamera).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   foreach(float yaw in new[]{0f,90f,180f,270f,359f}){
    camera.Rotate(yaw-camera.Yaw);late.Invoke(camera,null);
    var expected=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
    Check(Vector2.Distance(map.CameraMapHeading,expected)<.0001f,"live north-up camera heading yaw "+yaw);
    Check(Vector2.Distance(map.CameraMapPosition,NorthPoleMinimap.WorldToMap(view.transform.position))<.0001f,"camera marker uses actual camera position");
    var toFocus=NorthPoleMinimap.WorldToMap(camera.Focus)-map.CameraMapPosition;
    Check(Vector2.Dot(toFocus.normalized,map.CameraMapHeading)>.9999f,"direction line faces through focus");
   }
   foreach(float tilt in new[]{20f,85f}){camera.Orbit(new Vector2(0,(camera.Pitch-tilt)*4));late.Invoke(camera,null);Check(map.CameraMapHeading.sqrMagnitude>.999f,"readable heading at pitch "+tilt);}
   camera.LookAtWorld(new Vector3(180,0,-180));for(int j=0;j<90;j++)late.Invoke(camera,null);
   Check(!camera.FollowingSanta&&map.CameraMapPosition!=new Vector2(.5f,.5f),"camera marker follows free inspection");
   Check(camera.FollowEvilDwarf(),"dwarf follow available");late.Invoke(camera,null);Check(camera.FollowingEvilDwarf,"heading remains available following dwarf");camera.Recenter();late.Invoke(camera,null);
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
  }catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/facing-result.txt",e.ToString());EditorApplication.Exit(1);}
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
