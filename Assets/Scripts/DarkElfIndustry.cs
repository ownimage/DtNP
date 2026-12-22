using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The imported Evil Dwarf plays the protected Dark Elf antagonist.
[RequireComponent(typeof(CharacterController))]
public sealed class DarkElfIndustry : MonoBehaviour
{
    public const int StoneMineWood=30,CoalMineWood=40,PressStone=40,PressCoal=20,CoalPerSnowman=2;
    public const float RunSpeed=7,ChopSeconds=2.5f,MineSeconds=5,BuildMineSeconds=8,BuildPressSeconds=12;
    static DarkElfIndustry fallback;
    public static DarkElfIndustry Instance { get => NorthPoleNetwork.Active && NorthPoleTeam.Local != null ? NorthPoleTeam.Local.Dwarf ?? fallback : fallback; private set => fallback = value; }
    public enum Task { GatherWood,BuildStoneMine,MineStone,BuildCoalMine,MineCoal,BuildPress,FuelPress }
    public Task CurrentTask { get; private set; }
    public int Wood { get; private set; }
    public int Stone { get; private set; }
    public int Coal { get; private set; }
    public int TreesCut { get; private set; }
    public int SnowmenMade { get; private set; }
    public bool Evading { get; private set; }
    public float Progress { get; private set; }
    public float MovementSpeed => navigator!=null?navigator.Speed:0;
    public DarkElfStructure StoneMine { get; private set; }
    public DarkElfStructure CoalMine { get; private set; }
    public DarkElfStructure Press { get; private set; }
    public readonly List<string> History=new List<string>();
    public static readonly Vector3 StoneSite=new Vector3(25,0,8),CoalSite=new Vector3(25,0,-24),PressSite=new Vector3(0,0,28);
    public const float PressClearingRadius=14,PressExitHalfWidth=6;
    public string Activity => NorthPoleHome.PlayingEvilDwarf?"Player controlled - move and hold R to chop":Evading?"Running away from Santa":CurrentTask==Task.GatherWood?"Cutting trees for 70 wood":CurrentTask==Task.BuildStoneMine?"Building stone mine":CurrentTask==Task.MineStone?"Mining 40 stone":CurrentTask==Task.BuildCoalMine?"Building coal mine":CurrentTask==Task.MineCoal?"Mining 20 coal":(CurrentTask==Task.BuildPress?"Building snowman press":"Mining coal to fuel the press");
    SnowmanEnemyGame game;
    CharacterController body;
    DarkElfNavigator navigator;
    Animator animator;
    HarvestableTree tree;
    Vector3 treeApproach,fleeGoal;
    readonly HashSet<HarvestableTree> rejected=new HashSet<HarvestableTree>();
    float retryAt,elapsed,pressClock,evadeUntil,commitUntil;
    Vector3 territory;
    bool working;
    Vector2 statusScroll;
    public static void Begin(SnowmanEnemyGame encounter)
    {
        if(Instance!=null)return;
        var prefab=Resources.Load<GameObject>("Enemies/DarkElf");
        if(prefab==null){Debug.LogError("Dark Elf prefab missing: run Build Dark Elf Industry Assets.");return;}
        var root=Instantiate(prefab,SnowmanEnemyGame.Ground(new Vector3(8,0,-5))+Vector3.up*.1f,Quaternion.identity);
        root.transform.localScale*=2.55f/1.8f;
        root.name="Dark Elf";root.GetComponent<DarkElfIndustry>().Initialize(encounter);
    }
    void Awake(){Instance=this;body=GetComponent<CharacterController>();animator=GetComponentInChildren<Animator>();navigator=new DarkElfNavigator(transform,body);}
    internal void ConfigureEncounter(SnowmanEnemyGame encounter) { game = encounter; }
    public void Initialize(SnowmanEnemyGame encounter)
    {
        game=encounter;territory=transform.position;
        gameObject.AddComponent<DwarfHealth>();gameObject.AddComponent<DwarfAxe>();
        gameObject.AddComponent<EvilDwarfBuilding>();
        ClearBuildingTrees();
        foreach(var actor in FindObjectsByType<CharacterController>())if(actor!=body)Physics.IgnoreCollision(body,actor);
        History.Add("Started: wood 0, stone 0, coal 0");
    }
    static void ClearBuildingTrees()
    {
        // Include mature foliage and branch-collider extents, not just trunks.
        // Keep the factory apron and its southbound lane permanently tree-free.
        var treeRoots=FindObjectsByType<CapsuleCollider>().Where(c=>c.name.Contains("Pine")).Select(c=>c.transform)
            .Concat(FindObjectsByType<NorthPoleTreeType>().Select(t=>t.transform)).Distinct();
        foreach(var trunk in treeRoots)
        {
            if(!trunk.name.Contains("Pine"))continue;
            var bounds=new Bounds(trunk.transform.position,Vector3.zero);
            foreach(var part in trunk.GetComponentsInChildren<Renderer>())bounds.Encapsulate(part.bounds);
            foreach(var part in trunk.GetComponentsInChildren<Collider>())if(part.enabled)bounds.Encapsulate(part.bounds);
            float nearX=Mathf.Clamp(PressSite.x,bounds.min.x,bounds.max.x);
            float nearZ=Mathf.Clamp(PressSite.z,bounds.min.z,bounds.max.z);
            bool apron=new Vector2(nearX-PressSite.x,nearZ-PressSite.z).sqrMagnitude<=PressClearingRadius*PressClearingRadius;
            bool lane=bounds.max.x>=PressSite.x-PressExitHalfWidth&&bounds.min.x<=PressSite.x+PressExitHalfWidth&&bounds.max.z>=-5&&bounds.min.z<=PressSite.z;
            bool mine=new[]{StoneSite,CoalSite}.Any(p=>Vector3.ProjectOnPlane(trunk.transform.position-p,Vector3.up).magnitude<5);
            if(apron||lane||mine)trunk.gameObject.SetActive(false);
        }
        Physics.SyncTransforms();
    }
    void Update(){if (NorthPoleHome.IsPaused) return; Tick(Time.deltaTime);}
    public void Tick(float dt)
    {
        if(!NorthPoleMatch.CanChange||GetComponent<DwarfHealth>()?.IsDead==true||game==null)return;
        if(NorthPoleNetwork.IsClient)return;
        if(NorthPoleTeam.PlayerDwarf(this)){TickPlayer(dt);return;}
        if(game.Player==null)return;
        elapsed+=dt;working=false;
        if(game.EnemiesPaused){navigator.Stand(dt);Animate();return;}
        RunPress(dt);
        var away=Vector3.ProjectOnPlane(transform.position-game.Player.transform.position,Vector3.up);
        if(away.magnitude<3.2f)GetComponent<DwarfAxe>()?.TryAttack();
        if(GetComponent<DwarfAxe>()?.Attacking==true){navigator.Stand(dt);working=true;Animate();return;}
        if(away.magnitude<10&&!Evading&&elapsed>=commitUntil){Evading=true;evadeUntil=elapsed+2;fleeGoal=EscapeGoal(away);}
        if(Evading)
        {
            if(away.magnitude>=16||elapsed>=evadeUntil){Evading=false;commitUntil=elapsed+4;if(tree!=null)navigator.SetWorkTree(tree);}
            else
            {
                navigator.ReleaseWorkTreeWhenClear();
                if(navigator.MoveTo(fleeGoal,dt,5.5f)||navigator.Failed)fleeGoal=EscapeGoal(away);
                Animate();return;
            }
        }
        switch(CurrentTask)
        {
            case Task.GatherWood:
                GatherWood(dt);break;
            case Task.BuildStoneMine:
                if(StoneMine==null&&Wood>=StoneMineWood){Wood-=StoneMineWood;StoneMine=DarkElfStructure.Create(DarkElfStructure.Kind.StoneMine,StoneSite);History.Add("Spent 30 wood on stone mine");}
                if(Build(StoneMine,BuildMineSeconds,dt)){CurrentTask=Task.MineStone;History.Add("Stone mine complete");}break;
            case Task.MineStone:
                if(Mine(StoneMine,dt)){Stone+=10;History.Add("Mined 10 stone");if(Stone>=PressStone)CurrentTask=Task.BuildCoalMine;}break;
            case Task.BuildCoalMine:
                if(CoalMine==null&&Wood>=CoalMineWood){Wood-=CoalMineWood;CoalMine=DarkElfStructure.Create(DarkElfStructure.Kind.CoalMine,CoalSite);History.Add("Spent 40 wood on coal mine");}
                if(Build(CoalMine,BuildMineSeconds,dt)){CurrentTask=Task.MineCoal;History.Add("Coal mine complete");}break;
            case Task.MineCoal:
                if(Mine(CoalMine,dt)){Coal+=5;History.Add("Mined 5 coal");if(Coal>=PressCoal)CurrentTask=Task.BuildPress;}break;
            case Task.BuildPress:
                if(Press==null&&Stone>=PressStone&&Coal>=PressCoal){ClearBuildingTrees();Stone-=PressStone;Coal-=PressCoal;Press=DarkElfStructure.Create(DarkElfStructure.Kind.SnowmanPress,PressSite);History.Add("Spent 40 stone and 20 coal on press");}
                if(Build(Press,BuildPressSeconds,dt)){game.RegisterPress(Press.Output);CurrentTask=Task.FuelPress;History.Add("Coal-powered snowman press complete");}break;
            case Task.FuelPress:
                if(Mine(CoalMine,dt))Coal+=5;break;
        }
        Animate();
    }
    public bool CanAfford(int wood,int stone,int coal) => Wood>=wood&&Stone>=stone&&Coal>=coal;
    public bool Spend(int wood,int stone,int coal)
    {
        if(!NorthPoleMatch.CanChange||GetComponent<DwarfHealth>()?.IsDead==true||wood<0||stone<0||coal<0||!CanAfford(wood,stone,coal))return false;
        Wood-=wood;Stone-=stone;Coal-=coal;return true;
    }
    public void RecordPlayerBuilding(DarkElfStructure building)
    {
        if(building.Type==DarkElfStructure.Kind.StoneMine)StoneMine=building;
        else if(building.Type==DarkElfStructure.Kind.CoalMine)CoalMine=building;
        else Press=building;
    }
    public void RecordPlayerSnowman(){SnowmenMade++;}
    public void AddMineral(bool coal){if(!NorthPoleMatch.CanChange)return;if(coal)Coal+=5;else Stone+=10;}
    public void ApplyNetworkResources(int wood,int stone,int coal,float progress)
    {
        if(!NorthPoleNetwork.IsClient)return;
        Wood=wood;Stone=stone;Coal=coal;Progress=progress;
    }
    float playerFallSpeed;
    void TickPlayer(float dt)
    {
        if(Camera.main==null)return;
        if(GetComponent<DwarfAxe>()?.Attacking==true){working=true;Animate();return;}
        Evading=false;working=false;
        var camera=Camera.main.transform;
        var input=NorthPoleInput.Movement;
        var direction=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(camera.forward,Vector3.up).normalized*input.y+
            Vector3.ProjectOnPlane(camera.right,Vector3.up).normalized*input.x,1);
        bool running=NorthPoleTeam.RemoteActor(this)?NorthPoleNetwork.DwarfRunning:NorthPoleInput.RunHeld;
        if(NorthPoleTeam.RemoteActor(this))direction=NorthPoleNetwork.DwarfMovement;
        if(body.isGrounded&&playerFallSpeed<0)playerFallSpeed=-2;
        playerFallSpeed+=Physics.gravity.y*dt;
        body.Move((direction*(running?RunSpeed:5)+Vector3.up*playerFallSpeed)*dt);
        if(direction.sqrMagnitude>.01f){GetComponent<EvilDwarfBuilding>()?.StopMining();Face(transform.position+direction,dt);tree=null;Progress=0;}
        else
        {
            var playerBuilding=GetComponent<EvilDwarfBuilding>();
            if(playerBuilding!=null&&playerBuilding.Mine(dt,out var workTarget))
            {
                tree=null;Progress=0;working=true;FaceWork(workTarget,dt);
                if(animator!=null){animator.SetBool("Working",true);animator.SetFloat("Speed",0);}
                return;
            }
            HarvestableTree nearest=null;float best=4.5f*4.5f;
            foreach(var candidate in HarvestableTree.Trees)
            {
                if(candidate==null||!candidate.CanHarvest)continue;
                var delta=candidate.transform.position+Vector3.up-(transform.position+Vector3.up);
                float distance=delta.sqrMagnitude;
                if(distance>=best)continue;
                if(Physics.Raycast(transform.position+Vector3.up,delta.normalized,out var hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore)&&!hit.transform.IsChildOf(candidate.transform))continue;
                nearest=candidate;best=distance;
            }
            if(tree!=nearest){tree=nearest;Progress=0;}
            if(tree!=null&&body.isGrounded&&(NorthPoleTeam.RemoteActor(this)?NorthPoleNetwork.DwarfChopping:NorthPoleInput.WorkHeld))
            {
                FaceWork(tree.transform.position,dt,true);working=true;Progress+=dt/ChopSeconds;
                if(Progress>=1){if(tree.Fell(transform.position)){Wood+=HarvestableTree.WoodYield;TreesCut++;}tree=null;Progress=0;}
            }
            else Progress=0;
        }
        if(animator!=null){animator.SetBool("Working",working);animator.SetFloat("Speed",direction.magnitude*(running?RunSpeed:5));}
    }
    Vector3 EscapeGoal(Vector3 away)
    {
        if(away.sqrMagnitude<.1f)away=Vector3.right;
        foreach(float angle in new[]{0f,45f,-45f,90f,-90f,135f,-135f})
        {
            var goal=SnowmanEnemyGame.Ground(territory+Vector3.ClampMagnitude(transform.position+Quaternion.Euler(0,angle,0)*away.normalized*12-territory,38));
            if(navigator.Clear(goal))return goal;
        }
        return SnowmanEnemyGame.Ground(transform.position+Vector3.forward*8);
    }
    void GatherWood(float dt)
    {
        if(Wood>=StoneMineWood+CoalMineWood){Progress=0;CurrentTask=Task.BuildStoneMine;tree=null;return;}
        if(tree==null||!tree.CanHarvest)
        {
            tree=null;Progress=0;navigator.SetWorkTree(null);
            if(elapsed<retryAt){navigator.Stand(dt);return;}
            foreach(var candidate in HarvestableTree.Trees.Where(t=>t!=null&&t.CanHarvest&&!rejected.Contains(t)).OrderBy(t=>(t.transform.position-transform.position).sqrMagnitude).Take(35))
            {
                navigator.SetWorkTree(candidate);
                var trunk=candidate.GetComponent<CapsuleCollider>();
                float trunkRadius=trunk!=null?trunk.radius*Mathf.Max(trunk.transform.lossyScale.x,trunk.transform.lossyScale.z):.7f;
                if(candidate.GetComponent<NorthPoleTreeType>()!=null)
                    foreach(var part in candidate.GetComponentsInChildren<Collider>())
                        if(part.enabled)trunkRadius=Mathf.Max(trunkRadius,new Vector2(part.bounds.center.x-candidate.transform.position.x,part.bounds.center.z-candidate.transform.position.z).magnitude+Mathf.Max(part.bounds.extents.x,part.bounds.extents.z));
                float distance=trunkRadius+body.radius*Mathf.Max(transform.lossyScale.x,transform.lossyScale.z)+.06f;
                for(int i=0;i<16;i++)
                {
                    var direction=Quaternion.Euler(0,i*22.5f,0)*Vector3.forward;
                    var point=SnowmanEnemyGame.Ground(candidate.transform.position+direction*distance);
                    if(!navigator.Clear(point))continue;
                    tree=candidate;treeApproach=point;break;
                }
                if(tree!=null)break;navigator.SetWorkTree(null);rejected.Add(candidate);
            }
            if(tree==null){retryAt=elapsed+3;rejected.Clear();navigator.Stand(dt);return;}
        }
        if(!navigator.MoveTo(treeApproach,dt,RunSpeed,.1f))
        {
            if(navigator.Failed){rejected.Add(tree);tree=null;navigator.SetWorkTree(null);}return;
        }
        var aim=tree.transform.position+Vector3.up;
        var delta=aim-(transform.position+Vector3.up);
        if(delta.magnitude>4.5f||(Physics.Raycast(transform.position+Vector3.up,delta.normalized,out var hit,delta.magnitude,~0,QueryTriggerInteraction.Ignore)&&!hit.transform.IsChildOf(tree.transform)))
        {rejected.Add(tree);tree=null;Progress=0;navigator.SetWorkTree(null);return;}
        FaceWork(tree.transform.position,dt,true);working=true;Progress+=dt/ChopSeconds;
        if(Progress>=1)
        {
            if(tree.Fell(transform.position)){Wood+=HarvestableTree.WoodYield;TreesCut++;History.Add("Harvested tree +10 wood");}
            tree=null;Progress=0;navigator.SetWorkTree(null);
        }
    }
    bool Build(DarkElfStructure site,float seconds,float dt)
    {
        if(site==null)return false;
        if(!navigator.MoveTo(site.WorkPoint,dt,RunSpeed))return false;
        working=true;Face(site.transform.position,dt);Progress=Mathf.Clamp01(Progress+dt/seconds);site.Reveal(Progress);
        if(Progress<1)return false;Progress=0;return true;
    }
    bool Mine(DarkElfStructure site,float dt)
    {
        if(site==null||!site.Complete)return false;
        if(!navigator.MoveTo(site.MiningPoint,dt,RunSpeed,.1f))return false;
        working=true;FaceWork(site.MiningTarget,dt);Progress+=dt/MineSeconds;
        if(Progress<1)return false;Progress=0;return true;
    }
    void Face(Vector3 point,float dt){var d=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),360*dt);}
    void FaceWork(Vector3 point,float dt,bool alignTrunk=false)
    {
        var d=Vector3.ProjectOnPlane(point-transform.position,Vector3.up);
        // Put the right-hand axe lane across the target rather than its centre
        // line passing beside the trunk while the torso faces it square-on.
        float angle=alignTrunk?Mathf.Asin(Mathf.Clamp(.46f*transform.lossyScale.x/Mathf.Max(d.magnitude,.01f),0,.95f))*Mathf.Rad2Deg:25;
        if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d)*Quaternion.Euler(0,-angle,0),360*dt);
    }
    void Animate(){if(animator!=null){animator.SetBool("Working",working);animator.SetFloat("Speed",navigator.Speed);}}
    void RunPress(float dt)
    {
        if(Press==null||!Press.Complete)return;
        var mechanism=Press.GetComponentInChildren<SnowmanFactoryMachine>();
        if(mechanism!=null&&mechanism.Busy)return;
        pressClock=Mathf.Min(pressClock+dt,Mathf.Clamp(game.RespawnSeconds,1,60));
        bool powered=Coal>=CoalPerSnowman&&game.AliveCount<game.PopulationLimit;
        Press.SetPowered(powered);
        Press.SetProductionProgress(pressClock/Mathf.Clamp(game.RespawnSeconds,1,60));
        if(!powered||pressClock<Mathf.Clamp(game.RespawnSeconds,1,60))return;
        if(game.TryProduce()){Coal-=CoalPerSnowman;SnowmenMade++;pressClock=0;Press.Stamp();}
    }
    public void DrawStatus(Rect area)
    {
        statusScroll=GUI.BeginScrollView(area,statusScroll,new Rect(0,0,area.width-20,306));
        DrawStatusContent(new Rect(0,0,area.width-20,306));GUI.EndScrollView();
    }
    void DrawStatusContent(Rect area)
    {
        var style=new GUIStyle(GUI.skin.label){wordWrap=true};
        GUI.Label(new Rect(area.x,area.y,area.width,42),"DARK ELF â€” "+Activity,style);
        GUI.Label(new Rect(area.x,area.y+46,area.width,22),$"Wood {Wood}   Stone {Stone}   Coal {Coal}");
        GUI.Label(new Rect(area.x,area.y+72,area.width,42),$"Trees cut: {TreesCut}    Snowmen pressed: {SnowmenMade}\nWork progress: {Mathf.RoundToInt(Progress*100)}%",style);
        GUI.Label(new Rect(area.x,area.y+120,area.width,82),"Stone mine: 30 wood\nCoal mine: 40 wood\nPress: 40 stone + 20 coal\nEach snowman burns 2 coal",style);
        if(GUI.Button(new Rect(area.x,area.y+210,area.width,28),"Find Dark Elf on camera")&&Camera.main!=null)Camera.main.GetComponent<NorthPoleRtsCamera>()?.LookAtWorld(transform.position);
        GUI.Label(new Rect(area.x,area.y+248,area.width,50),"He runs at 12 m/s and evades Santa. Enemy pause also pauses his work and the press.",style);
    }
    void OnGUI()
    {
        if (NorthPoleHome.LocalInputBlocked) return;
        using var guiScale=NorthPoleGui.Begin();
        if(NorthPoleHome.PlayingEvilDwarf && !NorthPoleMenuUI.Active)
            GUI.Box(new Rect(16,16,700,65),"EVIL DWARF — WASD / arrows: move • Shift: run • Hold R: chop / mine\nClick / tap snow to build • Home: follow Evil Dwarf\nWood: "+Wood+" • Stone: "+Stone+" • Coal: "+Coal+" • Chop: "+Mathf.RoundToInt(Progress*100)+"%");
        if(Camera.main==null)return;
        var p=NorthPoleGui.WorldToScreenPoint(Camera.main,transform.position+Vector3.up*2.9f);
        if(p.z>0&&p.x>0&&p.x<NorthPoleGui.Width&&p.y>0&&p.y<NorthPoleGui.Height)GUI.Box(new Rect(p.x-90,NorthPoleGui.Height-p.y,180,22),Evading?"Dark Elf â€” escaping":"Dark Elf");
    }
    void OnDestroy(){navigator?.SetWorkTree(null);if(Instance==this)Instance=null;}
}
