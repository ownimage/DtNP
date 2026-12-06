// Verification only: copy to an isolated project's Assets/Editor.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad] public static class MinimapViewportChecks
{
    const string Active="MinimapViewportActive", Index="MinimapViewportScene";
    static bool done;
    static double start;
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static MinimapViewportChecks(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/Verify Minimap Viewport")]
    public static void Run(){SessionState.SetBool(Active,true);SessionState.SetInt(Index,0);Next();}
    static void Next(){done=false;start=EditorApplication.timeSinceStartup;EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(Index,0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Late(NorthPoleRtsCamera c)=>typeof(NorthPoleRtsCamera).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);
    static void Tick()
    {
        if(!SessionState.GetBool(Active,false))return;
        try {
            if(start==0)start=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-start>180)throw new Exception("timeout");
            if(done&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetInt(Index,1);Next();return;}
            if(done||!EditorApplication.isPlaying||Time.timeSinceLevelLoad<2)return;
            var view=Camera.main;var camera=view.GetComponent<NorthPoleRtsCamera>();var map=view.GetComponent<NorthPoleMinimap>();
            Check(camera!=null&&map!=null,"runtime camera/minimap present");
            int count=0;float oldAspect=view.aspect;
            foreach(float aspect in new[]{16f/9,21f/9,4f/3})
            foreach(float pitch in new[]{20f,55f,85f})
            foreach(float yaw in new[]{0f,45f,90f,180f,270f,359f})
            foreach(float zoom in new[]{2f,24f,80f}) {
                camera.Rotate(yaw-camera.Yaw);camera.Orbit(new Vector2(0,(camera.Pitch-pitch)*4));camera.SetZoom(zoom);Late(camera);view.aspect=aspect;
                Vector2 top;
                Check(map.TryViewportMapPoint(new Vector2(.5f,1),out top),"top-centre plane intersection");
                var plane=new Plane(Vector3.up,camera.Focus);var ray=view.ViewportPointToRay(new Vector3(.5f,1,0));plane.Raycast(ray,out float distance);
                Check(Vector2.Distance(top,NorthPoleMinimap.WorldToMap(ray.GetPoint(distance)))<.00001f,"exact top-centre endpoint");
                Check(Vector2.Distance(map.CameraMapPosition,NorthPoleMinimap.WorldToMap(view.transform.position))<.00001f,"actual camera endpoint");
                Check(Vector2.Dot((top-map.CameraMapPosition).normalized,map.CameraMapHeading)>.9999f,"arrow points from camera to top centre");
                Vector2 a,b;map.TryViewportMapPoint(new Vector2(0,1),out a);map.TryViewportMapPoint(new Vector2(1,1),out b);
                Check(Vector2.Distance((a+b)*.5f,top)<.00001f,"arrow ends at midpoint of top screen edge");
                foreach(var corner in new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up}) {
                    Vector2 p;Check(map.TryViewportMapPoint(corner,out p),"screen corner intersection");
                    var world=NorthPoleMinimap.MapToWorld(p);world.y=camera.Focus.y;
                    // Only use the inverse inside the map; MapToWorld intentionally clamps.
                    if(p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1)Check(Vector2.Distance(view.WorldToViewportPoint(world),corner)<.0001f,"footprint corner projects to screen corner");
                }
                count++;
            }
            view.aspect=oldAspect;
            camera.LookAtWorld(new Vector3(180,0,-180));Late(camera);Check(!camera.FollowingSanta&&map.CameraMapHeading.sqrMagnitude>.99f,"free pan indicator");
            Check(camera.FollowEvilDwarf(),"dwarf follow available");Late(camera);Check(camera.FollowingEvilDwarf&&map.CameraMapHeading.sqrMagnitude>.99f,"dwarf follow indicator");
            camera.Recenter();camera.Rotate(45-camera.Yaw);camera.Orbit(new Vector2(0,(camera.Pitch-55)*4));camera.SetZoom(24);Late(camera);
            Debug.Log("MINIMAP_VIEWPORT_PASS: "+Scenes[SessionState.GetInt(Index,0)]+" "+count+" projection poses; free pan and both follow modes");
            done=true;
            if(SessionState.GetInt(Index,0)==0)EditorApplication.ExitPlaymode();
            else {
                SessionState.SetBool(Active,false);SnowmanEnemyGame.Instance.EnemiesPaused=true;
                Directory.CreateDirectory("Logs");File.WriteAllText("Logs/minimap-viewport-result.txt","PASS: both Santa scenes, 162 projection poses each, 3 aspect ratios, all pitch/zoom extremes and 6 yaws, top-centre endpoint, screen corners, actual camera position, free pan and follow modes. Editor remains in Play for visual inspection.");
                Debug.Log("MINIMAP_VIEWPORT_ALL_OK");
            }
        }catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/minimap-viewport-result.txt",e.ToString());EditorApplication.Exit(1);}
    }
}
