using System.Collections.Generic;
using UnityEngine;

public enum NorthPoleSide { Santa, Dwarf }
public interface INorthPoleDamageable
{
    NorthPoleSide Side { get; }
    bool IsDead { get; }
    void Damage(float amount);
}

public static class NorthPoleDamage
{
    public static MonoBehaviour Target(Collider collider)
    {
        foreach (var part in collider.GetComponentsInParent<MonoBehaviour>())
            if (part is INorthPoleDamageable) return part;
        return null;
    }
    public static bool Hostile(MonoBehaviour target, NorthPoleSide side, Transform owner = null) => target != null &&
        target is INorthPoleDamageable health && !health.IsDead && (NorthPoleNetwork.Active
            ? NorthPoleTeam.Of(target) != null && NorthPoleTeam.Of(owner) != null && NorthPoleTeam.Of(target) != NorthPoleTeam.Of(owner)
            : health.Side != side);

    // Ignore the firing actor, but retain all solid cover and intervening actors.
    public static bool Visible(Vector3 origin, MonoBehaviour target, Transform owner)
    {
        foreach (var collider in target.GetComponentsInChildren<Collider>())
            if (collider.enabled && (collider.ClosestPoint(origin)-origin).sqrMagnitude < .00001f) return true;
        Vector3 delta = target.transform.position + Vector3.up * 1.2f - origin;
        float nearest = float.PositiveInfinity;
        Collider first = null;
        foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude + .25f,
            ~(1 << 2), QueryTriggerInteraction.Ignore))
        {
            if (owner != null && hit.transform.IsChildOf(owner) || hit.distance >= nearest) continue;
            nearest = hit.distance; first = hit.collider;
        }
        return first != null && Target(first) == target;
    }
    public static void Splash(Vector3 position, float radius, float damage, NorthPoleSide side, Transform owner)
    {
        var seen = new HashSet<MonoBehaviour>();
        foreach (var collider in Physics.OverlapSphere(position, radius, ~(1 << 2), QueryTriggerInteraction.Ignore))
        {
            var target = Target(collider);
            if (Hostile(target, side, owner) && seen.Add(target) && Visible(position + Vector3.up * .04f, target, owner))
                ((INorthPoleDamageable)target).Damage(damage);
        }
    }
}
