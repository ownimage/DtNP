using UnityEngine;

public sealed class FortCannon : MonoBehaviour
{
    public const int MaxLevel = 4;
    public const float CycleSeconds = 2.4f;
    public Transform turret, barrel, muzzle, firstBarrel;
    public Material projectileMaterial;
    public bool Operational { get; private set; }
    public int ShotsFired { get; private set; }
    public int Level { get; private set; } = 1;
    static readonly Vector2[][] Layouts =
    {
        new[] { Vector2.zero },
        new[] { new Vector2(-.32f, 0), new Vector2(.32f, 0) },
        new[] { new Vector2(-.32f, -.23f), new Vector2(.32f, -.23f), new Vector2(0, .32f) },
        new[] { new Vector2(-.32f, -.31f), new Vector2(.32f, -.31f), new Vector2(-.32f, .31f), new Vector2(.32f, .31f) }
    };
    readonly Transform[] barrels = new Transform[MaxLevel];
    MonoBehaviour target;
    const float RecoilSeconds = .24f;
    float nextSearch, nextShot, recoilTime;

    public void Activate() => Operational = true;

    // The new barrel gets its own construction reveal. Existing barrels stay operational.
    internal GameObject BeginUpgrade()
    {
        if (Level >= MaxLevel || barrels[Level] != null) return null;
        barrels[0] = firstBarrel;
        barrels[Level] = Instantiate(firstBarrel, barrel, false);
        barrels[Level].name = "Gilt barrel " + (Level + 1);
        for (int i = 0; i <= Level; i++) barrels[i].localPosition = Layouts[Level][i];
        return barrels[Level].gameObject;
    }

    internal void FinishUpgrade()
    {
        if (Level < MaxLevel && barrels[Level] != null) Level++;
    }

    internal Vector3 Origin(int i)
    {
        var tube = i == 0 ? firstBarrel : barrels[i];
        return muzzle.position + barrel.TransformVector(tube.localPosition);
    }

    void Update()
    {
        if (NorthPoleHome.IsPaused || !Operational) return;
        AnimateVolley(Time.deltaTime);
        if (Time.time >= nextSearch)
        {
            nextSearch = Time.time + .4f;
            float best = 22 * 22;
            target = null;
            foreach (var enemy in FindObjectsByType<MonoBehaviour>())
            {
                if (!NorthPoleDamage.Hostile(enemy, NorthPoleSide.Santa,transform)) continue;
                float distance = (enemy.transform.position - transform.position).sqrMagnitude;
                if (distance < best) { best = distance; target = enemy; }
            }
        }
        if (target == null) return;
        Vector3 aim = target.transform.position + Vector3.up * 1.1f;
        if (!AimAt(aim, Time.deltaTime) || Time.time < nextShot) return;
        // Use one sight line for the entire volley. Each SnowRocket still collides independently.
        if (!Physics.Raycast(muzzle.position, (aim - muzzle.position).normalized, out var hit, 22,
            ~(1 << 2), QueryTriggerInteraction.Ignore) || NorthPoleDamage.Target(hit.collider) != target)
            return;
        for (int i = 0; i < Level; i++)
        {
            Vector3 origin = Origin(i);
            CreateShot(origin).AddComponent<SnowRocket>().Launch((aim - origin).normalized, transform, NorthPoleAudio.Shot.Cannon);
        }
        nextShot = Time.time + CycleSeconds;
        NorthPoleAudio.Play(NorthPoleAudio.Shot.Cannon, muzzle.position);
    }

    internal bool AimAt(Vector3 aim, float seconds)
    {
        Vector3 flat = Vector3.ProjectOnPlane(aim - turret.position, Vector3.up);
        if (flat.sqrMagnitude < .01f) return false;
        turret.rotation = Quaternion.RotateTowards(turret.rotation, Quaternion.LookRotation(flat), 160 * seconds);
        float pitch = Mathf.Atan2(turret.position.y - aim.y, flat.magnitude) * Mathf.Rad2Deg;
        barrel.localRotation = Quaternion.Euler(pitch, 0, 0);
        return Vector3.Angle(turret.forward, flat) <= 5;
    }

    internal void AnimateVolley(float seconds)
    {
        if (recoilTime <= 0) return;
        recoilTime = Mathf.Max(0, recoilTime - seconds);
        float t = 1 - recoilTime / RecoilSeconds;
        barrel.localPosition = barrel.localRotation * Vector3.back * (.19f * Mathf.Sin(Mathf.PI * t));
    }

    internal GameObject CreateShot(Vector3 origin)
    {
        ShotsFired++;
        recoilTime = RecoilSeconds;
        var shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shot.name = "Igloo cannon snowball";
        shot.transform.position = origin;
        shot.transform.localScale = Vector3.one * .24f;
        var collider = shot.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        shot.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
        return shot;
    }
}
