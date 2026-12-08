using System;
using UnityEngine;
using Object = UnityEngine.Object;

// Advance only the displayed attack and its projectile while the main level is paused.
internal sealed class NorthPoleAttackShowreel
{
    internal const float Separation = 7f;
    readonly Transform santa;
    readonly Quaternion santaFacing;
    readonly Collider target;
    readonly Transform carrot;
    readonly TopHatAttack hat;
    readonly Func<Transform,bool> releaseHat;
    readonly Action hitSanta;
    SnowmanNose shot;
    float untilAttack, untilCarrotRestores, recoil;

    public NorthPoleAttackShowreel(GameObject snowmanPrefab, Transform stage, Transform santa)
    {
        this.santa = santa;
        santaFacing = santa.localRotation;
        var holder = new GameObject("Snowman");
        holder.transform.SetParent(stage, false);
        holder.transform.localPosition = Vector3.left * (Separation * .5f);
        holder.transform.localRotation = Quaternion.LookRotation(Vector3.right);
        holder.SetActive(false);
        var snowman = Object.Instantiate(snowmanPrefab, holder.transform, false);
        foreach (var behavior in snowman.GetComponentsInChildren<MonoBehaviour>(true))
            behavior.enabled = false;
        foreach (var collider in snowman.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        hat = snowman.GetComponent<TopHatAttack>();
        if (hat == null)
        {
            foreach (var part in snowman.GetComponentsInChildren<Transform>(true))
            {
                if (part.name != "Carrot nose") continue;
                carrot = part;
                break;
            }
        }
        holder.SetActive(true);

        // Separate target capsule so Santa's visual recoil does not move the hit volume.
        var capsule = santa.parent.gameObject.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(santa.localPosition.x, 1.2f, santa.localPosition.z);
        capsule.height = 2.4f;
        capsule.radius = .52f;
        capsule.enabled = false;
        target = capsule;
        releaseHat = ReleaseHat;
        hitSanta = () => recoil = .32f;
    }

    Vector3 Aim => target.bounds.center;

    public void Begin()
    {
        Reset();
        target.enabled = true;
        Physics.SyncTransforms();
        untilAttack = 1;
    }

    public void Reset()
    {
        if (shot != null)
        {
            shot.gameObject.SetActive(false);
            Object.Destroy(shot.gameObject);
        }
        shot = null;
        hat?.ResetPose();
        if (carrot != null) carrot.gameObject.SetActive(true);
        target.enabled = false;
        recoil = 0;
        santa.localRotation = santaFacing;
    }

    public void Advance(float seconds)
    {
        float dt = Mathf.Clamp(seconds, 0, .1f);
        recoil = Mathf.Max(0, recoil - dt);
        if (shot != null) shot.AdvanceFlight(dt);
        santa.localRotation = Quaternion.Euler(0, 0, -12 * Mathf.Sin(Mathf.PI * recoil / .32f)) * santaFacing;
        if (carrot != null && !carrot.gameObject.activeSelf && (untilCarrotRestores -= dt) <= 0)
            carrot.gameObject.SetActive(true);

        if (hat != null && hat.Attacking)
        {
            hat.AdvanceWindup(dt, releaseHat);
            return;
        }
        untilAttack -= dt;
        if (untilAttack > 0) return;
        if (hat != null)
        {
            hat.BeginWindup();
        }
        else if (carrot != null)
        {
            var heading = (Aim - carrot.position).normalized;
            var projectile = SnowmanEnemy.CreateCarrotShot(carrot, heading);
            Launch(projectile, heading, false);
            carrot.gameObject.SetActive(false);
            untilCarrotRestores = .65f;
        }
    }

    bool ReleaseHat(Transform newHat)
    {
        Launch(newHat.gameObject.AddComponent<SnowmanNose>(), (Aim - newHat.position).normalized, true);
        return true;
    }

    void Launch(SnowmanNose projectile, Vector3 heading, bool spin)
    {
        shot = projectile;
        shot.transform.SetParent(santa.parent, true);
        shot.LaunchForShowreel(heading, target, spin, hitSanta);
        untilAttack = 2.8f;
    }
}
