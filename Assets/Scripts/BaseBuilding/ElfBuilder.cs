using System.Collections.Generic;
using UnityEngine;

public enum HelperRole { WoodGatherer, Builder }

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
    DarkElfNavigator navigator;
    public FortBaseSite Site { get; private set; }
    public bool OnSite { get; private set; }
    public HarvestableTree Tree { get; private set; }
    readonly HashSet<HarvestableTree> rejected = new();
    FortBaseSite blockedSite;
    Vector3 approach, lastPosition;
    float chopTime, retryTree, retrySite, stalled;
    public bool Working { get; private set; }
    public bool Arrived => !hasDestination;
    public HelperRole Role { get; private set; }
    public HelperRole RequestedRole { get; private set; }
    public string Activity => Site != null ? Site.JobName :
        Role == HelperRole.Builder ? "Available for construction" :
        Tree == null ? "Looking for a tree" : Working ? "Chopping wood" : "Walking to a tree";

    public void SetRole(HelperRole role)
    {
        RequestedRole = role;
        if (role == Role || (Site != null && Site.Busy && OnSite)) return;
        if (Site != null) Site.ReleaseWorker(this);
        else Assign(null);
        Role = role;
        retryTree = 0;
    }

    void Awake()
    {
        controller=GetComponent<CharacterController>();animator=GetComponentInChildren<Animator>();
        if(hammer!=null)hammer.SetActive(false);
        navigator = new DarkElfNavigator(transform, controller, .75f);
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
    internal bool CanVisit(FortBaseSite site) => site != blockedSite || Time.time >= retrySite;

    internal void Assign(FortBaseSite site)
    {
        Site = site;
        if (site == null) Role = RequestedRole;
        OnSite = hasDestination = false;
        Tree = null;
        stalled = chopTime = 0;
        lastPosition = transform.position;
        rejected.Clear();
        SetWorking(false);
        navigator.Stand(0);
    }

    bool Travel(Vector3 point, float dt)
    {
        if (navigator.MoveTo(point, dt, 2.8f, .25f))
        {
            stalled = 0;
            return true;
        }
        if ((transform.position - lastPosition).sqrMagnitude > .16f)
        {
            lastPosition = transform.position;
            stalled = 0;
        }
        stalled += dt;
        if (!navigator.Failed && stalled < 3) return false;
        if (Site != null)
        {
            blockedSite = Site;
            retrySite = Time.time + 5;
            Site.ReleaseWorker(this);
        }
        else DropTree(true);
        return false;
    }

    void DropTree(bool failed)
    {
        if (failed && Tree != null) rejected.Add(Tree);
        else rejected.Clear();
        Tree = null;
        chopTime = stalled = 0;
        SetWorking(false);
        retryTree = Time.time + .25f;
    }

    void FindTree()
    {
        float best = float.PositiveInfinity;
        var game = BaseBuildingGame.Instance;
        foreach (var tree in HarvestableTree.Trees)
        {
            if (tree == null || !tree.CanHarvest || rejected.Contains(tree)) continue;
            float d = (tree.transform.position - transform.position).sqrMagnitude;
            if (d >= best || game.Claimed(tree)) continue;
            best = d;
            Tree = tree;
        }
        if (Tree == null)
        {
            rejected.Clear();
            retryTree = Time.time + 2;
            return;
        }
        Vector3 trunk = Tree.transform.position;
        Vector3 radial = Vector3.ProjectOnPlane(transform.position - trunk, Vector3.up).normalized;
        if (radial.sqrMagnitude < .01f) radial = Vector3.forward;
        var extents = Tree.GroundReservation.extents;
        float distance = Mathf.Clamp(Mathf.Max(extents.x, extents.z) + .5f, 1.4f, 3.8f);
        for (int i = 0; i < 12; i++)
        {
            Vector3 point = SnowmanEnemyGame.Ground(trunk + Quaternion.Euler(0, i * 30, 0) * radial * distance);
            if (!navigator.Clear(point)) continue;
            approach = point;
            return;
        }
        DropTree(true);
    }

    void GatherWood(float dt)
    {
        if (Tree != null && !Tree.CanHarvest) DropTree(false);
        if (Tree == null && Time.time >= retryTree) FindTree();
        if (Tree == null) { navigator.Stand(dt); return; }
        if (Working) navigator.Stand(dt);
        else if (!Travel(approach, dt)) return;
        Vector3 delta = Tree.transform.position - transform.position;
        if (delta.magnitude > SantaHarvesting.Reach ||
            (Physics.Raycast(transform.position + Vector3.up, delta.normalized, out var hit,
                delta.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(Tree.transform)))
        {
            DropTree(true);
            return;
        }
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(delta, Vector3.up));
        if (!controller.isGrounded) return;
        if (!Working) SetWorking(true);
        chopTime += dt;
        if (chopTime < SantaHarvesting.ChopSeconds) return;
        Tree.Fell(BaseBuildingGame.Instance.Inventory, transform.position);
        DropTree(false);
    }

    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        float dt = Time.deltaTime;
        Vector3 start = transform.position;
        if (Site == null)
        {
            if (Role == HelperRole.WoodGatherer) GatherWood(dt);
            else navigator.Stand(dt);
        }
        else if (!OnSite) OnSite = Travel(Site.transform.position, dt);
        else if (hasDestination)
        {
            // The builder uses the open courtyard between work stations.
            Vector3 delta = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
            if (delta.magnitude < .16f)
            {
                hasDestination = false;
                navigator.Stand(dt);
            }
            else
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 450 * dt);
                controller.Move(Vector3.ClampMagnitude(delta, 2.8f * dt));
                navigator.Stand(dt);
            }
        }
        else
        {
            navigator.Stand(dt);
            Vector3 look = Vector3.ProjectOnPlane(facing - transform.position, Vector3.up);
            if (look.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 450 * dt);
        }
        float distance = Vector3.ProjectOnPlane(transform.position - start, Vector3.up).magnitude;
        bool moving = distance > .1f * dt;
        walkPhase = Mathf.Repeat(walkPhase + distance / MetresPerCycle, 1);
        walkWeight = Mathf.MoveTowards(walkWeight, moving ? 1 : 0, dt / .12f);
        animator.SetFloat("Speed", moving ? 1 : 0, .12f, dt);
    }
}
