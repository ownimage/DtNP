using UnityEngine;
using Object = UnityEngine.Object;

// Visual actors only: no live spawn registry, AI, population or collision state.
internal sealed class NorthPoleStoneSpawnShowreel
{
    const float WalkClearSeconds=3.2f, RestSeconds=1.2f;
    readonly Transform stage, snowman;
    readonly GameObject run;
    float clock;
    float DeliverySeconds => StoneSnowmanSpawn.RiseSeconds+StoneSnowmanSpawn.WalkSeconds;
    public Bounds Bounds { get; }
    public string Status => clock<StoneSnowmanSpawn.RiseSeconds?"Rising and spinning":clock<DeliverySeconds?"Walking through tunnel":clock<DeliverySeconds+WalkClearSeconds?"Walking clear":"Next snowman...";

    public NorthPoleStoneSpawnShowreel(GameObject prefab,Transform stage)
    {
        this.stage=stage;
        run=new GameObject("Stone snowman spawn demonstration");run.transform.SetParent(stage,false);
        var statue=Object.Instantiate(prefab,run.transform,false);statue.transform.localPosition=Vector3.down*.12f;
        Isolate(statue);
        var actor=Object.Instantiate(Resources.Load<GameObject>("Enemies/TexturedSnowman"),run.transform,false);
        actor.name="Showreel regular snowman";Isolate(actor);snowman=actor.transform;
        var bounds=new Bounds(stage.position,Vector3.zero);
        foreach(var renderer in statue.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);
        bounds.Encapsulate(stage.TransformPoint(Vector3.forward*(StoneSnowmanSpawn.ExitDistance+2)+Vector3.up*2.45f));
        Bounds=bounds;
        RestorePortrait();
    }
    static void Isolate(GameObject model)
    {
        foreach(var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
        foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
    }
    void Pose(float time) => StoneSnowmanSpawn.ShowDelivery(snowman,
        stage.position+Vector3.up*.08f,stage.TransformPoint(Vector3.forward*StoneSnowmanSpawn.ExitDistance)+Vector3.up*.08f,stage.rotation,time);
    public void RestorePortrait(){run.SetActive(true);snowman.gameObject.SetActive(true);Pose(DeliverySeconds);}
    public void Hide(){run.SetActive(false);}
    public void Restart(){clock=0;run.SetActive(true);snowman.gameObject.SetActive(true);Pose(0);}
    public void Advance(float seconds)
    {
        clock=Mathf.Repeat(clock+Mathf.Clamp(seconds,0,.1f),DeliverySeconds+WalkClearSeconds+RestSeconds);
        snowman.gameObject.SetActive(clock<DeliverySeconds+WalkClearSeconds);
        if(clock<=DeliverySeconds)Pose(clock);
        else
        {
            float t=clock-DeliverySeconds;
            snowman.position=stage.TransformPoint(Vector3.forward*(StoneSnowmanSpawn.ExitDistance+t*1.4f))+Vector3.up*.08f;
            snowman.rotation=stage.rotation*Quaternion.Euler(0,0,Mathf.Sin(t*14)*2);
        }
    }
}
