using UnityEngine;

// Applied after the locomotion Animator: feet keep their animations, hands stay on the weapon.
[DefaultExecutionOrder(200)]
public sealed class SantaWeaponPose : MonoBehaviour
{
    public const float StanceYaw = 48f;
    SantaImportedVisual supplied;
    public float StanceAngle => supplied != null ? supplied.StanceAngle : StanceYaw;
    Transform weapon, rightUpper, rightLower, rightHand, leftUpper, leftLower, leftHand, spine, chest, neck, head;
    Vector3 aimPoint;
    bool hasAim;
    bool lookAtAim;
    public Vector3 SupportPalm { get; private set; }
    public Vector3 TriggerPalm { get; private set; }
    public float SupportError { get; private set; }
    public float TriggerError { get; private set; }

    public void Initialize(Transform weaponRoot)
    {
        weapon = weaponRoot;
        supplied = GetComponent<SantaImportedVisual>();
        var animator = GetComponentInChildren<Animator>();
        if (animator == null || !animator.isHuman) return;
        rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        neck = animator.GetBoneTransform(HumanBodyBones.Neck);
    }

    public void SetAimPoint(Vector3 point, bool turnHead = true) { aimPoint = point; hasAim = true; lookAtAim = turnHead; }
    public void ClearAimPoint() { hasAim = false; lookAtAim = false; }
    void LateUpdate() { if (!NorthPoleHome.IsPaused) ApplyPose(); }

    public void ApplyPose()
    {
        if (supplied != null) {
            supplied.ApplyAim(weapon,hasAim,aimPoint);
            SupportPalm=supplied.SupportPalm;TriggerPalm=supplied.TriggerPalm;
            SupportError=TriggerError=0;return;
        }
        if (weapon == null || rightUpper == null || leftHand == null) return;
        // Override the borrowed locomotion's forward lean with a stable upper-body aiming stance.
        // The animated hips and legs still provide the walk/run cycle and body bob.
        if (spine != null) spine.rotation = transform.rotation;
        if (chest != null) chest.rotation = transform.rotation;
        if (neck != null) neck.rotation = transform.rotation;
        // The tube's underside sits on top of the shoulder, rather than at the arm's centre.
        weapon.position = rightUpper.position + transform.up * .33f
            + transform.right * .025f + transform.forward * .29f;
        Vector3 direction = hasAim ? aimPoint - weapon.position
            : transform.TransformDirection(Quaternion.Euler(0, -StanceYaw, 0) * Vector3.forward);
        Vector3 localDirection = transform.InverseTransformDirection(direction.normalized);
        float yaw = Mathf.Clamp(Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg, -58f, -38f);
        float pitch = Mathf.Clamp(Mathf.Atan2(localDirection.y,
            new Vector2(localDirection.x, localDirection.z).magnitude) * Mathf.Rad2Deg, -12f, 20f);
        weapon.rotation = transform.rotation * Quaternion.Euler(-pitch, yaw, 0);
        if (!Reachable(weapon.rotation))
        {
            Quaternion rest = transform.rotation * Quaternion.Euler(0, -StanceYaw, 0);
            Quaternion wanted = weapon.rotation;
            float low = 0, high = 1;
            for (int i = 0; i < 10; i++)
            {
                float middle = (low + high) * .5f;
                if (Reachable(Quaternion.Slerp(rest, wanted, middle))) low = middle;
                else high = middle;
            }
            weapon.rotation = Quaternion.Slerp(rest, wanted, low);
        }

        // Santa stands at an angle to the target so his short cartoon arms can reach both grips.
        SupportPalm = weapon.TransformPoint(new Vector3(-.34f, -.205f, .50f));
        TriggerPalm = weapon.TransformPoint(new Vector3(0, -.30f, .12f));
        Quaternion supportRotation = Quaternion.LookRotation(weapon.right, weapon.up);
        Quaternion triggerRotation = Quaternion.LookRotation(-weapon.right, weapon.forward);
        Vector3 leftPalmOffset = new Vector3(-.047f, 0, .005f);
        Vector3 rightPalmOffset = new Vector3(.047f, 0, .005f);
        Solve(leftUpper, leftLower, leftHand, SupportPalm - supportRotation * leftPalmOffset,
            supportRotation, leftUpper.position - transform.right * .25f - transform.up * .4f + transform.forward * .3f);
        Solve(rightUpper, rightLower, rightHand, TriggerPalm - triggerRotation * rightPalmOffset,
            triggerRotation, rightUpper.position + transform.right * .28f - transform.up * .35f + transform.forward * .18f);
        SupportError = Vector3.Distance(leftHand.TransformPoint(leftPalmOffset), SupportPalm);
        TriggerError = Vector3.Distance(rightHand.TransformPoint(rightPalmOffset), TriggerPalm);
        if (head != null) head.rotation = Quaternion.LookRotation(lookAtAim ? weapon.forward : transform.forward, transform.up);
    }

    bool Reachable(Quaternion rotation)
    {
        Quaternion supportRotation = Quaternion.LookRotation(rotation * Vector3.right, rotation * Vector3.up);
        Quaternion triggerRotation = Quaternion.LookRotation(rotation * Vector3.left, rotation * Vector3.forward);
        Vector3 support = weapon.position + rotation * new Vector3(-.34f, -.205f, .50f)
            - supportRotation * new Vector3(-.047f, 0, .005f);
        Vector3 trigger = weapon.position + rotation * new Vector3(0, -.30f, .12f)
            - triggerRotation * new Vector3(.047f, 0, .005f);
        float leftReach = Vector3.Distance(leftUpper.position, leftLower.position) + Vector3.Distance(leftLower.position, leftHand.position);
        float rightReach = Vector3.Distance(rightUpper.position, rightLower.position) + Vector3.Distance(rightLower.position, rightHand.position);
        return Vector3.Distance(leftUpper.position, support) <= leftReach - .006f
            && Vector3.Distance(rightUpper.position, trigger) <= rightReach - .006f;
    }

    static void Solve(Transform upper, Transform lower, Transform hand, Vector3 target,
        Quaternion rotation, Vector3 elbowHint)
    {
        float upperLength = Vector3.Distance(upper.position, lower.position);
        float lowerLength = Vector3.Distance(lower.position, hand.position);
        Vector3 delta = target - upper.position;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f,
            upperLength + lowerLength - .001f);
        Vector3 direction = delta.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(elbowHint - upper.position, direction).normalized;
        if (bend.sqrMagnitude < .001f) bend = Vector3.ProjectOnPlane(Vector3.down, direction).normalized;
        float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2 * distance);
        float height = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
        Vector3 elbow = upper.position + direction * along + bend * height;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        hand.rotation = rotation;
    }
}
