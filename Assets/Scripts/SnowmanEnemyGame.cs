using System.Collections.Generic;
using UnityEngine;

// Owns the encounter, settings and a fixed set of respawning enemy slots.
public sealed class SnowmanEnemyGame : MonoBehaviour
{
    public const int MaximumPopulation=500;
    int populationLimit=14,spawnCursor;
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
    public static SnowmanEnemyGame Instance { get; private set; }
    public float MoveSpeed { get; set; } = 1.1f;
    public float Tracking { get; set; } = .7f;
    public float FireRange { get; set; } = 10f;
    public float RespawnSeconds { get; set; } = 12f;
    public bool ShowSettings { get; set; } = true;
    public SantaPlayer Player { get; private set; }
    public Transform[] SpawnPoints { get; private set; }
    public int AliveCount { get { int n=0; foreach(var slot in slots) if(slot.enemy!=null)n++; return n; } }
    sealed class Slot { public SnowmanEnemy enemy; public float diedAt=-1000, nextAttempt; public int generation; }
    readonly List<Slot> slots = new List<Slot>();
    GameObject template;
    Material markerMaterial;
    MeshCollider groundCollider;
    Vector2 settingsScroll;
    Rect Panel => new Rect(Mathf.Max(16,Screen.width-354),112,Mathf.Min(338,Screen.width-32),Mathf.Max(120,Mathf.Min(390,Screen.height-128)));
    Rect Toggle => new Rect(Mathf.Max(16,Screen.width-354),78,338,28);

    public void Initialize(SantaPlayer player, SnowmanPlayer source)
    {
        Instance=this; Player=player;
        var landscape=FindAnyObjectByType<NorthPoleLandscape>();
        if(landscape!=null)groundCollider=landscape.GetComponent<MeshCollider>();
        if(player.GetComponent<SantaHealth>()==null)player.gameObject.AddComponent<SantaHealth>();
        // Clone the preserved scene template without ever enabling its player input.
        template=Instantiate(source.gameObject,transform);
        template.name="Enemy template (inactive)";template.SetActive(false);
        template.GetComponent<SnowmanPlayer>().enabled=false;
        SpawnPoints=new Transform[4];
        markerMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        markerMaterial.color=new Color(.1f,.65f,.9f);
        var positions=new[]{new Vector3(-32,0,-32),new Vector3(32,0,-32),new Vector3(-32,0,32),new Vector3(32,0,32)};
        for(int i=0;i<positions.Length;i++)
        {
            Vector3 point=Ground(positions[i]);
            // Clear a small spawn pocket, including branch collisions.
            foreach(var tree in FindObjectsByType<CapsuleCollider>())
                if(tree.name.Contains("Pine")&&Vector3.ProjectOnPlane(tree.transform.position-point,Vector3.up).magnitude<5)
                    tree.gameObject.SetActive(false);
            var root=new GameObject("Snowman spawn point "+(i+1));root.transform.SetParent(transform);root.transform.position=point;
            SpawnPoints[i]=root.transform;
            var ring=root.AddComponent<LineRenderer>();ring.loop=true;ring.useWorldSpace=false;ring.positionCount=40;
            ring.widthMultiplier=.16f;ring.sharedMaterial=markerMaterial;
            for(int k=0;k<40;k++){float a=k*Mathf.PI*2/40;ring.SetPosition(k,new Vector3(Mathf.Cos(a)*3,.12f,Mathf.Sin(a)*3));}
            var beacon=GameObject.CreatePrimitive(PrimitiveType.Cylinder);beacon.name="Ice-blue spawn beacon";
            beacon.transform.SetParent(root.transform,false);beacon.transform.localPosition=Vector3.up*1.5f;
            beacon.transform.localScale=new Vector3(.3f,1.5f,.3f);beacon.GetComponent<Renderer>().sharedMaterial=markerMaterial;
            var collider=beacon.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
        }
        Physics.SyncTransforms();
        for(int i=0;i<MaximumPopulation;i++)slots.Add(new Slot());
        for(int i=0;i<PopulationLimit;i++)TrySpawn(i);
    }

    public static Vector3 Ground(Vector3 point)
    {
        var ground=Instance!=null?Instance.groundCollider:null;
        if(ground!=null&&ground.Raycast(new Ray(new Vector3(point.x,30,point.z),Vector3.down),out var hit,60))
            point.y=hit.point.y;
        else point.y=0;
        return point;
    }

