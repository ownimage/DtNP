using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-10000)]
public sealed partial class NorthPoleNetwork : MonoBehaviour
{
    enum Role { Host, Client }
    enum Message : byte { Hello = 1, Welcome, Ready, World, Applied, Start, Input, Build, BuildResult, Placement, PlacementResult, Heartbeat, Sound, Axe, Result, Surrender, RematchVote, Rematch, SantaShot, SantaPlan, SantaAction, SantaReply }
    public struct Marker { public byte kind, owner; public Vector3 position; public float fraction; }
    static NorthPoleNetwork instance;
    static bool commandLineChecked;
    public static NorthPoleSide SelectedFaction { get; set; } = NorthPoleSide.Santa;
    NorthPoleSide hostFaction, clientFaction;
    public static NorthPoleSide HostFaction => instance?.hostFaction ?? NorthPoleSide.Santa;
    public static NorthPoleSide ClientFaction => instance?.clientFaction ?? NorthPoleSide.Dwarf;
    public static int LocalSlot => IsClient ? 1 : 0;
    public static NorthPoleSide LocalFaction => IsClient ? ClientFaction : HostFaction;
    internal static string FactionName(NorthPoleSide side) => side == NorthPoleSide.Santa ? "Santa" : "Evil Dwarf";
    bool remoteJump;
    public static bool ConsumeRemoteJump() { if (!IsHost) return false; bool value = RemoteFresh && instance.remoteJump; instance.remoteJump=false; return value; }

    static string address = "127.0.0.1", portText = "7777";
    internal static string Address { get => address; set => address = value; }
    internal static string PortText { get => portText; set => portText = value; }
    internal static string WaitingText => !Active ? "" : instance.remoteReady || instance.initialReceived
        ? "Synchronising the North Pole…" : IsHost
        ? "Waiting for the other player…\nYour LAN address: " + instance.addresses + "\nTCP port: " + portText
        : "Connecting to the host's game…\n" + address + ":" + portText;
    public static string LastMessage { get; private set; } = "";
    public static bool Active => instance != null;
    public static bool IsHost => instance != null && instance.role == Role.Host;
    public static bool IsClient => instance != null && instance.role == Role.Client;
    public static bool InMatch => instance != null && instance.running;
    public static Vector3 DwarfMovement => RemoteFresh ? instance.remoteMovement : Vector3.zero;
    public static bool DwarfRunning => RemoteFresh && instance.remoteRunning;
    public static bool DwarfChopping => IsHost ? RemoteFresh && instance.remoteChopping : NorthPoleInput.WorkHeld;
    static bool RemoteFresh => IsHost && InMatch && Time.unscaledTime - instance.lastInput < .35f;
    public static IReadOnlyList<Marker> Markers => instance?.markers;
    public static float RemoteSantaHealth => NorthPoleTeam.Remote?.Santa?.GetComponent<SantaHealth>()?.Health ?? 100;
    public static int ReplicatedNodes => instance?.world?.NodeCount ?? 0;
    public static int LastSnapshotBytes => instance?.world?.LastPacketBytes ?? 0;
    public static int WorldSnapshotsReceived => instance?.worldSnapshotsReceived ?? 0;
    public static float SecondsSinceWorldSnapshot => instance == null || instance.worldSnapshotsReceived == 0 ? -1 : Time.unscaledTime - instance.lastWorldSnapshot;
    int worldSnapshotsReceived;
    float lastWorldSnapshot;
    public static bool BuildPending => IsClient && instance.buildPending;
    int pressAlive, pressCap, portalAlive, portalCap;
    public static int PressAlive => IsClient ? instance.pressAlive : SnowmanEnemyGame.Instance != null ? SnowmanEnemyGame.Instance.AliveCount : 0;
    public static int PressCap => IsClient ? instance.pressCap : SnowmanEnemyGame.Instance != null ? SnowmanEnemyGame.Instance.PopulationLimit : 0;
    public static int PortalAlive => IsClient ? instance.portalAlive : TopHatSnowmanSpawns.Instance != null ? TopHatSnowmanSpawns.Instance.AliveCount : 0;
    public static int PortalCap => IsClient ? instance.portalCap : TopHatSnowmanSpawns.Instance != null ? TopHatSnowmanSpawns.Instance.PopulationLimit : 0;
    public static Rect StatusRect => NorthPoleMenuUI.Active
        ? new Rect(512, NorthPoleGui.Height - 68, Mathf.Max(180, Mathf.Min(600, NorthPoleGui.Width - 912)), 52)
        : new Rect(450, NorthPoleGui.Height - 36, 600, 26);
    internal static string StatusText => "TWO PLAYERS • You: " + FactionName(LocalFaction) + " • Opponent: " + FactionName(IsHost ? ClientFaction : HostFaction);

