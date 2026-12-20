using UnityEngine;

// Logical 1080p coordinates shared by drawing, projection and world-input guards.
public static class NorthPoleGui
{
    public static float ScaleFor(int width,int height)=>Mathf.Max(.1f,Mathf.Min(width/1920f,height/1080f));
    public static float Scale=>ScaleFor(Screen.width,Screen.height)*Mathf.Clamp(NorthPoleUIInput.ScalePreference,.85f,1.5f);
    public static float Width=>Screen.width/Scale;
    public static float Height=>Screen.height/Scale;
    public static Vector2 MouseBottom=>(Vector2)NorthPoleInput.MousePosition/Scale;
    public static Vector2 Pointer
    {
        get
        {
            Vector2 point=NorthPoleInput.PointerPosition/Scale;
            return new Vector2(point.x,Height-point.y);
        }
    }
    public static Vector3 WorldToScreenPoint(Camera camera,Vector3 world)
    {var p=camera.WorldToScreenPoint(world);return new Vector3(p.x/Scale,p.y/Scale,p.z);}
    public static Scope Begin()=>new Scope(true);
    public struct Scope : System.IDisposable
    {
        Matrix4x4 previous;
        public Scope(bool unused=false){previous=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));}
        public void Dispose(){GUI.matrix=previous;}
    }
}
