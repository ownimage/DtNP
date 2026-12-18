using System.Collections.Generic;
using UnityEngine;

public sealed class PixieDustClump : MonoBehaviour
{
    public const int Yield = 5;
    public const float CollectSeconds = 2;
    public static readonly HashSet<PixieDustClump> Clumps = new();
    public ElfBuilder ClaimedBy { get; set; }
    internal NorthPolePixies Owner;
    bool collected;
    void OnEnable() => Clumps.Add(this);
    void OnDisable() { Clumps.Remove(this);ClaimedBy=null; }
    public bool Collect(SantaResources inventory, ElfBuilder worker)
    {
        if(collected || inventory==null || worker==null || ClaimedBy!=worker)return false;
        collected=true;
        inventory.AddPixieDust(Yield);
        if(Owner!=null)Owner.RemoveDeposit(transform.position);
        Clumps.Remove(this);
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }
}