    Role role;
    DirectConnection connection;
    NorthPoleNetworkAssets catalog;
    NorthPoleWorldSync world;
    string levelPath, addresses;
    string closeRequested;
    bool hello, welcomed, loaded, prepared, remoteReady, initialSent, initialReceived, running;
    bool previousRunInBackground;
    int prepareFrame, buildSequence, handledBuild;
    float began, lastPacket, nextSnapshot, nextInput, nextHeartbeat, lastInput, nextQuery, lastBuild;
    Vector3 remoteMovement;
    bool remoteRunning, remoteChopping, buildPending;
    readonly List<Marker> markers = new List<Marker>();
    int querySequence, answeredQuery = -1;
    EvilDwarfBuilding.Choice queryChoice;
    Vector3 queryPoint;
    float queryYaw;
    bool placementClear;
    string placementReason = "Checking placement with host…";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; commandLineChecked = false; LastMessage = ""; }

    static NorthPoleNetwork Create(Role role)
    {
        if (Active) throw new InvalidOperationException("Leave the current match before starting another.");
        var assets = Resources.Load<NorthPoleNetworkAssets>("NorthPoleNetworkAssets");
        if (assets == null || string.IsNullOrEmpty(assets.fingerprint))
            throw new InvalidOperationException("Network assets are missing. Use Tools > Defend the North Pole > Prepare Network Assets, then rebuild.");
        var network = new GameObject("Direct two-player match").AddComponent<NorthPoleNetwork>();
        DontDestroyOnLoad(network.gameObject);
        network.role = role; network.catalog = assets; network.began = network.lastPacket = Time.unscaledTime;
        network.previousRunInBackground = Application.runInBackground;
        Application.runInBackground = true;
        instance = network; LastMessage = "";
        return network;
    }
    public static bool Host(int port)
    {
        if(Active){LastMessage="Leave the current match before starting another.";return false;}
        try
        {
            ValidatePort(port);
            var network = Create(Role.Host);
            network.hostFaction = SelectedFaction;
            network.levelPath = SceneManager.GetActiveScene().path;
            network.addresses = LocalAddresses();
            network.connection = DirectConnection.Listen(port);
            portText = port.ToString();
            NorthPoleHome.BeginNetworkLevel(network.hostFaction == NorthPoleSide.Dwarf, network.levelPath);
            Debug.Log("NETWORK_LISTENING " + port);
            return true;
        }
        catch (Exception error) { FailStart(error); return false; }
    }
    public static bool Join(string host, int port)
    {
        if(Active){LastMessage="Leave the current match before starting another.";return false;}
        try
        {
            ValidatePort(port);
            if (string.IsNullOrWhiteSpace(host) || host.Length > 253) throw new ArgumentException("Enter the host PC's address.");
            var network = Create(Role.Client);
            network.clientFaction = SelectedFaction;
            address = host.Trim(); portText = port.ToString();
            network.connection = DirectConnection.Connect(address, port);
            return true;
        }
        catch (Exception error) { FailStart(error); return false; }
    }
    static void ValidatePort(int port) { if (port < 1024 || port > 65535) throw new ArgumentException("Choose a port from 1024 to 65535."); }
    static void FailStart(Exception error)
    {
        LastMessage = error.Message;
        if (instance != null) { Application.runInBackground=instance.previousRunInBackground; instance.connection?.Dispose(); Destroy(instance.gameObject); instance = null; }
    }
    static string LocalAddresses()
    {
        var result = new List<string>();
        try { foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName())) if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip)) result.Add(ip.ToString()); }
        catch (SocketException) { }
        return result.Count == 0 ? "No LAN address found" : string.Join(" / ", result);
    }

    internal static void LevelLoaded()
    {
        if (!Active) return;
        instance.loaded = true; instance.prepareFrame = Time.frameCount + 2;
        Time.timeScale = 0; AudioListener.pause = true;
    }
    public static void TryCommandLine()
    {
        if (commandLineChecked) return;
        commandLineChecked = true;
        var args = Environment.GetCommandLineArgs();
        int port = 7777;
        for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "-dtnp-port") int.TryParse(args[i + 1], out port);
        for (int i=0;i+1<args.Length;i++) if(args[i]=="-dtnp-faction") SelectedFaction=args[i+1]=="dwarf"?NorthPoleSide.Dwarf:NorthPoleSide.Santa;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-dtnp-host") { Host(port); return; }
            if (args[i] == "-dtnp-join" && i + 1 < args.Length) { Join(args[i + 1], port); return; }
        }
    }
    void Prepare()
    {
        NorthPoleTeam.Prepare();
        if (role == Role.Client)
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (behaviour.gameObject.scene != SceneManager.GetActiveScene() || behaviour.GetType().Assembly != typeof(SantaPlayer).Assembly) continue;
                if (behaviour is NorthPoleHome || behaviour is NorthPoleRtsCamera || behaviour is NorthPoleMinimap
                    || behaviour is NorthPoleAudio || (behaviour is EvilDwarfBuilding || behaviour is DarkElfIndustry) && NorthPoleTeam.LocalActor(behaviour) || behaviour is SantaResources || behaviour is INorthPoleLocalUI || behaviour is NorthPoleTeam || behaviour is NorthPoleOpponentColours
                    || behaviour is BaseBuildingGame && NorthPoleTeam.LocalActor(behaviour) || behaviour is SantaBazooka && NorthPoleTeam.LocalActor(behaviour)) continue;
                behaviour.enabled = false;
            }
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsInactive.Include)) animator.enabled = false;
            foreach (var body in FindObjectsByType<CharacterController>(FindObjectsInactive.Include)) body.enabled = false;
            foreach (var team in NorthPoleTeam.Players)
            {
                var pick=team.Commander.gameObject.AddComponent<CapsuleCollider>();
                var body=team.Commander.GetComponent<CharacterController>();
                pick.center=body.center;pick.height=body.height;pick.radius=body.radius;
            }
            foreach (var body in FindObjectsByType<Rigidbody>()) { body.isKinematic = true; body.detectCollisions = false; }
        }
        world = new NorthPoleWorldSync(catalog, role == Role.Client);
        prepared = true;
        if (role == Role.Client) Send(Message.Ready);
    }
    void Send(Message message, Action<BinaryWriter> write = null)
    {
        using (var stream = new MemoryStream())
        {
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true)) { writer.Write((byte)message); write?.Invoke(writer); }
            if (!connection.Send(stream.ToArray())) closeRequested = connection.Error ?? "The network connection was closed.";
        }
    }
    void Update()
    {
        try
        {
            if (connection == null) return;
            if(closeRequested!=null){End("Connection closed: "+closeRequested);return;}
            if (connection.Error != null) { End("Connection closed: " + connection.Error); return; }
            if (connection.Connected && role == Role.Client && !hello)
            {
                hello = true;
                Send(Message.Hello, w => { w.Write(2); w.Write(catalog.fingerprint); w.Write((byte)clientFaction); });
            }
            int processed = 0;
            while (processed++ < 64 && connection.Receive(out var bytes))
            {
                lastPacket = Time.unscaledTime;
                using (var stream = new MemoryStream(bytes))
                using (var reader = new BinaryReader(stream))
                {
                    Receive((Message)reader.ReadByte(), reader);
                    if (stream.Position != stream.Length) throw new InvalidDataException("Unexpected trailing network data.");
                }
                if (instance != this) return;
            }
            if(closeRequested!=null){End("Connection closed: "+closeRequested);return;}
            if (loaded && welcomed && !prepared && Time.frameCount >= prepareFrame) Prepare();
            if (role == Role.Host && prepared && remoteReady && !initialSent)
            { SendWorld(); initialSent = true; }
            if (!running && role == Role.Client && Time.unscaledTime - began > 60) { End("Timed out joining the match."); return; }
            if (welcomed && Time.unscaledTime - lastPacket > 20) { End("The other player stopped responding."); return; }
            if (!welcomed) return;
            if (Time.unscaledTime >= nextHeartbeat) { nextHeartbeat = Time.unscaledTime + 2; Send(Message.Heartbeat); }
            if (!running) return;
            if (role == Role.Host && Time.unscaledTime >= nextSnapshot && connection.PendingBytes < 4 * 1024 * 1024)
            { nextSnapshot = Time.unscaledTime + 1f / 15; SendWorld(); }
            if (role == Role.Client && Time.unscaledTime >= nextInput)
            {
                nextInput = Time.unscaledTime + .05f;
                bool allowed = Application.isFocused && !NorthPoleHome.LocalInputBlocked;
                var input = allowed ? NorthPoleInput.Movement : Vector2.zero;
                var camera = Camera.main.transform;
                var movement = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized * input.y
                    + Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized * input.x, 1);
                SendInput(movement, allowed && NorthPoleInput.RunHeld, allowed && NorthPoleInput.WorkHeld, allowed && NorthPoleInput.JumpPressed);
                if (LocalFaction == NorthPoleSide.Dwarf && allowed && NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.Q)) RequestAxe();
            }
        }
        catch (IOException error) { End("Connection closed: " + error.Message); }
        catch (Exception error) { Debug.LogException(error); End("Match ended: " + error.Message); }
    }
    void LateUpdate() { if (role == Role.Client && prepared) world.Interpolate(); }
    void Receive(Message message, BinaryReader r)
    {
        if(ReceiveMatch(message,r))return;
        if (message == Message.Hello && role == Role.Host && !welcomed)
        {
            int version = r.ReadInt32(); string fingerprint = r.ReadString();
            if (version != 2 || fingerprint != catalog.fingerprint) throw new InvalidDataException("Game versions differ. Use the same game build on both PCs.");
            clientFaction=(NorthPoleSide)r.ReadByte();
            if ((byte)clientFaction > 1) throw new InvalidDataException("Invalid faction.");
            welcomed = true;
            Send(Message.Welcome, w => { w.Write(catalog.fingerprint); w.Write(levelPath); w.Write((byte)hostFaction); w.Write((byte)clientFaction); });
        }
        else if (message == Message.Welcome && role == Role.Client && !welcomed)
        {
            if (r.ReadString() != catalog.fingerprint) throw new InvalidDataException("Game versions differ. Use the same game build on both PCs.");
            levelPath = r.ReadString(); hostFaction=(NorthPoleSide)r.ReadByte(); clientFaction=(NorthPoleSide)r.ReadByte();
            if ((byte)hostFaction>1 || (byte)clientFaction>1) throw new InvalidDataException("Invalid faction.");
            welcomed = true;
            NorthPoleHome.BeginNetworkLevel(clientFaction == NorthPoleSide.Dwarf, levelPath);
        }
        else if (message == Message.Ready && role == Role.Host && welcomed && !remoteReady) remoteReady = true;
        else if (message == Message.World && role == Role.Client && prepared)
        {
            ReadStats(r); world.Apply(r);
            worldSnapshotsReceived++; lastWorldSnapshot = Time.unscaledTime;
            foreach(var team in NorthPoleTeam.Players) team.Bases?.RefreshReplicas();
            if (!initialReceived) { initialReceived = true; Send(Message.Applied); }
        }
        else if (message == Message.Applied && role == Role.Host && initialSent && !running)
        { BeginMatch(); Send(Message.Start); }
        else if (message == Message.Start && role == Role.Client && initialReceived && !running) BeginMatch();
        else if (message == Message.Input && role == Role.Host && running)
        {
            var movement = NorthPoleWorldSync.Vector(r); bool run = r.ReadBoolean(), chop = r.ReadBoolean(), jump = r.ReadBoolean();
            if (!Finite(movement) || Mathf.Abs(movement.y) > .001f || movement.sqrMagnitude > 1.01f) throw new InvalidDataException("Invalid player movement.");
            remoteJump |= jump;
            remoteMovement = NorthPoleMatch.Finished ? Vector3.zero : Vector3.ClampMagnitude(movement, 1); remoteRunning = run; remoteChopping = chop; lastInput = Time.unscaledTime;
        }
        else if ((message == Message.Build || message == Message.Placement) && role == Role.Host && running)
        {
            if (clientFaction != NorthPoleSide.Dwarf) throw new InvalidDataException("Only dwarfs build industry.");
            int sequence = r.ReadInt32(); var choice = (EvilDwarfBuilding.Choice)r.ReadByte(); var point = NorthPoleWorldSync.Vector(r); float yaw = r.ReadSingle();
            if ((int)choice > 3 || !Finite(point) || !Finite(yaw) || Mathf.Abs(point.x) > 1000 || Mathf.Abs(point.z) > 1000 || Mathf.Abs(point.y) > 100)
                throw new InvalidDataException("Invalid building request.");
            if (message == Message.Placement)
            {
                bool clear = NorthPoleTeam.Players[1].Dwarf.GetComponent<EvilDwarfBuilding>().CanPlace(choice, point, Quaternion.Euler(0, yaw, 0), out var reason);
                Send(Message.PlacementResult, w => { w.Write(sequence); w.Write(clear); w.Write(reason); });
            }
            else
            {
                if (sequence <= handledBuild) return;
                handledBuild = sequence;
                bool built = false; string reason = "Please wait before placing another building.";
                if (Time.unscaledTime >= lastBuild + .1f)
                { lastBuild = Time.unscaledTime; built = NorthPoleTeam.Players[1].Dwarf.GetComponent<EvilDwarfBuilding>().TryBuild(choice, point, Quaternion.Euler(0, yaw, 0), out reason); }
                Send(Message.BuildResult, w => { w.Write(sequence); w.Write(built); w.Write(reason); });
            }
        }
        else if (message == Message.BuildResult && role == Role.Client && running)
        {
            int sequence = r.ReadInt32(); bool built = r.ReadBoolean(); string reason = r.ReadString();
            if (sequence == buildSequence) { buildPending = false; EvilDwarfBuilding.Instance.NetworkBuildResult(built, reason); answeredQuery = -1; }
        }
        else if (message == Message.PlacementResult && role == Role.Client && running)
        {
            int sequence = r.ReadInt32(); bool clear = r.ReadBoolean(); string reason = r.ReadString();
            if (sequence == querySequence) { answeredQuery = sequence; placementClear = clear; placementReason = reason; }
        }
        else if (message == Message.Sound && role == Role.Client && running)
        {
            int sound = r.ReadByte(); Vector3 point = NorthPoleWorldSync.Vector(r);
            if (sound < Enum.GetValues(typeof(NorthPoleAudio.Shot)).Length && Finite(point)) NorthPoleAudio.Play((NorthPoleAudio.Shot)sound, point);
        }
        else if (message != Message.Heartbeat || !welcomed) throw new InvalidDataException("Unexpected network message.");
    }
    void BeginMatch()
    {
        running = true; lastInput = Time.unscaledTime;
        NorthPoleHome.NetworkStarted();
        Debug.Log("NETWORK_MATCH_STARTED " + role);
    }
    void SendWorld() => Send(Message.World, w => { WriteStats(w); world.Capture(w); });
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);

    // Internal entry points also allow the scratch two-process checks to drive real requests.
    internal void SendInput(Vector3 movement, bool run, bool chop, bool jump = false) => Send(Message.Input, w => { NorthPoleWorldSync.Vector(w, movement); w.Write(run); w.Write(chop); w.Write(jump); });
    public static bool RequestBuild(EvilDwarfBuilding.Choice choice, Vector3 point, Quaternion rotation, out string reason)
    {
        reason = "Waiting for the host to confirm placement…";
        if (!IsClient || !InMatch) { reason = "The match is not connected."; return false; }
        if (instance.buildPending) return false;
        instance.buildPending = true;
        instance.SendBuilding(Message.Build, ++instance.buildSequence, choice, point, rotation.eulerAngles.y);
        return false;
    }
    void SendBuilding(Message kind, int sequence, EvilDwarfBuilding.Choice choice, Vector3 point, float yaw)
        => Send(kind, w => { w.Write(sequence); w.Write((byte)choice); NorthPoleWorldSync.Vector(w, point); w.Write(yaw); });
    public static bool CheckPlacement(EvilDwarfBuilding.Choice choice, Vector3 point, Quaternion rotation, out string reason)
    {
        var n = instance;
        float yaw = rotation.eulerAngles.y;
        bool same = n.queryChoice == choice && (n.queryPoint - point).sqrMagnitude < .0001f && Mathf.Abs(Mathf.DeltaAngle(n.queryYaw, yaw)) < .01f;
        if (Time.unscaledTime >= n.nextQuery)
        {
            n.nextQuery = Time.unscaledTime + .12f;
            n.queryChoice = choice; n.queryPoint = point; n.queryYaw = yaw;
            n.SendBuilding(Message.Placement, ++n.querySequence, choice, point, yaw);
            // Retain the last answer while revalidating the same location.
            if (same && n.answeredQuery >= 0) n.answeredQuery = n.querySequence;
        }
        if (same && n.answeredQuery == n.querySequence) { reason = n.placementReason; return n.placementClear; }
        reason = "Checking placement with host…";
        return false;
    }
    public static void PlaySound(NorthPoleAudio.Shot sound, Vector3 point)
    {
        if (IsHost && InMatch) instance.Send(Message.Sound, w => { w.Write((byte)sound); NorthPoleWorldSync.Vector(w, point); });
    }

    void WriteStats(BinaryWriter w)
    {
        foreach(var team in NorthPoleTeam.Players)
        {
            float health=team.Santa!=null?team.Santa.GetComponent<SantaHealth>().Health:team.Dwarf.GetComponent<DwarfHealth>().Health;
            w.Write(health);
            if(team.Santa!=null) { var inv=team.Santa.GetComponent<SantaResources>(); w.Write(inv.Wood);w.Write(inv.PixieDust);w.Write(team.Santa.GetComponent<SantaHarvesting>().Progress); }
            else {var d=team.Dwarf;w.Write(d.Wood);w.Write(d.Stone);w.Write(d.Coal);w.Write(d.Progress);w.Write(d.GetComponent<EvilDwarfBuilding>().MiningFraction);w.Write(team.Press.AliveCount);w.Write(team.Press.PopulationLimit);w.Write(team.Portals.AliveCount);w.Write(team.Portals.PopulationLimit);}
        }
        markers.Clear();
        foreach(var target in FindObjectsByType<SnowmanTarget>()) markers.Add(new Marker{kind=1,owner=(byte)(NorthPoleTeam.Of(target)?.Slot??0),position=target.transform.position,fraction=target.HealthFraction});
        foreach(var team in NorthPoleTeam.Players)
        {
            if(team.Bases!=null) foreach(var site in team.Bases.Sites) if(site!=null) markers.Add(new Marker{kind=3,owner=(byte)team.Slot,position=site.transform.position});
            if(team.Portals!=null) foreach(var portal in team.Portals.Points) if(portal!=null) markers.Add(new Marker{kind=2,owner=(byte)team.Slot,position=portal.position});
        }
        w.Write(markers.Count);foreach(var marker in markers){w.Write(marker.kind);w.Write(marker.owner);NorthPoleWorldSync.Vector(w,marker.position);w.Write(marker.fraction);}
    }
    void ReadStats(BinaryReader r)
    {
        foreach(var team in NorthPoleTeam.Players)
        {
            float health=r.ReadSingle();
            if(team.Santa!=null){team.Santa.GetComponent<SantaHealth>().ApplyNetworkHealth(health);team.Santa.GetComponent<SantaResources>().ApplyNetwork(r.ReadInt32(),r.ReadInt32());team.Santa.GetComponent<SantaHarvesting>().ApplyNetwork(r.ReadSingle());}
            else {team.Dwarf.GetComponent<DwarfHealth>().ApplyNetworkHealth(health);team.Dwarf.ApplyNetworkResources(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadSingle());team.Dwarf.GetComponent<EvilDwarfBuilding>().ApplyNetworkMining(r.ReadSingle());int pa=r.ReadInt32(),pc=r.ReadInt32(),ta=r.ReadInt32(),tc=r.ReadInt32();if(team.IsLocal){pressAlive=pa;pressCap=pc;portalAlive=ta;portalCap=tc;}}
        }
        markers.Clear();for(int i=0,count=NorthPoleWorldSync.Count(r,2000);i<count;i++)markers.Add(new Marker{kind=r.ReadByte(),owner=r.ReadByte(),position=NorthPoleWorldSync.Vector(r),fraction=r.ReadSingle()});
    }
    public static void Leave() { if (Active) instance.End("The match has ended."); }
    void End(string reason)
    {
        if (instance != this) return;
        LastMessage = reason; Debug.Log("NETWORK_MATCH_ENDED " + reason);
        if(running && NorthPoleMatch.Instance!=null)
        {
            NorthPoleMatch.Finish(NorthPoleMatch.Outcome.Interrupted,reason);
            CloseSession(reason);return;
        }
        running = false; connection?.Dispose(); world?.Dispose(); Application.runInBackground=previousRunInBackground; instance = null;
        Destroy(gameObject);
        NorthPoleHome.ReturnFromNetwork();
    }
    void OnApplicationQuit() { connection?.Dispose(); }
    void OnDestroy() { connection?.Dispose(); world?.Dispose(); if (instance == this) instance = null; }

    public static bool DrawSetup(float center, float top)
    {
        var label = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(center - 350, top, 700, 60), "TWO PLAYERS — DIRECT CONNECTION\nChoose your commander on each PC before hosting or joining.", label);
        SelectedFaction=GUI.Toggle(new Rect(center-300,top+55,600,28),SelectedFaction==NorthPoleSide.Dwarf,"Play as Evil Dwarf (unticked: Santa)")?NorthPoleSide.Dwarf:NorthPoleSide.Santa;
        GUI.Label(new Rect(center - 300, top + 80, 190, 32), "Host address:");
        address = GUI.TextField(new Rect(center - 100, top + 80, 390, 36), address, 253);
        GUI.Label(new Rect(center - 300, top + 130, 190, 32), "Port (both PCs):");
        portText = GUI.TextField(new Rect(center - 100, top + 130, 160, 36), portText, 5);
        bool valid = int.TryParse(portText, out int port) && port >= 1024 && port <= 65535;
        bool enabled = GUI.enabled; GUI.enabled = enabled && valid;
        if (GUI.Button(new Rect(center - 300, top + 190, 285, 55), "Host game — " + FactionName(SelectedFaction))) Host(port);
        if (GUI.Button(new Rect(center + 15, top + 190, 285, 55), "Join game — " + FactionName(SelectedFaction))) Join(address, port);
        GUI.enabled = enabled;
        GUI.Label(new Rect(center - 360, top + 265, 720, 110), "On the same network, enter the host PC's LAN address. Allow the game through the host's firewall on that network. Internet hosting needs a reachable public address and TCP port forwarding. Use the same game build on both PCs.", label);
        GUI.Label(new Rect(center - 360, top + 385, 720, 70), LastMessage, label);
        return GUI.Button(new Rect(center - 150, top + 465, 300, 48), "Back to home");
    }
    public static void DrawWaiting()
    {
        using var scale = NorthPoleGui.Begin();
        int previousDepth=GUI.depth;
        GUI.depth = -200;
        GUI.Box(new Rect(0, 0, NorthPoleGui.Width, NorthPoleGui.Height), "");
        float x = NorthPoleGui.Width * .5f, y = NorthPoleGui.Height * .5f - 130;
        var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 25 };
        string text = IsHost ? "Waiting for the other player…\nYour LAN address: " + instance.addresses + "\nTCP port: " + portText
            : "Connecting to the host's game…\n" + address + ":" + portText;
        if (instance.remoteReady || instance.initialReceived) text = "Synchronising the North Pole…";
        GUI.Label(new Rect(x - 400, y, 800, 180), text, label);
        if (GUI.Button(new Rect(x - 140, y + 200, 280, 50), "Cancel connection")) Leave();
        GUI.depth=previousDepth;
    }
    void OnGUI()
    {
        if (!running || NorthPoleHome.LocalInputBlocked) return;
        using var scale = NorthPoleGui.Begin();
        if (!NorthPoleMenuUI.Active) GUI.Box(StatusRect, StatusText);
        if (role != Role.Client) return;
        foreach(var team in NorthPoleTeam.Players) if(team.Santa!=null) DrawHealth(team.Santa.transform.position,team.Santa.GetComponent<SantaHealth>().Health/100); else DrawHealth(team.Dwarf.transform.position,team.Dwarf.GetComponent<DwarfHealth>().Health/100);
        foreach (var marker in markers) if (marker.kind == 1) DrawHealth(marker.position, marker.fraction);
    }
    static void DrawHealth(Vector3 position, float fraction)
    {
        if (Camera.main == null) return;
        var point = NorthPoleGui.WorldToScreenPoint(Camera.main, position + Vector3.up * 2.8f);
        if (point.z <= 0 || point.x < 0 || point.x > NorthPoleGui.Width || point.y < 0 || point.y > NorthPoleGui.Height) return;
        var color = GUI.color;
        GUI.color = new Color(.08f, .1f, .14f); GUI.DrawTexture(new Rect(point.x - 32, NorthPoleGui.Height - point.y, 64, 9), Texture2D.whiteTexture);
        GUI.color = SnowmanTarget.HealthBarColor(fraction); GUI.DrawTexture(new Rect(point.x - 31, NorthPoleGui.Height - point.y + 1, 62 * Mathf.Clamp01(fraction), 7), Texture2D.whiteTexture);
        GUI.color = color;
    }
}
