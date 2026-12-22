using System.Collections.Generic;
using UnityEngine;

// Independent carrot-snowman portals. Class name retained to preserve references.
public sealed class TopHatSnowmanSpawns : MonoBehaviour
{
    static TopHatSnowmanSpawns fallback;
    public static TopHatSnowmanSpawns Instance { get => NorthPoleNetwork.Active && NorthPoleTeam.Local != null ? NorthPoleTeam.Local.Portals ?? fallback : fallback; private set => fallback = value; }
    public const int MaximumPoints=12;
    public const int MaximumPopulation=500;
    int pointCount=3,populationLimit=14,serial;
    float interval=20;
    SnowmanEnemyGame game;
    GameObject prefab;
    readonly List<Transform> points=new List<Transform>();
    readonly List<float> clocks=new List<float>();
    readonly List<SnowmanEnemy> enemies=new List<SnowmanEnemy>();
    GameObject stonePrefab;
    bool playerMode;
    public IReadOnlyList<Transform> Points => points;
    public int AliveCount { get { enemies.RemoveAll(e=>e==null);return enemies.Count; } }
    public int PointCount {get=>pointCount;set {int n=Mathf.Clamp(value,0,MaximumPoints);if(playerMode && n>points.Count)return;if(n==pointCount)return;pointCount=n;if(game!=null)RebuildPoints();}}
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
        stonePrefab=Resources.Load<GameObject>("Buildings/StoneSnowman");
        if(stonePrefab==null){Debug.LogError("Stone snowman spawn prefab missing: run Import Stone Snowman Spawn Point.");return;}
        if(NorthPoleHome.DwarfIsPlayerControlled)ConfigurePlayerMode();else RebuildPoints();
    }
    void RebuildPoints()
    {
        while(points.Count>pointCount){int i=points.Count-1;points[i].GetComponent<StoneSnowmanSpawn>().Release();points[i].gameObject.SetActive(false);Destroy(points[i].gameObject);points.RemoveAt(i);clocks.RemoveAt(i);}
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
                // Reserve the full statue footprint and front approach, not just
                // the small actor capsule. Never clear trees to make room.
                if(!ClearSite(candidate))continue;
                bool near=false;foreach(var other in points)if(Vector3.Distance(candidate,other.position)<18)near=true;
                if(near)continue;position=candidate;found=true;break;
            }
            if(!found){Debug.LogWarning("No clear portal spawn patch found for point "+(i+1));break;}
            var point=Instantiate(stonePrefab,position-Vector3.up*.24f,Quaternion.LookRotation(-Vector3.ProjectOnPlane(position,Vector3.up).normalized),transform).transform;
            point.name="Stone carrot snowman spawn point "+(i+1);point.gameObject.AddComponent<StoneSnowmanSpawn>();
            points.Add(point);clocks.Add(0);
            Physics.SyncTransforms();
        }
    }
    public void ConfigurePlayerMode()
    {
        if(playerMode)return;
        playerMode=true;pointCount=0;RebuildPoints();
    }
    public bool AddPlayerPoint(Vector3 position) => AddPlayerPoint(position,Quaternion.identity);
    public bool AddPlayerPoint(Vector3 position,Quaternion rotation)
    {
        ConfigurePlayerMode();
        if(stonePrefab==null||points.Count>=MaximumPoints)return false;
        var point=Instantiate(stonePrefab,SnowmanEnemyGame.Ground(position)-Vector3.up*.12f,rotation,transform).transform;
        point.name="Player stone snowman spawn point "+(points.Count+1);
        point.gameObject.AddComponent<StoneSnowmanSpawn>();points.Add(point);clocks.Add(0);pointCount=points.Count;
        Physics.SyncTransforms();return true;
    }
    public static bool Clear(Vector3 p)=>!Physics.CheckCapsule(p+Vector3.up*.65f,p+Vector3.up*1.8f,.68f,~(1<<2),QueryTriggerInteraction.Ignore);
    static bool ClearSite(Vector3 p)
    {
        // The landscape is the only permitted overlap under the statue.
        foreach(var c in Physics.OverlapBox(p+Vector3.up*4.5f,new Vector3(6,4.7f,6),Quaternion.identity,~(1<<2),QueryTriggerInteraction.Ignore))
            if(c.GetComponent<NorthPoleLandscape>()==null)return false;
        float y=SnowmanEnemyGame.Ground(p).y;
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            if(Mathf.Abs(SnowmanEnemyGame.Ground(p+new Vector3(x*6,0,z*6)).y-y)>.35f)return false;
        return true;
    }
    public bool TrySpawnAt(int index)
    {
        if(game==null||game.EnemiesPaused||prefab==null||index<0||index>=points.Count||AliveCount>=PopulationLimit)return false;
        var spawn=points[index].GetComponent<StoneSnowmanSpawn>();
        if(!spawn.CanBegin(game))return false;
        var actor=Instantiate(prefab,spawn.Centre-Vector3.up*3,points[index].rotation,transform);
        actor.name="Portal carrot snowman "+(++serial);
        foreach(var part in actor.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;
        var input=actor.GetComponent<SnowmanPlayer>();if(input!=null)input.enabled=false;
        if(actor.GetComponent<SnowmanTarget>()==null)actor.AddComponent<SnowmanTarget>();
        var cc=actor.GetComponent<CharacterController>();cc.enabled=true;cc.minMoveDistance=0;
        var enemy=actor.AddComponent<SnowmanEnemy>();enemy.Initialize(game,-1,((serial*307)%500+.5f)/500);
        enemies.Add(enemy);actor.SetActive(true);spawn.Begin(enemy,game);return true;
    }
    public void Tick(float dt)
    {
        if(game==null||game.EnemiesPaused||prefab==null)return;
        for(int i=0;i<points.Count;i++)
        {
            points[i].GetComponent<StoneSnowmanSpawn>().Tick(dt);
            clocks[i]=Mathf.Min(SpawnInterval,clocks[i]+Mathf.Max(0,dt));
            if(clocks[i]<SpawnInterval)continue;
            if(TrySpawnAt(i))clocks[i]=0;
        }
    }
    void Update(){if(NorthPoleHome.DwarfIsPlayerControlled)ConfigurePlayerMode();if (NorthPoleHome.IsPaused) return; Tick(Time.deltaTime);}
    void OnDestroy(){if(Instance==this)Instance=null;}
}
