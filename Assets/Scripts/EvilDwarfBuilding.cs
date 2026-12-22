using System.Collections.Generic;
using UnityEngine;

// Player-owned construction. Pointer actions are polled through Input System,
// including menu choices, so touch does not depend on legacy IMGUI emulation.
[DefaultExecutionOrder(150)]
public sealed partial class EvilDwarfBuilding : MonoBehaviour
{
    public enum Choice { SpawnPoint, StoneMine, CoalMine, SnowmanPress }
    public const int SpawnWood = 20;
    static EvilDwarfBuilding fallback;
    public static EvilDwarfBuilding Instance { get => NorthPoleNetwork.Active && NorthPoleTeam.Local != null ? NorthPoleTeam.Local.Dwarf?.GetComponent<EvilDwarfBuilding>() ?? fallback : fallback; private set => fallback = value; }
    sealed class Job
    {
        public DarkElfStructure structure;
        public float progress, clock;
        public Choice choice;
        public float padRadius;
    }
    readonly List<Job> jobs = new List<Job>();
    DarkElfIndustry owner;
    Choice? selected;
    bool menu, tracking, touchGesture, dragged, hasSite;
    Vector2 pressPosition;
    Vector3 site;
    LineRenderer ring, accessRing, padRing;
    GameObject preview, previewModel, previewPad;
    Choice? previewChoice;
    Material previewPadMaterial;
    float yaw;
    bool rotating, touchRotating;
    int rotationTouchId, touchRotationFrame=-1;
    Vector2 touchRotationPointer;
    public static bool CapturesTouchRotation => Instance!=null && NorthPoleHome.PlayingEvilDwarf && !NorthPoleHome.IsPaused &&
        (Instance.touchRotating || Instance.touchRotationFrame==Time.frameCount);
    Vector2 rotatePointer;
    Rect RotateLeft => new Rect(Panel.x+12,Panel.y+270,120,36);
    Rect RotateRight => new Rect(Panel.x+140,Panel.y+270,120,36);
    Rect MovePreview => new Rect(Panel.x+268,Panel.y+270,140,36);
    Material ringMaterial;
    string message = "Click / tap empty snow to choose a building.";
    float mineProgress;
    public float MiningFraction => mining!=null?mineProgress/DarkElfIndustry.MineSeconds:0;
    internal float DisplayMiningFraction => NorthPoleNetwork.IsClient ? remoteMiningFraction : MiningFraction;
    float remoteMiningFraction;
    public void ApplyNetworkMining(float value){remoteMiningFraction=value;}
    string networkResult;
    float networkResultUntil;
    public void NetworkBuildResult(bool built,string reason){if(built)Close();message=networkResult=reason;networkResultUntil=Time.unscaledTime+3;}
    DarkElfStructure mining;
    Rect Panel => NorthPoleMenuUI.Active ? BaseBuildingGame.NativePanel : new Rect(NorthPoleGui.Width - 436, NorthPoleGui.Height - 416, 420, 400);
    Rect Option(int index) => new Rect(Panel.x + 12, Panel.y + 65 + index * 48, Panel.width - 24, 44);
    Rect Cancel => new Rect(Panel.x + 12, Panel.yMax - 42, Panel.width - 24, 32);
    public static bool PointerOverPanel() => Instance != null && NorthPoleHome.PlayingEvilDwarf &&
        (Instance.menu || Instance.selected.HasValue) && Instance.Panel.Contains(NorthPoleGui.Pointer);

