using UnityEngine;

public sealed class FortCannon : MonoBehaviour
{
    public Transform turret, barrel, muzzle;
    public Material projectileMaterial;
    public bool Operational { get; private set; }
    public int ShotsFired { get; private set; }
    SnowmanTarget target;
    float nextSearch,nextShot;
    public void Activate() { Operational=true; }
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if(!Operational)return;
        if(Time.time>=nextSearch)
        {
            nextSearch=Time.time+.4f;float best=22*22;target=null;
            foreach(var enemy in FindObjectsByType<SnowmanTarget>())
            {
                float distance=(enemy.transform.position-transform.position).sqrMagnitude;
                if(distance<best){best=distance;target=enemy;}
            }
        }
        if(target==null)return;
        Vector3 aim=target.transform.position+Vector3.up*1.1f;
        if(!AimAt(aim,Time.deltaTime)||Time.time<nextShot)return;
        if(Physics.Raycast(muzzle.position,(aim-muzzle.position).normalized,out var hit,22,~(1<<2),QueryTriggerInteraction.Ignore)
            &&hit.collider.GetComponentInParent<SnowmanTarget>()==target)
        {
            nextShot=Time.time+2.4f;ShotsFired++;
            var shot=CreateShot();
            shot.AddComponent<SnowRocket>().Launch((aim-muzzle.position).normalized,transform,NorthPoleAudio.Shot.Cannon);
            NorthPoleAudio.Play(NorthPoleAudio.Shot.Cannon,muzzle.position);
        }
    }

    internal bool AimAt(Vector3 aim,float seconds)
    {
        Vector3 flat=Vector3.ProjectOnPlane(aim-turret.position,Vector3.up);
        if(flat.sqrMagnitude<.01f)return false;
        turret.rotation=Quaternion.RotateTowards(turret.rotation,Quaternion.LookRotation(flat),160*seconds);
        barrel.rotation=Quaternion.LookRotation(aim-barrel.position);
        return Vector3.Angle(turret.forward,flat)<=5;
    }

    internal GameObject CreateShot()
    {
        var shot=GameObject.CreatePrimitive(PrimitiveType.Sphere);shot.name="Igloo cannon snowball";
        shot.transform.position=muzzle.position;shot.transform.localScale=Vector3.one*.24f;
        var collider=shot.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
        shot.GetComponent<Renderer>().sharedMaterial=projectileMaterial;
        return shot;
    }
}
