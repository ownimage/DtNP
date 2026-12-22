using UnityEngine;

public sealed class DwarfHealth : MonoBehaviour, INorthPoleDamageable
{
    public float Health { get; private set; } = 100;
    public NorthPoleSide Side => NorthPoleSide.Dwarf;
    public bool IsDead => Health <= 0;
    float flashUntil;
    public void Damage(float amount)
    {
        if (!NorthPoleMatch.CanChange || IsDead || amount <= 0 || float.IsNaN(amount)) return;
        Health = Mathf.Max(0, Health - amount); flashUntil = Time.time + .3f;
        if (IsDead)
        {
            GetComponent<EvilDwarfBuilding>()?.StopMining();
            var animator = GetComponentInChildren<Animator>();
            if (animator != null) { animator.SetBool("Working", false); animator.SetFloat("Speed", 0); }
            NorthPoleMatch.Defeated(Side,transform);
        }
    }
    public void ApplyNetworkHealth(float health) { if (NorthPoleNetwork.IsClient) Health = health; }
    void OnGUI()
    {
        if (NorthPoleHome.LocalInputBlocked || Camera.main == null) return;
        using var scale = NorthPoleGui.Begin();
        var p = NorthPoleGui.WorldToScreenPoint(Camera.main, transform.position + Vector3.up * 3);
        if (p.z <= 0) return;
        var old = GUI.color;
        GUI.color = Color.black; GUI.DrawTexture(new Rect(p.x-42, NorthPoleGui.Height-p.y,84,12), Texture2D.whiteTexture);
        GUI.color = Time.time < flashUntil ? Color.white : SnowmanTarget.HealthBarColor(Health/100);
        GUI.DrawTexture(new Rect(p.x-41, NorthPoleGui.Height-p.y+1,82*Health/100,10), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(p.x-70, NorthPoleGui.Height-p.y-24,140,24), $"Evil Dwarf {Health:0}/100");
    }
}
