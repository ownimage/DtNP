using UnityEngine;

public sealed class DwarfAxe : MonoBehaviour
{
    public const float Range = 3.2f, Windup = .45f, Cooldown = 1.25f;
    public bool Attacking { get; private set; }
    public int Hits { get; private set; }
    float strikeAt, readyAt;
    GameObject warning;
    Material warningMaterial;
    public static void Request()
    {
        if (NorthPoleHome.LocalInputBlocked) return;
        if (NorthPoleNetwork.IsClient) NorthPoleNetwork.RequestAxe();
        else DarkElfIndustry.Instance?.GetComponent<DwarfAxe>()?.TryAttack();
    }
    public bool TryAttack()
    {
        if (!NorthPoleMatch.CanChange || NorthPoleHome.IsPaused || Attacking || Time.time < readyAt || GetComponent<DwarfHealth>().IsDead) return false;
        Attacking = true; strikeAt = Time.time + Windup; readyAt = Time.time + Cooldown;
        GetComponent<EvilDwarfBuilding>()?.StopMining();
        warning = GameObject.CreatePrimitive(PrimitiveType.Cylinder); warning.name = "Axe windup danger circle";
        warning.transform.position = transform.position + Vector3.up * .05f;
        warning.transform.localScale = new Vector3(Range*2, .025f, Range*2);
        var collider = warning.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
        warningMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")); warningMaterial.color = new Color(1,.35f,.08f);
        warning.GetComponent<Renderer>().sharedMaterial = warningMaterial;
        return true;
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused || !NorthPoleMatch.CanChange || GetComponent<DwarfHealth>().IsDead) return;
        if (NorthPoleTeam.LocalActor(this) && NorthPoleHome.PlayingEvilDwarf && NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Q)) TryAttack();
        if (!Attacking || Time.time < strikeAt) return;
        Attacking = false; Destroy(warning); Destroy(warningMaterial);
        var seen = new System.Collections.Generic.HashSet<MonoBehaviour>();
        foreach (var collider in Physics.OverlapSphere(transform.position, Range))
        {
            var target = NorthPoleDamage.Target(collider);
            if (!NorthPoleDamage.Hostile(target, NorthPoleSide.Dwarf,transform) || !seen.Add(target) ||
                Vector3.Distance(target.transform.position, transform.position) > Range ||
                !NorthPoleDamage.Visible(transform.position + Vector3.up*1.2f, target, transform)) continue;
            ((INorthPoleDamageable)target).Damage(18); Hits++;
        }
    }
    void OnDestroy() { if (warning != null) Destroy(warning); if (warningMaterial != null) Destroy(warningMaterial); }
}
