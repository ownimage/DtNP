using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SnowmanEnemy : MonoBehaviour
{
    public bool FactoryExiting { get; set; }
    public SnowmanEnemyGame Game { get; private set; }
    public float Personality { get; private set; }
    public float TrackingWeight => Mathf.Clamp01(Game.Tracking+(Personality-.5f)*Mathf.Clamp01(Game.Tracking)*(1-Mathf.Clamp01(Game.Tracking)));
    public int ShotsFired { get; private set; }
    public int Slot { get; private set; }
    CharacterController controller;
    Transform nose;
    TopHatAttack hatAttack;
    Vector3 wander,chosen;
    bool aiming;
    float nextWander,nextShot,restoreNose,verticalVelocity,nextThink;
    readonly RaycastHit[] hits=new RaycastHit[32];
    static readonly float[] SteeringAngles={0f,40f,-40f,80f,-80f,120f,-120f,180f};
    public void Initialize(SnowmanEnemyGame game,int slot,float personality)
    {
        Game=game;Slot=slot;Personality=personality;controller=GetComponent<CharacterController>();
        foreach(var part in GetComponentsInChildren<Transform>(true))if(part.name=="Carrot nose"){nose=part;break;}
        hatAttack=GetComponent<TopHatAttack>();
        if(hatAttack!=null){hatAttack.Initialize(this);nose=hatAttack.AimOrigin;}
        nextShot=Time.time+1+personality*2;
        nextThink=Time.time+personality*.2f;
        ChooseWander();
    }
    void ChooseWander()
    {
        float angle=(Slot*137.5f+Time.time*31+ShotsFired*47)*Mathf.Deg2Rad;
        wander=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));nextWander=Time.time+2+Personality*3;
    }
    public bool CanFire()
    {
        return nose!=null&&CanFireFrom(nose.position);
    }
    public bool CanFireFrom(Vector3 origin)
    {
        if(FactoryExiting||Game==null||Game.Player==null||Game.EnemiesPaused)return false;
        Vector3 delta=Game.Player.transform.position+Vector3.up*1.2f-origin;
        if(delta.magnitude>Mathf.Clamp(Game.FireRange,2,25))return false;
        int count=Physics.RaycastNonAlloc(origin,delta.normalized,hits,delta.magnitude+.2f,~0,QueryTriggerInteraction.Ignore);
        float nearest=float.PositiveInfinity;Collider obstruction=null;
        for(int i=0;i<count;i++)
        {
            if(hits[i].transform.IsChildOf(transform)||hits[i].distance>=nearest)continue;
            nearest=hits[i].distance;obstruction=hits[i].collider;
        }
        return obstruction!=null&&obstruction.GetComponentInParent<SantaPlayer>()==Game.Player;
    }
    public bool TryFire()
    {
        if(Time.time<nextShot||!CanFire())return false;
        if(hatAttack!=null)return hatAttack.Begin();
        Vector3 aim=Game.Player.transform.position+Vector3.up*1.2f;
        Vector3 heading=(aim-nose.position).normalized;
        CreateCarrotShot(nose,heading).Launch(heading,transform);
        NorthPoleAudio.Play(NorthPoleAudio.Shot.Carrot,nose.position);
        nose.gameObject.SetActive(false);restoreNose=Time.time+.65f;
        nextShot=Time.time+2.8f;ShotsFired++;return true;
    }
    internal static SnowmanNose CreateCarrotShot(Transform carrot,Vector3 heading)
    {
        var shot=Instantiate(carrot.gameObject,carrot.position,Quaternion.FromToRotation(Vector3.up,heading));
        shot.name="Flying carrot nose";
        shot.transform.localScale=carrot.lossyScale;
        shot.SetActive(true);
        return shot.AddComponent<SnowmanNose>();
    }
    public void HatLaunched(){nextShot=Time.time+2.8f;ShotsFired++;}
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if(FactoryExiting||Game==null||Game.Player==null||Game.EnemiesPaused)return;
        if(hatAttack==null&&nose!=null&&!nose.gameObject.activeSelf&&Time.time>=restoreNose)nose.gameObject.SetActive(true);
        if(Time.time>=nextWander)ChooseWander();
        Vector3 toward=Vector3.ProjectOnPlane(Game.Player.transform.position-transform.position,Vector3.up);
        if(Time.time>=nextThink)
        {
        nextThink=Time.time+.2f;
        Vector3 desired=Vector3.Lerp(wander,toward.normalized,TrackingWeight).normalized;
        // Local steering respects trees and completed buildings without walking through them.
        chosen=Vector3.zero;float best=float.NegativeInfinity;
        if(Game.MoveSpeed>0)
        foreach(float angle in SteeringAngles)
        {
            Vector3 direction=Quaternion.Euler(0,angle,0)*desired;
            int count=Physics.SphereCastNonAlloc(transform.position+Vector3.up*1.1f,.58f,direction,hits,1.4f,~(1<<2),QueryTriggerInteraction.Ignore);
            bool blocked=false;for(int i=0;i<count;i++)if(!hits[i].transform.IsChildOf(transform)){blocked=true;break;}
            if(blocked)continue;
            float score=Vector3.Dot(direction,desired)+.15f*Vector3.Dot(direction,transform.forward);
            if(score>best){best=score;chosen=direction;}
        }
        aiming=CanFire();
        }
        if(toward.magnitude<2.2f)chosen=Vector3.zero;
        var facing=aiming?toward:chosen;
        if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(facing),120*Time.deltaTime);
        if(controller.isGrounded&&verticalVelocity<0)verticalVelocity=-2;
        verticalVelocity+=Physics.gravity.y*Time.deltaTime;
        controller.Move((chosen*Mathf.Clamp(Game.MoveSpeed,0,3)+Vector3.up*verticalVelocity)*Time.deltaTime);
        TryFire();
    }
    void OnDestroy(){if(Game!=null)Game.EnemyRemoved(Slot,this);}
}
