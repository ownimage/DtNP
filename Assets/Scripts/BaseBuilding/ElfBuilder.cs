using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ElfBuilder : MonoBehaviour
{
    public GameObject hammer;
    CharacterController controller;
    Animator animator;
    Transform hips, body, cookieHips, spine, chest, head;
    Transform[] joints;
    const float MetresPerCycle = 1.45f;
    AnimationClip walk;
    float walkPhase, walkWeight;
    Quaternion[] basePose;
    Vector3 cookieRest;
    (Transform shoulder, Transform hand, Transform arm, Transform wrist) left, right;
    Vector3 destination, facing;
    bool hasDestination;
    float verticalVelocity;
    public bool Working { get; private set; }
    public bool Arrived => !hasDestination;
    public string Activity => Working ? "Hammering ice blocks" : hasDestination ? "Walking to construction" : "Ready for work";

    void Awake()
    {
        controller=GetComponent<CharacterController>();animator=GetComponentInChildren<Animator>();
        if(hammer!=null)hammer.SetActive(false);
        FitGingerbread();
    }

    void FitGingerbread()
    {
        // Keep the humanoid as the animation driver for the imported crafting clips.
        var original = GetComponentInChildren<SkinnedMeshRenderer>();
        var model = Instantiate(Resources.Load<GameObject>("Christmas/Gingerbread_man"), transform, false);
        var galleryAnimator = model.GetComponent<Animator>();
        foreach (var clip in galleryAnimator.runtimeAnimatorController.animationClips)
            if (clip.name == "GingerbreadWalk") walk = clip;
        galleryAnimator.enabled = false;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        original.enabled = false;
        body = model.transform;
        body.localRotation = Quaternion.Euler(0, 180, 0);
        float scale = original.sharedMesh.bounds.size.y / 2.2f;
        body.localScale = Vector3.one * scale;

        var bones = new Dictionary<string, Transform>();
        foreach (var bone in GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
        Transform Cookie(string name) => bones["mixamorig:" + name];
        hips = bones["Hips"];
        cookieHips = Cookie("Hips");
        cookieRest = cookieHips.localPosition;
        spine = Cookie("Spine");
        chest = Cookie("Spine1");
        head = Cookie("Head");
        joints = model.GetComponentInChildren<SkinnedMeshRenderer>().bones;
        basePose = new Quaternion[joints.Length];
        left = (bones["LeftUpperArm"], bones["LeftHand"], Cookie("LeftForeArm"), Cookie("LeftHand"));
        right = (bones["RightUpperArm"], bones["RightHand"], Cookie("RightForeArm"), Cookie("RightHand"));
    }

    static void AimArm((Transform shoulder, Transform hand, Transform arm, Transform wrist) limb, float side)
    {
        // The original hammer swing passes behind the shoulder. Follow its 3D
        // direction continuously, keeping the short biscuit arms outside the torso.
        var reach = limb.arm.parent.InverseTransformDirection(limb.hand.position - limb.shoulder.position).normalized;
        reach.x = side * Mathf.Max(.63f, side * reach.x);
        limb.arm.localRotation = Quaternion.FromToRotation(limb.wrist.localPosition, reach);
    }

    void LateUpdate()
    {
        // The humanoid kneels during the strike. Keep the cookie's wide feet
        // planted and transfer the lean and hand movement from the same clip.
        cookieHips.localPosition = cookieRest;
        foreach (var joint in joints) joint.localRotation = Quaternion.identity;
        var shoulders = (left.shoulder.position + right.shoulder.position) * .5f;
        var torso = body.InverseTransformDirection(shoulders - hips.position);
        float lean = Mathf.Clamp(Mathf.Atan2(-torso.z, torso.y) * Mathf.Rad2Deg, -8, 32);
        spine.localRotation = Quaternion.AngleAxis(-.64f * lean, Vector3.right);
        chest.localRotation = Quaternion.AngleAxis(-.36f * lean, Vector3.right);
        head.localRotation = Quaternion.AngleAxis(.2f * lean, Vector3.right);
        AimArm(left, 1);
        AimArm(right, -1);
        if (walkWeight > 0 && walk != null) BlendWalk();
        // Keep the hammer's animated orientation and centre the grip in the new palm.
        hammer.transform.position = right.wrist.position;
    }

    void BlendWalk()
    {
        for (int i = 0; i < joints.Length; i++) basePose[i] = joints[i].localRotation;
        walk.SampleAnimation(body.gameObject, walkPhase * walk.length);
        cookieHips.localPosition = Vector3.Lerp(cookieRest, cookieHips.localPosition, walkWeight);
        for (int i = 0; i < joints.Length; i++)
            joints[i].localRotation = Quaternion.Slerp(basePose[i], joints[i].localRotation, walkWeight);
    }

    public void GoTo(Vector3 point, Vector3 lookAt)
    {
        destination=point;facing=lookAt;hasDestination=true;SetWorking(false);
    }
    public void SetWorking(bool value)
    {
        Working=value;if(animator!=null)animator.SetBool("Working",value);
        if(hammer!=null)hammer.SetActive(value);
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        Vector3 start = transform.position;
        Vector3 delta=Vector3.ProjectOnPlane(destination-transform.position,Vector3.up);
        float speed=0;
        if(hasDestination)
        {
            if(delta.magnitude<.16f)hasDestination=false;
            else
            {
                speed=2.8f;transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),450*Time.deltaTime);
                controller.Move(delta.normalized*Mathf.Min(speed*Time.deltaTime,delta.magnitude));
            }
        }
        if(!hasDestination)
        {
            Vector3 look=Vector3.ProjectOnPlane(facing-transform.position,Vector3.up);
            if(look.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(look),450*Time.deltaTime);
        }
        if(controller.isGrounded&&verticalVelocity<0)verticalVelocity=-2;
        verticalVelocity+=Physics.gravity.y*Time.deltaTime;controller.Move(Vector3.up*verticalVelocity*Time.deltaTime);
        float distance = Vector3.ProjectOnPlane(transform.position - start, Vector3.up).magnitude;
        walkPhase = Mathf.Repeat(walkPhase + distance / MetresPerCycle, 1);
        walkWeight = Mathf.MoveTowards(walkWeight, speed > 0 && distance > .00001f ? 1 : 0, Time.deltaTime / .12f);
        animator.SetFloat("Speed",speed>.1f?1:0,.12f,Time.deltaTime);
    }
}
