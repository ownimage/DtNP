using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SantaPlayer : MonoBehaviour
{
    CharacterController controller;
    Animator animator;
    float verticalVelocity;
    public bool IsMoving { get; private set; }
    public Vector3 MovementDirection { get; private set; }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        Move(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
            Input.GetKey(KeyCode.LeftShift), Input.GetKeyDown(KeyCode.Space), Time.deltaTime);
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
        using var guiScale=NorthPoleGui.Begin();
        GUI.Box(new Rect(16, 16, 560, 58), "DEFEND THE NORTH POLE — RTS VIEW\nWASD: move  •  Shift: run  •  Q / E: rotate  •  Wheel: zoom\nMiddle drag: pan  •  Home: follow Santa  •  M: minimap");
    }
}
