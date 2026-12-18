using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ElfBuilder : MonoBehaviour
{
    public GameObject hammer;
    CharacterController controller;
    Animator animator;
    readonly List<(Transform source, Transform target, Quaternion offset)> pose = new();
    Transform hips, body;
    const float MetresPerCycle = 1.45f;
    AnimationClip walk;
    float walkPhase, walkWeight;
    Quaternion[] basePose;
    Quaternion leftWristRest, rightWristRest;
    Vector3 restHips;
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
        void Map(string source, string target)
        {
            var from = bones[source];
            var to = Cookie(target);
            pose.Add((from, to, Quaternion.Inverse(from.rotation) * to.rotation));
        }

        hips = bones["Hips"];
        restHips = transform.InverseTransformPoint(hips.position);
        Map("Hips", "Hips");
        Map("Spine", "Spine");
        Map("Chest", "Spine1");
        Map("Neck", "Neck");
        Map("Head", "Head");
        foreach (string side in new[] { "Left", "Right" })
        {
            Map(side + "UpperLeg", side + "UpLeg");
            Map(side + "LowerLeg", side + "Leg");
            Map(side + "UpperArm", side + "ForeArm");
        }
        left = (bones["LeftUpperArm"], bones["LeftHand"], Cookie("LeftForeArm"), Cookie("LeftHand"));
        right = (bones["RightUpperArm"], bones["RightHand"], Cookie("RightForeArm"), Cookie("RightHand"));
        leftWristRest = left.wrist.localRotation;
        rightWristRest = right.wrist.localRotation;
        basePose = new Quaternion[pose.Count];
    }

    // The cookie has one arm segment per side. Aim it along the animated reach,
    // preserving upper-arm twist and the original hand's hammer orientation.
    static void AimArm((Transform shoulder, Transform hand, Transform arm, Transform wrist) limb)
    {
        var reach = limb.hand.position - limb.shoulder.position;
        var axis = limb.wrist.position - limb.arm.position;
        limb.arm.rotation = Quaternion.FromToRotation(axis, reach) * limb.arm.rotation;
    }

    void LateUpdate()
    {
        body.localPosition = transform.InverseTransformPoint(hips.position) - restHips;
        foreach (var joint in pose) joint.target.rotation = joint.source.rotation * joint.offset;
        AimArm(left);
        AimArm(right);
        left.wrist.localRotation = leftWristRest;
        right.wrist.localRotation = rightWristRest;
        if (walkWeight > 0 && walk != null) BlendWalk();
        // The hand joint starts at the cuff. The palm centre lies another
        // 0.077 source units along the 0.110-unit forearm axis.
        hammer.transform.position = right.wrist.position + .7f * (right.wrist.position - right.arm.position);
    }

    void BlendWalk()
    {
        // Sample last so the humanoid pose cannot overwrite the cookie's own stride.
        for (int i = 0; i < pose.Count; i++) basePose[i] = pose[i].target.localRotation;
        walk.SampleAnimation(body.gameObject, walkPhase * walk.length);
        for (int i = 0; i < pose.Count; i++)
        {
            var bone = pose[i].target;
            bone.localRotation = Quaternion.Slerp(basePose[i], bone.localRotation, walkWeight);
        }
        left.wrist.localRotation = Quaternion.Slerp(leftWristRest, left.wrist.localRotation, walkWeight);
        right.wrist.localRotation = Quaternion.Slerp(rightWristRest, right.wrist.localRotation, walkWeight);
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
