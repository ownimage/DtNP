using System.Collections.Generic;
using UnityEngine;

// Chunky stone masonry, timber mine mouths and a deliberately eccentric press.
public sealed class DarkElfStructure : MonoBehaviour
{
    public enum Kind { StoneMine,CoalMine,SnowmanPress }
    public Kind Type { get; private set; }
    public bool Complete => emergence!=null?emergence.Complete:reveal!=null&&reveal.Complete;
    public Transform Output { get; private set; }
    public string ProductionStatus { get; set; } = "";
    public Vector3 WorkPoint => SnowmanEnemyGame.Ground(transform.TransformPoint(Vector3.back*4.4f));
    // Construction stays outside the rotating emergence. Mining uses the
    // completed mine's working face instead of the old shared 4.4m offset.
    // Coal is worked at its east rock bank, clear of the empty south rail apron.
    public Vector3 MiningTarget
    {
        get
        {
            var box=GetComponentInChildren<BoxCollider>();
            if(box==null)return transform.position+MiningOutward*2;
            var local=box.center+(Type==Kind.CoalMine?new Vector3(box.size.x*.5f,0,.5f):new Vector3(0,0,-box.size.z*.5f));
            var point=box.transform.TransformPoint(local);point.y=transform.position.y;return point;
        }
    }
    Vector3 MiningOutward => transform.TransformDirection(Type==Kind.CoalMine?Vector3.right:Vector3.back);
    public Vector3 MiningPoint => SnowmanEnemyGame.Ground(MiningTarget+MiningOutward*(Type==Kind.CoalMine?.65f:.85f));
    ConstructionReveal reveal;
    BuildingEmergence emergence;
    readonly List<Material> materials=new List<Material>();
    readonly List<Transform> smoke=new List<Transform>();
    Transform ram,wheel;
    SnowmanFactoryMachine factory;
    bool powered;
    float phase,stamp;
    Material stone,timber,metal,brass,snow,coal,fire;
    public static DarkElfStructure Create(Kind kind,Vector3 position) => Create(kind,position,Quaternion.identity);
    public static DarkElfStructure Create(Kind kind,Vector3 position,Quaternion rotation)
    {
        var root=new GameObject(kind==Kind.StoneMine?"Dark Elf stone mine":kind==Kind.CoalMine?"Dark Elf coal mine":"Coal-powered snowman press");
        root.transform.position=SnowmanEnemyGame.Ground(position);root.transform.rotation=rotation;
        var structure=root.AddComponent<DarkElfStructure>();structure.Type=kind;structure.BuildVisual();return structure;
    }
    public void AddWhiteFoundation(float radius,float height,Vector2 center,float top)
    {
        transform.position=new Vector3(transform.position.x,top,transform.position.z);
        var pad=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pad.name="White levelling foundation";pad.transform.SetParent(transform,false);
        pad.transform.localPosition=new Vector3(center.x,-height*.5f,center.y);pad.transform.localScale=new Vector3(radius*2,height*.5f,radius*2);
        var rounded=pad.GetComponent<Collider>();rounded.enabled=false;Destroy(rounded);
        pad.AddComponent<MeshCollider>().sharedMesh=pad.GetComponent<MeshFilter>().sharedMesh;
        pad.GetComponent<Renderer>().sharedMaterial=Material("White foundation",new Color(.94f,.97f,1));
        Output.localPosition=Vector3.back*Mathf.Max(4.9f,radius-center.y+.9f);
    }
    Material Material(string name,Color color)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=color};materials.Add(m);return m;
    }
    Transform Piece(string name,PrimitiveType type,Vector3 at,Vector3 size,Material material,bool solid=true,Transform parent=null)
    {
        var item=GameObject.CreatePrimitive(type);item.name=name;item.transform.SetParent(parent!=null?parent:transform,false);
        item.transform.localPosition=at;item.transform.localScale=size;
        item.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid)item.GetComponent<Collider>().isTrigger=true;return item.transform;
    }
    void BuildVisual()
    {
        string resource=Type==Kind.StoneMine?"Buildings/StoneMine":Type==Kind.CoalMine?"Buildings/CoalMine":"Buildings/SnowmanFactory";
        var prefab=resource!=null?Resources.Load<GameObject>(resource):null;
        if(prefab!=null)
        {
            var model=Instantiate(prefab,transform,false);
            factory=model.GetComponent<SnowmanFactoryMachine>();
            Output=new GameObject(Type==Kind.SnowmanPress?"Snowman output":"Mine output").transform;Output.SetParent(transform,false);Output.localPosition=Vector3.back*(Type==Kind.SnowmanPress?4.9f:5.2f);
            emergence=gameObject.AddComponent<BuildingEmergence>();emergence.Begin(model.transform);return;
        }
        if(Type==Kind.StoneMine)Debug.LogError("Stone mine mesh missing: run Import Stone Mine.");
        stone=Material("Cold grey masonry",new Color(.34f,.4f,.43f));timber=Material("Dark timber",new Color(.26f,.12f,.055f));
        metal=Material("Iron machinery",new Color(.13f,.18f,.21f));brass=Material("Warm brass",new Color(.65f,.4f,.13f));
        snow=Material("Packed snow",new Color(.88f,.96f,1));coal=Material("Coal and mine darkness",new Color(.025f,.032f,.04f));fire=Material("Boiler glow",new Color(1,.3f,.04f));
        fire.EnableKeyword("_EMISSION");fire.SetColor("_EmissionColor",new Color(2,.35f,.02f));
        if(Type==Kind.SnowmanPress)MakePress();else MakeMine();
        Output=new GameObject("Snowman output").transform;Output.SetParent(transform,false);Output.localPosition=new Vector3(0,0,Type==Kind.SnowmanPress?-3.1f:-5.2f);
        reveal=gameObject.AddComponent<ConstructionReveal>();reveal.Begin();
    }
    void MakeMine()
    {
        Piece("Rock plinth",PrimitiveType.Cube,new Vector3(0,.2f,0),new Vector3(5,.4f,4),stone);
        Piece("Dark mine opening",PrimitiveType.Cube,new Vector3(0,1.3f,1),new Vector3(2.8f,2.4f,.4f),coal);
        for(int side=-1;side<=1;side+=2)
        {
            Piece("Timber pit prop",PrimitiveType.Cube,new Vector3(side*1.35f,1.35f,-.7f),new Vector3(.35f,2.7f,.4f),timber);
            for(int level=0;level<4;level++)Piece("Rough stone wall",PrimitiveType.Cube,new Vector3(side*1.85f,.55f+level*.7f,.4f),new Vector3(.85f,.65f,2.7f),stone);
            Piece("Cart rail",PrimitiveType.Cube,new Vector3(side*.5f,.47f,-.7f),new Vector3(.09f,.1f,3.3f),metal,false);
        }
        Piece("Mine lintel",PrimitiveType.Cube,new Vector3(0,2.8f,-.7f),new Vector3(3.2f,.4f,.5f),timber);
        for(int i=0;i<5;i++)
        {
            var rock=Piece("Rocky roof",PrimitiveType.Sphere,new Vector3((i-2)*.85f,2.8f+(.5f-Mathf.Abs(i-2)*.18f),.4f),new Vector3(1.4f,1.1f,2.7f),stone);
            rock.localRotation=Quaternion.Euler(i*12,i*27,0);
        }
        Piece("Minecart",PrimitiveType.Cube,new Vector3(0,.85f,-.8f),new Vector3(1.05f,.65f,1.15f),metal);
        for(int i=0;i<5;i++)Piece(Type==Kind.CoalMine?"Coal in cart":"Stone in cart",PrimitiveType.Sphere,new Vector3((i%2-.5f)*.4f,1.23f+(i%3)*.08f,-.8f+(i/2-1)*.3f),Vector3.one*.5f,Type==Kind.CoalMine?coal:stone,false);
        Piece("Mine sign board",PrimitiveType.Cube,new Vector3(0,3.55f,-1),new Vector3(2.3f,.55f,.16f),timber,false);
        Piece(Type==Kind.CoalMine?"Coal sign emblem":"Stone sign emblem",PrimitiveType.Sphere,new Vector3(0,3.55f,-1.13f),new Vector3(.38f,.32f,.12f),Type==Kind.CoalMine?coal:snow,false);
    }
    void MakePress()
    {
        Piece("Stone press foundation",PrimitiveType.Cube,new Vector3(0,.23f,0),new Vector3(6,.46f,4.6f),stone);
        for(int side=-1;side<=1;side+=2)
        {
            for(int row=0;row<6;row++)Piece("Press masonry tower",PrimitiveType.Cube,new Vector3(side*2.15f,.85f+row*.65f,.4f),new Vector3(.9f,.6f,1.4f),stone);
            Piece("Brass piston guide",PrimitiveType.Cylinder,new Vector3(side*1.25f,2.6f,.4f),new Vector3(.16f,1.6f,.16f),brass,false);
        }
        Piece("Stone arch crossbeam",PrimitiveType.Cube,new Vector3(0,4.45f,.4f),new Vector3(5.2f,.7f,1.6f),stone);
        ram=new GameObject("Moving snowman stamp").transform;ram.SetParent(transform,false);ram.localPosition=new Vector3(0,3.6f,.35f);
        Piece("Brass ram shaft",PrimitiveType.Cylinder,new Vector3(0,.5f,0),new Vector3(.36f,.9f,.36f),brass,false,ram);
        Piece("Iron stamp plate",PrimitiveType.Cube,Vector3.zero,new Vector3(3,.3f,1.6f),metal,false,ram);
        Piece("Snowman outlet chute",PrimitiveType.Cube,new Vector3(0,.1f,-2.05f),new Vector3(1.8f,.12f,2.8f),metal,false);
        Piece("Lower mould tray",PrimitiveType.Cube,new Vector3(0,.65f,.25f),new Vector3(3.4f,.4f,2.2f),metal);
        for(int i=0;i<3;i++)Piece("Snowman mould ball",PrimitiveType.Sphere,new Vector3(0,1.2f+i*.65f,.1f),Vector3.one*(1.1f-i*.2f),snow,false);
        Piece("Snow hopper",PrimitiveType.Cube,new Vector3(0,5.1f,1),new Vector3(2.8f,.8f,2.1f),timber);
        Piece("Snow in hopper",PrimitiveType.Sphere,new Vector3(0,5.5f,1),new Vector3(2.5f,.5f,1.8f),snow,false);
        Piece("Coal furnace",PrimitiveType.Cube,new Vector3(3.35f,.9f,.4f),new Vector3(1.8f,1.8f,2),stone);
        Piece("Glowing firebox",PrimitiveType.Cube,new Vector3(3.35f,.65f,-.64f),new Vector3(.95f,.65f,.12f),fire,false);
        for(int i=0;i<5;i++)Piece("Firebox iron bars",PrimitiveType.Cube,new Vector3(2.95f+i*.2f,.65f,-.74f),new Vector3(.06f,.75f,.08f),metal,false);
        Piece("Brass boiler",PrimitiveType.Cylinder,new Vector3(3.35f,2,.4f),new Vector3(1.6f,.7f,1.6f),brass);
        Piece("Crooked chimney",PrimitiveType.Cylinder,new Vector3(3.5f,3.8f,.4f),new Vector3(.45f,1.2f,.45f),metal);
        var elbow=Piece("Chimney elbow",PrimitiveType.Cylinder,new Vector3(3.7f,4.85f,.4f),new Vector3(.5f,.35f,.5f),metal);elbow.localRotation=Quaternion.Euler(0,0,-35);
        wheel=new GameObject("Spinning flywheel").transform;wheel.SetParent(transform,false);wheel.localPosition=new Vector3(-2.9f,1.8f,-.9f);
        var rim=Piece("Flywheel rim",PrimitiveType.Cylinder,Vector3.zero,new Vector3(1.9f,.11f,1.9f),brass,false,wheel);rim.localRotation=Quaternion.Euler(90,0,0);
        for(int i=0;i<6;i++){var spoke=Piece("Flywheel spoke",PrimitiveType.Cube,Vector3.zero,new Vector3(1.75f,.12f,.26f),metal,false,wheel);spoke.localRotation=Quaternion.Euler(0,0,i*30);}
        Piece("Flywheel hub",PrimitiveType.Sphere,new Vector3(0,0,-.22f),Vector3.one*.45f,brass,false,wheel);
        Piece("Coal bunker",PrimitiveType.Cube,new Vector3(4.1f,.35f,-1.4f),new Vector3(1.4f,.6f,1.4f),timber);
        for(int i=0;i<6;i++)Piece("Fuel coal",PrimitiveType.Sphere,new Vector3(3.8f+(i%3)*.25f,.7f+(i/3)*.15f,-1.4f),Vector3.one*.4f,coal,false);
    }
    public void Reveal(float progress){if(emergence!=null)emergence.Reveal(progress);else reveal.Reveal(progress);}
    public void SetPowered(bool value){powered=value;foreach(var puff in smoke)puff.gameObject.SetActive(value);}
    public void SetProductionProgress(float progress){if(factory!=null)factory.SetProduction(progress,powered);}
    public void Stamp(){stamp=1;if(factory!=null)factory.Produced();}
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if(factory!=null||!Complete||Type!=Kind.SnowmanPress||SnowmanEnemyGame.Instance==null||SnowmanEnemyGame.Instance.EnemiesPaused)return;
        if(!powered)return;
        phase+=Time.deltaTime;stamp=Mathf.Max(0,stamp-Time.deltaTime);
        wheel.Rotate(0,0,Time.deltaTime*160,Space.Self);
        ram.localPosition=new Vector3(0,3.6f-Mathf.Abs(Mathf.Sin(phase*2.4f))*(stamp>0?1.1f:.35f),.35f);
        if(smoke.Count==0)for(int i=0;i<6;i++)smoke.Add(Piece("Chimney steam",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.3f,snow,false));
        for(int i=0;i<smoke.Count;i++)
        {
            float t=Mathf.Repeat(phase*.45f+i/(float)smoke.Count,1);
            smoke[i].localPosition=new Vector3(3.8f+t*.7f,5.1f+t*2,.4f+Mathf.Sin(i+phase)*.15f);
            smoke[i].localScale=Vector3.one*(.25f+t*.5f);
        }
    }
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Camera.main==null)return;var p=NorthPoleGui.WorldToScreenPoint(Camera.main,transform.position+Vector3.up*(Type==Kind.SnowmanPress?6:emergence!=null?4.7f:4));
        if(p.z<0||p.x<0||p.x>NorthPoleGui.Width||p.y<0||p.y>NorthPoleGui.Height)return;
        string name=Type==Kind.StoneMine?"Stone mine":Type==Kind.CoalMine?"Coal mine":"Coal-powered snowman press";
        GUI.Box(new Rect(p.x-165,NorthPoleGui.Height-p.y,330,Type==Kind.SnowmanPress&&ProductionStatus.Length>0?52:22),
            name+(Complete?"":" — building")+(Type==Kind.SnowmanPress&&ProductionStatus.Length>0?"\n"+ProductionStatus:""),new GUIStyle(GUI.skin.box){wordWrap=true});
    }
    void OnDestroy(){foreach(var material in materials)if(material!=null)Destroy(material);}
}
