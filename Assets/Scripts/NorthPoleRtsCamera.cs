using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class NorthPoleRtsCamera : MonoBehaviour
{
    public const float MinimumZoom=10, MaximumZoom=80;
    public Transform Target { get; private set; }
    public bool FollowingSanta => followedTarget!=null&&followedTarget==Target;
    public bool FollowingEvilDwarf => followedTarget!=null&&followedTarget!=Target;
    Transform followedTarget;
    public Vector3 Focus { get; private set; }
    public float Yaw { get; private set; } = 45;
    public float Zoom { get; private set; } = 24;
    public const float Pitch=55, Distance=72;
    Vector3 desiredFocus;
    Vector2 lastMouse;
    bool dragging;
    Camera view;

    public void Configure(Transform target)
    {
        Target=target;view=GetComponent<Camera>();
        var old=GetComponent<SnowmanFollowCamera>();if(old!=null)old.enabled=false;
        view.orthographic=true;view.orthographicSize=Zoom;view.nearClipPlane=.3f;view.farClipPlane=600;
        RenderSettings.fogStartDistance=130;RenderSettings.fogEndDistance=420;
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
    public void Recenter(){followedTarget=Target;if(Target!=null)desiredFocus=GroundFocus(Target.position);}
    public bool FollowEvilDwarf()
    {
        var dwarf=DarkElfIndustry.Instance;
        if(dwarf==null)return false;
        followedTarget=dwarf.transform;desiredFocus=GroundFocus(followedTarget.position);return true;
    }
    public void LookAtWorld(Vector3 point){followedTarget=null;desiredFocus=GroundFocus(point);}
    public void SetZoom(float size){Zoom=Mathf.Clamp(size,MinimumZoom,MaximumZoom);}
    public void Rotate(float degrees){Yaw=Mathf.Repeat(Yaw+degrees,360);}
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
    void LateUpdate()
    {
        if(Target==null||view==null)return;
        if(Input.GetKeyDown(KeyCode.Home))Recenter();
        Rotate(((Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0))*60*Time.deltaTime);
        bool overUi=SnowmanEnemyGame.PointerOverPanel()||BaseBuildingGame.PointerOverPanel();
        if(!overUi)SetZoom(Zoom-Input.mouseScrollDelta.y*2);
        Vector2 mouse=Input.mousePosition;
        if(Input.GetMouseButtonDown(2)&&!overUi){dragging=true;lastMouse=mouse;}
        if(dragging&&Input.GetMouseButton(2)&&!overUi)PanByScreenDelta(mouse-lastMouse);
        if(Input.GetMouseButtonUp(2))dragging=false;
        lastMouse=mouse;
        if(followedTarget!=null)desiredFocus=GroundFocus(followedTarget.position);
        Focus=Vector3.Lerp(Focus,desiredFocus,1-Mathf.Exp(-8*Time.deltaTime));
        ApplyPose();
    }
}
