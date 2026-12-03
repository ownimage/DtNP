using System.Collections.Generic;
using UnityEngine;

// Owns the encounter, settings and a fixed set of respawning enemy slots.
public sealed class SnowmanEnemyGame : MonoBehaviour
{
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
    Rect Panel => new Rect(Mathf.Max(16,Screen.width-354),112,338,310);
    Rect Toggle => new Rect(Mathf.Max(16,Screen.width-354),78,338,28);

    public void Initialize(SantaPlayer player, SnowmanPlayer source)
    {
        Instance=this; Player=player;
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
        for(int i=0;i<14;i++)slots.Add(new Slot());
        for(int i=0;i<slots.Count;i++)TrySpawn(i);
    }

    public static Vector3 Ground(Vector3 point)
    {
        var landscape=FindAnyObjectByType<NorthPoleLandscape>();
        if(landscape!=null&&landscape.GetComponent<MeshCollider>().Raycast(new Ray(new Vector3(point.x,30,point.z),Vector3.down),out var hit,60))
            point.y=hit.point.y;
        else point.y=0;
        return point;
    }

    public bool TrySpawn(int index)
    {
        var slot=slots[index];if(slot.enemy!=null)return false;
        slot.nextAttempt=Time.time+.5f;
        var origin=SpawnPoints[index%SpawnPoints.Length].position;
        for(int attempt=0;attempt<16;attempt++)
        {
            float angle=(index*97+slot.generation*43+attempt*137.5f)*Mathf.Deg2Rad;
            float radius=1.1f+(attempt%3)*.8f;
            Vector3 point=Ground(origin+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius)+Vector3.up*.08f;
            if(Vector3.Distance(point,Player.transform.position)<8)continue;
            if(Physics.CheckCapsule(point+Vector3.up*.65f,point+Vector3.up*1.8f,.65f,~(1<<2),QueryTriggerInteraction.Ignore))continue;
            var model=Instantiate(template,point,Quaternion.identity,transform);
            model.name="Enemy snowman "+(index+1);
            foreach(Transform part in model.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
            var controller=model.GetComponent<CharacterController>();controller.minMoveDistance=0;controller.enabled=true;
            if(model.GetComponent<SnowmanTarget>()==null)model.AddComponent<SnowmanTarget>();
            slot.enemy=model.AddComponent<SnowmanEnemy>();
            slot.enemy.Initialize(this,index,((index*5)%14+.5f)/14f);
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
        for(int i=0;i<slots.Count;i++)
            if(slots[i].enemy==null&&Time.time>=slots[i].nextAttempt&&Time.time-slots[i].diedAt>=Mathf.Clamp(RespawnSeconds,1,60))TrySpawn(i);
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
        GUILayout.BeginArea(new Rect(Panel.x+14,Panel.y+10,Panel.width-28,Panel.height-20));
        GUILayout.Label("SNOWMAN SETTINGS  •  "+AliveCount+" / 14 active");
        GUILayout.Label("1. Move speed: "+MoveSpeed.ToString("F1")+" m/s");MoveSpeed=GUILayout.HorizontalSlider(MoveSpeed,0,3);
        GUILayout.Space(6);
        GUILayout.Label("2. Track Santa: "+Mathf.RoundToInt(Tracking*100)+"%");Tracking=GUILayout.HorizontalSlider(Tracking,0,1);
        GUILayout.Label("0 = wander   •   100 = chase\nEach snowman has its own tracking tendency.");
        GUILayout.Space(6);
        GUILayout.Label("3. Nose firing range: "+FireRange.ToString("F0")+" m");FireRange=GUILayout.HorizontalSlider(FireRange,2,25);
        GUILayout.Space(6);
        GUILayout.Label("4. Respawn delay: "+RespawnSeconds.ToString("F0")+" seconds");RespawnSeconds=GUILayout.HorizontalSlider(RespawnSeconds,1,60);
        if(GUILayout.Button("Reset defaults")){MoveSpeed=1.1f;Tracking=.7f;FireRange=10;RespawnSeconds=12;}
        GUILayout.EndArea();
    }
    void OnDestroy(){if(Instance==this)Instance=null;if(markerMaterial!=null)Destroy(markerMaterial);}
}
