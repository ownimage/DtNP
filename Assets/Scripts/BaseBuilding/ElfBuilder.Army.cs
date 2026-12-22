using UnityEngine;

public sealed partial class ElfBuilder : INorthPoleDamageable
{
    public NorthPoleSide Side => NorthPoleSide.Santa;
    public float Health { get; private set; } = 60;
    public bool IsDead => Health <= 0;
    public int Level { get; private set; } = 1;
    public FortBaseSite Factory { get; private set; }
    public int ButtonsFired { get; private set; }
    float nextVolley, nextEnemySearch;
    MonoBehaviour armyTarget;
    internal void SetFactory(FortBaseSite factory, int level)
    {
        Factory = factory; Level = Mathf.Clamp(level,1,3);
        name += " • L" + Level;
    }
    public void Damage(float amount)
    {
        if (!NorthPoleMatch.CanChange || IsDead || amount <= 0 || float.IsNaN(amount)) return;
        Health = Mathf.Max(0,Health-amount);
        if (!IsDead) return;
        if (Site != null) Site.ReleaseWorker(this);
        ReleaseDust(); Destroy(gameObject);
    }
    void TickArmy(float dt)
    {
        SetWorking(false);
        if (Time.time >= nextEnemySearch)
        {
            nextEnemySearch = Time.time + .5f; armyTarget = null;
            float best = 35*35;
            foreach (var target in FindObjectsByType<MonoBehaviour>())
            {
                if (!NorthPoleDamage.Hostile(target,Side,transform)) continue;
                float distance = (target.transform.position-transform.position).sqrMagnitude;
                if (distance < best) { best = distance; armyTarget = target; }
            }
        }
        if (!NorthPoleDamage.Hostile(armyTarget,Side,transform))
        {
            var santa = OwnedGame.Player.transform;
            if (Vector3.Distance(santa.position,transform.position) > 6) Travel(santa.position,dt);
            else navigator.Stand(dt);
            return;
        }
        var aim = armyTarget.transform.position + Vector3.up*1.2f;
        var origin = transform.position + Vector3.up*1.25f;
        bool visible = NorthPoleDamage.Visible(origin,armyTarget,transform);
        if (Vector3.Distance(transform.position,armyTarget.transform.position)>12 || !visible)
        { Travel(armyTarget.transform.position,dt); return; }
        navigator.Stand(dt);
        var flat = Vector3.ProjectOnPlane(aim-transform.position,Vector3.up);
        if (flat.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat),450*dt);
        if (Time.time < nextVolley || Vector3.Angle(transform.forward,flat)>10) return;
        for (int i=0;i<Level;i++)
        {
            var start = origin + Vector3.up*(i-1)*.22f + transform.forward*.55f;
            GumdropButton.Fire(start,aim,transform,i); ButtonsFired++;
        }
        nextVolley = Time.time + 1.6f;
    }
}
