using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class NorthPoleRtsCamera : MonoBehaviour
{
    public const float MinimumZoom=2, MaximumZoom=80;
    public Transform Target { get; private set; }
    public bool FollowingSanta => followedTarget!=null&&followedTarget==Target;
    public bool FollowingEvilDwarf => followedTarget!=null&&followedTarget!=Target;
    Transform followedTarget;
    public Vector3 Focus { get; private set; }
    public float Yaw { get; private set; } = 45;
    public float Zoom { get; private set; } = 24;
    public const float MinimumPitch=20, MaximumPitch=85, Distance=72;
    public float Pitch { get; private set; } = 55;
    Vector3 desiredFocus;
    CameraDrag drag;
    internal bool TouchOrbits { get; set; }
    internal bool CapturesLeftMouse => drag.CapturesLeftMouse;
    Camera view;

    public void Configure(Transform target)
    {
        Target=target;view=GetComponent<Camera>();
        var old=GetComponent<SnowmanFollowCamera>();if(old!=null)old.enabled=false;
        view.orthographic=true;view.orthographicSize=Zoom;view.nearClipPlane=.3f;view.farClipPlane=600;
        RenderSettings.fogStartDistance=130;RenderSettings.fogEndDistance=420;
        NorthPoleTwilight.Apply(view);
        Recenter();Focus=desiredFocus;ApplyPose();
        var minimap=GetComponent<NorthPoleMinimap>();if(minimap==null)minimap=gameObject.AddComponent<NorthPoleMinimap>();
        minimap.Configure(this);
    }
    Vector3 GroundFocus(Vector3 point)
    {
        float half=NorthPoleLandscape.Size/2;
        point.x=Mathf.Clamp(point.x,-half,half);point.z=Mathf.Clamp(point.z,-half,half);
        return SnowmanEnemyGame.Ground(point)+Vector3.up*1.2f;
    }
    public void FollowSanta(){followedTarget=Target;if(Target!=null)desiredFocus=GroundFocus(Target.position);}
    public void Recenter(){if(NorthPoleNetwork.Active && NorthPoleTeam.Local?.Commander != null){followedTarget=NorthPoleTeam.Local.Commander;desiredFocus=GroundFocus(followedTarget.position);return;}if(NorthPoleHome.PlayingEvilDwarf && FollowEvilDwarf())return;FollowSanta();}
    public bool FollowEvilDwarf()
    {
        var dwarf=DarkElfIndustry.Instance;
        if(dwarf==null)return false;
        followedTarget=dwarf.transform;desiredFocus=GroundFocus(followedTarget.position);return true;
    }
    public void FollowLocalCommander() => Recenter();
    public void FollowOpponent()
    {
        Transform opponent = NorthPoleNetwork.Active ? NorthPoleTeam.Remote?.Commander
            : NorthPoleHome.PlayingEvilDwarf ? Object.FindAnyObjectByType<SantaPlayer>()?.transform
            : DarkElfIndustry.Instance?.transform;
        if (opponent == null) return;
        followedTarget = opponent;
        desiredFocus = GroundFocus(opponent.position);
    }
    public void LookAtWorld(Vector3 point){followedTarget=null;desiredFocus=GroundFocus(point);}
    public void SetZoom(float size){Zoom=Mathf.Clamp(size,MinimumZoom,MaximumZoom);}
    public void Rotate(float degrees){Yaw=Mathf.Repeat(Yaw+degrees,360);}
    public void Orbit(Vector2 delta)
    {
        Rotate(delta.x*.25f);
        Pitch=Mathf.Clamp(Pitch-delta.y*.25f,MinimumPitch,MaximumPitch);
    }
    public void PanByScreenDelta(Vector2 delta)
    {
        var plane=new Plane(Vector3.up,Focus);
        Vector2 center=new Vector2(Screen.width*.5f,Screen.height*.5f);
        Ray from=view.ScreenPointToRay(center),to=view.ScreenPointToRay(center+delta);
        if(!plane.Raycast(from,out float a)||!plane.Raycast(to,out float b))return;
        LookAtWorld(desiredFocus+from.GetPoint(a)-to.GetPoint(b));
    }
    void ApplyPose()
    {
        transform.rotation=Quaternion.Euler(Pitch,Yaw,0);
        transform.position=Focus-transform.forward*Distance;
        view.orthographicSize=Zoom;
    }
    void OnApplicationFocus(bool focused){if(!focused)drag=default;}
    void LateUpdate()
    {
        if (NorthPoleHome.LocalInputBlocked) { drag=default; return; }
        if(Target==null||view==null)return;
        if(NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Home))Recenter();
        Rotate(((NorthPoleInput.Held(UnityEngine.InputSystem.Key.E)?1:0)-(NorthPoleInput.Held(UnityEngine.InputSystem.Key.Q)?1:0))*60*Time.deltaTime);
        bool overUi=SnowmanEnemyGame.PointerOverPanel()||BaseBuildingGame.PointerOverPanel();
        if(!overUi)SetZoom(Zoom*Mathf.Pow(.88f,NorthPoleInput.Scroll));
        if(EvilDwarfBuilding.CapturesTouchRotation)drag=default;
        else if(drag.Read(overUi,TouchOrbits?CameraDragMode.Orbit:CameraDragMode.Move,out var mode,out var delta))
        {
            if(mode==CameraDragMode.Zoom)SetZoom(Zoom*CameraDrag.ZoomFactor(delta));
            else if(mode==CameraDragMode.Orbit)Orbit(delta);
            else PanByScreenDelta(delta);
        }
        if(followedTarget!=null)desiredFocus=GroundFocus(followedTarget.position);
        Focus=Vector3.Lerp(Focus,desiredFocus,1-Mathf.Exp(-8*Time.deltaTime));
        ApplyPose();
    }
}
