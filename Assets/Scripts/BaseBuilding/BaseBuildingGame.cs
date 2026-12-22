using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(100)]
public sealed partial class BaseBuildingGame : MonoBehaviour
{
    static BaseBuildingGame fallback;
    public static BaseBuildingGame Instance { get => NorthPoleNetwork.Active && NorthPoleTeam.Local != null ? NorthPoleTeam.Local.Bases ?? fallback : fallback; private set => fallback = value; }
    public SantaPlayer Player { get; private set; }
    public FortBaseSite[] Sites { get; private set; }
    public FortBaseSite Selected { get; private set; }
    NorthPoleBaseKit kit;
    public SantaResources Inventory { get; private set; }
    readonly System.Collections.Generic.List<ElfBuilder> helpers = new();
    public int HelperCount => helpers.Count;
    public int RoleCount(HelperRole role) => helpers.Count(h => h.Role == role);
    public int BuilderCount => helpers.Count(h => h.Role == HelperRole.Builder);
    public ElfBuilder SelectedHelper { get; private set; }
    bool managingHouse;
    int? touchSelection;
    Vector2 touchSelectionStart;

    internal void NetworkReply(bool success,string text) { placementMessage=text;if(success)ClearCandidate(); }
    internal void ConfigurePlayer(SantaPlayer player) { Player = player; Inventory = player.GetComponent<SantaResources>(); }
    internal void RefreshReplicas() { Sites = GetComponentsInChildren<FortBaseSite>(); helpers.Clear(); helpers.AddRange(GetComponentsInChildren<ElfBuilder>()); }
    void Start()
    {
        Inventory = Player.GetComponent<SantaResources>();
        SpawnHelper(Player.transform.position, HelperRole.WoodGatherer);
    }

    internal bool SpawnHelper(Vector3 origin, HelperRole role, FortBaseSite factory = null)
    {
        if(!NorthPoleMatch.CanChange)return false;
        var body = kit.elf.GetComponent<CharacterController>();
        float scale = kit.elf.transform.localScale.y;
        float radius = body.radius * scale + .06f;
        float height = body.height * scale;
        for (int i = -1; i < 24; i++)
        {
            Vector3 offset = i < 0 ? Vector3.zero : Quaternion.Euler(0, i * 45, 0) * Vector3.right * (1.2f + i / 8);
            Vector3 point = SnowmanEnemyGame.Ground(origin + offset) + Vector3.up * .1f;
            if (Physics.CheckCapsule(point + Vector3.up * radius, point + Vector3.up * (height - radius),
                radius, ~0, QueryTriggerInteraction.Ignore)) continue;
            var model = Instantiate(kit.elf, point, Quaternion.identity, transform);
            model.name = "Gingerbread helper " + (helpers.Count + 1);
            var capsule = model.GetComponent<CharacterController>();
            Physics.IgnoreCollision(capsule, Player.GetComponent<CharacterController>());
            foreach (var other in helpers) Physics.IgnoreCollision(capsule, other.GetComponent<CharacterController>());
            var helper = model.GetComponent<ElfBuilder>();
            helper.SetFactory(factory, factory != null ? factory.FactoryLevel : 1);
            helper.SetRole(role);
            helpers.Add(helper);
            return true;
        }
        return false;
    }