    public static void Cost(Choice choice, out int wood, out int stone, out int coal)
    {
        wood = choice == Choice.SpawnPoint ? SpawnWood : choice == Choice.StoneMine ? DarkElfIndustry.StoneMineWood : choice == Choice.CoalMine ? DarkElfIndustry.CoalMineWood : 0;
        stone = choice == Choice.SnowmanPress ? DarkElfIndustry.PressStone : 0;
        coal = choice == Choice.SnowmanPress ? DarkElfIndustry.PressCoal : 0;
    }
    static readonly Dictionary<Choice, Bounds> footprints = new Dictionary<Choice, Bounds>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetFootprints() { footprints.Clear(); }
    public static Bounds Footprint(Choice choice)
    {
        if (footprints.TryGetValue(choice, out var result)) return result;
        string resource = choice == Choice.SpawnPoint ? "StoneSnowman" : choice == Choice.StoneMine ? "StoneMine" : choice == Choice.CoalMine ? "CoalMine" : "SnowmanFactory";
        var prefab = Resources.Load<GameObject>("Buildings/" + resource);
        bool found = false; result = new Bounds(Vector3.up * 2, new Vector3(4, 4, 4));
        if (prefab != null)
        {
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var matrix = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var bounds = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = matrix.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!found) { result = new Bounds(corner, Vector3.zero); found = true; } else result.Encapsulate(corner);
                }
            }
        }
        // A small construction margin, rather than metres of unused land.
        result.Expand(new Vector3(.3f, 0, .3f));
        footprints[choice] = result; return result;
    }
    public static Bounds Access(Choice choice)
    {
        var body = Footprint(choice);
        if (choice == Choice.CoalMine) return new Bounds(new Vector3(body.max.x + .5f, .9f, body.center.z + .5f), new Vector3(1.5f, 1.8f, 1.6f));
        if (choice == Choice.StoneMine) return new Bounds(new Vector3(body.center.x, .9f, body.min.z - .6f), new Vector3(1.6f, 1.8f, 1.6f));
        float end = choice == Choice.SpawnPoint ? 8.5f : -7.9f;
        float start = choice == Choice.SpawnPoint ? body.max.z : body.min.z;
        return new Bounds(new Vector3(0, 1.2f, (start + end) * .5f), new Vector3(1.8f, 2.4f, Mathf.Max(.1f, Mathf.Abs(end - start))));
    }
    struct Plot
    {
        public Bounds bounds;
        public Vector3 origin;
        public Quaternion rotation;
        public bool circle;
        public Vector3 Center => origin + rotation * bounds.center;
        public Vector3[] Corners()
        {
            if(circle)
            {
                var center=Center;float r=bounds.extents.x;
                return new[]{center+new Vector3(-r,0,-r),center+new Vector3(r,0,-r),center+new Vector3(r,0,r),center+new Vector3(-r,0,r)};
            }
            var min=bounds.min;var max=bounds.max;
            return new[]{origin+rotation*new Vector3(min.x,0,min.z),origin+rotation*new Vector3(max.x,0,min.z),
                origin+rotation*new Vector3(max.x,0,max.z),origin+rotation*new Vector3(min.x,0,max.z)};
        }
        public bool Near(Vector3 point,float radius)
        {
            if(circle)return Vector3.ProjectOnPlane(Center-point,Vector3.up).magnitude<bounds.extents.x+radius;
            var local=Quaternion.Inverse(rotation)*(point-origin);
            float x=Mathf.Clamp(local.x,bounds.min.x,bounds.max.x),z=Mathf.Clamp(local.z,bounds.min.z,bounds.max.z);
            return new Vector2(local.x-x,local.z-z).sqrMagnitude<radius*radius;
        }
        public bool Overlaps(Plot other)
        {
            if(circle)return other.Near(Center,bounds.extents.x);
            if(other.circle)return Near(other.Center,other.bounds.extents.x);
            var a=Corners();var b=other.Corners();
            foreach(var axis in new[]{rotation*Vector3.right,rotation*Vector3.forward,other.rotation*Vector3.right,other.rotation*Vector3.forward})
            {
                float amin=float.PositiveInfinity,amax=float.NegativeInfinity,bmin=amin,bmax=amax;
                foreach(var p in a){float d=Vector3.Dot(p,axis);amin=Mathf.Min(amin,d);amax=Mathf.Max(amax,d);}
                foreach(var p in b){float d=Vector3.Dot(p,axis);bmin=Mathf.Min(bmin,d);bmax=Mathf.Max(bmax,d);}
                if(amax<=bmin||bmax<=amin)return false;
            }
            return true;
        }
    }
    struct Foundation
    {
        public bool needed;
        public float radius,top,bottom;
        public Vector2 center;
        public float Height => top-bottom;
    }
    static Plot Area(Bounds bounds,Vector3 point,Quaternion rotation,bool circle=false) => new Plot{bounds=bounds,origin=point,rotation=rotation,circle=circle};
    static Foundation Support(Choice choice,Vector3 point,Quaternion rotation)
    {
        var body=Footprint(choice);var pad=new Foundation{center=new Vector2(body.center.x,body.center.z),radius=Mathf.Max(body.extents.x,body.extents.z)+.25f};
        float low=point.y,high=point.y;
        for(int x=0;x<=8;x++)for(int z=0;z<=8;z++)
        {
            var local=new Vector3(Mathf.Lerp(body.min.x,body.max.x,x/8f),0,Mathf.Lerp(body.min.z,body.max.z,z/8f));
            float y=SnowmanEnemyGame.Ground(point+rotation*local).y;low=Mathf.Min(low,y);high=Mathf.Max(high,y);
        }
        pad.needed=choice==Choice.SnowmanPress&&(high-point.y>.12f||point.y-low>.12f);
        if(pad.needed)
            for(int x=-6;x<=6;x++)for(int z=-6;z<=6;z++)
            {
                var offset=new Vector2(x,z)/6*pad.radius;if(offset.sqrMagnitude>pad.radius*pad.radius)continue;
                float y=SnowmanEnemyGame.Ground(point+rotation*new Vector3(pad.center.x+offset.x,0,pad.center.y+offset.y)).y;
                low=Mathf.Min(low,y);high=Mathf.Max(high,y);
            }
        pad.top=high+.02f;pad.bottom=low-.12f;return pad;
    }
    static Bounds ExitArea(Choice choice,Foundation pad)
    {
        if(choice!=Choice.SnowmanPress||!pad.needed)return Access(choice);
        var body=Footprint(choice);float end=-Mathf.Max(4.9f,pad.radius-pad.center.y+.9f)-3;
        return new Bounds(new Vector3(0,1.2f,(body.min.z+end)*.5f),new Vector3(1.8f,2.4f,body.min.z-end));
    }
    static Plot PadArea(Foundation pad,Vector3 point,Quaternion rotation) => Area(new Bounds(new Vector3(pad.center.x,(pad.top+pad.bottom)*.5f-point.y,pad.center.y),new Vector3(pad.radius*2,pad.Height,pad.radius*2)),point,rotation,true);
    static IEnumerable<Plot> JobAreas(Job job)
    {
        var position=job.structure.transform.position;var rotation=job.structure.transform.rotation;
        var pad=new Foundation{needed=job.padRadius>0,radius=job.padRadius,center=new Vector2(Footprint(job.choice).center.x,Footprint(job.choice).center.z)};
        yield return Area(Footprint(job.choice),position,rotation);
        yield return Area(ExitArea(job.choice,pad),position,rotation);
        if(pad.needed)yield return Area(new Bounds(new Vector3(pad.center.x,0,pad.center.y),new Vector3(pad.radius*2,1,pad.radius*2)),position,rotation,true);
    }
    static string Title(Choice choice) => choice == Choice.SpawnPoint ? "Snowman spawn point" : choice == Choice.StoneMine ? "Stone Mine" : choice == Choice.CoalMine ? "Coal Mine" : "Snowman Press";
    void Awake() { Instance = this; owner = GetComponent<DarkElfIndustry>(); }
    void OnApplicationFocus(bool focused) { if (!focused) { tracking = false; touchRotating=false; } }

    void Update()
    {
        if(NorthPoleNetwork.IsHost && NorthPoleTeam.RemoteActor(this)){if(!NorthPoleHome.IsPaused)TickBuildings(Time.deltaTime);return;}
        if(NorthPoleNetwork.IsHost && !NorthPoleHome.IsPaused)TickBuildings(Time.deltaTime);
        bool active = NorthPoleHome.PlayingEvilDwarf && !NorthPoleHome.LocalInputBlocked;
        if (ring != null) ring.gameObject.SetActive(active && selected.HasValue && hasSite);
        if (accessRing != null) accessRing.gameObject.SetActive(active && selected.HasValue && hasSite);
        if (padRing != null) padRing.gameObject.SetActive(false);
        if (preview != null) preview.SetActive(active && selected.HasValue && hasSite);
        if (!active) { tracking = false; touchRotating=false; return; }
        if(!NorthPoleNetwork.IsClient){(NorthPoleTeam.Of(this)?.Portals ?? TopHatSnowmanSpawns.Instance)?.ConfigurePlayerMode();if(!NorthPoleNetwork.IsHost)TickBuildings(Time.deltaTime);}
        if (NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Escape)) Close();
        if (selected.HasValue && NorthPoleInput.MousePressed(1) && !NorthPoleUIInput.BlocksWorld) { rotating=!rotating; rotatePointer=NorthPoleInput.MousePosition; }
        if (selected.HasValue && rotating && !NorthPoleUIInput.BlocksWorld && !NorthPoleInput.TouchHeld && !touchRotating && !(NorthPoleInput.PrimaryTouch?.press.wasReleasedThisFrame ?? false))
        {
            var pointer=(Vector2)NorthPoleInput.MousePosition;yaw=Mathf.Repeat(yaw+(pointer.x-rotatePointer.x)*.5f,360);rotatePointer=pointer;
        }
        var touch = NorthPoleInput.PrimaryTouch;
        bool touchDown = touch?.press.wasPressedThisFrame ?? false;
        if(touchDown && selected.HasValue && NorthPoleInput.OrbitModifier && !SnowmanEnemyGame.PointerOverPanel() && !BaseBuildingGame.PointerOverPanel())
        {
            touchRotating=true;rotating=true;tracking=false;rotationTouchId=touch.touchId.ReadValue();
            touchRotationPointer=touch.position.ReadValue();
        }
        if(touchRotating)
        {
            touchRotationFrame=Time.frameCount;
            if(touch!=null && touch.touchId.ReadValue()==rotationTouchId)
            {
                var position=touch.position.ReadValue();
                if(NorthPoleInput.OrbitModifier)yaw=Mathf.Repeat(yaw+(position.x-touchRotationPointer.x)*.5f,360);
                touchRotationPointer=position;
            }
            if(!NorthPoleInput.TouchHeld || touch==null || touch.touchId.ReadValue()!=rotationTouchId)touchRotating=false;
            rotatePointer=NorthPoleInput.MousePosition;
            DrawRing();return;
        }
        if (touchDown || (!NorthPoleInput.TouchHeld && NorthPoleInput.MousePressed(0)))
        {
            tracking = true; touchGesture = touchDown; dragged = CameraDrag.HasModifier || NorthPoleUIInput.BlocksWorld || NorthPoleUIInput.SuppressWorldTap;
            pressPosition = touchDown ? touch.startPosition.ReadValue() : NorthPoleInput.PointerPosition;
        }
        if (tracking && (NorthPoleUIInput.SuppressWorldTap || NorthPoleUIInput.BlocksWorld || (NorthPoleInput.PointerPosition - pressPosition).sqrMagnitude > NorthPoleInput.TapSlop * NorthPoleInput.TapSlop)) dragged = true;
        bool released = touchGesture ? touch?.press.wasReleasedThisFrame ?? false : NorthPoleInput.MouseReleased(0);
        if (tracking && released)
        {
            tracking = false;
            if (!dragged && !CameraDrag.HasModifier) Tap();
        }
        if (selected.HasValue && !rotating && !PointerOverPanel() && !SnowmanEnemyGame.PointerOverPanel() &&
            (!NorthPoleInput.TouchHeld || !dragged) && GroundAtPointer(out var point, true))
        { site = point; hasSite = true; }
        DrawRing();
    }
    bool GroundAtPointer(out Vector3 point, bool terrainOnly = false)
    {
        point = default;
        if (Camera.main == null) return false;
        if (terrainOnly)
        {
            var landscape = FindAnyObjectByType<NorthPoleLandscape>();
            var ground = landscape != null ? landscape.GetComponent<Collider>() : null;
            if (ground == null || !ground.Raycast(Camera.main.ScreenPointToRay(NorthPoleInput.PointerPosition), out var terrainHit, 1000)) return false;
            point = terrainHit.point; return true;
        }
        if (!Physics.Raycast(Camera.main.ScreenPointToRay(NorthPoleInput.PointerPosition), out var hit, 1000, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (hit.collider.GetComponent<NorthPoleLandscape>() == null && hit.collider.name != "Snowfield") return false;
        point = SnowmanEnemyGame.Ground(hit.point); return true;
    }
    void Tap()
    {
        Vector2 pointer = NorthPoleGui.Pointer;
        if (PointerOverPanel())
        {
            if (Cancel.Contains(pointer)) { Close(); return; }
            if(selected.HasValue)
            {
                if(RotateLeft.Contains(pointer)){yaw=Mathf.Repeat(yaw-15,360);rotating=true;rotatePointer=NorthPoleInput.MousePosition;return;}
                if(RotateRight.Contains(pointer)){yaw=Mathf.Repeat(yaw+15,360);rotating=true;rotatePointer=NorthPoleInput.MousePosition;return;}
                if(MovePreview.Contains(pointer)){rotating=false;return;}
            }
            if (menu)
                for (int i = 0; i < 4; i++)
                    if (Option(i).Contains(pointer)) { selected = (Choice)i; yaw=0; rotating=false; menu = false; message = "Right-click then move mouse to rotate. Left-click builds. Escape cancels."; return; }
            return;
        }
        if (SnowmanEnemyGame.PointerOverPanel()) return;
        if(!rotating || !selected.HasValue)
        {
            if(!GroundAtPointer(out var point, selected.HasValue))return;
            site=point;hasSite=true;
        }
        if (!selected.HasValue) { menu = true; return; }
        if (TryBuild(selected.Value, site, out var reason)) Close();
        else message = reason;
    }
    void Close() { selected = null; menu = false; hasSite = false; rotating=false; touchRotating=false; touchRotationFrame=-1; yaw=0; if(preview!=null)preview.SetActive(false); if(padRing!=null)padRing.gameObject.SetActive(false); if (ring != null) ring.gameObject.SetActive(false); if (accessRing != null) accessRing.gameObject.SetActive(false); }

    public static bool ReservesGround(Vector3 point, float radius)
    {
        if(!NorthPoleHome.DwarfIsPlayerControlled && !NorthPoleNetwork.Active)return false;
        foreach(var building in FindObjectsByType<EvilDwarfBuilding>())
            foreach(var job in building.jobs)if(job.structure!=null)foreach(var area in JobAreas(job))if(area.Near(point,radius))return true;
        return false;
    }
    public bool CanPlace(Choice choice,Vector3 point,out string reason) => CanPlace(choice,point,Quaternion.Euler(0,yaw,0),out reason);
    public bool CanPlace(Choice choice,Vector3 point,Quaternion rotation,out string reason)
    {
        if(NorthPoleNetwork.IsClient)return NorthPoleNetwork.CheckPlacement(choice,point,rotation,out reason);
        point=SnowmanEnemyGame.Ground(point);var pad=Support(choice,point,rotation);
        if(pad.needed&&pad.Height>1.5f){reason=$"Terrain needs a foundation {pad.Height:F2} m high (maximum 1.50 m). Choose gentler ground.";return false;}
        float height=pad.needed?pad.top:point.y;
        var origin=new Vector3(point.x,height,point.z);
        var body=Area(Footprint(choice),origin,rotation);
        var areas=new List<Plot>{body,Area(ExitArea(choice,pad),point,rotation)};
        if(pad.needed)areas.Add(PadArea(pad,point,rotation));
        if(!pad.needed)
            for(int x=0;x<=4;x++)for(int z=0;z<=4;z++)
            {
                var sample=point+rotation*new Vector3(Mathf.Lerp(body.bounds.min.x,body.bounds.max.x,x/4f),0,Mathf.Lerp(body.bounds.min.z,body.bounds.max.z,z/4f));
                float change=Mathf.Abs(SnowmanEnemyGame.Ground(sample).y-point.y);
                if(change>.35f){reason=$"Snow varies {change:F2} m beneath the building (limit 0.35 m).";return false;}
            }
        foreach(var area in areas)
        {
            float limit=NorthPoleLandscape.Size/2-1;
            foreach(var corner in area.Corners())if(Mathf.Abs(corner.x)>limit||Mathf.Abs(corner.z)>limit)
            {reason="Keep the building, foundation and access inside the snowfield.";return false;}
            foreach(var tree in HarvestableTree.Trees)
                if(tree!=null&&tree.gameObject.activeInHierarchy&&area.Overlaps(Area(tree.GroundReservation,Vector3.zero,Quaternion.identity)))
                {reason="A tree or its regrowth overlaps the building or access.";return false;}
            foreach(var bases in FindObjectsByType<BaseBuildingGame>())foreach(var baseSite in bases.Sites)
                if(baseSite!=null&&area.Near(baseSite.transform.position,BaseBuildingGame.FootprintRadius))
                {reason="Leave room for Santa's complete base plan.";return false;}
            foreach(var industry in FindObjectsByType<EvilDwarfBuilding>())foreach(var job in industry.jobs)if(job.structure!=null)foreach(var other in JobAreas(job))if(area.Overlaps(other))
                {reason="This overlaps another building or its access.";return false;}
            float bottom=area.circle?pad.bottom:point.y+.12f;
            float top=area.circle?pad.top:Mathf.Max(bottom+.5f,area.Center.y+area.bounds.extents.y);
            var center=new Vector3(area.Center.x,(bottom+top)*.5f,area.Center.z);
            var half=new Vector3(area.bounds.extents.x,(top-bottom)*.5f,area.bounds.extents.z);
            foreach(var obstacle in Physics.OverlapBox(center,half,area.rotation,~0,QueryTriggerInteraction.Ignore))
            {
                if(obstacle.GetComponent<NorthPoleLandscape>()!=null||obstacle.name=="Snowfield")continue;
                if(area.circle)
                {
                    var closest=obstacle.bounds.ClosestPoint(center);
                    if(Vector3.ProjectOnPlane(closest-center,Vector3.up).sqrMagnitude>area.bounds.extents.x*area.bounds.extents.x)continue;
                }
                reason="Not enough room: "+obstacle.name;return false;
            }
        }
        reason=pad.needed?$"Enough room. White foundation: {pad.Height:F2} m high.":"Enough room.";return true;
    }
    public bool TryBuild(Choice choice,Vector3 point,out string reason) => TryBuild(choice,point,Quaternion.Euler(0,yaw,0),out reason);
    public bool TryBuild(Choice choice,Vector3 point,Quaternion rotation,out string reason)
    {
        if(NorthPoleMatch.Finished){reason="The match has finished.";return false;}
        if(NorthPoleNetwork.IsClient)return NorthPoleNetwork.RequestBuild(choice,point,rotation,out reason);
        if (!NorthPoleTeam.PlayerDwarf(this) || NorthPoleHome.IsPaused) { reason = "Construction is paused."; return false; }
        if (!CanPlace(choice, point, rotation, out reason)) return false;
        Cost(choice, out int wood, out int stone, out int coal);
        if (!owner.CanAfford(wood, stone, coal)) { reason = "Insufficient resources. Chop trees or mine, then try again."; return false; }
        if (choice == Choice.SpawnPoint)
        {
            var spawns = NorthPoleTeam.Of(this)?.Portals ?? TopHatSnowmanSpawns.Instance;
            if (spawns == null || !spawns.AddPlayerPoint(point,rotation)) { reason = "Spawn point unavailable or 12-point limit reached."; return false; }
        }
        else
        {
            var kind = choice == Choice.StoneMine ? DarkElfStructure.Kind.StoneMine : choice == Choice.CoalMine ? DarkElfStructure.Kind.CoalMine : DarkElfStructure.Kind.SnowmanPress;
            var structure = DarkElfStructure.Create(kind, point,rotation);
            if (NorthPoleTeam.Of(this) is NorthPoleTeam team) structure.transform.SetParent(team.transform,true);
            var pad=Support(choice,SnowmanEnemyGame.Ground(point),rotation);
            if(pad.needed)structure.AddWhiteFoundation(pad.radius,pad.Height,pad.center,pad.top);
            jobs.Add(new Job { structure = structure, choice = choice, padRadius=pad.needed?pad.radius:0 });
            owner.RecordPlayerBuilding(structure);
        }
        owner.Spend(wood, stone, coal); reason = "Construction started."; return true;
    }
    void TickBuildings(float dt)
    {
        var game=NorthPoleTeam.Of(this)?.Press ?? SnowmanEnemyGame.Instance;
        if(game==null)return;
        foreach(var job in jobs)
        {
            var building=job.structure;if(building==null)continue;
            bool press=building.Type==DarkElfStructure.Kind.SnowmanPress;
            if(game.EnemiesPaused){if(press)building.ProductionStatus="Paused by enemy settings";continue;}
            if(!building.Complete)
            {
                job.progress=Mathf.Min(1,job.progress+dt/(press?DarkElfIndustry.BuildPressSeconds:DarkElfIndustry.BuildMineSeconds));
                if(job.progress>=1-.000001f)job.progress=1;
                building.Reveal(job.progress);
                if(press)building.ProductionStatus="Construction "+Mathf.RoundToInt(job.progress*100)+"%";
                continue;
            }
            if(!press)continue;
            var machine=building.GetComponentInChildren<SnowmanFactoryMachine>();
            if(machine!=null&&machine.Busy){building.ProductionStatus="Pressing / delivering snowman";continue;}
            float interval=Mathf.Clamp(game.RespawnSeconds,1,60);job.clock=Mathf.Min(interval,job.clock+dt);
            bool fuel=owner.Coal>=DarkElfIndustry.CoalPerSnowman;
            bool room=game.AliveCount<game.PopulationLimit;
            building.SetPowered(fuel&&room);building.SetProductionProgress(job.clock/interval);
            if(!fuel){building.ProductionStatus="Needs 2 coal fuel per snowman (coal: "+owner.Coal+")";continue;}
            if(!room){building.ProductionStatus="Press snowman population limit reached";continue;}
            string blocked=game.PressExitBlocked(building.Output);
            if(blocked.Length>0){building.ProductionStatus=blocked;continue;}
            if(job.clock<interval){building.ProductionStatus="Next snowman in "+Mathf.CeilToInt(interval-job.clock)+"s - costs 2 coal";continue;}
            game.RegisterPress(building.Output);
            if(game.TryProduce())
            {
                owner.Spend(0,0,DarkElfIndustry.CoalPerSnowman);owner.RecordPlayerSnowman();job.clock=0;building.Stamp();
                building.ProductionStatus="Pressing / delivering snowman";
            }
            else building.ProductionStatus="Waiting for an available snowman slot";
        }
    }
    public void StopMining() { mining = null; mineProgress = 0; }
    public bool Mine(float dt, out Vector3 target)
    {
        target = default;
        if (!NorthPoleTeam.PlayerDwarf(this) || !(NorthPoleTeam.RemoteActor(this)?NorthPoleNetwork.DwarfChopping:NorthPoleInput.WorkHeld) || !GetComponent<CharacterController>().isGrounded)
        { mining = null; mineProgress = 0; return false; }
        DarkElfStructure nearest = null; float best = 4.5f * 4.5f;
        foreach (var job in jobs)
        {
            var building = job.structure;
            if (building == null || !building.Complete || building.Type == DarkElfStructure.Kind.SnowmanPress) continue;
            var workTarget = building.MiningTarget + Vector3.up;
            float distance = (workTarget - (transform.position + Vector3.up)).sqrMagnitude;
            if (distance >= best) continue;
            var delta = workTarget - (transform.position + Vector3.up);
            if (Physics.Raycast(transform.position + Vector3.up, delta.normalized, out var hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(building.transform)) continue;
            nearest = building; best = distance;
        }
        if (mining != nearest) { mining = nearest; mineProgress = 0; }
        if (mining == null) return false;
        target = mining.MiningTarget + Vector3.up; mineProgress += dt;
        if (mineProgress >= DarkElfIndustry.MineSeconds) { owner.AddMineral(mining.Type == DarkElfStructure.Kind.CoalMine); mineProgress = 0; }
        return true;
    }
    void DrawOutline(LineRenderer line,Plot area)
    {
        line.loop=true;line.gameObject.SetActive(true);
        if(area.circle)
        {
            line.positionCount=80;
            for(int i=0;i<80;i++)line.SetPosition(i,SnowmanEnemyGame.Ground(area.Center+Quaternion.Euler(0,i*4.5f,0)*Vector3.forward*area.bounds.extents.x)+Vector3.up*.12f);
        }
        else
        {
            line.positionCount=4;var corners=area.Corners();
            for(int i=0;i<4;i++)line.SetPosition(i,SnowmanEnemyGame.Ground(corners[i])+Vector3.up*.12f);
        }
    }
    void ClearPreview()
    {
        if(preview!=null){preview.SetActive(false);Destroy(preview);}
        if(previewPadMaterial!=null)Destroy(previewPadMaterial);
        preview=null;previewChoice=null;
    }
    void UpdatePreview(Quaternion rotation,Foundation pad)
    {
        if(preview==null||previewChoice!=selected)
        {
            ClearPreview();previewChoice=selected;
            string resource=selected==Choice.SpawnPoint?"StoneSnowman":selected==Choice.StoneMine?"StoneMine":selected==Choice.CoalMine?"CoalMine":"SnowmanFactory";
            var prefab=Resources.Load<GameObject>("Buildings/"+resource);if(prefab==null)return;
            preview=new GameObject("Building placement preview");preview.SetActive(false);
            previewModel=Instantiate(prefab,preview.transform,false);
            foreach(var behaviour in previewModel.GetComponentsInChildren<Behaviour>(true))behaviour.enabled=false;
            foreach(var collider in previewModel.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var part in previewModel.GetComponentsInChildren<Transform>(true))part.gameObject.layer=2;
            previewPad=GameObject.CreatePrimitive(PrimitiveType.Cylinder);previewPad.name="Preview white foundation";previewPad.transform.SetParent(preview.transform,false);
            previewPad.GetComponent<Collider>().enabled=false;previewPad.layer=2;
            previewPadMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));previewPadMaterial.color=new Color(.94f,.97f,1);
            previewPad.GetComponent<Renderer>().sharedMaterial=previewPadMaterial;
        }
        preview.transform.SetPositionAndRotation(new Vector3(site.x,pad.needed?pad.top:SnowmanEnemyGame.Ground(site).y-(selected==Choice.SpawnPoint?.12f:0),site.z),rotation);
        previewPad.SetActive(pad.needed);
        previewPad.transform.localPosition=new Vector3(pad.center.x,-pad.Height*.5f,pad.center.y);
        previewPad.transform.localScale=new Vector3(pad.radius*2,pad.Height*.5f,pad.radius*2);
        preview.SetActive(true);
    }
    void DrawRing()
    {
        if(!selected.HasValue||!hasSite)return;
        if(ring==null)
        {
            ring=new GameObject("Dwarf building footprint").AddComponent<LineRenderer>();
            accessRing=new GameObject("Dwarf building access").AddComponent<LineRenderer>();
            padRing=new GameObject("Dwarf foundation footprint").AddComponent<LineRenderer>();
            ringMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));ring.sharedMaterial=accessRing.sharedMaterial=padRing.sharedMaterial=ringMaterial;
            ring.widthMultiplier=.12f;accessRing.widthMultiplier=.06f;padRing.widthMultiplier=.08f;
        }
        var rotation=Quaternion.Euler(0,yaw,0);var point=SnowmanEnemyGame.Ground(site);var pad=Support(selected.Value,point,rotation);
        bool clear=CanPlace(selected.Value,point,rotation,out var reason);ringMaterial.color=clear?Color.green:Color.red;
        message=reason+"\nRight-click or Alt + touch drag: rotate; left-click / tap: build. Escape: cancel.";
        if(NorthPoleNetwork.BuildPending)message="Waiting for the host to confirm placement…\n"+message;
        else if(NorthPoleNetwork.IsClient&&Time.unscaledTime<networkResultUntil)message=networkResult+"\n"+message;
        DrawOutline(ring,Area(Footprint(selected.Value),point,rotation));DrawOutline(accessRing,Area(ExitArea(selected.Value,pad),point,rotation));
        padRing.gameObject.SetActive(pad.needed);if(pad.needed)DrawOutline(padRing,PadArea(pad,point,rotation));
        UpdatePreview(rotation,pad);
    }
    void OnGUI()
    {
        if (NorthPoleMenuUI.Active) return;
        if (!NorthPoleHome.PlayingEvilDwarf || NorthPoleHome.LocalInputBlocked) return;
        using var scale = NorthPoleGui.Begin();
        if (mining != null) GUI.Box(new Rect(NorthPoleGui.Width / 2 - 180, NorthPoleGui.Height - 80, 360, 50), "Mining: " + Mathf.RoundToInt(mineProgress / DarkElfIndustry.MineSeconds * 100) + "% — hold R");
        if(NorthPoleNetwork.IsClient&&remoteMiningFraction>0)GUI.Box(new Rect(NorthPoleGui.Width/2-180,NorthPoleGui.Height-80,360,50),"Mining: "+Mathf.RoundToInt(remoteMiningFraction*100)+"% — hold R");
        if (!menu && !selected.HasValue) return;
        GUI.Box(Panel, "EVIL DWARF CONSTRUCTION");
        var copy = new GUIStyle(GUI.skin.label) { wordWrap = true };
        GUI.Label(new Rect(Panel.x + 12, Panel.y + 28, Panel.width - 24, 30), $"Wood {owner.Wood}   Stone {owner.Stone}   Coal {owner.Coal}");
        if (menu)
            for (int i = 0; i < 4; i++)
            {
                Cost((Choice)i, out int wood, out int stone, out int coal);
                string cost = wood > 0 ? wood + " wood" : stone + " stone + " + coal + " coal";
                GUI.Box(Option(i), Title((Choice)i) + " — " + cost + (i==3?"\nFuel: 2 additional coal per snowman":"") + (owner.CanAfford(wood, stone, coal) ? "" : " (insufficient)"), GUI.skin.button);
            }
        else
        {
            Cost(selected.Value, out int wood, out int stone, out int coal);
            GUI.Label(new Rect(Panel.x + 12, Panel.y + 65, Panel.width - 24, 190), Title(selected.Value) + $"\nCost: {wood} wood, {stone} stone, {coal} coal\n" + (selected==Choice.SnowmanPress?"Fuel: 2 additional coal per snowman\n":"") +
                (owner.CanAfford(wood, stone, coal) ? "Resources available." : "Insufficient resources.") + "\nOutline: building. Thin outline: access.\nGreen: enough room. Red: blocked.\n" + message, copy);
        }
        if(selected.HasValue)
        {
            GUI.Box(RotateLeft,"Rotate −15°",GUI.skin.button);GUI.Box(RotateRight,"Rotate +15°",GUI.skin.button);
            GUI.Box(MovePreview,"Move preview",GUI.skin.button);
        }
        GUI.Box(Cancel, "Cancel", GUI.skin.button);
    }
    void OnDestroy()
    {
        if (ring != null) Destroy(ring.gameObject);
        if (accessRing != null) Destroy(accessRing.gameObject);
        if (padRing != null) Destroy(padRing.gameObject);
        ClearPreview();
        if (ringMaterial != null) Destroy(ringMaterial);
        if (Instance == this) Instance = null;
    }
}
