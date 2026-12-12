using System.Collections.Generic;
using UnityEngine;

// Keep the root active so timers run; animate and hide the existing art only.
public sealed class HarvestableTree : MonoBehaviour
{
    public const int WoodYield=10;
    public const float GrowDuration=2;
    public enum TreeState { Standing, Falling, Waiting, Growing }
    public TreeState State { get; private set; }
    public bool CanHarvest => State==TreeState.Standing&&gameObject.activeInHierarchy;
    public static readonly List<HarvestableTree> Trees=new List<HarvestableTree>();
    Renderer[] visuals;
    bool[] visible;
    Collider[] colliders;
    bool[] solid;
    Quaternion upright,fallen;
    Vector3 fullScale;
    Bounds clearance;
    GameObject stump;
    float cutAt,animationAt;
    bool showreel;
    float Clock=>showreel?Time.unscaledTime:Time.time;
    readonly Collider[] occupants=new Collider[64];

    public bool ReservesGround(Vector3 center,float radius)
    {
        float x=Mathf.Clamp(center.x,clearance.min.x,clearance.max.x);
        float z=Mathf.Clamp(center.z,clearance.min.z,clearance.max.z);
        return new Vector2(center.x-x,center.z-z).sqrMagnitude<radius*radius;
    }
    public Bounds GroundReservation => clearance;
    public bool ReservesGround(Bounds footprint) => footprint.min.x < clearance.max.x && footprint.max.x > clearance.min.x &&
        footprint.min.z < clearance.max.z && footprint.max.z > clearance.min.z;
    void Awake()
    {
        fullScale=transform.localScale;upright=transform.localRotation;
        visuals=GetComponentsInChildren<Renderer>();visible=new bool[visuals.Length];
        for(int i=0;i<visuals.Length;i++)visible[i]=visuals[i].enabled;
        colliders=GetComponentsInChildren<Collider>();solid=new bool[colliders.Length];
        clearance=new Bounds(transform.position+Vector3.up,Vector3.zero);
        for(int i=0;i<colliders.Length;i++){solid[i]=colliders[i].enabled;if(solid[i])clearance.Encapsulate(colliders[i].bounds);}
        Trees.Add(this);enabled=false;
    }
    internal void ConfigureShowreel()
    {
        showreel=true;
        Trees.Remove(this);
    }

    internal void ResetShowreel()
    {
        transform.localRotation=upright;transform.localScale=fullScale;
        SetVisuals(true);State=TreeState.Standing;enabled=false;
        if(stump!=null)stump.SetActive(false);
    }

    public bool Fell(SantaResources inventory,Vector3 cutter)
    {
        if(inventory==null||!Fell(cutter))return false;
        inventory.AddWood(WoodYield);return true;
    }
    public bool Fell(Vector3 cutter)
    {
        if(!CanHarvest)return false;
        State=TreeState.Falling;enabled=true;cutAt=animationAt=Clock;
        Vector3 away=Vector3.ProjectOnPlane(transform.position-cutter,Vector3.up).normalized;
        if(away.sqrMagnitude<.1f)away=Vector3.forward;
        fallen=Quaternion.AngleAxis(80,transform.parent!=null?transform.parent.InverseTransformDirection(Vector3.Cross(Vector3.up,away)):Vector3.Cross(Vector3.up,away))*upright;
        foreach(var collider in colliders)collider.enabled=false;
        if(stump==null)
        {
            stump=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stump.name="Harvested tree stump";
            stump.transform.position=transform.position+Vector3.up*.16f;stump.transform.localScale=new Vector3(.45f,.16f,.45f);
            stump.transform.SetParent(transform.parent,true);
            foreach(var renderer in visuals)if(renderer.name=="Trunk"){stump.GetComponent<Renderer>().sharedMaterial=renderer.sharedMaterial;break;}
            if(TryGetComponent<NorthPoleTreeType>(out var type)&&type.StumpMaterial!=null)stump.GetComponent<Renderer>().sharedMaterial=type.StumpMaterial;
            var c=stump.GetComponent<Collider>();c.enabled=false;Destroy(c);
        }
        stump.SetActive(true);return true;
    }
    bool HasOccupant()
    {
        int count=Physics.OverlapBoxNonAlloc(clearance.center,clearance.extents+Vector3.one*.2f,occupants,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)if(occupants[i] is CharacterController)return true;
        return false;
    }
    void SetVisuals(bool show){for(int i=0;i<visuals.Length;i++)visuals[i].enabled=show&&visible[i];}
    void Update()
    {
        if (!showreel&&NorthPoleHome.IsPaused) return;
        if(State==TreeState.Falling)
        {
            float t=Mathf.Clamp01((Clock-animationAt)/.65f);
            transform.localRotation=Quaternion.Slerp(upright,fallen,t*t);
            if(t<1)return;
            SetVisuals(false);transform.localRotation=upright;State=TreeState.Waiting;
        }
        if(State==TreeState.Waiting)
        {
            float delay=showreel?2:SnowmanEnemyGame.Instance!=null?SnowmanEnemyGame.Instance.TreeRegrowthSeconds:60;
            if(Clock-cutAt<delay||(!showreel&&HasOccupant()))return;
            animationAt=Clock;State=TreeState.Growing;SetVisuals(true);transform.localScale=fullScale*.03f;
        }
        if(State==TreeState.Growing)
        {
            float t=Mathf.Clamp01((Clock-animationAt)/GrowDuration);
            transform.localScale=fullScale*Mathf.Lerp(.03f,1,Mathf.SmoothStep(0,1,t));
            if(t<1||(!showreel&&HasOccupant()))return;
            for(int i=0;i<colliders.Length;i++)colliders[i].enabled=solid[i];
            stump.SetActive(false);State=TreeState.Standing;enabled=false;
        }
    }
    void OnDisable(){if(stump!=null)stump.SetActive(false);}
    void OnDestroy(){Trees.Remove(this);if(stump!=null)Destroy(stump);}
}
