#if DTNP_DUEL_CHECKS
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Scratch runtime only. Real scenes/physics, real ordered transport, no desktop input.
[DefaultExecutionOrder(20000)]
public sealed class DuelChecks : MonoBehaviour, INorthPoleLocalUI
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    string mode,folder;
    int phase,round,checks;
    float since,began;
    bool baseScene,loading;
    float healthBefore;
    int woodBefore,coalBefore,buttons;
    ElfBuilder soldier;
    GameObject cover;
    static object Call(object o,string m,params object[] a)=>o.GetType().GetMethod(m,Flags).Invoke(o,a);
    static void Set(object o,string f,object v)=>o.GetType().GetField(f,Flags).SetValue(o,v);
    static void Prop(object o,string p,object v)=>o.GetType().GetProperty(p,Flags).SetValue(o,v);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(FindAnyObjectByType<DuelChecks>()!=null)return;
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-duel-check");
        if(i<0)return;
        var c=new GameObject("Duel checks").AddComponent<DuelChecks>();DontDestroyOnLoad(c);
        c.mode=args[i+1];c.folder=args[i+2];Directory.CreateDirectory(c.folder);
        c.baseScene=Array.IndexOf(args,"-duel-base")>=0;c.began=c.since=Time.unscaledTime;
        if(c.baseScene&&c.mode=="host")typeof(NorthPoleNetwork).GetField("commandLineChecked",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
    }
    void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;Debug.Log("DUEL_OK "+text);}
    void Next(int p){phase=p;since=Time.unscaledTime;}
    bool After(float seconds)=>Time.unscaledTime-since>seconds;
    void Done(){Debug.Log("DUEL_ALL_OK "+mode+" checks="+checks);File.WriteAllText(Path.Combine(folder,mode+".done"),checks.ToString());Application.Quit(0);enabled=false;}
    void Update()
    {
        try
        {
            if(Time.unscaledTime-began>160)throw new Exception("Timeout phase="+phase+" round="+round);
            if(mode=="solo")Solo();else Network();
        }
        catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(folder,mode+".failed"),e.ToString());Application.Quit(1);enabled=false;}
    }
    NorthPoleHome Home=>FindAnyObjectByType<NorthPoleHome>();
    SantaHealth Santa=>BaseBuildingGame.Instance.Player.GetComponent<SantaHealth>();
    DwarfHealth Dwarf=>DarkElfIndustry.Instance.GetComponent<DwarfHealth>();
    void PositionActors(float distance=7)
    {
        // Use a remote, clear part of the actual landscape, retaining real controllers.
        var santa=BaseBuildingGame.Instance.Player;
        santa.Teleport(SnowmanEnemyGame.Ground(new Vector3(-150,0,-150))+Vector3.up*.1f);
        var body=DarkElfIndustry.Instance.GetComponent<CharacterController>();body.enabled=false;
        Dwarf.transform.position=santa.transform.position+Vector3.forward*distance;body.enabled=true;
        DarkElfIndustry.Instance.enabled=false;
        Camera.main.GetComponent<NorthPoleRtsCamera>().FollowSanta();
        Camera.main.GetComponent<NorthPoleRtsCamera>().Recenter();
        Physics.SyncTransforms();
    }
    void FireRocket()
    {
        var origin=Santa.transform.position+Vector3.up*1.2f;
        var shot=GameObject.CreatePrimitive(PrimitiveType.Sphere);shot.transform.position=origin;
        shot.transform.localScale=Vector3.one*.18f;var collider=shot.GetComponent<Collider>();collider.enabled=false;Object.Destroy(collider);
        shot.AddComponent<SnowRocket>().Launch(Dwarf.transform.position+Vector3.up*1.2f-origin,Santa.transform);
    }
    void FactoryChecks()
    {
        var game=BaseBuildingGame.Instance;var inventory=game.Inventory;
        inventory.AddWood(20);
        FortBaseSite site=null;
        foreach(var clearing in NorthPoleLandscape.FortClearings)
            if(game.CanPlaceBase(clearing,out _,out _)){site=game.CreateBase(clearing,0,0,false,null,true,false);break;}
        Check(site!=null,"paid house-only site accepted");Prop(site,"HasHouse",true);
        Check(!site.UpgradeFactory()&&site.FactoryLevel==1&&inventory.Wood==0,"unaffordable factory upgrade has no charge or level change");
        inventory.AddWood(180);inventory.AddPixieDust(100);
        Check(game.SpawnHelper(Santa.transform.position+Vector3.right*5,HelperRole.Army,site),"L1 factory produces Army helper");
        var crew=(System.Collections.Generic.List<ElfBuilder>)typeof(BaseBuildingGame).GetField("helpers",Flags).GetValue(game);
        var first=crew[crew.Count-1];first.enabled=false;Check(first.Level==1,"initial helper level one");
        int w=inventory.Wood,d=inventory.PixieDust;
        Check(site.UpgradeFactory()&&site.FactoryLevel==2&&inventory.Wood==w-40&&inventory.PixieDust==d-10,"L2 factory atomic cost 40 wood / 10 dust");
        Check(first.Level==1,"existing helper retains level after upgrade");
        Check(game.SpawnHelper(Santa.transform.position+Vector3.right*9,HelperRole.WoodGatherer,site),"L2 production");
        var second=crew[crew.Count-1];second.enabled=false;Check(second.Level==2&&second.GatheringEfficiency==1.5f,"new L2 wood helper work rate");
        w=inventory.Wood;d=inventory.PixieDust;
        Check(site.UpgradeFactory()&&site.FactoryLevel==3&&inventory.Wood==w-80&&inventory.PixieDust==d-25&&!site.UpgradeFactory(),"L3 exact cost 80 wood / 25 dust; repeated upgrade refused");
        Check(game.SpawnHelper(Santa.transform.position+Vector3.right*13,HelperRole.PixieDustCollector,site),"L3 production");
        soldier=crew[crew.Count-1];soldier.enabled=false;
        Check(soldier.Level==3&&soldier.GatheringEfficiency==2,"L3 dust collection rate");
        soldier.SetRole(HelperRole.Army);Check(soldier.Level==3&&soldier.RequestedRole==HelperRole.Army,"role changes retain factory level");
        soldier.transform.position=Santa.transform.position+Vector3.right*2;Physics.SyncTransforms();
        buttons=soldier.ButtonsFired;Call(soldier,"TickArmy",.1f);
        Check(soldier.ButtonsFired==buttons+3,"L3 Army emits three gumdrop buttons");
        first.transform.position=Santa.transform.position+Vector3.left*2;Physics.SyncTransforms();Call(first,"TickArmy",.1f);
        Check(first.ButtonsFired==1,"L1 Army emits one gumdrop button");
        second.SetRole(HelperRole.Army);second.transform.position=Santa.transform.position+Vector3.right*4;
        second.transform.rotation=Quaternion.LookRotation(Dwarf.transform.position-second.transform.position);Physics.SyncTransforms();Call(second,"TickArmy",.1f);
        Check(second.ButtonsFired==2,"L2 Army emits two gumdrop buttons");
    }
    void FreezeChecks()
    {
        Check(NorthPoleHome.IsPaused&&NorthPoleHome.LocalInputBlocked&&Time.timeScale==0,"result stops shared simulation and local input");
        float h=Dwarf.Health;int wood=BaseBuildingGame.Instance.Inventory.Wood;
        Dwarf.Damage(8);BaseBuildingGame.Instance.Inventory.AddWood(10);
        Check(Dwarf.Health==h&&BaseBuildingGame.Instance.Inventory.Wood==wood,"finished match rejects damage and income");
        Check(!DarkElfIndustry.Instance.Spend(0,0,0)&&!BaseBuildingGame.Instance.Inventory.TrySpend(NorthPoleCurrency.Wood,0),"finished match rejects spending");
        Check(!DarkElfIndustry.Instance.GetComponent<DwarfAxe>().TryAttack(),"finished match refuses axe attack");
        Check(Santa!=null&&Dwarf!=null,"both commander objects survive result");
    }
    void Solo()
    {
        if(Home==null||DarkElfIndustry.Instance==null)return;
        if(phase==0)
        {
            if(baseScene&&!loading){loading=true;SceneManager.LoadScene("NorthPoleBaseBuilding");return;}
            if(baseScene&&SceneManager.GetActiveScene().name!="NorthPoleBaseBuilding")return;
            Home.StartSelectedLevel();PositionActors();FactoryChecks();healthBefore=Dwarf.Health;Next(1);
        }
        else if(phase==1&&After(.6f))
        {Check(Dwarf.Health<healthBefore,"actual gumdrop flight damages dwarf");FireRocket();healthBefore=Dwarf.Health;Next(2);}
        else if(phase==2&&After(.6f))
        {
            Check(Dwarf.Health<healthBefore,"actual rocket flight/splash damages dwarf");
            // The same screen-ray resolver serves mouse and touch targeting.
            var bazooka=Santa.GetComponent<SantaBazooka>();var args=new object[]{(Vector2)Camera.main.WorldToScreenPoint(Dwarf.transform.position+Vector3.up*1.2f),null};
            Call(bazooka,"AimFromScreen",args);Check(args[1] is DwarfHealth,"finger aim ray recognises dwarf damage target");
            Dwarf.Damage(1000);Next(3);
        }
        else if(phase==3&&NorthPoleMatch.Finished)
        {
            Check(NorthPoleMatch.Instance.Result==NorthPoleMatch.Outcome.Santa,"solo victory resolves once");FreezeChecks();
            Home.Restart();Next(4);
        }
        else if(phase==4&&NorthPoleMatch.Instance.State==NorthPoleMatch.Phase.Playing)
        {
            Check(Santa.Health==100&&Dwarf.Health==100&&Time.timeScale==1,"solo replay clears result/health/freeze");
            PositionActors(2.4f);Set(Santa,"protectedUntil",0f);healthBefore=Santa.Health;
            Check(DarkElfIndustry.Instance.GetComponent<DwarfAxe>().TryAttack(),"axe begins independent telegraph");
            Check(!DarkElfIndustry.Instance.GetComponent<DwarfAxe>().TryAttack(),"axe rejects repeated commands during windup/cooldown");
            Check(Santa.Health==healthBefore,"no damage before axe windup");Next(5);
        }
        else if(phase==5&&After(.7f))
        {
            Check(Santa.Health==healthBefore-18,"axe hits within range after telegraph");
            healthBefore=Santa.Health;Next(50);
        }
        else if(phase==50&&After(1))
        {
            cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.transform.position=(Santa.transform.position+Dwarf.transform.position)/2+Vector3.up*1.5f;
            cover.transform.localScale=new Vector3(2,3,.3f);Physics.SyncTransforms();
            Check(DarkElfIndustry.Instance.GetComponent<DwarfAxe>().TryAttack(),"second axe starts after cooldown");Next(51);
        }
        else if(phase==51&&After(.7f))
        {
            Check(Santa.Health==healthBefore,"solid cover blocks axe impact");Object.Destroy(cover);Next(52);
        }
        else if(phase==52&&After(1))
        {
            Check(DarkElfIndustry.Instance.GetComponent<DwarfAxe>().TryAttack(),"axe begins dodge check");
            Santa.GetComponent<SantaPlayer>().Teleport(Santa.transform.position+Vector3.left*6);Next(53);
        }
        else if(phase==53&&After(.7f))
        {
            Check(Santa.Health==healthBefore,"leaving axe range during windup avoids damage");
            NorthPoleMatch.Sandbox=true;Set(Santa,"protectedUntil",0f);Santa.Damage(1000);
            Check(Santa.Health==100&&!NorthPoleMatch.Finished,"explicit Sandbox preserves Santa recovery");
            NorthPoleMatch.Sandbox=false;Set(Santa,"protectedUntil",0f);Santa.Damage(1000);Next(6);
        }
        else if(phase==6&&NorthPoleMatch.Finished)
        {Check(NorthPoleMatch.Instance.Result==NorthPoleMatch.Outcome.Dwarf,"solo defeat");Home.Restart();Next(7);}
        else if(phase==7&&NorthPoleMatch.Instance.State==NorthPoleMatch.Phase.Playing)
        {Santa.Damage(1000);Dwarf.Damage(1000);Next(8);}
        else if(phase==8&&NorthPoleMatch.Finished)
        {Check(NorthPoleMatch.Instance.Result==NorthPoleMatch.Outcome.Draw,"same-frame commander deaths draw");Done();}
    }
    string ResultFile=>Path.Combine(folder,"round-"+round+"-"+mode);
    void Network()
    {
        if(baseScene&&mode=="host"&&!NorthPoleNetwork.Active)
        {
            if(!loading){loading=true;SceneManager.LoadScene("NorthPoleBaseBuilding");return;}
            if(SceneManager.GetActiveScene().name=="NorthPoleBaseBuilding"&&Home!=null)NorthPoleNetwork.Host(7792);
            return;
        }
        if(Home==null||DarkElfIndustry.Instance==null)return;
        if(!NorthPoleNetwork.InMatch && !(NorthPoleMatch.Finished && round==4))return;
        if(phase==0)
        {
            Check(NorthPoleMatch.Instance.State==NorthPoleMatch.Phase.Playing,"network starts playing");
            Check(Santa.Health==100&&Dwarf.Health==100&&Time.timeScale==1,"fresh network round health/time");Next(1);
        }
        else if(phase==1&&After(1))
        {
            if(mode=="host")
            {
                if(round==0){PositionActors();FireRocket();Next(2);return;}
                if(round==1){PositionActors(2.4f);Prop(Santa,"Health",18f);Set(Santa,"protectedUntil",0f);File.WriteAllText(Path.Combine(folder,"axe-ready"),"ready");}
                if(round==2){Santa.Damage(1000);Dwarf.Damage(1000);}
                if(round==3)NorthPoleNetwork.Surrender();
                if(round==4){NorthPoleNetwork.ReturnHome();Done();return;}
            }
            else if(round==1)
            {
                if(!File.Exists(Path.Combine(folder,"axe-ready")))return;
                NorthPoleNetwork.RequestAxe();
            }
            Next(3);
        }
        else if(phase==2&&After(.6f))
        {Check(Dwarf.Health==60,"network host actual rocket damages dwarf");Dwarf.Damage(1000);Next(3);}
        else if(phase==3&&NorthPoleMatch.Finished)
        {
            var expected=round==0?NorthPoleMatch.Outcome.Santa:round==1||round==3?NorthPoleMatch.Outcome.Dwarf:round==2?NorthPoleMatch.Outcome.Draw:NorthPoleMatch.Outcome.Interrupted;
            Check(NorthPoleMatch.Instance.Result==expected,"shared result round "+round+": "+expected);
            if(round==0&&mode=="client")Check(Dwarf.Health==0,"final commander health snapshot received");
            if(mode=="host")FreezeChecks();
            File.WriteAllText(ResultFile,expected.ToString());Next(4);
        }
        else if(phase==4&&After(.3f))
        {
            if(round==4){Check(NorthPoleMatch.Instance.Result==NorthPoleMatch.Outcome.Interrupted,"connection loss is interruption");Done();return;}
            if(!File.Exists(Path.Combine(folder,"round-"+round+"-"+(mode=="host"?"client":"host"))))return;
            NorthPoleNetwork.VoteRematch();Check(NorthPoleNetwork.RematchRequested||!NorthPoleNetwork.InMatch,"rematch vote sent");Next(5);
        }
        else if(phase==5&&NorthPoleNetwork.InMatch&&!NorthPoleMatch.Finished)
        {round++;Next(0);}
    }
}
#endif
