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
        if (NorthPoleHome.IsPaused || GetComponent<SantaHealth>()?.IsDead == true) return;
        if (NorthPoleTeam.RemoteActor(this)) { MoveWorld(NorthPoleNetwork.DwarfMovement, NorthPoleNetwork.DwarfRunning, NorthPoleNetwork.ConsumeRemoteJump(), Time.deltaTime); return; }
        if (!NorthPoleNetwork.Active && NorthPoleHome.PlayingEvilDwarf) { BuildThreeBases(Time.deltaTime); return; }
        Move(NorthPoleInput.Movement,
            NorthPoleInput.RunHeld, NorthPoleInput.JumpPressed, Time.deltaTime);
    }

    DarkElfNavigator baseNavigator;
    Vector3? nextBase;
    int searchIndex;
    float searchAgain;
    readonly System.Collections.Generic.HashSet<Vector2Int> unreachableBases = new System.Collections.Generic.HashSet<Vector2Int>();
    void BuildThreeBases(float dt)
    {
        var building=NorthPoleTeam.Of(this)?.Bases ?? BaseBuildingGame.Instance;
        if(building==null)return;
        if(baseNavigator==null)baseNavigator=new DarkElfNavigator(transform,controller);
        IsMoving=false;MovementDirection=Vector3.zero;
        if(building.Sites.Length<3)
        {
            if(!nextBase.HasValue && Time.time>=searchAgain)
            {
                // Search a deterministic square spiral, a few footprints per frame.
                for(int attempt=0;attempt<4;attempt++)
                {
                    // Try prepared clearings before falling back to the full map search.
                    int index = searchIndex++ - NorthPoleLandscape.FortClearings.Length;
                    if (index < 0)
                    {
                        var plot = NorthPoleLandscape.FortClearings[index + NorthPoleLandscape.FortClearings.Length];
                        if (!unreachableBases.Contains(Vector2Int.RoundToInt(plot / 4)) &&
                            building.CanPlaceBase(new Vector3(plot.x, 0, plot.y), out var prepared, out _))
                        { nextBase = prepared; break; }
                        continue;
                    }
                    int ring=Mathf.CeilToInt((Mathf.Sqrt(index+1)-1)/2);
                    int side=Mathf.Max(1,ring*2), offset=index-(2*ring-1)*(2*ring-1);
                    int edge=offset/side, along=offset%side;
                    var cell=edge==0?new Vector2Int(-ring+along,-ring):edge==1?new Vector2Int(ring,-ring+along):edge==2?new Vector2Int(ring-along,ring):new Vector2Int(-ring,ring-along);
                    if(ring>48){searchIndex=0;searchAgain=Time.time+5;break;}
                    if(unreachableBases.Contains(cell))continue;
                    if(building.CanPlaceBase(new Vector3(cell.x*4,0,cell.y*4),out var center,out _))
                    {nextBase=center;break;}
                }
            }
            if(nextBase.HasValue)
            {
                var before=transform.position;
                if(baseNavigator.MoveTo(nextBase.Value,dt,6,.6f))
                {
                    // Wait here while the shared helpers collect the house cost.
                    if (building.Inventory.Wood >= SantaResources.HouseCost)
                    {
                        building.CreateBase(nextBase.Value,4,4,true);
                        nextBase=null;searchIndex=0;
                    }
                }
                else if(baseNavigator.Failed)
                {
                    unreachableBases.Add(new Vector2Int(Mathf.RoundToInt(nextBase.Value.x/4),Mathf.RoundToInt(nextBase.Value.z/4)));
                    nextBase=null;
                }
                MovementDirection=Vector3.ProjectOnPlane(transform.position-before,Vector3.up)/Mathf.Max(dt,.001f);
                IsMoving=MovementDirection.sqrMagnitude>.01f;
            }
            else baseNavigator.Stand(dt);
        }
        else baseNavigator.Stand(dt);
        if(animator!=null){animator.SetFloat("Speed",IsMoving?2:0,.12f,dt);animator.SetBool("Airborne",!controller.isGrounded);}
    }

    public void Move(Vector2 input, bool running, bool jumping, float deltaTime)
    {
        if (Camera.main == null) return;
        var camera = Camera.main.transform;
        Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
        Vector3 direction = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1);
        MoveWorld(direction,running,jumping,deltaTime);
    }
    public void MoveWorld(Vector3 direction, bool running, bool jumping, float deltaTime)
    {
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
        if (NorthPoleMenuUI.Active) return;
        if ((NorthPoleHome.LocalInputBlocked || NorthPoleHome.PlayingEvilDwarf)) return;
        using var guiScale=NorthPoleGui.Begin();
        GUI.Label(new Rect(16, 82, 700, 65), NorthPoleHome.SantaObjective, new GUIStyle(GUI.skin.box) { wordWrap = true });
        GUI.Box(new Rect(16, 16, 700, 58), "DEFEND THE NORTH POLE \u2014 RTS VIEW\nWASD: move  \u2022  Shift: run  \u2022  Q / E: rotate  \u2022  Wheel: zoom\nMiddle drag: pan  \u2022  Alt + middle drag: orbit  \u2022  Home: follow Santa  \u2022  M: minimap");
    }
}
