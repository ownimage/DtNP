using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class FortBaseSite : MonoBehaviour
{
    BaseBuildingGame OwnedGame => GetComponentInParent<BaseBuildingGame>() ?? BaseBuildingGame.Instance;
    public const float Radius=13.5f;
    const int WallCount = 120; // 0.71 m between centres for 0.77 m blocks.
    const float IglooOpening = 8.5f;
    public bool PlannedHouse { get; private set; }
    public bool PlannedWorkshop { get; private set; }
    public bool HasHouse { get; private set; }
    public Transform House { get; private set; }
    HelperRole outputRole;
    public HelperRole OutputRole { get => outputRole; set { if (NorthPoleNetwork.IsClient) NorthPoleNetwork.RequestSantaAction(this,2,(int)value); else if (NorthPoleMatch.CanChange && System.Enum.IsDefined(typeof(HelperRole),value)) outputRole=value; } }
    bool heating = true;
    public bool Heating { get => heating; set { if (NorthPoleNetwork.IsClient) NorthPoleNetwork.RequestSantaAction(this,3,value?1:0); else if (NorthPoleMatch.CanChange) heating=value; } }
    float warmTime, retrySpawn;
    public string HeatStatus => !Heating ? "Heating off" :
        OwnedGame.Inventory.Wood < SantaResources.FuelCost ? "Cold - waiting for wood" :
        warmTime >= SantaResources.HeatSeconds ? "Waiting for a clear doorway" :
        $"Next helper in {Mathf.CeilToInt(SantaResources.HeatSeconds - warmTime)} seconds";

    void HeatHouse()
    {
        var game = OwnedGame;
        if (!Heating || game.Inventory.Wood < SantaResources.FuelCost) return;
        warmTime = Mathf.Min(SantaResources.HeatSeconds, warmTime + Time.deltaTime);
        if (warmTime < SantaResources.HeatSeconds || Time.time < retrySpawn) return;
        retrySpawn = Time.time + 1;
        if (!game.SpawnHelper(Lot(false) - LotDirection(false) * 3.6f, OutputRole, this)) return;
        game.Inventory.TrySpend(NorthPoleCurrency.Wood, SantaResources.FuelCost);
        warmTime = 0;
    }

    public bool HasWorkshop { get; private set; }
    // Clearance for the current 2.55m Santa capsule and accepted terrain variation.
    const float IglooHeightScale=1.18f;
    public string siteName;
    public NorthPoleBaseKit kit;
    readonly List<ElfBuilder> crew = new();
    readonly HashSet<ElfBuilder> sentToStation = new();
    public int CrewCount => NorthPoleNetwork.IsClient ? replicaCrew : crew.Count;
    public int WorkingCount { get; private set; }
    public bool NeedsBuilders => automatic && (Busy || !PlanComplete());
    ConstructionReveal reveal;
    Action<GameObject> completeJob;
    Vector3 station, target;
    float workSeconds, requiredSeconds;
    bool sharedBusy;
    public bool Busy => sharedBusy || cannonJobs.Count > 0;
    public bool HasWalls { get; private set; }
    public float Progress { get; private set; }
    public string JobName { get; private set; }="Ready to build";
    public int IglooCount => NorthPoleNetwork.IsClient ? replicaIgloos : igloos.Count;
    public int CannonCount { get; private set; }
    public readonly List<GameObject> igloos=new List<GameObject>();
    readonly FortCannon[] cannons = new FortCannon[4];
    readonly int[] plannedLevels = new int[4];
    readonly List<GameObject> wallSections=new List<GameObject>();
    public int CannonLevel(int index) => index >= 0 && index < cannons.Length && cannons[index] != null ? cannons[index].Level : 0;
    public int PlannedLevel(int index) => index >= 0 && index < PlannedCannons ? plannedLevels[index] : 0;
    public bool HasCannon(int index) => CannonLevel(index) > 0;
    public bool CanInteract => OwnedGame!=null&&OwnedGame.Player!=null
        &&Vector3.Distance(OwnedGame.Player.transform.position,transform.position)<10;

    public int PlannedIgloos { get; private set; }
    public int PlannedCannons { get; private set; }
    public bool PlannedWalls { get; private set; }
    bool automatic;
    public static bool ValidPlan(int igloos, int roofs, int[] levels)
    {
        if (igloos < 0 || igloos > 4 || roofs < 0 || roofs > igloos) return false;
        if (levels == null) return true;
        if (levels.Length < roofs) return false;
        for (int i = 0; i < roofs; i++)
            if (levels[i] < 1 || levels[i] > FortCannon.MaxLevel) return false;
        return true;
    }
    public bool SetPlan(int iglooTarget,int cannonTarget,bool walls, int[] levels = null, bool house = false, bool workshop = false)
    {
        if (NorthPoleNetwork.IsClient) return NorthPoleNetwork.RequestPlan(this, transform.position, iglooTarget, cannonTarget, walls, levels, house, workshop);
        if (!NorthPoleMatch.CanChange || !ValidPlan(iglooTarget, cannonTarget, levels)) return false;
        if (house && !PlannedHouse &&
            !OwnedGame.Inventory.TrySpend(NorthPoleCurrency.Wood, SantaResources.HouseCost)) return false;
        for (int i = 0; i < cannonTarget; i++)
            plannedLevels[i] = Mathf.Max(plannedLevels[i], levels == null ? 1 : levels[i]);
        PlannedIgloos=Mathf.Max(PlannedIgloos,iglooTarget);
        PlannedCannons=Mathf.Max(PlannedCannons,cannonTarget);
        PlannedHouse |= house; PlannedWorkshop |= workshop;
        PlannedWalls|=walls;automatic=true;
        OwnedGame.EnsureBuilderFor(this);
        return true;
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if (HasHouse) HeatHouse();
        if (!automatic) return;
        TickConstruction(Time.deltaTime);
    }

    bool PlanComplete()
    {
        if (IglooCount < PlannedIgloos || (PlannedWalls && !HasWalls) ||
            (PlannedHouse && !HasHouse) || (PlannedWorkshop && !HasWorkshop)) return false;
        for (int i = 0; i < PlannedCannons; i++)
            if (CannonLevel(i) < plannedLevels[i]) return false;
        return true;
    }
    Vector3 Slot(int index) => transform.position+Quaternion.Euler(0,index*90,0)*Vector3.forward*Radius;
    Quaternion SlotRotation(int index) => Quaternion.Euler(0,index*90+180,0);
    bool BuildIgloo()
    {
        if(!HasAvailableBuilder()||sharedBusy||IglooCount>=4)return false;
        int index=IglooCount;Vector3 location=Slot(index);
        BeginJob("Building igloo "+(index+1),location+(transform.position-location).normalized*3.8f,location,
            ()=>CreateIgloo(index,HasWalls),8,model=>
            {
                igloos.Add(model);MoveSantaClear(location,2.3f);
            });
        return true;
    }
    public bool UpgradeCannon(int index)
    {
        if (crew.Count == 0 || index < 0 || index >= IglooCount || CannonLevel(index) >= FortCannon.MaxLevel)
            return false;
        PlannedCannons = Mathf.Max(PlannedCannons, index + 1);
        plannedLevels[index] = Mathf.Max(plannedLevels[index], CannonLevel(index) + 1);
        automatic = true;
        AdvanceCannons(0);
        RefreshBuildStatus();
        return true;
    }
    // Both lots face the courtyard. Keep the cardinal paths and southeast gate open.
    static Vector3 LotDirection(bool workshop) => new Vector3(workshop ? 1 : -1, 0, 1).normalized;
    Vector3 Lot(bool workshop) => transform.position + LotDirection(workshop) * 8.7f;

    internal GameObject CreateInterior(bool workshop)
    {
        string resource = workshop ? "Santas_Workshop" : "Gingerbread_house";
        var prefab = Resources.Load<GameObject>("Christmas/" + resource);
        return Instantiate(prefab, Lot(workshop), Quaternion.LookRotation(LotDirection(workshop)), transform);
    }

    void BuildInterior(bool workshop)
    {
        Vector3 location = Lot(workshop);
        float depth = workshop ? 3.75f : 2.15f;
        BeginJob(workshop ? "Building Santa's Workshop" : "Building Gingerbread House",
            location - LotDirection(workshop) * (depth + 1.2f), location,
            () => CreateInterior(workshop), workshop ? 12 : 8, model =>
            {
                if (workshop) HasWorkshop = true;
                else { HasHouse = true; House = model.transform; }
                var player = OwnedGame.Player;
                var local = model.transform.InverseTransformPoint(player.transform.position);
                if (Mathf.Abs(local.x) < (workshop ? 3.5f : 2.25f) + .8f && Mathf.Abs(local.z) < depth + .8f)
                    TeleportSanta(transform.position + Vector3.up * .1f);
            }, true);
    }

    bool BuildWalls()
    {
        if(!HasAvailableBuilder()||sharedBusy||HasWalls)return false;
        BeginJob("Building circular fort walls",transform.position+Quaternion.Euler(0,225,0)*Vector3.forward*(Radius-1.2f),transform.position+Quaternion.Euler(0,225,0)*Vector3.forward*Radius,
            CreateWalls,12,model=>
            {
                HasWalls=true;
                var player=OwnedGame.Player;
                Vector3 delta=Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up);
                if(Mathf.Abs(delta.magnitude-Radius)<.8f)TeleportSanta(transform.position+Vector3.up*.1f);
            },true);
        return true;
    }
    internal GameObject CreateIgloo(int index,bool removeWalls)
    {
        if(removeWalls)RemoveWallsAt(index);
        var igloo=Instantiate(kit.igloo,Slot(index),SlotRotation(index),transform);
        igloo.transform.localScale=Vector3.Scale(igloo.transform.localScale,new Vector3(1,IglooHeightScale,1));
        return igloo;
    }

    internal GameObject CreateCannon(GameObject igloo)
    {
        var cannon=Instantiate(kit.cannon,igloo.transform.TransformPoint(Vector3.up*3.02f),igloo.transform.rotation,igloo.transform);
        // Keep the cannon's original proportions on the raised roof.
        cannon.transform.localScale=Vector3.Scale(kit.cannon.transform.localScale,new Vector3(1,1/IglooHeightScale,1));
        return cannon;
    }

    internal GameObject CreateWalls()
    {
        var ring=new GameObject("Circular snow fort");ring.transform.SetParent(transform,false);
        for(int i=0;i<WallCount;i++)
        {
            float angle=i*360f/WallCount;
            if(Mathf.Abs(Mathf.DeltaAngle(angle,0))<IglooOpening||Mathf.Abs(Mathf.DeltaAngle(angle,135))<6)continue;
            var wall=Instantiate(kit.wall,transform.position+Quaternion.Euler(0,angle,0)*Vector3.forward*Radius,
                Quaternion.Euler(0,angle,0),ring.transform);wall.name="Wall "+angle;wallSections.Add(wall);
        }
        for(int slot=1;slot<IglooCount;slot++)RemoveWallsAt(slot);
        return ring;
    }

    void RemoveWallsAt(int slot)
    {
        foreach(var wall in wallSections)
        {
            if(wall==null)continue;
            Vector3 d=wall.transform.position-transform.position;
            float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            if(Mathf.Abs(Mathf.DeltaAngle(angle,slot*90))<IglooOpening){wall.SetActive(false);Destroy(wall);}
        }
    }
    internal void AddWorker(ElfBuilder helper)
    {
        if (helper.Site != null || helper.Role != HelperRole.Builder) return;
        crew.Add(helper);
        helper.Assign(this);
    }

    internal void ReleaseWorker(ElfBuilder helper)
    {
        if (!crew.Remove(helper)) return;
        sentToStation.Remove(helper);
        foreach (var job in cannonJobs) if (job.Worker == helper) job.Worker = null;
        helper.Assign(null);
    }

    // A job may be prepared as soon as a worker is assigned. Work only advances at its station.
    bool HasAvailableBuilder() => crew.Exists(worker => !HasCannonJob(worker));

    void BeginJob(string label, Vector3 workPoint, Vector3 face, Func<GameObject> create,
        float duration, Action<GameObject> finish, bool wallRing = false)
    {
        sharedBusy = true;
        sharedJobName = label;
        station = workPoint;
        target = face;
        requiredSeconds = duration;
        workSeconds = 0;
        completeJob = finish;
        var model = create();
        model.name = label;
        reveal = model.AddComponent<ConstructionReveal>();
        reveal.Begin(wallRing);
        sentToStation.Clear();
        foreach (var helper in crew)
        {
            if (HasCannonJob(helper)) continue;
            sentToStation.Add(helper);
            helper.GoTo(WorkPosition(sentToStation.Count - 1), face);
        }
    }

    Vector3 WorkPosition(int index)
    {
        // Rows of three along the clear approach. Larger crews fan out
        // in the open centre without extending the rows through the wall.
        Vector3 radial = station - transform.position;
        Vector3 forward = radial.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        int rows = Mathf.Max(1, Mathf.FloorToInt((radial.magnitude - 3.5f) / 1.2f) + 1);
        if (index < rows * 3)
        {
            int column = index % 3;
            float lateral = column == 0 ? 0 : column == 1 ? 1.1f : -1.1f;
            return station - forward * (index / 3 * 1.2f) + side * lateral;
        }
        int extra = index - rows * 3;
        float radius = 2.55f * Mathf.Sqrt((extra + 1f) / (crew.Count - rows * 3));
        return transform.position + Quaternion.Euler(0, extra * 137.508f, 0) * forward * radius;
    }

    void AdvanceJob(float dt)
    {
        sharedWorkingCount = 0;
        foreach (var helper in crew)
        {
            if (HasCannonJob(helper)) continue;
            if (sentToStation.Add(helper))
            {
                helper.GoTo(WorkPosition(sentToStation.Count - 1), target);
                continue;
            }
            if (!helper.OnSite || !helper.Arrived) continue;
            if (!helper.Working) helper.SetWorking(true);
            sharedWorkingCount++;
        }
        if (sharedWorkingCount == 0) return;

        // One model, one progress value and one completion for the whole crew.
        workSeconds += dt * sharedWorkingCount;
        float progress = Mathf.Clamp01(workSeconds / requiredSeconds);
        reveal.Reveal(progress);
        if (progress < 1) return;
        completeJob(reveal.gameObject);
        completeJob = null;
        reveal = null;
        sharedBusy = false;
        sharedWorkingCount = 0;
        for (int i = crew.Count - 1; i >= 0; i--)
        {
            var helper = crew[i];
            if (HasCannonJob(helper)) continue;
            helper.SetWorking(false);
            if (helper.RequestedRole != HelperRole.Builder) ReleaseWorker(helper);
        }
        sentToStation.Clear();
    }
    void MoveSantaClear(Vector3 center,float radius)
    {
        if(Vector3.ProjectOnPlane(OwnedGame.Player.transform.position-center,Vector3.up).magnitude<radius)
            TeleportSanta(transform.position+Vector3.up*.1f);
    }
    void TeleportSanta(Vector3 point)
    {
        OwnedGame.Player.Teleport(point);
    }
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Camera.main==null)return;Vector3 p=NorthPoleGui.WorldToScreenPoint(Camera.main,transform.position+Vector3.up*.6f);
        if(p.z<0||Vector3.Distance(Camera.main.transform.position,transform.position)>45)return;
        var style=new GUIStyle(GUI.skin.box){fontSize=14,alignment=TextAnchor.MiddleCenter};
        GUI.Box(new Rect(p.x-105,NorthPoleGui.Height-p.y,210,26),siteName+"  "+IglooCount+" / 4",style);
        if(Busy)GUI.Box(new Rect(p.x-155,NorthPoleGui.Height-p.y+27,310,25),$"{JobName}  {Mathf.RoundToInt(Progress*100)}%  |  Builders {WorkingCount}/{CrewCount}");
    }
}
