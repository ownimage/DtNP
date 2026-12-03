using UnityEngine;

// The supplied mesh has a fused hand/coat and a modeled launcher. Keep its upper
// firing pose intact, animate the legs, and aim the whole upper body as one piece.
public sealed class SantaImportedVisual : MonoBehaviour
{
    public Transform torso, visualRoot;
    public Vector3 barrelOrigin, barrelDirection = Vector3.forward;
    public float barrelLength;
    public Vector3 leftPalm, rightPalm;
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
        visualRoot.rotation=transform.rotation;
        torso.rotation=visualRoot.rotation;
        Vector3 origin=torso.TransformPoint(barrelOrigin);
        Vector3 local=aiming?transform.InverseTransformDirection((target-origin).normalized):Vector3.forward;
        float sourceYaw=Mathf.Atan2(barrelDirection.x,barrelDirection.z)*Mathf.Rad2Deg;
        float sourcePitch=Mathf.Atan2(barrelDirection.y,new Vector2(barrelDirection.x,barrelDirection.z).magnitude)*Mathf.Rad2Deg;
        float yaw=aiming?Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg-sourceYaw,-25,25):0;
        float pitch=aiming?Mathf.Clamp(Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg-sourcePitch,-25,15):0;
        visualRoot.rotation=transform.rotation*Quaternion.Euler(-pitch,yaw,0);
        torso.rotation=visualRoot.rotation;
        weapon.position=torso.TransformPoint(barrelOrigin);
        weapon.rotation=torso.rotation*Quaternion.LookRotation(barrelDirection,Vector3.up);
    }
}


