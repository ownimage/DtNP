using System.Linq;
using UnityEngine;

// Connection slots are teams. Faction and local presentation are independent.
public sealed class NorthPoleTeam : MonoBehaviour
{
    public int Slot { get; private set; }
    public NorthPoleSide Faction { get; private set; }
    public SantaPlayer Santa { get; private set; }
    public BaseBuildingGame Bases { get; private set; }
    public DarkElfIndustry Dwarf { get; private set; }
    public SnowmanEnemyGame Press { get; private set; }
    public TopHatSnowmanSpawns Portals { get; private set; }
    public Transform Commander => Santa != null ? Santa.transform : Dwarf != null ? Dwarf.transform : null;
    public bool IsLocal => Slot == NorthPoleNetwork.LocalSlot;
    public static readonly NorthPoleTeam[] Players = new NorthPoleTeam[2];
    public static NorthPoleTeam Local => Players[NorthPoleNetwork.LocalSlot];
    public static NorthPoleTeam Remote => Players[1 - NorthPoleNetwork.LocalSlot];
    public static NorthPoleTeam Of(Component actor) => actor != null ? actor.GetComponentInParent<NorthPoleTeam>() : null;
    public static bool LocalActor(Component actor) => !NorthPoleNetwork.Active || Of(actor)?.IsLocal == true;
    public static bool RemoteActor(Component actor) => NorthPoleNetwork.IsHost && Of(actor)?.Slot == 1;
    public static bool PlayerDwarf(Component actor) => NorthPoleNetwork.Active ? Of(actor) != null : NorthPoleHome.DwarfIsPlayerControlled;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Players[0] = Players[1] = null; }

    public static void Prepare()
    {
        var santa = Object.FindAnyObjectByType<SantaPlayer>();
        var bases = BaseBuildingGame.Instance;
        var dwarf = DarkElfIndustry.Instance;
        var press = SnowmanEnemyGame.Instance;
        var portals = TopHatSnowmanSpawns.Instance;
        // Clone the authored commander, retaining its rig, weapon and art references.
        SantaPlayer secondSanta = null;
        if (NorthPoleNetwork.HostFaction == NorthPoleSide.Santa && NorthPoleNetwork.ClientFaction == NorthPoleSide.Santa)
        {
            secondSanta = Object.Instantiate(santa.gameObject).GetComponent<SantaPlayer>();
            var bazooka=secondSanta.GetComponent<SantaBazooka>();
            secondSanta.GetComponent<SantaWeaponPose>().Initialize(bazooka.muzzle.parent);
        }
        for (int slot = 0; slot < 2; slot++)
        {
            var team = new GameObject("Player team " + slot).AddComponent<NorthPoleTeam>();
            Players[slot] = team; team.Slot = slot;
            team.Faction = slot == 0 ? NorthPoleNetwork.HostFaction : NorthPoleNetwork.ClientFaction;
            if (team.Faction == NorthPoleSide.Santa)
            {
                team.Santa = slot == 1 && secondSanta != null ? secondSanta : santa;
                team.Santa.transform.SetParent(team.transform, true);
                team.Santa.name = "Santa commander";
                team.Bases = slot == 1 && secondSanta != null ? new GameObject("North Pole - Base Building").AddComponent<BaseBuildingGame>() : bases;
                team.Bases.transform.SetParent(team.transform, true);
                team.Bases.ConfigurePlayer(team.Santa);
            }
            else
            {
                bool second = slot == 1 && Players[0].Dwarf != null;
                team.Press = second ? new GameObject("Snowman encounter").AddComponent<SnowmanEnemyGame>() : press;
                team.Press.transform.SetParent(team.transform, true);
                if (second) team.Press.Initialize(santa, null);
                team.Portals = second ? new GameObject("Carrot portals").AddComponent<TopHatSnowmanSpawns>() : portals;
                team.Portals.transform.SetParent(team.transform, true);
                if (second) team.Portals.Initialize(team.Press);
                team.Portals.ConfigurePlayerMode();
                team.Dwarf = second ? Object.Instantiate(Resources.Load<GameObject>("Enemies/DarkElf"), team.transform).GetComponent<DarkElfIndustry>() : dwarf;
                team.Dwarf.transform.SetParent(team.transform, true);
                team.Dwarf.name = "Evil Dwarf commander";
                if (second) { team.Dwarf.transform.localScale *= 2.55f / 1.8f; team.Dwarf.Initialize(team.Press); }
                team.Dwarf.ConfigureEncounter(team.Press);
            }
        }
        if (!Players.Any(p => p.Santa == santa)) { santa.gameObject.SetActive(false); bases.gameObject.SetActive(false); }
        if (!Players.Any(p => p.Dwarf == dwarf)) { dwarf.gameObject.SetActive(false); press.gameObject.SetActive(false); portals.gameObject.SetActive(false); }
        foreach (var team in Players)
        {
            var body = team.Commander.GetComponent<CharacterController>();
            body.enabled = false;
            team.Commander.position = Spawn(team.Slot);
            body.enabled = true;
            if (team.Bases != null)
                foreach (var helper in team.Bases.GetComponentsInChildren<ElfBuilder>())
                {
                    var capsule=helper.GetComponent<CharacterController>();capsule.enabled=false;
                    helper.transform.position=Spawn(team.Slot)+Vector3.right*3;
                    capsule.enabled=true;
                }
        }
        new GameObject("Local opponent colours").AddComponent<NorthPoleOpponentColours>();
        Camera.main.GetComponent<NorthPoleRtsCamera>().Configure(Local.Commander);
        Physics.SyncTransforms();
    }
    static Vector3 Spawn(int slot)
    {
        // Equal, opposing slots; only clear the commander capsule, preserving resources.
        var origin = new Vector3(slot == 0 ? -36 : 36, 0, -5);
        for (int i = 0; i < 400; i++)
        {
            float a = i * 137.50776f * Mathf.Deg2Rad, r = Mathf.Sqrt(i) * .8f;
            var p = SnowmanEnemyGame.Ground(origin + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r) + Vector3.up * .12f;
            if (!Physics.CheckCapsule(p + Vector3.up * .65f, p + Vector3.up * 2, .7f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return p;
        }
        throw new System.InvalidOperationException("No clear commander spawn found.");
    }
    void OnDestroy() { if (Players[Slot] == this) Players[Slot] = null; }
}
