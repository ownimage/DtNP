using UnityEngine;

// Resolve the current camera, body turn and shoulder pose together, after animation.
[DefaultExecutionOrder(250)]
public class SantaBazooka : MonoBehaviour
{
    public Transform muzzle;
    public Vector3 LastShotDirection { get; private set; }
    public int ShotsFired { get; private set; }
    float nextShot,pendingUntil;
    bool pendingShot,aimHeld,hasAim;
    int? tapTouchId;
    Vector2 tapStart;
    Vector3 aimPoint;
    Material rocketMaterial;
    SantaWeaponPose pose;
    SantaPlayer player;
    readonly RaycastHit[] aimHits=new RaycastHit[32];
    const float Range=80;

    void Start()
    {
        pose=GetComponent<SantaWeaponPose>();player=GetComponent<SantaPlayer>();
        rocketMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));rocketMaterial.color=new Color(1,.55f,.08f);
    }
    void OnDestroy(){if(rocketMaterial!=null)Destroy(rocketMaterial);}
    void CancelAim(){pendingShot=false;hasAim=false;aimHeld=false;if(pose!=null)pose.ClearAimPoint();}
    Vector3 CursorAim() => AimFromScreen(NorthPoleInput.MousePosition,out _);

    Vector3 AimFromScreen(Vector2 position,out MonoBehaviour target)
    {
        var camera=Camera.main;var ray=camera.ScreenPointToRay(position);
        target=null;
        Transform hitTransform=null;
        float range=camera.orthographic?camera.farClipPlane:Range;
        Vector3 aim=ray.GetPoint(range);float nearest=float.PositiveInfinity;
        int count=Physics.RaycastNonAlloc(ray,aimHits,range,~(1<<2),QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            if(aimHits[i].transform.IsChildOf(transform)||aimHits[i].distance>=nearest)continue;
            nearest=aimHits[i].distance;aim=aimHits[i].point;hitTransform=aimHits[i].transform;
        }
        if(hitTransform!=null)target=NorthPoleDamage.Target(hitTransform.GetComponent<Collider>());
        if(!NorthPoleDamage.Hostile(target,NorthPoleSide.Santa,transform))target=null;
        if(float.IsPositiveInfinity(nearest)&&new Plane(Vector3.up,Vector3.up).Raycast(ray,out float enter))aim=ray.GetPoint(enter);
        return aim;
    }
    bool HandleTouch(bool blocked)
    {
        var touch=NorthPoleInput.PrimaryTouch;
        if(touch==null)return false;
        bool held=touch.press.isPressed;
        int id=touch.touchId.ReadValue();
        Vector2 position=touch.position.ReadValue();
        if(held&&touch.press.wasPressedThisFrame)
        {
            tapTouchId=!blocked&&!CameraDrag.HasModifier?id:null;
            tapStart=touch.startPosition.ReadValue();
        }
        float tapSlop=NorthPoleInput.TapSlop;
        if(blocked||NorthPoleUIInput.SuppressWorldTap||CameraDrag.HasModifier||tapTouchId!=id||
            (position-tapStart).sqrMagnitude>tapSlop*tapSlop)tapTouchId=null;
        if(held)
        {
            CancelAim();
            return true;
        }
        if(tapTouchId.HasValue&&touch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Ended)
        {
            Vector3 point=AimFromScreen(position,out var target);
            if(target!=null||NorthPoleUIInput.AimAtGround)RequestShot(point);
        }
        tapTouchId=null;
        return false;
    }
    // Retain a short click during a turn, but cancel it for UI/chopping or expiry.
    public void RequestShot(Vector3 point)
    {
        if (NorthPoleNetwork.IsClient) { NorthPoleNetwork.RequestShot(point); return; }
        aimPoint=point;hasAim=true;
        if(Time.time>=nextShot){pendingShot=true;pendingUntil=Time.time+.4f;}
    }
    public void AimAt(Vector3 point,float deltaTime)
    {
        aimPoint=point;hasAim=true;
        Vector3 flat=Vector3.ProjectOnPlane(aimPoint-transform.position,Vector3.up);
        if((player==null||!player.IsMoving)&&flat.sqrMagnitude>1)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat)*Quaternion.Euler(0,(pose!=null?pose.StanceAngle:SantaWeaponPose.StanceYaw),0),720*deltaTime);
        if(pose!=null){pose.SetAimPoint(aimPoint,player==null||!player.IsMoving);pose.ApplyPose();}
    }
    public bool TryFire()
    {
        if(!NorthPoleMatch.CanChange||GetComponent<SantaHealth>()?.IsDead==true||!pendingShot||!hasAim||muzzle==null||Time.time<nextShot)return false;
        if(Time.time>pendingUntil){pendingShot=false;return false;}
        Vector3 facing;
        if(player!=null&&player.IsMoving)facing=player.MovementDirection;
        else
        {
            var flat=Vector3.ProjectOnPlane(aimPoint-transform.position,Vector3.up);
            facing=flat.sqrMagnitude>1?Quaternion.Euler(0,(pose!=null?pose.StanceAngle:SantaWeaponPose.StanceYaw),0)*flat:transform.forward;
        }
        if(facing.sqrMagnitude>.01f&&Vector3.Angle(transform.forward,facing)>4)return false;
        // Never emit from a muzzle pose left over from before this turn.
        if(pose!=null)pose.ApplyPose();
        var rocket=GameObject.CreatePrimitive(PrimitiveType.Sphere);rocket.name="Bazooka snow rocket";
        rocket.transform.position=muzzle.position;rocket.transform.localScale=Vector3.one*.18f;
        var collider=rocket.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
        rocket.GetComponent<Renderer>().sharedMaterial=rocketMaterial;
        LastShotDirection=muzzle.forward.normalized;
        rocket.AddComponent<SnowRocket>().Launch(LastShotDirection,transform);
        NorthPoleAudio.Play(NorthPoleAudio.Shot.Bazooka,muzzle.position);
        nextShot=Time.time+.65f;pendingShot=false;ShotsFired++;return true;
    }
    float nextAiShot;
    void Update()
    {
        if (NorthPoleTeam.RemoteActor(this)) return;
        if(NorthPoleHome.PlayingEvilDwarf && !NorthPoleNetwork.Active && !NorthPoleHome.IsPaused)
        {
            var dwarf=DarkElfIndustry.Instance;
            if(dwarf!=null && Vector3.Distance(transform.position,dwarf.transform.position)<35 && Time.time>=nextAiShot)
            { RequestShot(dwarf.transform.position+Vector3.up*1.2f);nextAiShot=Time.time+2.2f; }
            return;
        }
        if((NorthPoleHome.LocalInputBlocked || NorthPoleHome.PlayingEvilDwarf)||Camera.main==null||Time.timeScale==0||muzzle==null||!Application.isFocused)
        {
            tapTouchId=null;
            CancelAim();
            return;
        }
        bool blocked=(BaseBuildingGame.Instance!=null&&BaseBuildingGame.Instance.ConsumingGroundClick)||NorthPoleInput.WorkHeld||BaseBuildingGame.PointerOverPanel()||SnowmanEnemyGame.PointerOverPanel();
        if(HandleTouch(blocked))return;
        if(blocked){CancelAim();return;}
        var cameraController=Camera.main.GetComponent<NorthPoleRtsCamera>();
        if(NorthPoleInput.MouseHeld(0) &&
            (CameraDrag.HasModifier || (cameraController != null && cameraController.CapturesLeftMouse)))
        {
            CancelAim();
            return;
        }
        aimHeld=NorthPoleInput.MouseHeld(0)||NorthPoleInput.MouseHeld(1);
        if(pendingShot&&Time.time>pendingUntil)pendingShot=false;
        if(!aimHeld&&!pendingShot){hasAim=false;if(pose!=null)pose.ClearAimPoint();return;}
        if(aimHeld){aimPoint=CursorAim();hasAim=true;}
        if(NorthPoleInput.MouseHeld(0))RequestShot(aimPoint);
    }
    void LateUpdate()
    {
        if(NorthPoleHome.IsPaused||NorthPoleNetwork.IsClient||!hasAim||muzzle==null)return;
        // The RTS camera moves in LateUpdate; use its finished pose for aiming.
        if(aimHeld&&Camera.main!=null)aimPoint=CursorAim();
        AimAt(aimPoint,Time.deltaTime);TryFire();
    }
    void OnGUI()
    {
        if (NorthPoleMenuUI.Active) return;
        if ((NorthPoleHome.LocalInputBlocked || NorthPoleHome.PlayingEvilDwarf)) return;
        using var guiScale=NorthPoleGui.Begin();
        var p=NorthPoleGui.MouseBottom;GUI.Label(new Rect(p.x-7,NorthPoleGui.Height-p.y-12,25,25),"+");
        GUI.Label(new Rect(20,78,650,24),"Tap snowman: fire | Click snow: plan base | Left mouse on enemy: fire | Right mouse: aim");
    }
}
