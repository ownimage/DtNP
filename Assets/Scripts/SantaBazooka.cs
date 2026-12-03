using UnityEngine;

// Fire after the weapon pose has followed the animated shoulder and solved the hand positions.
[DefaultExecutionOrder(250)]
public class SantaBazooka : MonoBehaviour
{
    public Transform muzzle;
    float nextShot;
    bool shotRequested;
    Material rocketMaterial;
    SantaWeaponPose pose;
    SantaPlayer player;
    readonly RaycastHit[] aimHits = new RaycastHit[32];
    const float Range = 80;

    void Start()
    {
        pose = GetComponent<SantaWeaponPose>();
        player = GetComponent<SantaPlayer>();
        rocketMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        rocketMaterial.color = new Color(1, .55f, .08f);
    }
    void OnDestroy() { if (rocketMaterial != null) Destroy(rocketMaterial); }

    void Update()
    {
        shotRequested = false;
        if (Camera.main == null || Time.timeScale == 0 || muzzle == null) return;
        if (Input.GetKey(KeyCode.R) || BaseBuildingGame.PointerOverPanel() || SnowmanEnemyGame.PointerOverPanel()) { if (pose != null) pose.ClearAimPoint(); return; }
        bool aiming = Input.GetMouseButton(0) || Input.GetMouseButton(1);
        if (!aiming) { if (pose != null) pose.ClearAimPoint(); return; }
        var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        float rayRange = Camera.main.orthographic ? Camera.main.farClipPlane : Range;
        Vector3 aim = ray.GetPoint(rayRange);
        int count = Physics.RaycastNonAlloc(ray, aimHits, rayRange, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            if (aimHits[i].transform.IsChildOf(transform) || aimHits[i].distance >= nearest) continue;
            aim = aimHits[i].point;
            nearest = aimHits[i].distance;
        }
        if (float.IsPositiveInfinity(nearest) && new Plane(Vector3.up, Vector3.up).Raycast(ray, out float enter))
            aim = ray.GetPoint(enter);
        Vector3 flat = Vector3.ProjectOnPlane(aim - transform.position, Vector3.up);
        if ((player == null || !player.IsMoving) && flat.sqrMagnitude > 1)
        {
            var stance = Quaternion.LookRotation(flat) * Quaternion.Euler(0, SantaWeaponPose.StanceYaw, 0);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, stance, 720 * Time.deltaTime);
        }
        if (pose != null) pose.SetAimPoint(aim, player == null || !player.IsMoving);
        shotRequested = Input.GetMouseButton(0) && Time.time >= nextShot;
    }

    void LateUpdate()
    {
        if (!shotRequested || muzzle == null) return;
        nextShot = Time.time + .65f;
        var rocket = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rocket.name = "Bazooka snow rocket";
        rocket.transform.position = muzzle.position;
        rocket.transform.localScale = Vector3.one * .18f;
        var collider = rocket.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        rocket.GetComponent<Renderer>().sharedMaterial = rocketMaterial;
        rocket.AddComponent<SnowRocket>().Launch(muzzle.forward, transform);
    }

    void OnGUI()
    {
        var p = Input.mousePosition;
        GUI.Label(new Rect(p.x - 7, Screen.height - p.y - 12, 25, 25), "+");
        GUI.Label(new Rect(20, 78, 650, 24), "Left mouse: fire • Right mouse: aim • Movement controls facing while walking");
    }
}

