using System.Collections.Generic;
using UnityEngine;

// One worker uses a terrain-grounded A* route; colliders remain authoritative.
public sealed class DarkElfNavigator
{
    readonly float Cell;
    readonly Transform actor;
    readonly CharacterController controller;
    readonly List<Vector3> route=new List<Vector3>();
    readonly Collider[] overlaps=new Collider[64];
    readonly Dictionary<Vector2Int,bool> blocked=new Dictionary<Vector2Int,bool>();
    readonly List<Node> heap=new List<Node>();
    Vector3 destination,lastPosition;
    float stuck,gravity;
    int cursor;
    bool hasDestination;
    readonly HashSet<Collider> workFoliage=new HashSet<Collider>();
    public float Speed { get; private set; }
    public bool Failed { get; private set; }
    sealed class Node { public Vector2Int cell; public float g,f; }
    static readonly Vector2Int[] Offsets={new Vector2Int(1,0),new Vector2Int(-1,0),new Vector2Int(0,1),new Vector2Int(0,-1),new Vector2Int(1,1),new Vector2Int(1,-1),new Vector2Int(-1,1),new Vector2Int(-1,-1)};
    public DarkElfNavigator(Transform root,CharacterController body, float cellSize = 1.5f){actor=root;controller=body;lastPosition=root.position;Cell=cellSize;}
    // Only the tree currently being cut lets this worker step under its foliage.
    // The trunk, other trees and collisions for Santa/enemies remain solid.
    public void SetWorkTree(HarvestableTree tree)
    {
        foreach(var collider in workFoliage)if(collider!=null&&controller!=null)Physics.IgnoreCollision(controller,collider,false);
        workFoliage.Clear();
        if(tree!=null)
        {
            var branches=tree.transform.Find("Branch collisions");
            if(branches!=null)foreach(var collider in branches.GetComponentsInChildren<Collider>())
            {workFoliage.Add(collider);Physics.IgnoreCollision(controller,collider,true);}
        }
        hasDestination=false;blocked.Clear();
    }
    public void ReleaseWorkTreeWhenClear()
    {
        foreach(var collider in workFoliage)if(collider!=null&&collider.enabled&&collider.bounds.Intersects(controller.bounds))return;
        if(workFoliage.Count>0)SetWorkTree(null);
    }
    Vector2Int Grid(Vector3 point)=>new Vector2Int(Mathf.RoundToInt(point.x/Cell),Mathf.RoundToInt(point.z/Cell));
    Vector3 World(Vector2Int point)=>SnowmanEnemyGame.Ground(new Vector3(point.x*Cell,0,point.y*Cell));
    public bool Clear(Vector3 point)
    {
        // Match the real scaled actor, including the enlarged Dark Elf presentation.
        float scale=actor.lossyScale.y;
        float radius=controller.radius*Mathf.Max(actor.lossyScale.x,actor.lossyScale.z)+.05f;
        float half=Mathf.Max(0,controller.height*scale*.5f-radius);
        Vector3 center=point+Vector3.up*(controller.center.y*scale+.08f);
        int count=Physics.OverlapCapsuleNonAlloc(center-Vector3.up*half,center+Vector3.up*half,radius,overlaps,~0,QueryTriggerInteraction.Ignore);
        if(count==overlaps.Length)return false;
        for(int i=0;i<count;i++)
            if(!overlaps[i].transform.IsChildOf(actor)&&!(overlaps[i] is CharacterController)&&!workFoliage.Contains(overlaps[i]))return false;
        return Mathf.Abs(point.x)<215&&Mathf.Abs(point.z)<215;
    }
    bool Blocked(Vector2Int cell)
    {
        if(!blocked.TryGetValue(cell,out bool value)){value=!Clear(World(cell));blocked.Add(cell,value);}
        return value;
    }
    void Push(Node node)
    {
        int i=heap.Count;heap.Add(node);
        while(i>0){int p=(i-1)/2;if(heap[p].f<=node.f)break;heap[i]=heap[p];i=p;}heap[i]=node;
    }
    Node Pop()
    {
        var top=heap[0];var tail=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);int i=0;
        while(i*2+1<heap.Count){int child=i*2+1;if(child+1<heap.Count&&heap[child+1].f<heap[child].f)child++;if(heap[child].f>=tail.f)break;heap[i]=heap[child];i=child;}
        if(heap.Count>0)heap[i]=tail;return top;
    }
    float Estimate(Vector2Int point, Vector2Int end)
    {
        if (Cell >= 1.5f) return Vector2Int.Distance(point, end);
        // Exact open-grid distance keeps long helper trips on the finer grid affordable.
        int x = Mathf.Abs(end.x - point.x), z = Mathf.Abs(end.y - point.y);
        return Mathf.Max(x, z) + .414214f * Mathf.Min(x, z);
    }
    bool Plan(Vector3 goal)
    {
        route.Clear();cursor=0;blocked.Clear();heap.Clear();Physics.SyncTransforms();
        if(!Clear(goal))return false;
        var start=Grid(actor.position);var end=Grid(goal);
        if(Blocked(end))
        {
            float best=float.PositiveInfinity;bool found=false;var requested=end;
            foreach(var offset in Offsets){var candidate=requested+offset;if(Blocked(candidate))continue;float d=(World(candidate)-goal).sqrMagnitude;if(d<best){end=candidate;best=d;found=true;}}
            if(!found)return false;
        }
        var costs=new Dictionary<Vector2Int,float>{{start,0}};var previous=new Dictionary<Vector2Int,Vector2Int>();
        Push(new Node{cell=start,g=0,f=Estimate(start,end)});
        for(int expanded=0;heap.Count>0&&expanded<12000;expanded++)
        {
            var node=Pop();if(costs[node.cell]<node.g)continue;
            if(node.cell==end)
            {
                var point=end;
                while(point!=start){route.Add(World(point));point=previous[point];}
                route.Reverse();route.Add(goal);return true;
            }
            foreach(var offset in Offsets)
            {
                var next=node.cell+offset;if(Blocked(next))continue;
                if(offset.x!=0&&offset.y!=0&&(Blocked(node.cell+new Vector2Int(offset.x,0))||Blocked(node.cell+new Vector2Int(0,offset.y))))continue;
                float cost=node.g+(offset.x!=0&&offset.y!=0?1.414214f:1);
                if(costs.TryGetValue(next,out float old)&&old<=cost)continue;
                costs[next]=cost;previous[next]=node.cell;Push(new Node{cell=next,g=cost,f=cost+Estimate(next,end)});
            }
        }
        return false;
    }
    public bool MoveTo(Vector3 point,float deltaTime,float speed,float arrivalDistance=.48f)
    {
        point=SnowmanEnemyGame.Ground(point);
        if(!hasDestination||(point-destination).sqrMagnitude>.25f||stuck>1)
        {
            destination=point;hasDestination=true;Failed=!Plan(point);stuck=0;
        }
        if(Failed){Stand(deltaTime);return false;}
        Vector3 remaining=Vector3.ProjectOnPlane(point-actor.position,Vector3.up);
        if(remaining.magnitude<arrivalDistance){Stand(deltaTime);return true;}
        while(cursor<route.Count-1&&Vector3.ProjectOnPlane(route[cursor]-actor.position,Vector3.up).magnitude<.4f)cursor++;
        if(cursor>=route.Count){hasDestination=false;return false;}
        Vector3 delta=Vector3.ProjectOnPlane(route[cursor]-actor.position,Vector3.up);
        Vector3 motion=delta.normalized*Mathf.Min(speed,delta.magnitude/Mathf.Max(deltaTime,.001f));
        Apply(motion,deltaTime);
        if(Vector3.ProjectOnPlane(actor.position-lastPosition,Vector3.up).sqrMagnitude<.0001f)stuck+=deltaTime;else stuck=0;
        lastPosition=actor.position;return false;
    }
    public void Stand(float dt){Apply(Vector3.zero,dt);hasDestination=false;}
    void Apply(Vector3 movement,float dt)
    {
        if(controller.isGrounded&&gravity<0)gravity=-2;
        gravity=Mathf.Max(-30,gravity+Physics.gravity.y*dt);
        var before=actor.position;controller.Move((movement+Vector3.up*gravity)*dt);
        Speed=Vector3.ProjectOnPlane(actor.position-before,Vector3.up).magnitude/Mathf.Max(dt,.001f);
        if(movement.sqrMagnitude>.01f)actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(movement),900*dt);
    }
}
