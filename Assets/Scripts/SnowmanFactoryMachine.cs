using UnityEngine;

// Samples one synchronized baked clip; all linkage parts share the same clock.
public sealed class SnowmanFactoryMachine : MonoBehaviour
{
    public AnimationClip Cycle;
    float progress,finish=-1;
    SnowmanEnemy delivery;
    readonly Collider[] occupants = new Collider[32];
    Transform ram,leftDoor,rightDoor;
    Vector3 ramRest;
    float deliveryClock;
    public bool Busy => delivery!=null||finish>=0;
    bool powered;
    public float PoseTime { get; private set; }
    public void SetProduction(float normalizedProgress,bool hasFuelAndRoom){progress=Mathf.Clamp01(normalizedProgress);powered=hasFuelAndRoom;}
    public void Produced(){if(delivery==null){finish=6.1f;Sample(finish);}}
    public void BeginDelivery(SnowmanEnemy enemy)
    {
        delivery=enemy;deliveryClock=0;finish=-1;enemy.FactoryExiting=true;
        var controller=enemy.GetComponent<CharacterController>();controller.enabled=true;
        foreach(var solid in GetComponentInParent<DarkElfStructure>().GetComponentsInChildren<Collider>())Physics.IgnoreCollision(controller,solid,true);
        PositionDelivery(0);DeliveryPose(0);
    }
    void Awake()
    {
        Sample(0);
        foreach(var t in GetComponentsInChildren<Transform>())
        {if(t.name=="Press_Ram")ram=t;if(t.name=="Door_L_Hinge")leftDoor=t;if(t.name=="Door_R_Hinge")rightDoor=t;}
        if(ram!=null)ramRest=ram.localPosition;
    }
    void DeliveryPose(float t)
    {
        Sample(Mathf.Min(6.1f,t));
        float lift=t<.8f?Mathf.SmoothStep(0,.8f,t/.8f):t<1.5f?Mathf.SmoothStep(.8f,-1.2f,(t-.8f)/.7f):Mathf.SmoothStep(-1.2f,.35f,(t-1.5f)/.7f);
        if(ram!=null)ram.localPosition=ramRest+Vector3.up*lift;
        float open=Mathf.SmoothStep(0,1,(t-2.2f)/.8f);
        // Mirrored native glTF hierarchy: local Y rotates the door hinges.
        if(leftDoor!=null)leftDoor.localRotation=Quaternion.Euler(0,open*1.65f*Mathf.Rad2Deg,0);
        if(rightDoor!=null)rightDoor.localRotation=Quaternion.Euler(0,-open*1.65f*Mathf.Rad2Deg,0);
    }
    void PositionDelivery(float distance)
    {
        if(delivery==null)return;
        var owner=GetComponentInParent<DarkElfStructure>();
        Vector3 start=owner.transform.position+Vector3.up*.96f;
        Vector3 end=SnowmanEnemyGame.Ground(owner.Output.position)+Vector3.up*.08f;
        PositionDelivery(delivery.transform,start,end,distance,owner.transform.rotation);
    }

    static void PositionDelivery(Transform actor,Vector3 start,Vector3 end,float distance,Quaternion rotation)
    {
        actor.position = ConveyorPoint(start, end, distance);
        actor.rotation=rotation*Quaternion.Euler(0,180, distance>0&&distance<1?Mathf.Sin(distance*45)*2:0);
    }

    static Vector3 ConveyorPoint(Vector3 start, Vector3 end, float distance)
    {
        Vector3 p=Vector3.Lerp(start,end,distance);
        // Stay on the conveyor, then descend its end onto the snow.
        p.y=distance<.72f?start.y:Mathf.Lerp(start.y,end.y,Mathf.SmoothStep(0,1,(distance-.72f)/.28f));
        return p;
    }
    internal void ShowDelivery(Transform actor, Vector3 start, Vector3 end, float time)
    {
        if(time<6)
        {
            DeliveryPose(time);
            PositionDelivery(actor,start,end,Mathf.Clamp01((time-3)/3),transform.rotation);
        }
        else SettlingPose(Mathf.Min(8,6.1f+time-6));
    }

    void SettlingPose(float time)
    {
        Sample(time);
        if(ram!=null)ram.localPosition=ramRest+Vector3.up*Mathf.SmoothStep(.35f,0,(time-6.1f)/1.9f);
    }

    void Sample(float time){PoseTime=time;if(Cycle!=null)Cycle.SampleAnimation(gameObject,time);}
    public void Tick(float dt)
    {
        var owner=GetComponentInParent<DarkElfStructure>();var game=SnowmanEnemyGame.Instance;
        if(owner==null||!owner.Complete||(game!=null&&game.EnemiesPaused))return;
        if(delivery!=null)
        {
            if(!delivery.gameObject.activeInHierarchy){delivery=null;finish=6.1f;return;}
            float next=deliveryClock+Mathf.Max(0,dt);
            // External occupants can stop the walkout without duplicate births.
            if(next>3)
            {
                Vector3 start = owner.transform.position + Vector3.up * .96f;
                Vector3 end = GroundEnd(owner);
                // Probe the same descent the actor follows, including long frames.
                float t = Mathf.Max(3, deliveryClock);
                while (t < Mathf.Min(next, 6))
                {
                    t = Mathf.Min(t + .05f, Mathf.Min(next, 6));
                    Vector3 p = ConveyorPoint(start, end, (t - 3) / 3);
                    int count = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .65f, p + Vector3.up * 1.8f,
                        .65f, occupants, ~(1 << 2), QueryTriggerInteraction.Ignore);
                    bool blocked = count == occupants.Length;
                    for (int i = 0; i < count; i++)
                    {
                        var c = occupants[i];
                        if (c.transform.IsChildOf(owner.transform) || c.transform.IsChildOf(delivery.transform)) continue;
                        if (c.TryGetComponent(out SnowmanEnemy other)) other.ClearOutlet(-owner.Output.forward);
                        blocked = true;
                    }
                    if (blocked) return;
                }
            }
            deliveryClock=next;DeliveryPose(deliveryClock);PositionDelivery(Mathf.Clamp01((deliveryClock-3)/3));
            if(deliveryClock>=6)
            {
                delivery.FactoryExiting=false;
                delivery.ClearOutlet(-owner.Output.forward);
                var controller=delivery.GetComponent<CharacterController>();
                foreach(var solid in owner.GetComponentsInChildren<Collider>())Physics.IgnoreCollision(controller,solid,false);
                delivery=null;finish=6.1f;
            }
            return;
        }
        if(finish>=0){finish=Mathf.Min(8,finish+Mathf.Max(0,dt));SettlingPose(finish);if(finish>=8)finish=-1;}
        else if(powered)
        {
            Sample(progress*6.1f);
            // Idle drive motion never opens an empty chamber or stamps thin air.
            if(leftDoor!=null)leftDoor.localRotation=Quaternion.identity;
            if(rightDoor!=null)rightDoor.localRotation=Quaternion.identity;
            if(ram!=null)ram.localPosition=ramRest;
        }
    }
    static Vector3 GroundEnd(DarkElfStructure owner)=>SnowmanEnemyGame.Ground(owner.Output.position)+Vector3.up*.08f;
    void Update(){if (NorthPoleHome.IsPaused) return; Tick(Time.deltaTime);}
}