    // A confirmed plan must be able to start even after all helpers became gatherers.
    internal void EnsureBuilderFor(FortBaseSite site)
    {
        if (site == null || !site.NeedsBuilders || BuilderCount > 0) return;
        ElfBuilder nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var helper in helpers)
        {
            if (helper == null || helper.Role == HelperRole.Army || helper.Site != null || !helper.CanVisit(site)) continue;
            float candidateDistance = (helper.transform.position - site.transform.position).sqrMagnitude;
            if (candidateDistance >= distance) continue;
            nearest = helper; distance = candidateDistance;
        }
        if (nearest == null) return;
        nearest.SetRole(HelperRole.Builder);
        site.AddWorker(nearest);
    }

    // Spread the available workforce evenly. Only move a builder between
    // active sites at a step boundary, so work already underway is preserved.
    void DispatchBuilders()
    {
        foreach (var helper in helpers)
        {
            if(helper.Role == HelperRole.Army)continue;
            var current = helper.Site;
            if (current != null && (current.Busy || current.CrewCount <= 1)) continue;
            bool recruit = helper.Role != HelperRole.Builder;
            if (recruit && (NorthPoleNetwork.Active || !NorthPoleHome.PlayingEvilDwarf)) continue;
            FortBaseSite target = null;
            int least = current != null ? current.CrewCount - 2 : recruit ? 0 : int.MaxValue;
            float nearest = float.PositiveInfinity;
            foreach (var site in Sites)
            {
                if (site == null || !site.NeedsBuilders || site.CrewCount > least || !helper.CanVisit(site)) continue;
                float distance = (site.transform.position - helper.transform.position).sqrMagnitude;
                if (site.CrewCount == least && distance >= nearest) continue;
                target = site;
                least = site.CrewCount;
                nearest = distance;
            }
            if (target == null) continue;
            if (current != null) current.ReleaseWorker(helper);
            if (recruit) helper.SetRole(HelperRole.Builder);
            target.AddWorker(helper);
        }
    }

    internal bool Claimed(HarvestableTree tree)
    {
        foreach (var helper in helpers) if (helper.Tree == tree) return true;
        return false;
    }
    Vector3? candidate;
    int plannedIgloos=1, plannedCannons;
    bool plannedWalls=true, plannedHouse=true, plannedWorkshop=true;
    readonly int[] plannedLevels = { 1, 1, 1, 1 };
    static readonly string[] RoofNames = { "North", "East", "South", "West" };
    string placementMessage="";
    LineRenderer preview;
    Material previewMaterial;
    public bool ConsumingGroundClick { get; private set; }
    public const float FootprintRadius=FortBaseSite.Radius+3f;
    Rect panel
    {
        get
        {
            float height = managingHouse || SelectedHelper != null ? 420 :
                Selected == null && !candidate.HasValue ? 222 :
                470 + (plannedCannons > 0 ? 28 + 32 * plannedCannons : 0);
            return new Rect(16, NorthPoleGui.Height - height - 16, 390, height);
        }
    }
    readonly Bounds[] industryPlots={
        new Bounds(DarkElfIndustry.StoneSite+new Vector3(0,0,-.8f),new Vector3(7,1,9)),
        new Bounds(DarkElfIndustry.CoalSite+new Vector3(.5f,0,-.8f),new Vector3(8,1,9)),
        new Bounds(DarkElfIndustry.PressSite+new Vector3(0,0,-1.5f),new Vector3(11,1,13))
    };
    static bool OverlapsPlot(Vector3 point,float radius,Bounds plot)
    {
        float dx=point.x-Mathf.Clamp(point.x,plot.min.x,plot.max.x);
        float dz=point.z-Mathf.Clamp(point.z,plot.min.z,plot.max.z);
        return dx*dx+dz*dz<radius*radius;
    }
    GUIStyle title,copy;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Spawn();}
    static void Loaded(Scene scene,LoadSceneMode mode){Spawn();}
    static void Spawn()
    {
        if(FindAnyObjectByType<SantaPlayer>()!=null&&FindAnyObjectByType<BaseBuildingGame>()==null)
            new GameObject("North Pole - Base Building").AddComponent<BaseBuildingGame>();
    }
    void Awake()
    {
        Instance=this;Player=FindAnyObjectByType<SantaPlayer>();
        kit=Resources.Load<NorthPoleBaseKit>("NorthPoleBaseKit");
        Sites=new FortBaseSite[0];
        if(kit==null){Debug.LogError("North Pole base-building assets are missing");enabled=false;}
    }
    void OnDestroy(){if(previewMaterial!=null)Destroy(previewMaterial);if(Instance==this)Instance=null;}
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if (NorthPoleNetwork.IsClient) { if (NorthPoleTeam.LocalActor(this)) ReadLocalSelection(); return; }
        helpers.RemoveAll(h=>h==null);
        if (helpers.Count == 0) SpawnHelper(Player.transform.position, HelperRole.WoodGatherer);
        DispatchBuilders();
        if (!NorthPoleNetwork.Active && NorthPoleHome.PlayingEvilDwarf)
        {
            // Autonomous Santa needs his starting helper to earn the first house.
            foreach (var helper in helpers)
                if (helper.Site == null && helper.Role == HelperRole.Builder)
                    helper.SetRole(HelperRole.WoodGatherer);
            return;
        }

        if (!NorthPoleTeam.LocalActor(this)) return;
        ReadLocalSelection();
    }
    void ReadLocalSelection()
    {
        if(NorthPoleHome.LocalInputBlocked)return;
        if(!NorthPoleInput.MouseHeld(0))ConsumingGroundClick=false;
        if(NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Escape))
        {
            touchSelection = null; ClearCandidate(); SelectedHelper = null; managingHouse = false;
        }
        if(NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.F))
        {
            var closest=Sites.Where(s=>s!=null).OrderBy(s=>(s.transform.position-Player.transform.position).sqrMagnitude).FirstOrDefault();
            if(closest!=null)Select(closest);
        }
        var touch = NorthPoleInput.PrimaryTouch;
        if (touch != null)
        {
            bool blocked = NorthPoleUIInput.BlocksWorld || CameraDrag.HasModifier || NorthPoleUIInput.SuppressWorldTap || NorthPoleUIInput.AimAtGround;
            if (touch.press.wasPressedThisFrame) { touchSelection = blocked ? null : touch.touchId.ReadValue(); touchSelectionStart = touch.startPosition.ReadValue(); }
            if (blocked || touchSelection != touch.touchId.ReadValue() || (touch.position.ReadValue() - touchSelectionStart).sqrMagnitude > NorthPoleInput.TapSlop * NorthPoleInput.TapSlop) touchSelection = null;
            if (touch.press.wasReleasedThisFrame)
            {
                if (touchSelection.HasValue && Camera.main != null) SelectAtRay(Camera.main.ScreenPointToRay(touch.position.ReadValue()));
                touchSelection = null;
            }
            return;
        }
        if (NorthPoleUIInput.BlocksWorld) { touchSelection = null; return; }
        if(!Application.isFocused||Camera.main==null||CameraDrag.HasModifier||
            !NorthPoleInput.MousePressed(0)||PointerOverPanel()||SnowmanEnemyGame.PointerOverPanel())return;
        SelectAtRay(Camera.main.ScreenPointToRay(NorthPoleInput.MousePosition));
    }
    internal void CycleHelper(HelperRole role)
    {
        int start = helpers.IndexOf(SelectedHelper);
        for (int i = 1; i <= helpers.Count; i++)
        {
            var helper = helpers[(start + i) % helpers.Count];
            if (helper.Role != role) continue;
            SelectHelper(helper);
            return;
        }
    }

    void SelectHelper(ElfBuilder helper)
    {
        ClearCandidate();
        SelectedHelper = helper;
        managingHouse = false;
    }

    void SelectAtRay(Ray ray)
    {
        if(!Physics.Raycast(ray,out var hit,Camera.main.farClipPlane,~(1<<2),QueryTriggerInteraction.Ignore))return;
        var helper = hit.collider.GetComponentInParent<ElfBuilder>();
        // The cookie's arms and head extend beyond its narrow movement capsule.
        if (helper == null && IsGround(hit.collider))
        {
            float best = .7f * .7f;
            foreach (var actor in helpers)
            {
                Vector3 offset = actor.transform.position + Vector3.up * .85f - ray.origin;
                float along = Vector3.Dot(offset, ray.direction);
                float distance = (offset - ray.direction * along).sqrMagnitude;
                if (along < 0 || along > hit.distance || distance >= best) continue;
                best = distance;
                helper = actor;
            }
        }
        if (helper != null && helper.GetComponentInParent<BaseBuildingGame>() == this)
        {
            SelectHelper(helper);
            ConsumingGroundClick = true;
            return;
        }
        var existing=hit.collider.GetComponentInParent<FortBaseSite>();
        if (existing != null && existing.GetComponentInParent<BaseBuildingGame>() == this)
        {
            Select(existing);
            managingHouse = existing.House != null && hit.transform.IsChildOf(existing.House);
            ConsumingGroundClick = true;
            return;
        }
        if(!IsGround(hit.collider))return;
        ConsumingGroundClick=true;
        var nearby=Sites.FirstOrDefault(s=>Vector3.ProjectOnPlane(s.transform.position-hit.point,Vector3.up).magnitude<FootprintRadius);
        if(nearby!=null){Select(nearby);return;}
        if (Selected != null)
        {
            System.Array.Fill(plannedLevels, 1);
            plannedHouse = plannedWorkshop = true;
        }
        SelectedHelper = null; managingHouse = false;
        Selected=null;candidate=hit.point;
        bool valid=CanPlaceBase(hit.point,out var center,out placementMessage);
        candidate=center;
        if(preview==null)
        {
            preview=new GameObject("Proposed base footprint").AddComponent<LineRenderer>();
            preview.transform.SetParent(transform);preview.loop=true;preview.widthMultiplier=.12f;
            preview.positionCount=64;previewMaterial=new Material(kit.marker);preview.sharedMaterial=previewMaterial;
        }
        previewMaterial.color=valid?Color.green:Color.red;
        preview.gameObject.SetActive(true);
        for(int i=0;i<64;i++)
        {
            Vector3 point=center+Quaternion.Euler(0,i*360f/64,0)*Vector3.forward*FootprintRadius;
            preview.SetPosition(i,SnowmanEnemyGame.Ground(point)+Vector3.up*.1f);
        }
    }
    static bool IsGround(Collider collider) => collider.GetComponent<NorthPoleLandscape>()!=null||collider.name=="Snowfield";
    public bool CanPlaceBase(Vector3 point,out Vector3 center,out string reason)
    {
        center=SnowmanEnemyGame.Ground(point);reason="";
        float r=FootprintRadius;
        if(EvilDwarfBuilding.ReservesGround(point,r)){reason="This footprint overlaps a dwarf construction site.";return false;}
        if(Mathf.Abs(center.x)+r>NorthPoleLandscape.Size/2-1||Mathf.Abs(center.z)+r>NorthPoleLandscape.Size/2-1)
            reason="The full base must fit inside the snowfield.";
        else if(FindObjectsByType<FortBaseSite>().Any(s=>s!=null&&Vector3.ProjectOnPlane(s.transform.position-point,Vector3.up).magnitude<r*2+1))
            reason="Leave room between bases.";
        // Reserve actual future structures, work points and the first three outlet metres.
        // The much larger tree-free factory clearing/lane is traversable land, not a building plot.
        else if(industryPlots.Any(plot=>OverlapsPlot(point,r,plot)))
            reason="This footprint overlaps an enemy building or its working space.";
        if(reason.Length>0)return false;
        // Sample the entire footprint on the actual landscape collider, never a roof.
        var landscape=FindAnyObjectByType<NorthPoleLandscape>();
        var ground=landscape!=null?landscape.GetComponent<Collider>():null;
        if(ground==null){reason="No snowfield found.";return false;}
        for(float x=-r;x<=r;x+=1)
        for(float z=-r;z<=r;z+=1)
        {
            if(x*x+z*z>r*r)continue;
            if(!ground.Raycast(new Ray(center+new Vector3(x,30,z),Vector3.down),out var sample,60)||
                Mathf.Abs(sample.point.y-center.y)>.3f||Vector3.Angle(sample.normal,Vector3.up)>8)
            {reason="Choose more level ground for the whole base.";return false;}
        }
        // Reserve regrowing trees too, even when their colliders are temporarily off.
        foreach(var tree in HarvestableTree.Trees)
            if(tree!=null&&tree.gameObject.activeInHierarchy&&tree.ReservesGround(center,r))
            {reason="Trees need to be outside the base footprint.";return false;}
        foreach(var obstacle in Physics.OverlapCapsule(center+Vector3.up*.4f,center+Vector3.up*5,r,~0,QueryTriggerInteraction.Ignore))
        {
            if(IsGround(obstacle)||obstacle.transform.IsChildOf(Player.transform)||(obstacle is CharacterController && obstacle.TryGetComponent<ElfBuilder>(out _)))continue;
            // Capsule end caps are deliberately conservative around tall scenery.
            reason="The footprint overlaps "+obstacle.name+". Choose clear ground.";return false;
        }
        reason="Room for a base. Choose your plan below.";return true;
    }
    public FortBaseSite CreateBase(Vector3 point,int igloos,int cannons,bool walls, int[] levels = null, bool house = true, bool workshop = true)
    {
        if (NorthPoleNetwork.IsClient) { NorthPoleNetwork.RequestPlan(null, point, igloos, cannons, walls, levels, house, workshop); return null; }
        if (!NorthPoleMatch.CanChange) return null;
        if(!FortBaseSite.ValidPlan(igloos,cannons,levels)||!CanPlaceBase(point,out var center,out placementMessage))return null;
        var root=new GameObject("Santa base "+(Sites.Length+1));root.transform.SetParent(transform);root.transform.position=center;
        var site=root.AddComponent<FortBaseSite>();site.siteName=root.name;site.kit=kit;
        if (!site.SetPlan(igloos,cannons,walls,levels,house,workshop))
        {
            Destroy(root);
            return null;
        }
        Sites=Sites.Concat(new[]{site}).ToArray();MakeMarker(root.transform,kit);
        Select(site);return site;
    }
    void ClearCandidate(){candidate=null;if(preview!=null)preview.gameObject.SetActive(false);}
    public void Select(FortBaseSite site)
    {
        SelectedHelper = null; managingHouse = false;
        ClearCandidate();Selected=site;
        for (int i = 0; i < plannedLevels.Length; i++) plannedLevels[i] = Mathf.Max(1, site.PlannedLevel(i));
        plannedIgloos=site.PlannedIgloos;plannedCannons=site.PlannedCannons;plannedWalls=site.PlannedWalls;
        plannedHouse=site.PlannedHouse; plannedWorkshop=site.PlannedWorkshop;
    }
    public bool TryRespawnPoint(out Vector3 point)
    {
        point=default;
        if(Player==null||Sites==null)return false;
        Physics.SyncTransforms();
        // Prefer the closest established outpost, then an unused clearing.
        foreach(var site in Sites.Where(s=>s!=null&&s.gameObject.activeInHierarchy)
            .OrderByDescending(s=>s.IglooCount>0)
            .ThenBy(s=>Vector3.ProjectOnPlane(s.transform.position-Player.transform.position,Vector3.up).sqrMagnitude))
        {
            if(Player.TryGroundPosition(site.transform.position,out point))return true;
            // Stay in the open courtyard, well inside the corner igloos and wall ring.
            for(int ring=1;ring<=3;ring++)
                for(int i=0;i<8;i++)
                {
                    Vector3 offset=Quaternion.Euler(0,i*45,0)*Vector3.forward*(ring*.75f);
                    if(Player.TryGroundPosition(site.transform.position+offset,out point))return true;
                }
        }
        return false;
    }
    public static bool PointerOverPanel()
    {
        if (NorthPoleMenuUI.Active) return NorthPoleUIInput.BlocksWorld;
        return !NorthPoleHome.PlayingEvilDwarf&&Instance!=null&&Instance.panel.Contains(NorthPoleGui.Pointer);
    }
    static void MakeMarker(Transform site,NorthPoleBaseKit kit)
    {
        var ring=new GameObject("Fort boundary marker").AddComponent<LineRenderer>();ring.transform.SetParent(site,false);
        ring.useWorldSpace=false;ring.loop=true;ring.widthMultiplier=.07f;ring.positionCount=64;ring.sharedMaterial=kit.marker;
        for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;ring.SetPosition(i,new Vector3(Mathf.Sin(a)*FootprintRadius,.06f,Mathf.Cos(a)*FootprintRadius));}
        var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);post.name="Base site beacon";post.transform.SetParent(site,false);
        post.transform.localPosition=new Vector3(0,1.7f,0);post.transform.localScale=new Vector3(.08f,1.7f,.08f);
        post.GetComponent<Renderer>().sharedMaterial=kit.foundation;Destroy(post.GetComponent<Collider>());
        var banner=GameObject.CreatePrimitive(PrimitiveType.Cube);banner.name="Amber base flag";banner.transform.SetParent(site,false);
        banner.transform.localPosition=new Vector3(.45f,3.1f,0);banner.transform.localScale=new Vector3(.85f,.5f,.04f);
        banner.GetComponent<Renderer>().sharedMaterial=kit.marker;Destroy(banner.GetComponent<Collider>());
        for(int i=0;i<4;i++)
        {
            var pad=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pad.name="Igloo foundation "+(i+1);pad.transform.SetParent(site,false);
            pad.transform.localPosition=Quaternion.Euler(0,i*90,0)*Vector3.forward*FortBaseSite.Radius+Vector3.up*.025f;
            pad.transform.localScale=new Vector3(3.7f,.025f,3.7f);pad.GetComponent<Renderer>().sharedMaterial=kit.foundation;
            Destroy(pad.GetComponent<Collider>());
        }
    }
    void DrawCannonLevels(FortBaseSite site)
    {
        if (plannedCannons == 0) return;
        GUILayout.Label($"Cannon levels   /   1 shot per barrel every {FortCannon.CycleSeconds:0.#} s", copy);
        for (int i = 0; i < plannedCannons; i++)
        {
            GUILayout.BeginHorizontal();
            int current = site != null ? site.CannonLevel(i) : 0;
            string label = RoofNames[i] + (current > 0 ? "   L" + current : "");
            GUILayout.Label(label, copy, GUILayout.Width(100), GUILayout.Height(26));
            int minimum = site != null ? site.PlannedLevel(i) : 1;
            Color background = GUI.backgroundColor;
            for (int level = 1; level <= FortCannon.MaxLevel; level++)
            {
                GUI.enabled = level >= minimum;
                GUI.backgroundColor = plannedLevels[i] == level ? new Color(.3f, .95f, .81f) : background;
                if (GUILayout.Toggle(plannedLevels[i] == level, "L" + level, GUI.skin.button, GUILayout.Height(26)))
                    plannedLevels[i] = level;
            }
            GUI.backgroundColor = background;
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
    }

    public static string RoleName(HelperRole role) => role switch
    {
        HelperRole.Builder => "Builder",
        HelperRole.Army => "Army",
        HelperRole.PixieDustCollector => "Pixie dust collector",
        HelperRole.Gatherer => "Gatherer",
        _ => "Wood collector"
    };

    HelperRole RoleButtons(HelperRole choice)
    {
        var saved = GUI.backgroundColor;
        for (int i = 0; i < 5; i++)
        {
            var role = (HelperRole)i;
            GUI.backgroundColor = choice == role ? new Color(.25f, .95f, .65f) : saved;
            if (GUI.Button(new Rect(panel.x + 14 + (i % 2) * 184, panel.y + 82 + (i / 2) * 44, 178, 38),
                (choice == role ? "* " : "") + RoleName(role))) choice = role;
        }
        GUI.backgroundColor = saved;
        return choice;
    }

    void DrawAssignment()
    {
        GUI.Box(panel, GUIContent.none);
        float x = panel.x + 14, y = panel.y + 10;
        if (SelectedHelper != null)
        {
            var helper = SelectedHelper;
            GUI.Label(new Rect(x, y, 360, 30), helper.name, title);
            GUI.Label(new Rect(x, y + 33, 360, 30), RoleName(helper.Role) + "  /  " + helper.Activity, copy);
            var choice = RoleButtons(helper.RequestedRole);
            if (choice != helper.RequestedRole) helper.SetRole(choice);
            GUI.Label(new Rect(x, y + 212, 360, 66), helper.Role != helper.RequestedRole
                ? "Will become a " + RoleName(helper.RequestedRole).ToLowerInvariant() + " after this construction step."
                : helper.Role == HelperRole.Builder ? "Takes queued build orders and waits between plans."
                : helper.Role == HelperRole.Army ? $"L{helper.Level}: fires {helper.Level} gumdrop buttons at nearby enemies."
                : helper.Role == HelperRole.Gatherer ? "Collects the nearest wood or dust at 80% work rate; normal travel speed."
                : helper.Role == HelperRole.PixieDustCollector ? "Collects 5 pixie dust per clump in 2 seconds."
                : "Collects wood for Santa until you change this role.", copy);
            Vector3 point = NorthPoleGui.WorldToScreenPoint(Camera.main, helper.transform.position + Vector3.up * 2);
            if (point.z > 0) GUI.Box(new Rect(point.x - 75, NorthPoleGui.Height - point.y - 25, 150, 24), RoleName(helper.Role));
            if (GUI.Button(new Rect(x, y + 370, 362, 32), "Done")) SelectedHelper = null;
        }
        else
        {
            GUI.Label(new Rect(x, y, 360, 30), "Gingerbread House", title);
            GUI.Label(new Rect(x, y + 33, 360, 30), Selected.siteName + "  /  New helpers", copy);
            Selected.OutputRole = RoleButtons(Selected.OutputRole);
            Selected.Heating = GUI.Toggle(new Rect(x, y + 212, 360, 24), Selected.Heating,
                $"Heat house ({SantaResources.FuelCost} wood per helper)");
            GUI.Label(new Rect(x, y + 242, 360, 34), Selected.HeatStatus, copy);
            GUI.Label(new Rect(x,y+280,360,42),$"Factory L{Selected.FactoryLevel}; future helpers only",copy);
            GUI.enabled=Selected.CanUpgradeFactory;
            if(GUI.Button(new Rect(x,y+326,362,38),Selected.UpgradeDescription))Selected.UpgradeFactory();
            GUI.enabled=true;
            if (GUI.Button(new Rect(x, y + 370, 362, 32), "Back to base plan")) managingHouse = false;
        }
    }

    void OnGUI()
    {
        if (NorthPoleMenuUI.Active) return;
        if ((NorthPoleHome.LocalInputBlocked || NorthPoleHome.PlayingEvilDwarf)) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Sites==null)return;
        if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold};copy=new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=14};}
        if (SelectedHelper != null || managingHouse)
        {
            DrawAssignment();
            return;
        }
        GUI.Box(panel,GUIContent.none);GUILayout.BeginArea(new Rect(panel.x+14,panel.y+10,panel.width-28,panel.height-20));
        GUILayout.Label("NORTH POLE OUTPOSTS",title);
        if(Selected==null&&!candidate.HasValue)
        {
            GUILayout.Label("Click empty snow to plan a base wherever the full footprint fits. Click an existing base to select it, or press F for the nearest base.",copy);
            GUILayout.Space(10);
            GUILayout.Label($"Click a helper to change jobs or a house to choose new helpers. Hold R near a tree to gather wood. A house costs {SantaResources.HouseCost} wood.",copy);
        }
        else
        {
            var site=Selected;
            GUILayout.Label(site!=null?site.siteName+"  /  "+site.IglooCount+" igloos  /  "+site.CannonCount+" cannons":"NEW BASE",copy);
            plannedWalls=GUILayout.Toggle(plannedWalls,"Circular fort walls");
            if(site!=null&&site.PlannedWalls)plannedWalls=true;
            plannedHouse = GUILayout.Toggle(plannedHouse, site != null && site.HasHouse ? "Gingerbread House (built)" : site != null && site.PlannedHouse ? "Gingerbread House (paid)" : $"Gingerbread House ({SantaResources.HouseCost} wood)");
            plannedWorkshop = GUILayout.Toggle(plannedWorkshop, site != null && site.HasWorkshop ? "Santa's Workshop (built)" : "Santa's Workshop");
            if (site != null)
            {
                plannedHouse |= site.PlannedHouse;
                plannedWorkshop |= site.PlannedWorkshop;
            }
            if (site != null && site.HasHouse)
            {
                site.Heating = GUILayout.Toggle(site.Heating, $"Heat house ({SantaResources.FuelCost} wood per helper)");
                GUILayout.Label(site.HeatStatus, copy);
                if (GUILayout.Button("New helpers: " + RoleName(site.OutputRole) + "   /   Manage house", GUILayout.Height(26)))
                    managingHouse = true;
            }
            GUILayout.Label("Igloos: "+plannedIgloos,copy);
            plannedIgloos=GUILayout.SelectionGrid(plannedIgloos,new[]{"0","1","2","3","4"},5);
            plannedIgloos=Mathf.Max(plannedIgloos,site!=null?site.PlannedIgloos:0);
            plannedCannons=Mathf.Clamp(plannedCannons,site!=null?site.PlannedCannons:0,plannedIgloos);
            GUILayout.Label("Roof cannons: "+plannedCannons+" (one per igloo)",copy);
            plannedCannons=GUILayout.SelectionGrid(plannedCannons,Enumerable.Range(0,plannedIgloos+1).Select(i=>i.ToString()).ToArray(),plannedIgloos+1);
            if(site!=null)plannedCannons=Mathf.Max(plannedCannons,site.PlannedCannons);
            DrawCannonLevels(site);
            bool valid=site!=null;
            if(candidate.HasValue)
            {
                valid=CanPlaceBase(candidate.Value,out _,out placementMessage);
                if(previewMaterial!=null)previewMaterial.color=valid?Color.green:Color.red;
            }
            GUILayout.Label(site!=null?site.JobName:placementMessage,copy);
            if (site != null && site.NeedsBuilders)
                GUILayout.Label($"Builders at work: {site.WorkingCount} of {site.CrewCount} assigned", copy);
            if (BuilderCount == 0) GUILayout.Label("The nearest available gingerbread helper will become a Builder when you confirm.", copy);
            if (plannedHouse && (site == null || !site.PlannedHouse) && Inventory.Wood < SantaResources.HouseCost)
            {
                GUILayout.Label($"Need {SantaResources.HouseCost - Inventory.Wood} more wood or untick the house.", copy);
                valid = false;
            }
            GUI.enabled=valid;
            if(GUILayout.Button(site==null?"Create base and build plan":"Extend automatic build plan",GUILayout.Height(30)))
            {
                if(site==null)CreateBase(candidate.Value,plannedIgloos,plannedCannons,plannedWalls,plannedLevels,plannedHouse,plannedWorkshop);
                else site.SetPlan(plannedIgloos,plannedCannons,plannedWalls,plannedLevels,plannedHouse,plannedWorkshop);
            }
            GUI.enabled=true;
            if(site!=null)GUILayout.Label("Plan: "+site.PlannedIgloos+" igloos, "+site.PlannedCannons+" cannons"+(site.PlannedWalls?", walls":"")+(site.Busy?"  /  "+Mathf.RoundToInt(site.Progress*100)+"%":""),copy);
            else if(GUILayout.Button("Cancel placement"))ClearCandidate();
        }
        GUILayout.EndArea();GUI.enabled=true;
    }
}
