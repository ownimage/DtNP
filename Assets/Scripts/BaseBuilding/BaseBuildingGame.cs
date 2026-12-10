using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BaseBuildingGame : MonoBehaviour
{
    public static BaseBuildingGame Instance { get; private set; }
    public SantaPlayer Player { get; private set; }
    public FortBaseSite[] Sites { get; private set; }
    public FortBaseSite Selected { get; private set; }
    int selectedIgloo;
    Rect panel;
    GUIStyle title,copy;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Spawn();}
    static void Loaded(Scene scene,LoadSceneMode mode){Spawn();}
    static void Spawn()
    {
        if(FindAnyObjectByType<SantaPlayer>()!=null&&FindAnyObjectByType<BaseBuildingGame>()==null)
            new GameObject("North Pole — Base Building").AddComponent<BaseBuildingGame>();
    }
    void Awake()
    {
        Instance=this;Player=FindAnyObjectByType<SantaPlayer>();
        var kit=Resources.Load<NorthPoleBaseKit>("NorthPoleBaseKit");
        if(kit==null){Debug.LogError("North Pole base-building assets are missing");enabled=false;return;}
        var points=new[]{new Vector3(0,0,-14),new Vector3(-14,0,13),new Vector3(14,0,13)};
        var names=new[]{"Holly Clearing","Aurora Ridge","Frostpine Camp"};Sites=new FortBaseSite[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            var site=new GameObject(names[i]);site.transform.SetParent(transform);site.transform.position=points[i];
            Sites[i]=site.AddComponent<FortBaseSite>();Sites[i].siteName=names[i];Sites[i].kit=kit;
            MakeMarker(site.transform,kit);
        }
        // Tree trunks and branch colliders are disabled together, leaving space for each complete fort.
        foreach(var tree in FindObjectsByType<CapsuleCollider>())
            if(tree.name.Contains("Pine")&&Sites.Any(s=>Vector3.ProjectOnPlane(tree.transform.position-s.transform.position,Vector3.up).magnitude<10))
                tree.gameObject.SetActive(false);
    }
    void Start()
    {
        // Keep the existing snowman targets clear of the new construction plots.
        var targets=FindObjectsByType<SnowmanTarget>();int i=0;
        foreach(var target in targets)
        {
            if(!Sites.Any(s=>Vector3.Distance(s.transform.position,target.transform.position)<9))continue;
            Vector3[] lanes={new Vector3(-7,0,0),new Vector3(7,0,0),new Vector3(0,0,7)};
            Vector3 p=lanes[i%lanes.Length]+new Vector3((i/3-2)*1.4f,.1f,0);i++;
            target.transform.position=p;
        }
    }
    void OnDestroy(){if(Instance==this)Instance=null;}
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        panel=new Rect(16,NorthPoleGui.Height-318,370,302);
        if(NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.F))
        {
            var closest=Sites.OrderBy(s=>(s.transform.position-Player.transform.position).sqrMagnitude).First();
            if(closest.CanInteract){Selected=closest;selectedIgloo=0;}
        }
    }
    public void Select(FortBaseSite site){Selected=site;selectedIgloo=0;}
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
        return Instance!=null&&Instance.panel.Contains(NorthPoleGui.Pointer);
    }
    static void MakeMarker(Transform site,NorthPoleBaseKit kit)
    {
        var ring=new GameObject("Fort boundary marker").AddComponent<LineRenderer>();ring.transform.SetParent(site,false);
        ring.useWorldSpace=false;ring.loop=true;ring.widthMultiplier=.07f;ring.positionCount=64;ring.sharedMaterial=kit.marker;
        for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;ring.SetPosition(i,new Vector3(Mathf.Sin(a)*8,.06f,Mathf.Cos(a)*8));}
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
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Sites==null)return;
        if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold};copy=new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=14};}
        GUI.Box(panel,GUIContent.none);GUILayout.BeginArea(new Rect(panel.x+14,panel.y+10,panel.width-28,panel.height-20));
        GUILayout.Label("NORTH POLE OUTPOSTS",title);
        if(Selected==null)
        {
            GUILayout.Label("Find an amber flag and press F to select a base site.",copy);
            foreach(var site in Sites)GUILayout.Label(site.siteName+" — "+Mathf.RoundToInt(Vector3.Distance(Player.transform.position,site.transform.position))+" m",copy);
            GUILayout.Space(8);GUILayout.Label("Each site supports four igloos, roof cannons, and a circular snow fort. An elf builds every upgrade.",copy);
        }
        else
        {
            var site=Selected;GUILayout.Label(site.siteName+"   •   Igloos "+site.IglooCount+" / 4",copy);
            if(!site.CanInteract)GUILayout.Label("Return to this site to order construction. Press F near another flag to switch.",copy);
            else GUILayout.Label(site.Worker!=null?site.Worker.Activity:"An elf will arrive with your first build order.",copy);
            GUI.enabled=site.CanInteract&&!site.Busy&&site.IglooCount<4&&(site.IglooCount==0||site.HasWalls);
            if(GUILayout.Button(site.IglooCount==0?"Build first igloo  •  8 seconds":"Add next corner igloo  •  8 seconds",GUILayout.Height(30)))site.BuildIgloo();
            GUI.enabled=site.CanInteract&&!site.Busy&&site.IglooCount>0&&!site.HasWalls;
            if(GUILayout.Button("Build circular fort walls  •  12 seconds",GUILayout.Height(30)))site.BuildWalls();
            GUI.enabled=true;
            if(site.IglooCount>0)
            {
                selectedIgloo=Mathf.Clamp(selectedIgloo,0,site.IglooCount-1);
                GUILayout.BeginHorizontal();GUILayout.Label("Upgrade igloo:");
                for(int i=0;i<site.IglooCount;i++){if(GUILayout.Toggle(selectedIgloo==i,(i+1).ToString(),"Button"))selectedIgloo=i;}
                GUILayout.EndHorizontal();
                GUI.enabled=site.CanInteract&&!site.Busy&&!site.HasCannon(selectedIgloo);
                if(GUILayout.Button(site.HasCannon(selectedIgloo)?"Cannon installed":"Install roof cannon  •  6 seconds",GUILayout.Height(30)))site.UpgradeCannon(selectedIgloo);
            }
            GUI.enabled=true;
            if(site.Busy)GUILayout.Label(site.JobName+"  "+Mathf.RoundToInt(site.Progress*100)+"%",copy);
            else if(site.IglooCount>0&&!site.HasWalls)GUILayout.Label("Build the walls to unlock three more igloo corners.",copy);
        }
        GUILayout.EndArea();GUI.enabled=true;
    }
}

