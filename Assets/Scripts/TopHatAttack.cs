using UnityEngine;

// Squash, duplicate, grow and release the supplied hat; no rig retargeting required.
public sealed class TopHatAttack : MonoBehaviour
{
    public Transform Hat;
    public Transform AimOrigin;
    public float HatHeight;
    public bool Attacking { get; private set; }
    public Transform ExtraHat { get; private set; }
    public int Emissions { get; private set; }
    Vector3 restScale;
    float elapsed;
    SnowmanEnemy enemy;
    const float Squashed=.045f, SquashTime=.25f, GrowTime=.55f, HoldTime=.15f;
    // Inactive press templates are disabled before their AI is initialized.
    void Awake(){if(Hat!=null)restScale=Hat.localScale;}
    public void Initialize(SnowmanEnemy actor){enemy=actor;restScale=Hat.localScale;}
    public bool Begin()
    {
        if(Attacking||Hat==null||enemy==null)return false;
        elapsed=0;Attacking=true;return true;
    }
    public void Advance(float dt)
    {
        if(!Attacking||enemy==null||enemy.Game==null||enemy.Game.EnemiesPaused)return;
        elapsed+=Mathf.Max(0,dt);
        if(elapsed<SquashTime){SetHeight(Mathf.Lerp(1,Squashed,Mathf.SmoothStep(0,1,elapsed/SquashTime)));return;}
        if(ExtraHat==null)
        {
            ExtraHat=Instantiate(Hat.gameObject,Hat.parent).transform;
            ExtraHat.name="New stacked top hat";
        }
        float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-SquashTime)/GrowTime));
        float height=Mathf.Lerp(Squashed,1,t);SetHeight(height);
        ExtraHat.localRotation=Hat.localRotation;ExtraHat.localScale=Hat.localScale;
        ExtraHat.localPosition=Hat.localPosition+Hat.localRotation*Vector3.up*(HatHeight*height);
        if(elapsed<SquashTime+GrowTime+HoldTime)return;
        // Recheck at release: Santa can move behind cover during the visible windup.
        Vector3 origin=ExtraHat.position;
        if(enemy.CanFireFrom(origin))
        {
            Vector3 direction=(enemy.Game.Player.transform.position+Vector3.up*1.2f-origin).normalized;
            var shot=ExtraHat.gameObject;shot.transform.SetParent(null,true);
            // Keep the supplied hat orientation at release; spin the complete hat in flight.
            shot.AddComponent<SnowmanNose>().Launch(direction,transform,true);
            NorthPoleAudio.Play(NorthPoleAudio.Shot.Carrot,origin);
            enemy.HatLaunched();Emissions++;ExtraHat=null;
        }
        ResetPose();
    }
    void SetHeight(float amount){Hat.localScale=new Vector3(restScale.x,restScale.y*amount,restScale.z);}
    public void ResetPose()
    {
        if(Hat!=null)Hat.localScale=restScale;
        if(ExtraHat!=null)Destroy(ExtraHat.gameObject);
        ExtraHat=null;Attacking=false;elapsed=0;
    }
    void Update(){if (NorthPoleHome.IsPaused) return; Advance(Time.deltaTime);}
    void OnDisable(){if(Hat!=null)ResetPose();}
}
