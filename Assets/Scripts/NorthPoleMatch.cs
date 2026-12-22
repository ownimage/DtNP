using UnityEngine;

// Resolve at the end of the frame so two lethal hits in one simulation frame draw.
[DefaultExecutionOrder(10000)]
public sealed class NorthPoleMatch : MonoBehaviour, INorthPoleLocalUI
{
    public enum Phase { Loading, Playing, Finished }
    public enum Outcome { None, Santa, Dwarf, Draw, Interrupted, Host, Client }
    public static NorthPoleMatch Instance { get; private set; }
    public static bool Sandbox { get; set; }
    public static bool Finished => Instance != null && Instance.State == Phase.Finished;
    public static bool CanChange => !NorthPoleNetwork.IsClient && !Finished;
    public Phase State { get; private set; }
    public Outcome Result { get; private set; }
    public string Reason { get; private set; } = "";
    public bool WasNetwork { get; private set; }
    bool santaDead, dwarfDead;
    int localSlot;
    public string Title => Result == Outcome.Draw ? "Draw" : Result == Outcome.Interrupted ? "Match interrupted" :
        (WasNetwork ? Result == (localSlot==1 ? Outcome.Client : Outcome.Host) : (Result == Outcome.Dwarf) == NorthPoleHome.PlayingEvilDwarf) ? "Victory" : "Defeat";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; Sandbox = false; }
    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    public static void Begin()
    {
        if (Instance == null) return;
        Instance.State = Phase.Playing; Instance.WasNetwork = NorthPoleNetwork.Active;
        Instance.localSlot=NorthPoleNetwork.LocalSlot;
        Instance.Result = Outcome.None; Instance.Reason = "";
        Instance.santaDead = Instance.dwarfDead = false;
        if (NorthPoleNetwork.Active) Sandbox = false;
    }
    public static void Defeated(NorthPoleSide side, Transform commander = null)
    {
        if (!CanChange || Sandbox || Instance == null || Instance.State != Phase.Playing) return;
        if (NorthPoleNetwork.Active ? NorthPoleTeam.Of(commander)?.Slot == 0 : side == NorthPoleSide.Santa) Instance.santaDead = true; else Instance.dwarfDead = true;
    }
    void LateUpdate()
    {
        if (!CanChange || State != Phase.Playing || !santaDead && !dwarfDead) return;
        var result = santaDead && dwarfDead ? Outcome.Draw : santaDead ? Outcome.Dwarf : Outcome.Santa;
        if (NorthPoleNetwork.Active && result != Outcome.Draw) result=santaDead?Outcome.Client:Outcome.Host;
        Finish(result, result == Outcome.Draw ? "Both commanders were defeated together." :
            NorthPoleNetwork.Active ? "Player " + (santaDead?"1":"2") + " commander was defeated." : santaDead ? "Santa was defeated." : "Evil Dwarf was defeated.");
        NorthPoleNetwork.BroadcastResult(Result, Reason);
    }
    public static void Finish(Outcome result, string reason)
    {
        if (Instance == null || Finished) return;
        Instance.State = Phase.Finished; Instance.Result = result; Instance.Reason = reason;
        NorthPoleUIInput.ResetActions(); NorthPoleUIInput.ConsumeRelease();
        Time.timeScale = 0; AudioListener.pause = true;
    }
    public static void Surrender(NorthPoleSide side, int slot = -1)
    {
        if (!CanChange || Instance == null || Instance.State != Phase.Playing) return;
        Finish(slot >= 0 ? slot==0?Outcome.Client:Outcome.Host : side == NorthPoleSide.Santa ? Outcome.Dwarf : Outcome.Santa,
            side == NorthPoleSide.Santa ? "Santa surrendered." : "Evil Dwarf surrendered.");
        NorthPoleNetwork.BroadcastResult(Instance.Result, Instance.Reason);
    }
}
