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
    readonly Collider[] neighbours = new Collider[16];
    Vector3 exitDirection;
    float exitTime;
    bool separating;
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
        if(FactoryExiting||Game==null||Game.Opponent==null||Game.EnemiesPaused)return false;
        Vector3 delta=Game.Opponent.position+Vector3.up*1.2f-origin;
        if(delta.magnitude>Mathf.Clamp(Game.FireRange,2,25))return false;
        int count=Physics.RaycastNonAlloc(origin,delta.normalized,hits,delta.magnitude+.2f,~0,QueryTriggerInteraction.Ignore);
        float nearest=float.PositiveInfinity;Collider obstruction=null;
        for(int i=0;i<count;i++)
        {
            if(hits[i].transform.IsChildOf(transform)||hits[i].distance>=nearest)continue;
            nearest=hits[i].distance;obstruction=hits[i].collider;
        }
        return obstruction!=null&&NorthPoleDamage.Hostile(NorthPoleDamage.Target(obstruction),NorthPoleSide.Dwarf,transform);
    }
    public bool TryFire()
    {
        if(Time.time<nextShot||!CanFire())return false;
        if(hatAttack!=null)return hatAttack.Begin();
        Vector3 aim=Game.Opponent.position+Vector3.up*1.2f;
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
    // Give the conveyor priority if another enemy walks into its path mid-cycle.
    internal void ClearOutlet(Vector3 outward)
    {
        if (FactoryExiting) return;
        exitDirection = outward;
        exitTime = 1.5f;
        nextThink = 0;
    }

    Vector3 Steer(Vector3 desired)
    {
        Vector3 origin = transform.position + Vector3.up * 1.1f;
        // A sweep alone misses colliders already overlapping its starting sphere.
        // Continue separating past the contact threshold to avoid rapid reversals.
        float range = separating ? 1.65f : 1.25f;
        int count = Physics.OverlapSphereNonAlloc(origin, range, neighbours, ~(1 << 2), QueryTriggerInteraction.Ignore);
        Vector3 away = Vector3.zero;
        float nearest = range * range;
        for (int i = 0; i < count; i++)
        {
            if (neighbours[i] == controller || !neighbours[i].TryGetComponent(out SnowmanEnemy other) || other == this) continue;
            Vector3 delta = Vector3.ProjectOnPlane(transform.position - other.transform.position, Vector3.up);
            if (delta.sqrMagnitude >= nearest) continue;
            nearest = delta.sqrMagnitude;
            // Regular enemies share slot -1, so use distinct entity IDs for a perfect tie.
            away = nearest > .00001f ? delta.normalized :
                (GetEntityId().CompareTo(other.GetEntityId()) < 0 ? Vector3.left : Vector3.right);
        }
        separating = nearest < range * range;
        if (separating)
        {
            // The same turn relative to opposite normals sends the pair to opposite sides.
            Vector3 side = Vector3.Cross(Vector3.up, away);
            desired = (away + side * .85f + desired * .35f).normalized;
        }

        Vector3 bestDirection = Vector3.zero;
        float best = float.NegativeInfinity;
        foreach (float angle in SteeringAngles)
        {
            Vector3 direction = Quaternion.Euler(0, angle, 0) * desired;
            if (separating && Vector3.Dot(direction, away) < 0) continue;
            float score = Vector3.Dot(direction, desired) + .15f * Vector3.Dot(direction, transform.forward);
            if (score <= best) continue;
            int n = Physics.SphereCastNonAlloc(origin, .58f, direction, hits, separating ? .45f : 1.4f,
                ~(1 << 2), QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                if (separating && hits[i].collider.TryGetComponent(out SnowmanEnemy neighbour) &&
                    Vector3.Dot(direction, transform.position - neighbour.transform.position) >= 0) continue;
                blocked = true;
                break;
            }
            if (blocked) continue;
            best = score;
            bestDirection = direction;
        }
        return bestDirection;
    }

    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if(FactoryExiting||Game==null||Game.Opponent==null||Game.EnemiesPaused)return;
        if(hatAttack==null&&nose!=null&&!nose.gameObject.activeSelf&&Time.time>=restoreNose)nose.gameObject.SetActive(true);
        if(Time.time>=nextWander)ChooseWander();
        Vector3 toward=Vector3.ProjectOnPlane(Game.Opponent.position-transform.position,Vector3.up);
        if (Time.time >= nextThink)
        {
            nextThink = Time.time + .2f;
            Vector3 desired = exitTime > 0 ? exitDirection : Vector3.Lerp(wander, toward.normalized, TrackingWeight).normalized;
            chosen = Game.MoveSpeed > 0 ? Steer(desired) : Vector3.zero;
            aiming = CanFire();
        }
        if (Game.MoveSpeed > 0 && exitTime > 0) exitTime -= Time.deltaTime;
        if (toward.magnitude < 2.2f && !separating && exitTime <= 0) chosen = Vector3.zero;
        var facing=aiming?toward:chosen;
        if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(facing),120*Time.deltaTime);
        if(controller.isGrounded&&verticalVelocity<0)verticalVelocity=-2;
        verticalVelocity+=Physics.gravity.y*Time.deltaTime;
        controller.Move((chosen*Mathf.Clamp(Game.MoveSpeed,0,3)+Vector3.up*verticalVelocity)*Time.deltaTime);
        TryFire();
    }
    void OnDestroy(){if(Game!=null)Game.EnemyRemoved(Slot,this);}
}
