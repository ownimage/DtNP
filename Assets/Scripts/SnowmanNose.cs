using UnityEngine;

// Carrots fly straight: Santa can dodge, and solid scenery stops them.
public sealed class SnowmanNose : MonoBehaviour
{
    Transform owner;
    Vector3 direction;
    float life;
    bool spinning;
    readonly RaycastHit[] hits=new RaycastHit[32];
    public void Launch(Vector3 heading,Transform source,bool spin=false){direction=heading.normalized;owner=source;spinning=spin;}
    public void Advance(float deltaTime)
    {
        if(SnowmanEnemyGame.Instance!=null&&SnowmanEnemyGame.Instance.EnemiesPaused)return;
        float distance=12*deltaTime;
        int count=Physics.SphereCastNonAlloc(transform.position,.1f,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
        float nearest=float.PositiveInfinity;Collider hit=null;
        for(int i=0;i<count;i++)
        {
            if((owner!=null&&hits[i].transform.IsChildOf(owner))||hits[i].transform.IsChildOf(transform)||hits[i].distance>=nearest)continue;
            nearest=hits[i].distance;hit=hits[i].collider;
        }
        if(hit!=null){var health=hit.GetComponentInParent<SantaHealth>();if(health!=null)health.Damage(2);NorthPoleAudio.PlayImpact(NorthPoleAudio.Shot.Carrot,transform.position+direction*nearest);Destroy(gameObject);enabled=false;return;}
        if(spinning)transform.Rotate(Vector3.up,900*deltaTime,Space.Self);
        transform.position+=direction*distance;life+=deltaTime;if(life>=4)Destroy(gameObject);
    }
    void Update(){if (NorthPoleHome.IsPaused) return; Advance(Time.deltaTime);}
}
