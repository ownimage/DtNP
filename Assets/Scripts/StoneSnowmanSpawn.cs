using UnityEngine;

// Owns one real regular snowman from underground birth to AI handoff.
public sealed class StoneSnowmanSpawn : MonoBehaviour
{
    public const float RiseSeconds=2.8f, WalkSeconds=4f, ExitDistance=5.5f;
    public bool Busy => delivery!=null;
    SnowmanEnemy delivery;
    float clock;
    SnowmanEnemyGame game;
    public Vector3 Centre => SnowmanEnemyGame.Ground(transform.position)+Vector3.up*.08f;
    public Vector3 Exit => SnowmanEnemyGame.Ground(transform.position+transform.forward*ExitDistance)+Vector3.up*.08f;

    public bool CanBegin(SnowmanEnemyGame encounter)
    {
        if(Busy||encounter==null||encounter.Player==null)return false;
        // Keep both the chamber and complete approach clear of Santa.
        for(int i=0;i<=12;i++)
        {
            Vector3 p=Path(i/12f);
            if(Vector3.Distance(p,encounter.Player.transform.position)<8||!ClearActor(p,null))return false;
        }
        return true;
    }
    public void Begin(SnowmanEnemy enemy,SnowmanEnemyGame encounter)
    {
        game=encounter;delivery=enemy;clock=0;enemy.FactoryExiting=true;
        // Direct procedural placement below the landscape; collision resumes
        // after the rise. Stone geometry has a genuine open tunnel.
        enemy.GetComponent<CharacterController>().enabled=false;Pose(0);
    }
    Vector3 Path(float t)
    {
        var p=Vector3.Lerp(Centre,Exit,t);
        p.y=SnowmanEnemyGame.Ground(p).y+.08f;return p;
    }
    bool ClearActor(Vector3 p,Transform actor)
    {
        foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.6f,p+Vector3.up*1.9f,.55f,~(1<<2),QueryTriggerInteraction.Ignore))
            if(!c.transform.IsChildOf(transform)&&(actor==null||!c.transform.IsChildOf(actor)))return false;
        return true;
    }
    void Pose(float time)
    {
        ShowDelivery(delivery.transform,Centre,Exit,transform.rotation,time);
        if(time>=RiseSeconds)delivery.transform.position=Path(Mathf.Clamp01((time-RiseSeconds)/WalkSeconds));
    }
    // Shared pose sampler for the isolated, unscaled-time showreel.
    internal static void ShowDelivery(Transform actor,Vector3 centre,Vector3 exit,Quaternion facing,float time)
    {
        float rise=Mathf.Clamp01(time/RiseSeconds),walk=Mathf.Clamp01((time-RiseSeconds)/WalkSeconds);
        actor.position=time<RiseSeconds?centre-Vector3.up*Mathf.SmoothStep(3,0,rise):Vector3.Lerp(centre,exit,walk);
        actor.rotation=facing*Quaternion.Euler(0,time<RiseSeconds?720*Mathf.SmoothStep(0,1,rise):0,walk>0&&walk<1?Mathf.Sin(walk*48)*2:0);
    }
    public void Tick(float dt)
    {
        if(delivery==null||game==null||game.EnemiesPaused)return;
        if(!delivery.gameObject.activeInHierarchy){delivery=null;return;}
        float next=Mathf.Min(RiseSeconds+WalkSeconds,clock+Mathf.Max(0,dt));
        // Sweep the path in small steps even when tests or a slow frame use large dt.
        for(float t=clock;t<next;)
        {
            t=Mathf.Min(next,t+.04f);
            if(t>RiseSeconds&&!ClearActor(Path((t-RiseSeconds)/WalkSeconds),delivery.transform))return;
        }
        clock=next;Pose(clock);
        if(clock>=RiseSeconds&& !delivery.GetComponent<CharacterController>().enabled)
            delivery.GetComponent<CharacterController>().enabled=true;
        if(clock>=RiseSeconds+WalkSeconds)
        {
            delivery.transform.rotation=transform.rotation;delivery.FactoryExiting=false;delivery=null;
        }
    }
    // Called by the owner, so all spawning and delivery share its pause clock.
    public void Release()
    {
        if(delivery==null)return;
        // Removing a point must not leave an actor underground or in AI hold.
        var actor=delivery;delivery=null;
        actor.gameObject.SetActive(false);Destroy(actor.gameObject);
    }
    void OnDestroy(){Release();}
}
