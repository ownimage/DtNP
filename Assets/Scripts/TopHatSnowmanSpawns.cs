using System.Collections.Generic;
using UnityEngine;

// Independent carrot-snowman portals. Class name retained to preserve references.
public sealed class TopHatSnowmanSpawns : MonoBehaviour
{
    public static TopHatSnowmanSpawns Instance { get; private set; }
    public const int MaximumPoints=12;
    public const int MaximumPopulation=500;
    int pointCount=3,populationLimit=14,serial;
    float interval=20;
    SnowmanEnemyGame game;
    GameObject prefab;
    readonly List<Transform> points=new List<Transform>();
    readonly List<float> clocks=new List<float>();
    readonly List<SnowmanEnemy> enemies=new List<SnowmanEnemy>();
    Material portalMaterial;
    public IReadOnlyList<Transform> Points => points;
    public int AliveCount { get { enemies.RemoveAll(e=>e==null);return enemies.Count; } }
    public int PointCount {get=>pointCount;set {int n=Mathf.Clamp(value,0,MaximumPoints);if(n==pointCount)return;pointCount=n;if(game!=null)RebuildPoints();}}
    public float SpawnInterval {get=>interval;set=>interval=Mathf.Clamp(value,1,60);}
    public int PopulationLimit
    {
        get=>populationLimit;
        set
        {
            populationLimit=Mathf.Clamp(value,0,MaximumPopulation);enemies.RemoveAll(e=>e==null);
            while(enemies.Count>populationLimit){var last=enemies[enemies.Count-1];enemies.RemoveAt(enemies.Count-1);last.gameObject.SetActive(false);Destroy(last.gameObject);}
        }
    }
    public void Initialize(SnowmanEnemyGame encounter)
    {
        Instance=this;game=encounter;prefab=Resources.Load<GameObject>("Enemies/TexturedSnowman");
        if(prefab==null){Debug.LogError("Portal textured snowman prefab missing: run Import Textured Snowman.");return;}
        RebuildPoints();
    }
    void RebuildPoints()
    {
        while(points.Count>pointCount){int i=points.Count-1;Destroy(points[i].gameObject);points.RemoveAt(i);clocks.RemoveAt(i);}
        while(points.Count<pointCount)
        {
            int i=points.Count;float angle=(i*137.50776f+30)*Mathf.Deg2Rad;
            Vector3 desired=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(42+(i%3)*10);
            Vector3 position=SnowmanEnemyGame.Ground(desired);
            // Search for a naturally clear patch; do not erase harvestable trees.
            bool found=false;
            for(int attempt=0;attempt<400;attempt++)
            {
                float a=attempt*137.50776f*Mathf.Deg2Rad,r=Mathf.Sqrt(attempt)*1.4f;
                Vector3 candidate=SnowmanEnemyGame.Ground(desired+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*r)+Vector3.up*.12f;
                if(!Clear(candidate))continue;
                bool near=false;foreach(var other in points)if(Vector3.Distance(candidate,other.position)<6)near=true;
                if(near)continue;position=candidate;found=true;break;
            }
            if(!found){Debug.LogWarning("No clear portal spawn patch found for point "+(i+1));break;}
            var point=new GameObject("Carrot snowman spawn point "+(i+1)).transform;point.SetParent(transform,false);point.position=position;
            var marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);marker.name="Amber carrot snowman portal";marker.transform.SetParent(point,false);marker.transform.localScale=new Vector3(2.4f,.035f,2.4f);marker.layer=2;
            Destroy(marker.GetComponent<Collider>());
            if(portalMaterial==null){portalMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));portalMaterial.color=new Color(1,.4f,.05f);}
            marker.GetComponent<Renderer>().sharedMaterial=portalMaterial;
            points.Add(point);clocks.Add(0);
        }
    }
    public static bool Clear(Vector3 p)=>!Physics.CheckCapsule(p+Vector3.up*.65f,p+Vector3.up*1.8f,.68f,~(1<<2),QueryTriggerInteraction.Ignore);
    public bool TrySpawnAt(int index)
    {
        if(game==null||game.EnemiesPaused||prefab==null||index<0||index>=points.Count||AliveCount>=PopulationLimit)return false;
        Vector3 p=SnowmanEnemyGame.Ground(points[index].position)+Vector3.up*.12f;
        if(Vector3.Distance(p,game.Player.transform.position)<8||!Clear(p))return false;
        var actor=Instantiate(prefab,p,Quaternion.LookRotation(-Vector3.ProjectOnPlane(p,Vector3.up).normalized),transform);
        actor.name="Portal carrot snowman "+(++serial);
        foreach(var part in actor.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
        var input=actor.GetComponent<SnowmanPlayer>();if(input!=null)input.enabled=false;
        if(actor.GetComponent<SnowmanTarget>()==null)actor.AddComponent<SnowmanTarget>();
        var cc=actor.GetComponent<CharacterController>();cc.enabled=true;cc.minMoveDistance=0;
        var enemy=actor.AddComponent<SnowmanEnemy>();enemy.Initialize(game,-1,((serial*307)%500+.5f)/500);
        enemies.Add(enemy);actor.SetActive(true);return true;
    }
    public void Tick(float dt)
    {
        if(game==null||game.EnemiesPaused||prefab==null)return;
        for(int i=0;i<points.Count;i++)
        {
            clocks[i]=Mathf.Min(SpawnInterval,clocks[i]+Mathf.Max(0,dt));
            if(clocks[i]<SpawnInterval)continue;
            if(TrySpawnAt(i))clocks[i]=0;
        }
    }
    void Update(){if (NorthPoleHome.IsPaused) return; Tick(Time.deltaTime);}
    void OnDestroy(){if(Instance==this)Instance=null;if(portalMaterial!=null)Destroy(portalMaterial);}
}