    public bool TrySpawn(int index)
    {
        if(index<0||index>=PopulationLimit||index>=slots.Count)return false;
        var slot=slots[index];if(slot.enemy!=null)return false;
        slot.nextAttempt=Time.time+.5f;
        var origin=SpawnPoints[index%SpawnPoints.Length].position;
        for(int attempt=0;attempt<32;attempt++)
        {
            float angle=(index*97+slot.generation*43+attempt*137.5f)*Mathf.Deg2Rad;
            float radius=1.1f+(attempt%8)*3f;
            Vector3 point=Ground(origin+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius)+Vector3.up*.08f;
            if(Vector3.Distance(point,Player.transform.position)<8)continue;
            if(Physics.CheckCapsule(point+Vector3.up*.65f,point+Vector3.up*1.8f,.65f,~(1<<2),QueryTriggerInteraction.Ignore))continue;
            var model=Instantiate(template,point,Quaternion.identity,transform);
            model.name="Enemy snowman "+(index+1);
            foreach(Transform part in model.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
            var controller=model.GetComponent<CharacterController>();controller.minMoveDistance=0;controller.enabled=true;
            if(model.GetComponent<SnowmanTarget>()==null)model.AddComponent<SnowmanTarget>();
            slot.enemy=model.AddComponent<SnowmanEnemy>();
            slot.enemy.Initialize(this,index,((index*307)%MaximumPopulation+.5f)/MaximumPopulation);
            slot.generation++;model.SetActive(true);return true;
        }
        return false; // Retry later rather than spawn inside an actor/building/tree.
    }

    public void EnemyRemoved(int index, SnowmanEnemy enemy)
    {
        if(index<0||index>=slots.Count||slots[index].enemy!=enemy)return;
        slots[index].enemy=null;slots[index].diedAt=Time.time;
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.F2))ShowSettings=!ShowSettings;
        if(Player==null)return;
        // Spread creation and retry work over frames when raising the limit.
        int attempts=0;
        for(int scanned=0;scanned<PopulationLimit&&attempts<4;scanned++)
        {
            int i=spawnCursor++%PopulationLimit;
            if(slots[i].enemy!=null||Time.time<slots[i].nextAttempt||Time.time-slots[i].diedAt<Mathf.Clamp(RespawnSeconds,1,60))continue;
            attempts++;TrySpawn(i);
        }
        if(spawnCursor>1000000)spawnCursor=0;
    }
    public static bool PointerOverPanel()
    {
        if(Instance==null)return false;
        Vector2 p=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
        return Instance.Toggle.Contains(p)||(Instance.ShowSettings&&Instance.Panel.Contains(p));
    }
    void OnGUI()
    {
        if(GUI.Button(Toggle,ShowSettings?"Hide snowman settings  [F2]":"Snowman settings  [F2]"))ShowSettings=!ShowSettings;
        if(!ShowSettings)return;
        GUI.Box(Panel,GUIContent.none);
        Rect panel=Panel;
        float x=panel.x+12,width=panel.width-24;
        GUI.Label(new Rect(x,panel.y+8,width,22),"SNOWMAN SETTINGS  •  "+AliveCount+" / "+PopulationLimit+" active");
        // Pin population above the scrolling controls: always visible, regardless of skin metrics.
        GUI.Label(new Rect(x,panel.y+32,width,20),"Maximum snowmen: "+PopulationLimit+" / "+MaximumPopulation);
        PopulationLimit=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x,panel.y+56,width,18),PopulationLimit,0,MaximumPopulation));
        Rect viewport=new Rect(x,panel.y+82,width,panel.height-92);
        float contentWidth=width-20;
        settingsScroll=GUI.BeginScrollView(viewport,settingsScroll,new Rect(0,0,contentWidth,296));
        GUI.Label(new Rect(0,0,contentWidth,20),"1. Move speed: "+MoveSpeed.ToString("F1")+" m/s");
        MoveSpeed=GUI.HorizontalSlider(new Rect(0,24,contentWidth,18),MoveSpeed,0,3);
        GUI.Label(new Rect(0,52,contentWidth,20),"2. Track Santa: "+Mathf.RoundToInt(Tracking*100)+"%");
        Tracking=GUI.HorizontalSlider(new Rect(0,76,contentWidth,18),Tracking,0,1);
        GUI.Label(new Rect(0,98,contentWidth,38),"0 = wander   •   100 = chase\nEach snowman has its own tendency.");
        GUI.Label(new Rect(0,144,contentWidth,20),"3. Nose firing range: "+FireRange.ToString("F0")+" m");
        FireRange=GUI.HorizontalSlider(new Rect(0,168,contentWidth,18),FireRange,2,25);
        GUI.Label(new Rect(0,196,contentWidth,20),"4. Respawn delay: "+RespawnSeconds.ToString("F0")+" seconds");
        RespawnSeconds=GUI.HorizontalSlider(new Rect(0,220,contentWidth,18),RespawnSeconds,1,60);
        if(GUI.Button(new Rect(0,260,contentWidth,28),"Reset defaults")){MoveSpeed=1.1f;Tracking=.7f;FireRange=10;RespawnSeconds=12;PopulationLimit=14;}
        GUI.EndScrollView();
    }
    void OnDestroy(){if(Instance==this)Instance=null;if(markerMaterial!=null)Destroy(markerMaterial);}
}
