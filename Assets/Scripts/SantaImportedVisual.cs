using UnityEngine;
using System.Collections.Generic;

// The supplied mesh has a fused hand/coat and a modeled launcher. Keep its upper
// firing pose intact and aim the chest while keeping the animated legs upright.
public sealed class SantaImportedVisual : MonoBehaviour
{
    public Transform torso, visualRoot;
    public Vector3 barrelOrigin, barrelDirection = Vector3.forward;
    public float barrelLength;
    public Vector3 leftPalm, rightPalm;
    struct BootSupport { public Transform bone; public Vector3[] points; }
    BootSupport[] boots;
    CharacterController body;
    Vector3 restingVisualPosition;
    readonly RaycastHit[] groundHits=new RaycastHit[16];
    public float StanceAngle => -Mathf.Atan2(barrelDirection.x,barrelDirection.z)*Mathf.Rad2Deg;
    public Vector3 SupportPalm => torso.TransformPoint(leftPalm);
    public Vector3 TriggerPalm => torso.TransformPoint(rightPalm);

    public Transform CreateWeapon()
    {
        var root = new GameObject("Bazooka").transform;
        root.SetParent(transform,false);root.gameObject.layer=2;
        // Geometry is already part of the supplied mesh: this root owns its muzzle only.
        root.gameObject.AddComponent<BazookaVisual>();
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(root,false);muzzle.localPosition=Vector3.forward*barrelLength;
        var pose=GetComponent<SantaWeaponPose>();if(pose==null)pose=gameObject.AddComponent<SantaWeaponPose>();
        pose.Initialize(root);pose.ApplyPose();return muzzle;
    }

    public void ApplyAim(Transform weapon,bool aiming,Vector3 target)
    {
        PrepareFootSupport();
        visualRoot.localPosition=restingVisualPosition;
        visualRoot.rotation=transform.rotation;
        torso.rotation=visualRoot.rotation;
        Vector3 origin=torso.TransformPoint(barrelOrigin);
        Vector3 local=aiming?transform.InverseTransformDirection((target-origin).normalized):Vector3.forward;
        float sourceYaw=Mathf.Atan2(barrelDirection.x,barrelDirection.z)*Mathf.Rad2Deg;
        float sourcePitch=Mathf.Atan2(barrelDirection.y,new Vector2(barrelDirection.x,barrelDirection.z).magnitude)*Mathf.Rad2Deg;
        float yaw=aiming?Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg-sourceYaw,-25,25):0;
        float pitch=aiming?Mathf.Clamp(Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg-sourcePitch,-25,15):0;
        torso.rotation=transform.rotation*Quaternion.Euler(-pitch,yaw,0);
        PlantBoots();
        weapon.position=torso.TransformPoint(barrelOrigin);
        weapon.rotation=torso.rotation*Quaternion.LookRotation(barrelDirection,Vector3.up);
    }

    void PrepareFootSupport()
    {
        if(boots!=null)return;
        restingVisualPosition=visualRoot.localPosition;body=GetComponent<CharacterController>();
        var animator=visualRoot.GetComponent<Animator>();
        var feet=new[]{animator.GetBoneTransform(HumanBodyBones.LeftFoot),animator.GetBoneTransform(HumanBodyBones.RightFoot)};
        var support=new List<BootSupport>();
        foreach(var renderer in visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(renderer.name=="Retargeted lower clothing")continue;
            var mesh=renderer.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var used=new HashSet<int>(mesh.triangles);
            foreach(var foot in feet)
            {
                int bone=System.Array.IndexOf(renderer.bones,foot);if(bone<0)continue;
                var points=new List<Vector3>();
                foreach(int i in used)if(weights[i].boneIndex0==bone&&weights[i].weight0>.999f)
                    points.Add(mesh.bindposes[bone].MultiplyPoint3x4(vertices[i]));
                if(points.Count>0)support.Add(new BootSupport{bone=foot,points=points.ToArray()});
            }
        }
        boots=support.ToArray();
    }
    void PlantBoots()
    {
        // Move only the visual; the controller and jump trajectory remain physical.
        // Evaluate the real supplied boot surfaces, rather than the offset rig joints.
        if(body==null||!body.isGrounded||boots.Length==0)return;
        float gap=float.PositiveInfinity;
        foreach(var boot in boots)
        {
            var matrix=boot.bone.localToWorldMatrix;var sole=Vector3.up*float.MaxValue;
            foreach(var point in boot.points)
            {
                var world=matrix.MultiplyPoint3x4(point);if(world.y<sole.y)sole=world;
            }
            gap=Mathf.Min(gap,sole.y-SupportHeight(sole));
        }
        float correction=Mathf.Clamp(.012f-gap,-.4f,.4f);
        visualRoot.position+=Vector3.up*correction;
    }
    float SupportHeight(Vector3 sole)
    {
        float height=SnowmanEnemyGame.Ground(sole).y;
        int count=Physics.RaycastNonAlloc(sole+Vector3.up*.25f,Vector3.down,groundHits,1f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            var hit=groundHits[i];
            if(hit.normal.y>.45f&&!(hit.collider is CharacterController)&&!hit.transform.IsChildOf(transform))
                height=Mathf.Max(height,hit.point.y);
        }
        return height;
    }
}
