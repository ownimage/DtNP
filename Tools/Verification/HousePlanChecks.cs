// Scratch-only companion to HudLayoutChecks. Uses simple test geometry, not art.
#if UNITY_EDITOR || DTNP_HUD_LAYOUT_CHECKS
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
using System.IO;
#endif
public static class HousePlanChecks
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Flags).SetValue(target, value);
    static void Prop(object target, string name, object value) => target.GetType().GetProperty(name, Flags).SetValue(target, value);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Flags).Invoke(target, args);
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); Debug.Log("HOUSE_PLAN_OK " + message); }
#if UNITY_EDITOR
    public static void PrepareResources()
    {
        Directory.CreateDirectory("Assets/Resources/Christmas");
        foreach (string name in new[] { "Gingerbread_house", "Santas_Workshop" })
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.name = "Test " + name;
            PrefabUtility.SaveAsPrefabAsset(cube, "Assets/Resources/Christmas/" + name + ".prefab");
            Object.DestroyImmediate(cube);
        }
        AssetDatabase.Refresh();
    }
#endif
    public static void Run(BaseBuildingGame game)
    {
        var helpers = (List<ElfBuilder>)typeof(BaseBuildingGame).GetField("helpers", Flags).GetValue(game);
        var inactive = new GameObject("House plan test data"); inactive.SetActive(false);
        var actors = new List<GameObject>();
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name = "Snowfield";
        ground.transform.position = Vector3.down * .5f; ground.transform.localScale = new Vector3(400,1,400);
        var player = inactive.AddComponent<SantaPlayer>(); player.transform.position = new Vector3(100,0,100);
        Prop(game,"Player",player);
        var kit = ScriptableObject.CreateInstance<NorthPoleBaseKit>();
        kit.igloo = new GameObject("Test igloo"); kit.igloo.transform.SetParent(inactive.transform,false);
        kit.wall = new GameObject("Test wall"); kit.wall.transform.SetParent(inactive.transform,false);
        FortBaseSite Site(Vector3 position)
        {
            var root = new GameObject("Test site"); root.transform.SetParent(inactive.transform,false); root.transform.position = position;
            var site = root.AddComponent<FortBaseSite>(); site.kit = kit; return site;
        }
        ElfBuilder Helper(float x, HelperRole role)
        {
            var mover = new GameObject("Test helper mover"); mover.transform.position = new Vector3(x,0,0); actors.Add(mover);
            var controller = mover.AddComponent<CharacterController>(); controller.height = 2; controller.radius = .3f; controller.center = Vector3.up;
            var root = new GameObject("Test helper"); root.SetActive(false); root.transform.SetParent(mover.transform,false);
            var helper = root.AddComponent<ElfBuilder>();
            Set(helper,"controller",controller); Set(helper,"navigator",new DarkElfNavigator(mover.transform,controller,.75f));
            helper.SetRole(role); helpers.Add(helper); return helper;
        }
        void ResetHelpers()
        {
            foreach (var helper in helpers) if(helper.Site != null) helper.Site.ReleaseWorker(helper);
            helpers.Clear(); foreach(var actor in actors) Object.DestroyImmediate(actor); actors.Clear();
        }
        void Tick(FortBaseSite site,float dt) => Call(site,"TickConstruction",dt);

        Check(FortBaseSite.ValidPlan(0,0,null) && !FortBaseSite.ValidPlan(0,1,null) && !FortBaseSite.ValidPlan(-1,0,null),"zero igloos permit zero cannons; invalid counts rejected");
        var far = Helper(30,HelperRole.WoodGatherer); var near = Helper(8,HelperRole.Gatherer); var closestBlocked = Helper(2,HelperRole.PixieDustCollector);
        var site = Site(Vector3.zero); Set(closestBlocked,"blockedSite",site); Set(closestBlocked,"retrySite",Time.time+100);
        Prop(near,"Tree",new GameObject("Test harvest target").AddComponent<HarvestableTree>());
        var inventory = game.Inventory;
        Check(!site.SetPlan(0,0,false,house:true) && game.BuilderCount==0 && site.CrewCount==0,"unaffordable plan leaves roles and crew unchanged");
        inventory.AddWood(20);
        Check(!site.SetPlan(0,1,false,house:true) && inventory.Wood==20 && game.BuilderCount==0,"invalid plan neither charges nor recruits");
        Prop(game,"Sites",new FortBaseSite[0]);
        Check(game.CreateBase(new Vector3(500,0,0),0,0,false,house:true,workshop:false)==null && game.BuilderCount==0 && inventory.Wood==20,"invalid placement neither charges nor recruits");
        Check(site.SetPlan(0,0,false,house:true) && inventory.Wood==0,"house-only plan pays once");
        Check(near.Role==HelperRole.Builder && near.RequestedRole==HelperRole.Builder && near.Site==site && near.Tree==null && site.CrewCount==1,"nearest eligible helper recruited and harvest released");
        Check(far.Role==HelperRole.WoodGatherer && closestBlocked.Role==HelperRole.PixieDustCollector,"other helpers retain their roles");
        Check(site.SetPlan(0,0,false,house:true) && inventory.Wood==0 && site.CrewCount==1,"repeated confirmation neither charges nor recruits twice");
        Tick(site,.1f);
        Check(site.IglooCount==0 && site.PlannedIgloos==0 && site.PlannedCannons==0 && site.JobName.Contains("Gingerbread House"),"house starts without a prerequisite igloo");
        Tick(site,3); Check(site.Progress==0 && !site.HasHouse,"travel time earns no construction progress");
        var destination = (Vector3)typeof(ElfBuilder).GetField("destination",Flags).GetValue(near);
        bool arrived = false;
        for(int i=0;i<250&&!arrived;i++) { Physics.SyncTransforms(); arrived=(bool)Call(near,"Travel",destination,.1f); }
        Check(arrived && (near.transform.position-new Vector3(8,0,0)).magnitude>2,"recruited helper travels using the navigator and CharacterController");
        Set(near,"hasDestination",false); Prop(near,"OnSite",true);
        Tick(site,4); Check(site.Progress>.49f && !site.HasHouse && near.Working,"arrival starts paid house construction");
        Tick(site,4.1f);
        Check(site.HasHouse && !site.HasWorkshop && !site.HasWalls && site.IglooCount==0 && site.CannonCount==0 && site.Progress==1,"house-only plan completes without extra buildings");
        near.SetRole(HelperRole.WoodGatherer);
        Check(site.SetPlan(0,0,false,house:true) && game.BuilderCount==0,"completed plan does not recruit a helper");

        // Extensions also start when every former builder is gathering again.
        Check(site.SetPlan(0,0,false,house:true,workshop:true) && game.BuilderCount==1 && near.Site==site,"extension recruits nearest helper after all builders changed roles");
        Tick(site,.1f); Check(site.JobName.Contains("Workshop") && site.IglooCount==0,"workshop extension keeps zero igloos");
        ResetHelpers();
        var existing = Helper(20,HelperRole.Builder); var gatherer = Helper(2,HelperRole.WoodGatherer);
        var another = Site(new Vector3(0,0,30)); Check(another.SetPlan(1,0,false) && gatherer.Role==HelperRole.WoodGatherer,"existing builder prevents extra recruitment");
        Prop(game,"Sites",new[]{another}); Call(game,"DispatchBuilders");
        Check(existing.Site==another && another.CrewCount==1,"existing builder still dispatched normally");
        ResetHelpers();
        var busy = Helper(1,HelperRole.Gatherer); var occupied = Site(new Vector3(0,0,50)); Prop(busy,"Site",occupied);
        var available = Helper(10,HelperRole.PixieDustCollector); var walls = Site(new Vector3(0,0,60));
        Check(walls.SetPlan(0,0,true) && available.Site==walls && busy.Site==occupied,"assigned helper not stolen; zero-igloo wall plan recruits available helper");
        Tick(walls,.1f); Check(walls.JobName.Contains("walls") && walls.IglooCount==0,"walls can start with zero igloos");
        ResetHelpers();
        var none = Site(new Vector3(0,0,80)); Check(none.SetPlan(0,0,false,workshop:true) && none.NeedsBuilders && none.CrewCount==0,"no helpers leaves plan waiting without spawning one");
        Object.DestroyImmediate(inactive); Object.DestroyImmediate(ground); Object.DestroyImmediate(kit);
        Debug.Log("HOUSE_PLAN_ALL_OK");
    }
}
#endif
