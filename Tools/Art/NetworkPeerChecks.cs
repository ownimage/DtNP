// Copy to isolated Assets/Scripts. The build helper enables this only in check players.
#if DTNP_NETWORK_CHECKS
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(20000)]
public sealed class NetworkPeerChecks : MonoBehaviour
{
    [Serializable] public sealed class Request { public int step, choice; public Vector3 point; public float yaw = 63; }
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    string folder;
    bool host, ui, matched, ending;
    bool baseCheck,baseLoading;
    int phase, lastRequest = -1;
    float since, began, lastWrite;
    Vector3 start, dwarfStart;
    int wood, stone, coal, enemies;
    DarkElfStructure mine, coalMine, press;
    HarvestableTree tree;
    Request request;
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Debug.Log("NETWORK_CHECK_OK " + message); }
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Flags).Invoke(target, args);
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Flags).SetValue(target, value);
    static void Balance(DarkElfIndustry dwarf, string currency, int value) => Set(dwarf, "<" + currency + ">k__BackingField", value);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (FindAnyObjectByType<NetworkPeerChecks>() != null) return;
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-dtnp-check-dir");
        if (index < 0 || index + 1 >= args.Length) return;
        var check = new GameObject("Network peer checks").AddComponent<NetworkPeerChecks>(); DontDestroyOnLoad(check.gameObject);
        check.folder = args[index + 1]; Directory.CreateDirectory(check.folder);
        check.host = Array.IndexOf(args, "-dtnp-host") >= 0;
        check.ui = Array.IndexOf(args, "-dtnp-ui-check") >= 0;
        check.baseCheck=check.host&&Array.IndexOf(args,"-dtnp-check-base")>=0;
        if(check.baseCheck)typeof(NorthPoleNetwork).GetField("commandLineChecked",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
        check.began = check.since = Time.unscaledTime;
        Application.runInBackground = true;
    }
    void Next(int next)
    {
        phase = next; since = Time.unscaledTime;
        request = new Request { step = next };
        Publish();
    }
    void Publish()
    {
        string path=Path.Combine(folder,"request.json"),temp=path+".tmp";
        File.WriteAllText(temp,JsonUtility.ToJson(request));
        for(int attempt=0;;attempt++)
        {
            try{if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);break;}
            catch(IOException){if(attempt>=20)throw;System.Threading.Thread.Sleep(2);}
        }
    }
    void RequestBuild(int step, EvilDwarfBuilding.Choice choice, Vector3 point)
    {
        phase=step;since=Time.unscaledTime;request=new Request{step=step,choice=(int)choice,point=point};Publish();
    }
    static Vector3 Site(EvilDwarfBuilding.Choice choice)
    {
        var rotation = Quaternion.Euler(0, 63, 0);
        Vector3 preferred=choice==EvilDwarfBuilding.Choice.StoneMine?DarkElfIndustry.StoneSite:choice==EvilDwarfBuilding.Choice.CoalMine?DarkElfIndustry.CoalSite:choice==EvilDwarfBuilding.Choice.SnowmanPress?DarkElfIndustry.PressSite:new Vector3(0,0,-20);
        if(EvilDwarfBuilding.Instance.CanPlace(choice,preferred,rotation,out _))return SnowmanEnemyGame.Ground(preferred);
        for (int z = -100; z <= 100; z += 8) for (int x = -100; x <= 100; x += 8)
        { var point = SnowmanEnemyGame.Ground(new Vector3(x, 0, z)); if (EvilDwarfBuilding.Instance.CanPlace(choice, point, rotation, out _)) return point; }
        throw new Exception("No valid test site for " + choice);
    }
    static void PlaceDwarf(Vector3 point)
    {
        var dwarf = DarkElfIndustry.Instance; var body = dwarf.GetComponent<CharacterController>(); body.enabled = false;
        dwarf.transform.position = SnowmanEnemyGame.Ground(point) + Vector3.up * .12f;
        Set(dwarf, "playerFallSpeed", 0f); body.enabled = true; body.Move(Vector3.down * .3f); Physics.SyncTransforms();
    }
    void TreeStance()
    {
        var dwarf = DarkElfIndustry.Instance; var body = dwarf.GetComponent<CharacterController>();
        float radius = body.radius * dwarf.transform.lossyScale.x;
        foreach (var candidate in HarvestableTree.Trees)
        {
            if (candidate == null || !candidate.CanHarvest) continue;
            for (float distance = 2; distance < 4.4f; distance += .3f) for (int i = 0; i < 16; i++)
            {
                var point = SnowmanEnemyGame.Ground(candidate.transform.position + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * distance);
                if (Physics.CheckCapsule(point + Vector3.up * (radius + .15f), point + Vector3.up * (2.3f - radius), radius, ~0, QueryTriggerInteraction.Ignore)) continue;
                var delta = candidate.transform.position - point;
                if (Physics.Raycast(point + Vector3.up, delta.normalized, out var hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(candidate.transform)) continue;
                tree = candidate; PlaceDwarf(point); return;
            }
        }
        throw new Exception("No harvest stance found");
    }
    void Update()
    {
        try
        {
            if (Time.unscaledTime - began > 240) throw new Exception("Two-process verification timed out at phase " + phase);
            if (ui) { Ui(); return; }
            if(baseCheck)
            {
                if(!baseLoading){baseLoading=true;SceneManager.LoadScene("Assets/Scenes/NorthPoleBaseBuilding.unity");return;}
                if(SceneManager.GetActiveScene().path!="Assets/Scenes/NorthPoleBaseBuilding.unity")return;
                typeof(NorthPoleNetwork).GetField("commandLineChecked",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,false);
                baseCheck=false;return;
            }
            if (!matched)
            {
                if (!NorthPoleNetwork.InMatch) return;
                matched = true; since = Time.unscaledTime;
                Check(NorthPoleHome.PlayingEvilDwarf == !host, "correct player role");
                Check(TopHatSnowmanSpawns.Instance.Points.Count == 0, "no free multiplayer spawn points");
                if (!host)
                {
                    Check(!BaseBuildingGame.Instance.enabled && !BaseBuildingGame.Instance.Player.enabled, "client does not run authoritative gameplay");
                    Check(NorthPoleNetwork.ReplicatedNodes > 1000, "real scene graph synchronised");
                    Camera.main.GetComponent<NorthPoleRtsCamera>().Rotate(90);
                    var network = FindAnyObjectByType<NorthPoleNetwork>(); Set(network, "nextInput", float.PositiveInfinity);
                    File.WriteAllText(Path.Combine(folder,"client-active.txt"),"OK");
                }
                else
                {
                    var game = SnowmanEnemyGame.Instance; game.MoveSpeed = 0; game.FireRange = 0;game.RespawnSeconds=60;
                    start = BaseBuildingGame.Instance.Player.transform.position;
                    Next(0);
                }
            }
            if (host) Host(); else Client();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            File.WriteAllText(Path.Combine(folder, host ? "host-failed.txt" : "client-failed.txt"), error.ToString());
            Application.Quit(1); enabled = false;
        }
    }
    float Elapsed => Time.unscaledTime - since;
    void Host()
    {
        var dwarf = DarkElfIndustry.Instance;
        if(phase==0&&File.Exists(Path.Combine(folder,"client-active.txt"))&&Elapsed>1)
        {
            PlaceDwarf(new Vector3(-78,0,0));dwarfStart=dwarf.transform.position;Next(1);
        }
        else if (phase == 1 && Elapsed > 3)
        {
            Check(dwarf.transform.position.x-dwarfStart.x > 8, "remote movement runs on host: "+dwarf.transform.position+" input="+NorthPoleNetwork.DwarfMovement+" dt="+Time.deltaTime);
            Check(Vector3.Distance(start, BaseBuildingGame.Instance.Player.transform.position) < .2f, "remote input does not move Santa");
            Check(Mathf.Abs(Mathf.DeltaAngle(Camera.main.GetComponent<NorthPoleRtsCamera>().Yaw,45))<.01f,"client camera rotation stays local");
            Next(2);
        }
        else if (phase == 2 && Elapsed > .4f) { TreeStance(); wood = dwarf.Wood; Next(3); }
        else if (phase == 3 && Elapsed > 3.3f)
        {
            Check(dwarf.Wood == wood + 10 && !tree.CanHarvest, "remote chopping yields exactly ten wood");
            Next(4);
        }
        else if (phase == 4 && Elapsed > .4f)
        { Balance(dwarf, "Wood", 0); RequestBuild(5, EvilDwarfBuilding.Choice.SpawnPoint, Site(EvilDwarfBuilding.Choice.SpawnPoint)); }
        else if (phase == 5 && Elapsed > 1)
        {
            Check(dwarf.Wood == 0 && TopHatSnowmanSpawns.Instance.Points.Count == 0, "host rejects unaffordable remote build without charge");
            Balance(dwarf, "Wood", 500); RequestBuild(6, EvilDwarfBuilding.Choice.SpawnPoint, new Vector3(219, 0, 219));
        }
        else if (phase == 6 && Elapsed > 1)
        {
            Check(dwarf.Wood == 500 && TopHatSnowmanSpawns.Instance.Points.Count == 0, "host rejects out-of-bounds remote build");
            RequestBuild(7, EvilDwarfBuilding.Choice.SpawnPoint, Site(EvilDwarfBuilding.Choice.SpawnPoint));
        }
        else if (phase == 7 && Elapsed > 1)
        {
            Check(dwarf.Wood == 480 && TopHatSnowmanSpawns.Instance.Points.Count == 1, "one remote spawn request has one exact payment");
            Check(Mathf.Abs(Mathf.DeltaAngle(63, TopHatSnowmanSpawns.Instance.Points[0].eulerAngles.y)) < .01f, "remote statue retains yaw");
            Balance(dwarf, "Stone", 100); Balance(dwarf, "Coal", 100);
            RequestBuild(8, EvilDwarfBuilding.Choice.StoneMine, Site(EvilDwarfBuilding.Choice.StoneMine));
        }
        else if (phase == 8 && Elapsed > 1)
        {
            mine = dwarf.StoneMine; Check(mine != null && dwarf.Wood == 450, "remote stone mine charged on host");
            RequestBuild(9, EvilDwarfBuilding.Choice.CoalMine, Site(EvilDwarfBuilding.Choice.CoalMine));
        }
        else if (phase == 9 && Elapsed > 1)
        {
            coalMine = dwarf.CoalMine; Check(coalMine != null && dwarf.Wood == 410, "remote coal mine charged on host");
            RequestBuild(10, EvilDwarfBuilding.Choice.SnowmanPress, Site(EvilDwarfBuilding.Choice.SnowmanPress));
        }
        else if (phase == 10 && Elapsed > 1)
        {
            press = dwarf.Press; Check(press != null && dwarf.Stone == 60 && dwarf.Coal == 80, "remote press charged on host");
            Next(11);
        }
        else if (phase == 11 && Elapsed > 13)
        {
            Check(mine.Complete && coalMine.Complete && press.Complete, "host constructs all remote buildings");
            Check(Mathf.Abs(Mathf.DeltaAngle(mine.transform.eulerAngles.y, 63)) < .01f, "remote mine yaw preserved");
            PlaceDwarf(mine.MiningPoint); stone = dwarf.Stone; Next(12);
        }
        else if (phase == 12 && Elapsed > 5.7f)
        {
            Check(dwarf.Stone == stone + 10, "remote hold R mines ten stone");
            Next(13);
        }
        else if (phase == 13 && Elapsed > .4f)
        {
            PlaceDwarf(coalMine.MiningPoint); coal = dwarf.Coal;
            Call(FindAnyObjectByType<NorthPoleHome>(), "OpenHome");
            Check(!NorthPoleHome.IsPaused && NorthPoleHome.LocalInputBlocked && Time.timeScale == 1, "host menu blocks local controls without pausing match");
            Next(14);
        }
        else if (phase == 14 && Elapsed > 5.7f)
        {
            Check(dwarf.Coal >= coal + 3, "remote mining and production continue while host menu is open");
            Call(FindAnyObjectByType<NorthPoleHome>(), "Resume");
            BaseBuildingGame.Instance.Player.Teleport(SnowmanEnemyGame.Ground(new Vector3(150, 0, 150)));
            Balance(dwarf, "Coal", 4); SnowmanEnemyGame.Instance.RespawnSeconds = 1;
            Next(15);
        }
        else if (phase == 15 && Elapsed > 8)
        {
            Check(SnowmanEnemyGame.Instance.AliveCount >= 1 && dwarf.Coal <= 2, "real coal-paid enemy production on host: alive="+SnowmanEnemyGame.Instance.AliveCount+" coal="+dwarf.Coal+" "+press.ProductionStatus);
            var health = BaseBuildingGame.Instance.Player.GetComponent<SantaHealth>(); health.Damage(25);
            NorthPoleAudio.Play(NorthPoleAudio.Shot.Cannon, Vector3.zero);
            Next(16);
            request.point=BaseBuildingGame.Instance.Player.transform.position;Publish();
        }
        else if (phase == 16 && Elapsed > 4)
        {
            Check(File.Exists(Path.Combine(folder, "client-world-ok.txt")), "client observes buildings, enemies, resources, health and sound");
            var building = BaseBuildingGame.Instance; building.Inventory.AddWood(20);
            var point = new Vector3(-68, 0, 0);
            Check(building.CanPlaceBase(point, out var center, out var reason), "Santa network base site remains valid: " + reason);
            building.CreateBase(center, 1, 0, true);
            Next(17);
        }
        else if (phase == 17 && Elapsed > 3)
        {
            Check(BaseBuildingGame.Instance.Sites.Length == 1, "Santa creates a base while opponent is connected");
            Check(File.Exists(Path.Combine(folder, "client-base-ok.txt")), "client observes Santa base");
            Next(18); ending = true;
        }
        else if (phase == 18 && ending && !NorthPoleNetwork.Active && Elapsed > 2)
        {
            Check(NorthPoleHome.IsPaused && !NorthPoleHome.PlayingEvilDwarf, "disconnect returns host to single-player home");
            Call(FindAnyObjectByType<NorthPoleHome>(), "Resume");
            Check(Time.timeScale == 1 && !NorthPoleHome.IsPaused, "single-player can resume after disconnect");
            Finish("HOST");
        }
    }
    void Client()
    {
        string path = Path.Combine(folder, "request.json"); if (!File.Exists(path)) return;
        Request incoming;
        try
        {
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(stream))incoming=JsonUtility.FromJson<Request>(reader.ReadToEnd());
        }
        catch (IOException) { return; }
        if (incoming == null) return;
        request = incoming;
        var network = FindAnyObjectByType<NorthPoleNetwork>();
        if (NorthPoleNetwork.InMatch)
        {
            network.SendInput(request.step == 1 ? Vector3.right : Vector3.zero, request.step == 1, request.step == 3 || request.step == 12 || request.step == 14);
        }
        if (request.step != lastRequest)
        {
            lastRequest = request.step; since = Time.unscaledTime;
            if (request.step >= 5 && request.step <= 10)
                EvilDwarfBuilding.Instance.TryBuild((EvilDwarfBuilding.Choice)request.choice, request.point, Quaternion.Euler(0, request.yaw, 0), out _);
            if (request.step == 18) { NorthPoleNetwork.Leave(); ending = true; }
        }
        if (request.step == 4 && Elapsed > .2f&&!File.Exists(Path.Combine(folder,"client-harvest-ok.txt")))
        {Check(DarkElfIndustry.Instance.Wood >= 10, "host harvest balance replicated");File.WriteAllText(Path.Combine(folder,"client-harvest-ok.txt"),"OK");}
        if (request.step == 16 && Elapsed > 2 && !File.Exists(Path.Combine(folder, "client-world-ok.txt")))
        {
            Check(GameObject.Find("Dark Elf stone mine") != null && GameObject.Find("Dark Elf coal mine") != null && GameObject.Find("Coal-powered snowman press") != null, "all host buildings rendered on client");
            Check(NorthPoleNetwork.Markers.Any(m => m.kind == 1) && NorthPoleNetwork.Markers.Any(m => m.kind == 2), "live enemies and portal appear on client minimap");
            Check(NorthPoleNetwork.RemoteSantaHealth < 100 && NorthPoleNetwork.RemoteSantaHealth >= 75, "Santa damage replicated");
            Check(Vector3.Distance(request.point,BaseBuildingGame.Instance.Player.transform.position)<.5f,"host Santa transform replicated");
            Check(NorthPoleAudio.Instance.Played[(int)NorthPoleAudio.Shot.Cannon] > 0, "host weapon sound replicated");
            Check(!FindObjectsByType<SantaPlayer>().Any(s => s.enabled), "client authoritative movement remains disabled");
            Check(FindAnyObjectByType<NorthPoleMenuUI>() != null && FindAnyObjectByType<NorthPoleMenuUI>().enabled, "client native UI remains enabled");
            Check(FindObjectsByType<NorthPoleTouchPad>().Any(p => !p.Work && p.enabled), "client touch movement remains enabled");
            Check(NorthPoleNetwork.PressAlive > 0 && NorthPoleNetwork.PressAlive <= NorthPoleNetwork.PressCap, "press population HUD data replicated");
            Check(NorthPoleNetwork.PortalAlive > 0 && NorthPoleNetwork.PortalAlive <= NorthPoleNetwork.PortalCap, "portal population HUD data replicated");
            Check(FindObjectsByType<UnityEngine.UI.Text>().Any(t => t.text.Contains("YOUR EVIL DWARF")), "client dwarf owner HUD visible");
            Check(FindObjectsByType<UnityEngine.UI.Text>().Any(t => t.text.Contains("WOOD " + DarkElfIndustry.Instance.Wood.ToString("N0")) && t.text.Contains("STONE " + DarkElfIndustry.Instance.Stone.ToString("N0")) && t.text.Contains("COAL " + DarkElfIndustry.Instance.Coal.ToString("N0"))), "client native wealth matches replicated balances");
            RenderEvidence(Path.Combine(folder,"client-world.png"));
            File.WriteAllText(Path.Combine(folder, "client-world-ok.txt"), "OK");
        }
        if (request.step == 17 && Elapsed > 1 && !File.Exists(Path.Combine(folder, "client-base-ok.txt")))
        {
            Check(NorthPoleNetwork.Markers.Any(m => m.kind == 3), "Santa base appears on client minimap");
            File.WriteAllText(Path.Combine(folder, "client-base-ok.txt"), "OK");
        }
        if (ending && !NorthPoleNetwork.Active && Elapsed > 2)
        {
            Check(DarkElfIndustry.Instance.enabled && BaseBuildingGame.Instance.Player.enabled, "leaving restores client single-player components");
            Check(NorthPoleHome.IsPaused && Time.timeScale == 0 && !NorthPoleHome.PlayingEvilDwarf, "client returns to clean home");
            Finish("CLIENT");
        }
    }
    void Ui()
    {
        if (phase == 0 && Elapsed > 2)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "home.png")); phase++; since = Time.unscaledTime;
        }
        else if (phase == 1 && Elapsed > 1)
        {
            var home = FindAnyObjectByType<NorthPoleHome>(); var field = typeof(NorthPoleHome).GetField("page", Flags);
            field.SetValue(home, Enum.Parse(field.FieldType, "Network")); phase++; since = Time.unscaledTime;
        }
        else if (phase == 2 && Elapsed > 1)
        { ScreenCapture.CaptureScreenshot(Path.Combine(folder, "network-menu.png")); phase++; since = Time.unscaledTime; }
        else if (phase == 3 && Elapsed > 1) Finish("UI");
    }
    static void RenderEvidence(string path)
    {
        var camera=Camera.main;
        var previous=camera.targetTexture;
        var rt=new RenderTexture(1200,900,24,RenderTextureFormat.ARGBHalf);
        camera.targetTexture=rt;
        for(int i=0;i<8;i++)camera.Render();
        var active=RenderTexture.active;RenderTexture.active=rt;
        var texture=new Texture2D(1200,900,TextureFormat.RGB24,false);
        texture.ReadPixels(new Rect(0,0,1200,900),0,0);texture.Apply();
        File.WriteAllBytes(path,texture.EncodeToPNG());
        RenderTexture.active=active;camera.targetTexture=previous;rt.Release();Destroy(rt);Destroy(texture);
    }
    void Finish(string role)
    {
        Debug.Log("NETWORK_" + role + "_ALL_OK");
        File.WriteAllText(Path.Combine(folder, role.ToLowerInvariant() + "-passed.txt"), "OK");
        Application.Quit(0); enabled = false;
    }
}
#endif
