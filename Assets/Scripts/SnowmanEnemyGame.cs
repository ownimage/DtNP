using System.Collections.Generic;
using UnityEngine;

// Owns the encounter, settings and a fixed set of respawning enemy slots.
public sealed class SnowmanEnemyGame : MonoBehaviour
{
    public const int MaximumPopulation=500;
    int populationLimit=14,spawnCursor;
    bool producing;
    public int PopulationLimit
    {
        get => populationLimit;
        set
        {
            int limit=Mathf.Clamp(value,0,MaximumPopulation);
            if(limit==populationLimit)return;
            populationLimit=limit;
            for(int i=limit;i<slots.Count;i++)
            {
                var enemy=slots[i].enemy;slots[i].enemy=null;slots[i].diedAt=-1000;slots[i].nextAttempt=0;
                if(enemy!=null){enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);}
            }
        }
    }
    static SnowmanEnemyGame fallback;
    public static SnowmanEnemyGame Instance { get => NorthPoleNetwork.Active && NorthPoleTeam.Local != null ? NorthPoleTeam.Local.Press ?? fallback : fallback; private set => fallback = value; }
    public float MoveSpeed { get; set; } = 1.1f;
    public float Tracking { get; set; } = .7f;
    public float FireRange { get; set; } = 10f;
    public float RespawnSeconds { get; set; } = 12f;
    public bool ShowSettings { get; set; }
    public bool EnemiesPaused { get; set; }
    public int SettingsTab { get; set; } = 2;
    float treeRegrowthSeconds=60;
    public float TreeRegrowthSeconds { get => treeRegrowthSeconds; set => treeRegrowthSeconds=Mathf.Clamp(value,5,300); }
    public SantaPlayer Player { get; private set; }
    public Transform Opponent => NorthPoleNetwork.Active ? NorthPoleTeam.Players[1-(NorthPoleTeam.Of(this)?.Slot ?? 1)]?.Commander : Player != null ? Player.transform : null;
    public Transform[] SpawnPoints { get; private set; }
    public int AliveCount { get { int n=0; foreach(var slot in slots) if(slot.enemy!=null)n++; return n; } }
    sealed class Slot { public SnowmanEnemy enemy; public float diedAt=-1000, nextAttempt; public int generation; }
    readonly List<Slot> slots = new List<Slot>();
    GameObject template;
    MeshCollider groundCollider;
    Vector2 settingsScroll;
    Rect Panel => new Rect(Mathf.Max(16,NorthPoleGui.Width-354),NorthPoleHome.PlayingEvilDwarf?112:166,Mathf.Min(338,NorthPoleGui.Width-32),Mathf.Max(190,Mathf.Min(450,NorthPoleGui.Height-(NorthPoleHome.PlayingEvilDwarf?128:182))));
    Rect Toggle => new Rect(Mathf.Max(16,NorthPoleGui.Width-354),NorthPoleHome.PlayingEvilDwarf?78:132,338,28);

    public void Initialize(SantaPlayer player, SnowmanPlayer source)
    {
        Instance=this; Player=player;
        var landscape=FindAnyObjectByType<NorthPoleLandscape>();
        if(landscape!=null)groundCollider=landscape.GetComponent<MeshCollider>();
        if(player.GetComponent<SantaHealth>()==null)player.gameObject.AddComponent<SantaHealth>();
        // Use the imported appearance; keep the preserved scene model as a fallback.
        var replacement=Resources.Load<GameObject>("Enemies/TopHatSnowman");
        if(replacement==null)Debug.LogError("Top hat press snowman prefab missing; run Import Top Hat Snowman.");
        template=Instantiate(replacement!=null?replacement:source.gameObject,transform);
        template.name="Enemy template (inactive)";template.SetActive(false);
        var input=template.GetComponent<SnowmanPlayer>();if(input!=null)input.enabled=false;
        SpawnPoints=new Transform[0];
        // Keep original scene art available, but begin with Santa and the Dark Elf only.
        foreach(var snowman in FindObjectsByType<SnowmanPlayer>())
            if (snowman.GetComponentInParent<NorthPoleTeam>() == null)
            if(snowman.gameObject!=template)snowman.gameObject.SetActive(false);
        foreach(var target in FindObjectsByType<SnowmanTarget>())if(target.GetComponentInParent<NorthPoleTeam>()==null)target.gameObject.SetActive(false);
        Physics.SyncTransforms();
        for(int i=0;i<MaximumPopulation;i++)slots.Add(new Slot());

    }

    public static Vector3 Ground(Vector3 point)
    {
        var ground=Instance!=null?Instance.groundCollider:null;
        if(ground!=null&&ground.Raycast(new Ray(new Vector3(point.x,30,point.z),Vector3.down),out var hit,60))
            point.y=hit.point.y;
        else point.y=0;
        return point;
    }

    public string PressExitBlocked(Transform outlet)
    {
        if(outlet==null)return "Press outlet missing";
        Vector3 point=Ground(outlet.position)+Vector3.up*.08f;
        if(Player!=null&&Vector3.Distance(point,Player.transform.position)<8)return "Waiting for Santa to move away from the exit";
        if(Physics.CheckCapsule(point+Vector3.up*.65f,point+Vector3.up*1.8f,.65f,~(1<<2),QueryTriggerInteraction.Ignore)||
            Physics.CapsuleCast(point+Vector3.up*.65f,point+Vector3.up*1.8f,.65f,-outlet.forward,3,~(1<<2),QueryTriggerInteraction.Ignore))
            return "Exit blocked - clear the outlet and its approach";
        return "";
    }
    public bool TrySpawn(int index)
    {
        if(!producing||SpawnPoints.Length==0||EnemiesPaused||index<0||index>=PopulationLimit||index>=slots.Count)return false;
        var slot=slots[index];if(slot.enemy!=null)return false;
        slot.nextAttempt=Time.time+.5f;
        var outlet=SpawnPoints[index%SpawnPoints.Length];
        var factory=outlet.GetComponentInParent<DarkElfStructure>()?.GetComponentInChildren<SnowmanFactoryMachine>();
        if(factory!=null&&factory.Busy)return false;
        Vector3 forward=outlet.forward;
        // Every snowman emerges from the machine's one physical outlet.
        // If it is occupied, wait rather than moving the birth position.
        Vector3 point=Ground(outlet.position)+Vector3.up*.08f;
        if(PressExitBlocked(outlet).Length>0)return false;
        var model=Instantiate(template,point,Quaternion.LookRotation(-forward),transform);
        model.name="Press top hat snowman "+(index+1);
        foreach(Transform part in model.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
        var controller=model.GetComponent<CharacterController>();controller.minMoveDistance=0;controller.enabled=true;
        if(model.GetComponent<SnowmanTarget>()==null)model.AddComponent<SnowmanTarget>();
        slot.enemy=model.AddComponent<SnowmanEnemy>();
        slot.enemy.Initialize(this,index,((index*307)%MaximumPopulation+.5f)/MaximumPopulation);
        slot.generation++;model.SetActive(true);if(factory!=null)factory.BeginDelivery(slot.enemy);return true;
    }

    public void EnemyRemoved(int index, SnowmanEnemy enemy)
    {
        if(index<0||index>=slots.Count||slots[index].enemy!=enemy)return;
        slots[index].enemy=null;slots[index].diedAt=Time.time;
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if(!NorthPoleNetwork.Active&&NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.F2))ShowSettings=!ShowSettings;
        if(Player==null||EnemiesPaused)return;
    }
    public void RegisterPress(Transform output) { SpawnPoints=new[]{output}; }
    public bool TryProduce()
    {
        if(EnemiesPaused||SpawnPoints.Length==0||AliveCount>=PopulationLimit)return false;
        producing=true;
        try
        {
            for(int scanned=0;scanned<PopulationLimit;scanned++)
            {
                int i=spawnCursor++%PopulationLimit;
                if(slots[i].enemy!=null||Time.time<slots[i].nextAttempt||Time.time-slots[i].diedAt<Mathf.Clamp(RespawnSeconds,1,60))continue;
                if(TrySpawn(i))return true;
            }
            return false;
        }
        finally { producing=false; }
    }
    public static bool PointerOverPanel()
    {
        if(NorthPoleUIInput.BlocksWorld||EvilDwarfBuilding.PointerOverPanel()||NorthPoleHome.PointerOverButton||NorthPoleMinimap.PointerOverPanel())return true;
        if(Instance==null)return false;
        if (NorthPoleMenuUI.Active) return false;
        Vector2 p=NorthPoleGui.Pointer;
        return SantaResources.PointerOverPanel()||!NorthPoleNetwork.Active&&(Instance.Toggle.Contains(p)||(Instance.ShowSettings&&Instance.Panel.Contains(p)));
    }
    void OnGUI()
    {
        if (NorthPoleMenuUI.Active || NorthPoleHome.LocalInputBlocked || NorthPoleNetwork.Active) return;
        using var guiScale=NorthPoleGui.Begin();
        if(GUI.Button(Toggle,ShowSettings?"Hide settings  [F2]":"Settings  [F2]"))ShowSettings=!ShowSettings;
        if(!ShowSettings)return;
        GUI.Box(Panel,GUIContent.none);
        Rect panel=Panel;
        float x=panel.x+12,width=panel.width-24;
        GUI.Label(new Rect(x,panel.y+8,width,22),"GAME SETTINGS");
        if(GUI.Toggle(new Rect(x,panel.y+32,width/4-3,26),SettingsTab==0,"Snowmen","Button"))SettingsTab=0;
        if(GUI.Toggle(new Rect(x+width/4,panel.y+32,width/4-3,26),SettingsTab==2,"Dark Elf","Button"))SettingsTab=2;
        if(GUI.Toggle(new Rect(x+width*2/4,panel.y+32,width/4-3,26),SettingsTab==1,"General","Button"))SettingsTab=1;
        if(GUI.Toggle(new Rect(x+width*3/4,panel.y+32,width/4-3,26),SettingsTab==3,"Portals","Button"))SettingsTab=3;
        if(SettingsTab==3)
        {
            var hats=TopHatSnowmanSpawns.Instance;
            if(hats==null)return;
            float cw=width-20;
            settingsScroll=GUI.BeginScrollView(new Rect(x,panel.y+66,width,panel.height-78),settingsScroll,new Rect(0,0,cw,330));
            GUI.Label(new Rect(0,0,cw,22),"Portal carrot snowmen: "+hats.AliveCount+" active");
            GUI.Label(new Rect(0,32,cw,22),"Spawn points: "+hats.PointCount+" ("+hats.Points.Count+" placed)");
            hats.PointCount=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(0,58,cw,18),hats.PointCount,0,TopHatSnowmanSpawns.MaximumPoints));
            GUI.Label(new Rect(0,88,cw,22),"Spawn interval: "+hats.SpawnInterval.ToString("F0")+" seconds / point");
            hats.SpawnInterval=GUI.HorizontalSlider(new Rect(0,114,cw,18),hats.SpawnInterval,1,60);
            GUI.Label(new Rect(0,144,cw,22),"Maximum portal snowmen: "+hats.PopulationLimit);
            hats.PopulationLimit=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(0,170,cw,18),hats.PopulationLimit,0,TopHatSnowmanSpawns.MaximumPopulation));
            GUI.Label(new Rect(0,200,cw,62),"Stone snowman spawners: rise, spin and walk out. Zero points stops arrivals. Snowmen settings control movement, tracking, range and pause.",new GUIStyle(GUI.skin.label){wordWrap=true});
            if(GUI.Button(new Rect(0,278,cw,28),"Reset portal defaults")){hats.PointCount=3;hats.SpawnInterval=20;hats.PopulationLimit=14;}
            GUI.EndScrollView();return;
        }
        if(SettingsTab==2)
        {
            var elf=DarkElfIndustry.Instance;
            if(elf!=null)elf.DrawStatus(new Rect(x,panel.y+66,width,panel.height-78));
            return;
        }
        if(SettingsTab==1)
        {
            float generalWidth=width-20;
            settingsScroll=GUI.BeginScrollView(new Rect(x,panel.y+66,width,panel.height-78),settingsScroll,new Rect(0,0,generalWidth,550));
            GUI.Label(new Rect(0,10,generalWidth,20),"Tree regrowth delay: "+TreeRegrowthSeconds.ToString("F0")+" seconds");
            TreeRegrowthSeconds=GUI.HorizontalSlider(new Rect(0,36,generalWidth,18),TreeRegrowthSeconds,5,300);
            var copy=new GUIStyle(GUI.skin.label){wordWrap=true};
            GUI.Label(new Rect(0,66,generalWidth,90),"Chopped trees grow back over 2 seconds after this delay. Occupied ground waits for room. Each harvested tree gives 10 wood.",copy);
            if(GUI.Button(new Rect(0,174,generalWidth,28),"Reset regrowth to 60 seconds"))TreeRegrowthSeconds=60;
            var sound=NorthPoleAudio.Instance;
            if(sound!=null)
            {
                GUI.Label(new Rect(0,216,generalWidth,20),"Music volume: "+Mathf.RoundToInt(sound.MusicVolume*100)+"%");
                sound.MusicVolume=GUI.HorizontalSlider(new Rect(0,240,generalWidth,18),sound.MusicVolume,0,1);
                GUI.Label(new Rect(0,270,generalWidth,20),"Sound effects: "+Mathf.RoundToInt(sound.EffectsVolume*100)+"%");
                sound.EffectsVolume=GUI.HorizontalSlider(new Rect(0,294,generalWidth,18),sound.EffectsVolume,0,1);
            }
            var pixies=Object.FindAnyObjectByType<NorthPolePixies>();
            if(pixies!=null)
            {
                GUI.Label(new Rect(0,336,generalWidth,20),"Pixies: "+pixies.Count);
                pixies.Count=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(0,360,generalWidth,18),pixies.Count,0,30));
                GUI.Label(new Rect(0,390,generalWidth,20),"Pixie speed: "+pixies.Speed.ToString("F1")+" m/s");
                pixies.Speed=GUI.HorizontalSlider(new Rect(0,414,generalWidth,18),pixies.Speed,0,15);
                GUI.Label(new Rect(0,444,generalWidth,20),"Dust drops / minute / pixie: "+pixies.DropsPerMinute.ToString("F1"));
                pixies.DropsPerMinute=GUI.HorizontalSlider(new Rect(0,468,generalWidth,18),pixies.DropsPerMinute,0,12);
                GUI.Label(new Rect(0,498,generalWidth,42),"Glowing dust remains for future harvesting.",copy);
            }
            GUI.EndScrollView();
            return;
        }
        // Pin population above the scrolling controls: always visible, regardless of skin metrics.
        GUI.Label(new Rect(x,panel.y+66,width,20),"Maximum press snowmen: "+PopulationLimit+" / "+MaximumPopulation+"  •  "+AliveCount+" active");
        PopulationLimit=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x,panel.y+90,width,18),PopulationLimit,0,MaximumPopulation));
        if(GUI.Button(new Rect(x,panel.y+114,width,28),EnemiesPaused?"Resume snowmen":"Pause snowmen"))EnemiesPaused=!EnemiesPaused;
        Rect viewport=new Rect(x,panel.y+152,width,Mathf.Max(20,panel.height-164));
        float contentWidth=width-20;
        settingsScroll=GUI.BeginScrollView(viewport,settingsScroll,new Rect(0,0,contentWidth,296));
        GUI.Label(new Rect(0,0,contentWidth,20),"1. Move speed: "+MoveSpeed.ToString("F1")+" m/s");
        MoveSpeed=GUI.HorizontalSlider(new Rect(0,24,contentWidth,18),MoveSpeed,0,3);
        GUI.Label(new Rect(0,52,contentWidth,20),"2. Track Santa: "+Mathf.RoundToInt(Tracking*100)+"%");
        Tracking=GUI.HorizontalSlider(new Rect(0,76,contentWidth,18),Tracking,0,1);
        GUI.Label(new Rect(0,98,contentWidth,38),"0 = wander   •   100 = chase\nEach snowman has its own tendency.");
        GUI.Label(new Rect(0,144,contentWidth,20),"3. Attack range: "+FireRange.ToString("F0")+" m");
        FireRange=GUI.HorizontalSlider(new Rect(0,168,contentWidth,18),FireRange,2,25);
        GUI.Label(new Rect(0,196,contentWidth,20),"4. Press cycle: "+RespawnSeconds.ToString("F0")+" seconds");
        RespawnSeconds=GUI.HorizontalSlider(new Rect(0,220,contentWidth,18),RespawnSeconds,1,60);
        if(GUI.Button(new Rect(0,260,contentWidth,28),"Reset defaults")){MoveSpeed=1.1f;Tracking=.7f;FireRange=10;RespawnSeconds=12;PopulationLimit=14;}
        GUI.EndScrollView();
    }
    void OnDestroy(){if(Instance==this)Instance=null;}
}
