#if DTNP_MIRROR_CHECKS
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

// Scratch runtime only. Two real processes and transport; no window/input automation.
[DefaultExecutionOrder(31000)]
public sealed class MirrorChecks : MonoBehaviour, INorthPoleLocalUI
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    string folder,mode;int phase,checks;float began,since;Vector3 initial,otherInitial;int otherWood;
    bool baseScene,loading,visual,captured;float healthBefore;
    bool host=>mode=="host";
    NorthPoleTeam Local=>NorthPoleTeam.Local;
    NorthPoleTeam Other=>NorthPoleTeam.Remote;
    NorthPoleTeam Client=>NorthPoleTeam.Players[1];
    NorthPoleNetwork Network=>Object.FindAnyObjectByType<NorthPoleNetwork>();
    string FileName(string name)=>Path.Combine(folder,name);
    bool Has(string name)=>File.Exists(FileName(name));
    void Signal(string name,string text="OK")=>File.WriteAllText(FileName(name),text);
    void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;Debug.Log("MIRROR_OK "+text);}
    static void Set(object o,string p,object v)=>o.GetType().GetProperty(p,F).SetValue(o,v);
    void Next(int value){phase=value;since=Time.unscaledTime;}
    bool After(float seconds)=>Time.unscaledTime-since>seconds;
    static void Place(Transform actor,Vector3 point){var cc=actor.GetComponent<CharacterController>();cc.enabled=false;actor.position=SnowmanEnemyGame.Ground(point)+Vector3.up*.1f;cc.enabled=true;Physics.SyncTransforms();}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Object.FindAnyObjectByType<MirrorChecks>()!=null)return;
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-mirror-check");if(i<0)return;
        var c=new GameObject("Mirror verification").AddComponent<MirrorChecks>();Object.DontDestroyOnLoad(c);
        c.mode=args[i+1];c.folder=args[i+2];Directory.CreateDirectory(c.folder);c.began=c.since=Time.unscaledTime;
        c.baseScene=Array.IndexOf(args,"-mirror-base")>=0;
        c.visual=Array.IndexOf(args,"-mirror-visual")>=0;
        if(c.baseScene && c.host)typeof(NorthPoleNetwork).GetField("commandLineChecked",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
    }
    void Done(){Signal(mode+".done",checks.ToString());Debug.Log("MIRROR_ALL_OK "+mode+" assertions="+checks);Application.Quit(0);enabled=false;}
    void Common()
    {
        Check(Local!=Other && Local.Slot==(host?0:1),"independent player slots");
        Check(Local.Commander!=Other.Commander && Local.Faction==NorthPoleNetwork.LocalFaction,"commander matches chosen faction");
        Check(NorthPoleHome.PlayingEvilDwarf==(Local.Dwarf!=null),"local HUD faction");
        Check(Camera.main.GetComponent<NorthPoleRtsCamera>().Target==Local.Commander,"local camera follows owner");
        var health=(MonoBehaviour)(Other.Santa!=null?(INorthPoleDamageable)Other.Santa.GetComponent<SantaHealth>():Other.Dwarf.GetComponent<DwarfHealth>());
        Check(NorthPoleDamage.Hostile(health,Local.Faction,Local.Commander),"opposing commander hostile even in mirrors");
        var friendly=(MonoBehaviour)(Local.Santa!=null?(INorthPoleDamageable)Local.Santa.GetComponent<SantaHealth>():Local.Dwarf.GetComponent<DwarfHealth>());
        Check(!NorthPoleDamage.Hostile(friendly,Local.Faction,Local.Commander),"own commander friendly");
        if(Local.Dwarf!=null)Check(Local.Portals.Points.Count==0,"no free local portals");
        if(!host && Local.Dwarf!=null)Check(Local.Dwarf.GetComponent<EvilDwarfBuilding>().enabled,"local dwarf retains construction input");
        if(!host && Other.Dwarf!=null)Check(!Other.Dwarf.GetComponent<EvilDwarfBuilding>().enabled,"opposing dwarf cannot consume local pointer input");
        if(Local.Santa!=null && Other.Santa!=null)Check(Local.Bases!=Other.Bases && Local.Bases.Inventory!=Other.Bases.Inventory,"separate Santa workforce and wallets");
        if(Local.Dwarf!=null && Other.Dwarf!=null)Check(Local.Press!=Other.Press && Local.Portals!=Other.Portals,"separate dwarf production");
        var materials=Other.Commander.GetComponentsInChildren<Renderer>();bool enemyPalette=false;
        foreach(var renderer in materials)foreach(var material in renderer.sharedMaterials)
        {
            int palette=NorthPoleOpponentColours.Palette(Other,renderer,material);enemyPalette|=palette>0;
            Check(NorthPoleOpponentColours.Palette(Local,Local.Commander,material)==0,"local commander keeps original palette");
        }
        if(NorthPoleOpponentColours.Mirror)
        {
            var block=new MaterialPropertyBlock();
            foreach(var team in NorthPoleTeam.Players)
                foreach(var renderer in team.Commander.GetComponentsInChildren<Renderer>())
                    for(int i=0;i<renderer.sharedMaterials.Length;i++)
                    {
                        if(!renderer.sharedMaterials[i].HasProperty("_BaseColor"))continue; // Null graphics/unlit materials expose no Lit colour properties.
                        renderer.GetPropertyBlock(block,i);
                        Check(block.GetFloat("_TeamMode")==NorthPoleOpponentColours.Palette(team,renderer,renderer.sharedMaterials[i]),"applied per-screen material property matches owner");
                        if(team.IsLocal && renderer.sharedMaterials[i].HasProperty("_BaseColor"))
                        {
                            var original=renderer.sharedMaterials[i];
                            Check(block.GetColor("_BaseColor")==original.GetColor("_BaseColor") && (!original.HasProperty("_BaseMap") || block.GetTexture("_BaseMap")==original.GetTexture("_BaseMap")),"own commander retains original texture and colour: "+renderer.name+" / "+original.name+" colour="+block.GetColor("_BaseColor")+" expected="+original.GetColor("_BaseColor")+" texture="+block.GetTexture("_BaseMap")+" expected="+original.GetTexture("_BaseMap"));
                        }
                    }
        }
        Check(enemyPalette==NorthPoleOpponentColours.Mirror,"only mirror opponent uses alternate palette");
        Check(Resources.Load<Texture2D>("NorthPoleSantaOpponent")!=null && Resources.Load<Texture2D>("NorthPoleDwarfOpponent")!=null && Resources.Load<Texture2D>("NorthPoleTopHatOpponent")!=null && Resources.Load<Texture2D>("NorthPoleSnowmanOpponent")!=null,"opponent textures packaged");
        if(NorthPoleOpponentColours.Mirror && Local.Dwarf!=null)
        {
            var fixture=new GameObject("render-only tint fixture");fixture.transform.SetParent(Other.transform);
            var renderer=fixture.AddComponent<MeshRenderer>();renderer.sharedMaterial=Resources.Load<GameObject>("Enemies/TopHatSnowman").GetComponentInChildren<Renderer>().sharedMaterial;
            Check(NorthPoleOpponentColours.Palette(Other,renderer,renderer.sharedMaterial)==4,"replicated snowman appearance works without host health component");
            Object.Destroy(fixture);
        }
        Check(RenderSettings.ambientSkyColor.r>=.6f,"brighter ambient illumination applied");
    }
    Vector3 FindPoint()
    {
        foreach(var point in NorthPoleLandscape.FortClearings)
        {
            var p=new Vector3(point.x,0,point.y);
            if(Client.Santa!=null ? Client.Bases.CanPlaceBase(p,out _,out _) : Client.Dwarf.GetComponent<EvilDwarfBuilding>().CanPlace(EvilDwarfBuilding.Choice.StoneMine,p,out _))return p;
        }
        for(float x=-170;x<=170;x+=10)for(float z=-170;z<=170;z+=10)
        {
            var p=new Vector3(x,0,z);
            if(Client.Santa!=null ? Client.Bases.CanPlaceBase(p,out _,out _) : Client.Dwarf.GetComponent<EvilDwarfBuilding>().CanPlace(EvilDwarfBuilding.Choice.StoneMine,p,out _))return p;
        }
        throw new Exception("No placement test point");
    }
    int Wood(NorthPoleTeam team)=>team.Santa!=null?team.Bases.Inventory.Wood:team.Dwarf.Wood;
    void Update()
    {
        try
        {
            if(Time.unscaledTime-began>145)throw new Exception("Timeout phase "+phase+" active="+NorthPoleNetwork.Active+" "+NorthPoleNetwork.LastMessage);
            if(phase==0)
            {
                if(baseScene && host && !loading){loading=true;UnityEngine.SceneManagement.SceneManager.LoadScene("NorthPoleBaseBuilding");return;}
                if(baseScene && host && !NorthPoleNetwork.Active)
                {
                    var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-dtnp-faction");NorthPoleNetwork.SelectedFaction=args[i+1]=="dwarf"?NorthPoleSide.Dwarf:NorthPoleSide.Santa;
                    int port=int.Parse(args[Array.IndexOf(args,"-dtnp-port")+1]);NorthPoleNetwork.Host(port);return;
                }
                if(!NorthPoleNetwork.InMatch)return;
                if(!After(2))return;
                if(visual){PrepareVisual();Next(100);return;}
                Common();
                if(!host) typeof(NorthPoleNetwork).GetField("nextInput",F).SetValue(Network,float.PositiveInfinity);
                if(host)
                {
                    foreach(var team in NorthPoleTeam.Players)
                    {
                        if(team.Bases!=null){foreach(var helper in team.Bases.GetComponentsInChildren<ElfBuilder>())helper.enabled=false;team.Bases.Inventory.AddWood(300);team.Bases.Inventory.AddPixieDust(100);}
                        else {Set(team.Dwarf,"Wood",300);Set(team.Dwarf,"Stone",100);Set(team.Dwarf,"Coal",100);}
                    }
                    Place(Local.Commander,new Vector3(-150,0,-150));Place(Client.Commander,new Vector3(-150,0,-130));
                    initial=Client.Commander.position;otherInitial=Local.Commander.position;otherWood=Wood(Local);
                    Signal("move");
                }
                Next(1);return;
            }
            if(phase==100)
            {
                Debug.developerConsoleVisible=false;
                if(!captured && After(5) && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                {captured=true;StartCoroutine(CaptureVisual());}
                return;
            }
            if(host)Host();else Joiner();
        }
        catch(Exception e){Debug.LogException(e);Signal(mode+".failed",e.ToString());Application.Quit(1);enabled=false;}
    }
    System.Collections.IEnumerator CaptureVisual()
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(FileName(mode+".png"));
        Debug.Log("VISUAL_SCREENSHOT_SAVED "+FileName(mode+".png"));
    }
    void PrepareVisual()
    {
        if(host)
        {
            foreach(var team in NorthPoleTeam.Players)
            {
                Place(team.Commander,new Vector3(-153+team.Slot*7,0,-150));team.Commander.rotation=Quaternion.Euler(0,225,0);
                if(team.Bases!=null)
                {
                    foreach(var helper in team.Bases.GetComponentsInChildren<ElfBuilder>())
                    {helper.enabled=false;Place(helper.transform,team.Commander.position+Vector3.forward*3);}
                }
                else
                {
                    for(int i=0;i<2;i++)
                    {
                        var actor=Object.Instantiate(Resources.Load<GameObject>(i==0?"Enemies/TopHatSnowman":"Enemies/TexturedSnowman"),team.Press.transform);
                        actor.AddComponent<SnowmanTarget>();
                        foreach(var behaviour in actor.GetComponentsInChildren<MonoBehaviour>())if(!(behaviour is SnowmanTarget))behaviour.enabled=false;
                        actor.transform.position=SnowmanEnemyGame.Ground(team.Commander.position+Vector3.forward*(3+i*3));actor.transform.rotation=Quaternion.Euler(0,225,0);
                    }
                }
            }
            Signal("visual-ready");
        }
        var camera=Camera.main.GetComponent<NorthPoleRtsCamera>();camera.SetZoom(7);camera.LookAtWorld(new Vector3(-149.5f,0,-148));
    }
    void Host()
    {
        if(phase==1 && Has("moved") && After(2))
        {
            Check(Vector3.Distance(initial,Client.Commander.position)>3,"remote owner movement applied by host");
            Check(Vector3.Distance(otherInitial,Local.Commander.position)<.5f,"remote input leaves host commander still");
            var point=FindPoint();Signal("build",JsonUtility.ToJson(new Point{position=point}));Next(2);
        }
        else if(phase==2 && After(2) && (Client.Bases!=null?Client.Bases.Sites.Length>0:Client.Dwarf.StoneMine!=null))
        {
            Check(Wood(Client)==300-(Client.Bases!=null?20:30),"remote construction charges its owner exactly once");
            Check(Wood(Local)==otherWood,"other owner's wallet unchanged");
            if(Client.Bases!=null){Set(Client.Bases.Sites[0],"HasHouse",true);Signal("upgrade");Next(3);}
            else {Signal("build-confirmed");Next(4);}
        }
        else if(phase==3 && Client.Bases.Sites[0].FactoryLevel==2)
        {
            Check(Client.Bases.Inventory.Wood==240 && Client.Bases.Inventory.PixieDust==90,"remote factory upgrade exact separate cost");
            Check(Client.Bases.Sites[0].OutputRole==HelperRole.WoodGatherer,"initial house role retained");Signal("build-confirmed");Next(4);
        }
        else if(phase==4 && Has("client-verified"))
        {
            // Same-type damage uses the actual combat delivery path, not faction inequality.
            Place(Client.Commander,new Vector3(-150,0,-145));
            var enemy=(INorthPoleDamageable)(Client.Santa!=null?(MonoBehaviour)Client.Santa.GetComponent<SantaHealth>():Client.Dwarf.GetComponent<DwarfHealth>());
            float before=Client.Santa!=null?Client.Santa.GetComponent<SantaHealth>().Health:Client.Dwarf.GetComponent<DwarfHealth>().Health;
            NorthPoleDamage.Splash(Client.Commander.position+Vector3.up,2,8,Local.Faction,Local.Commander);
            float after=Client.Santa!=null?Client.Santa.GetComponent<SantaHealth>().Health:Client.Dwarf.GetComponent<DwarfHealth>().Health;
            Check(after==before-8,"owner-aware splash damages opposing commander");
            Place(Client.Commander,new Vector3(-150,0,Client.Santa!=null?-145:-147.5f));
            healthBefore=Local.Santa!=null?Local.Santa.GetComponent<SantaHealth>().Health:Local.Dwarf.GetComponent<DwarfHealth>().Health;
            Signal("attack",JsonUtility.ToJson(new Point{position=Local.Commander.position+Vector3.up*1.2f}));Next(40);
        }
        else if(phase==40 && After(2))
        {
            float health=Local.Santa!=null?Local.Santa.GetComponent<SantaHealth>().Health:Local.Dwarf.GetComponent<DwarfHealth>().Health;
            Check(health==healthBefore-(Client.Santa!=null?40:18),"actual remote bazooka/axe damages opposing owner");
            Signal("surrender");Next(5);
        }
        else if(phase==5 && NorthPoleMatch.Finished)
        {
            Check(NorthPoleMatch.Instance.Result==NorthPoleMatch.Outcome.Host && NorthPoleMatch.Instance.Title=="Victory","host victory resolves by player identity");
            Check(!Local.Dwarf?.Spend(0,0,0)??true,"result blocks dwarf spending");
            Signal("host-result");Next(6);
        }
        else if(phase==6 && Has("client-result")){NorthPoleNetwork.VoteRematch();Next(7);}
        else if(phase==7 && NorthPoleNetwork.InMatch && !NorthPoleMatch.Finished && After(2))
        {
            Check(NorthPoleTeam.Players[0].Faction==NorthPoleNetwork.HostFaction && NorthPoleTeam.Players[1].Faction==NorthPoleNetwork.ClientFaction,"rematch retains factions and rebuilds owners");Signal("rematched");Next(8);
        }
        else if(phase==8 && Has("client-rematched"))Done();
    }
    void Joiner()
    {
        if(phase==1 && Has("move"))
        {
            Network.SendInput(Vector3.right,true,false);
            if(After(1.5f)){Network.SendInput(Vector3.zero,false,false);Signal("moved");Next(2);}
        }
        else if(phase==2 && Has("build") && Wood(Local)>=300)
        {
            var point=JsonUtility.FromJson<Point>(File.ReadAllText(FileName("build"))).position;
            if(Local.Bases!=null)Local.Bases.CreateBase(point,0,0,false,null,true,false);
            else Local.Dwarf.GetComponent<EvilDwarfBuilding>().TryBuild(EvilDwarfBuilding.Choice.StoneMine,point,out _);
            Next(3);
        }
        else if(phase==3 && Local.Bases!=null && Has("upgrade") && Local.Bases.Sites.Length>0 && Local.Bases.Sites[0].HasHouse)
        {Local.Bases.Sites[0].UpgradeFactory();Next(4);}
        else if((phase==3||phase==4) && Has("build-confirmed") && After(1))
        {
            if(Local.Bases!=null)Check(Local.Bases.Sites.Length==1 && Local.Bases.Sites[0].FactoryLevel==2 && Local.Bases.Inventory.Wood==240,"remote Santa receives house, upgrade and wallet replicas");
            else Check(Local.Dwarf.Wood==270,"remote dwarf receives own wallet");
            Signal("client-verified");Next(5);
        }
        else if(phase==5 && Has("attack"))
        {
            if(Local.Santa!=null)
            {
                var aim=JsonUtility.FromJson<Point>(File.ReadAllText(FileName("attack"))).position;
                var bazooka=Local.Santa.GetComponent<SantaBazooka>();
                var args=new object[]{(Vector2)Camera.main.WorldToScreenPoint(aim),null};
                typeof(SantaBazooka).GetMethod("AimFromScreen",F).Invoke(bazooka,args);
                Check(args[1] is INorthPoleDamageable,"remote finger aim ray resolves opposing commander");
                bazooka.RequestShot(aim);
            }
            else NorthPoleNetwork.RequestAxe();
            Next(50);
        }
        else if(phase==50 && Has("surrender")){NorthPoleNetwork.Surrender();Next(6);}
        else if(phase==6 && NorthPoleMatch.Finished)
        {
            Check(NorthPoleMatch.Instance.Title=="Defeat" && NorthPoleMatch.Instance.Result==NorthPoleMatch.Outcome.Host,"client defeat agrees by player identity");Signal("client-result");NorthPoleNetwork.VoteRematch();Next(7);
        }
        else if(phase==7 && Has("rematched") && NorthPoleNetwork.InMatch && !NorthPoleMatch.Finished)
        {
            Check(Local.Faction==NorthPoleNetwork.ClientFaction && Wood(Local)==0,"rematch clears owner wallet");Signal("client-rematched");Next(8);
        }
        else if(phase==8 && Has("host.done"))Done();
    }
    [Serializable]public class Point{public Vector3 position;}
}
#endif
