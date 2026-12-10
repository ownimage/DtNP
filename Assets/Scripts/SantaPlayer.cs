using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SantaPlayer : MonoBehaviour
{
    CharacterController controller;
    Animator animator;
    float verticalVelocity;
    public bool IsMoving { get; private set; }
    public Vector3 MovementDirection { get; private set; }

    public void Teleport(Vector3 point)
    {
        controller.enabled = false;
        transform.position = point;
        verticalVelocity = 0;
        IsMoving = false;
        MovementDirection = Vector3.zero;
        controller.enabled = true;
    }

    // Test the full, scaled capsule above the snow, not an igloo roof or a rig pivot.
    public bool TryGroundPosition(Vector3 point, out Vector3 position)
    {
        Vector3 scale = transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float halfHeight = Mathf.Max(radius, controller.height * Mathf.Abs(scale.y) * .5f);
        Vector3 offset = transform.TransformVector(controller.center);
        position = SnowmanEnemyGame.Ground(point);
        position.y += .08f + halfHeight - offset.y;
        Vector3 center = position + offset;
        Vector3 segment = Vector3.up * (halfHeight - radius);
        foreach (var obstacle in Physics.OverlapCapsule(center - segment, center + segment, radius,
            ~0, QueryTriggerInteraction.Ignore))
        {
            if (obstacle.transform.IsChildOf(transform) || Physics.GetIgnoreCollision(controller, obstacle)
                || Physics.GetIgnoreLayerCollision(gameObject.layer, obstacle.gameObject.layer)) continue;
            return false;
        }
        return true;
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        Move(NorthPoleInput.Movement,
            NorthPoleInput.Held(UnityEngine.InputSystem.Key.LeftShift), NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Space), Time.deltaTime);
    }

    public void Move(Vector2 input, bool running, bool jumping, float deltaTime)
    {
        if (Camera.main == null) return;
        var camera = Camera.main.transform;
        Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
        Vector3 direction = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1);
        IsMoving = direction.sqrMagnitude > .01f;
        MovementDirection = direction;
        if (IsMoving)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 720 * deltaTime);
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
        if (controller.isGrounded && jumping) verticalVelocity = 6;
        verticalVelocity += Physics.gravity.y * deltaTime;
        controller.Move((direction * (running ? 6 : 3.5f) + Vector3.up * verticalVelocity) * deltaTime);
        if (animator != null)
        {
            animator.SetFloat("Speed", direction.magnitude * (running ? 2 : 1), .12f, deltaTime);
            animator.SetBool("Airborne", !controller.isGrounded);
        }
    }

    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        GUI.Box(new Rect(16, 16, 700, 58), "DEFEND THE NORTH POLE \u2014 RTS VIEW\nWASD: move  \u2022  Shift: run  \u2022  Q / E: rotate  \u2022  Wheel: zoom\nMiddle drag: pan  \u2022  Alt + middle drag: orbit  \u2022  Home: follow Santa  \u2022  M: minimap");
    }
}
