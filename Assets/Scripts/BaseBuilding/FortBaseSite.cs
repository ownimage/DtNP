using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class FortBaseSite : MonoBehaviour
{
    public const float Radius=5.6f;
    // Clearance for the current 2.55m Santa capsule and accepted terrain variation.
    const float IglooHeightScale=1.18f;
    public string siteName;
    public NorthPoleBaseKit kit;
    public ElfBuilder Worker { get; private set; }
    public bool Busy { get; private set; }
    public bool HasWalls { get; private set; }
    public float Progress { get; private set; }
    public string JobName { get; private set; }="Ready to build";
    public int IglooCount => igloos.Count;
    public int CannonCount { get; private set; }
    public readonly List<GameObject> igloos=new List<GameObject>();
    readonly FortCannon[] cannons = new FortCannon[4];
    readonly int[] plannedLevels = new int[4];
    readonly List<GameObject> wallSections=new List<GameObject>();
    public int CannonLevel(int index) => index >= 0 && index < cannons.Length && cannons[index] != null ? cannons[index].Level : 0;
    public int PlannedLevel(int index) => index >= 0 && index < PlannedCannons ? plannedLevels[index] : 0;
    public bool HasCannon(int index) => CannonLevel(index) > 0;
    public bool CanInteract => BaseBuildingGame.Instance!=null&&BaseBuildingGame.Instance.Player!=null
        &&Vector3.Distance(BaseBuildingGame.Instance.Player.transform.position,transform.position)<10;

    public int PlannedIgloos { get; private set; }
    public int PlannedCannons { get; private set; }
    public bool PlannedWalls { get; private set; }
    bool automatic;
    public static bool ValidPlan(int igloos, int roofs, int[] levels)
    {
        if (igloos < 1 || igloos > 4 || roofs < 0 || roofs > igloos) return false;
        if (levels == null) return true;
        if (levels.Length < roofs) return false;
        for (int i = 0; i < roofs; i++)
            if (levels[i] < 1 || levels[i] > FortCannon.MaxLevel) return false;
        return true;
    }
    public bool SetPlan(int iglooTarget,int cannonTarget,bool walls, int[] levels = null)
    {
        if (!ValidPlan(iglooTarget, cannonTarget, levels)) return false;
        for (int i = 0; i < cannonTarget; i++)
            plannedLevels[i] = Mathf.Max(plannedLevels[i], levels == null ? 1 : levels[i]);
        PlannedIgloos=Mathf.Max(PlannedIgloos,iglooTarget);
        PlannedCannons=Mathf.Max(PlannedCannons,cannonTarget);
        PlannedWalls|=walls;automatic=true;return true;
    }
    void Update()
    {
        if(NorthPoleHome.IsPaused||!automatic||Busy)return;
        if(IglooCount==0){BuildIgloo();return;}
        for(int i=0;i<Mathf.Min(IglooCount,PlannedCannons);i++)
            if(!HasCannon(i)){UpgradeCannon(i);return;}
        if(PlannedWalls&&!HasWalls){BuildWalls();return;}
        if(IglooCount<PlannedIgloos){BuildIgloo();return;}
        // Finish the footprint before adding barrels, one round across all requested roofs at a time.
        for (int level = 2; level <= FortCannon.MaxLevel; level++)
            for (int i = 0; i < PlannedCannons; i++)
                if (plannedLevels[i] >= level && CannonLevel(i) < level) { UpgradeCannon(i); return; }
        JobName="Build plan complete";
    }
    Vector3 Slot(int index) => transform.position+Quaternion.Euler(0,index*90,0)*Vector3.forward*Radius;
    Quaternion SlotRotation(int index) => Quaternion.Euler(0,index*90+180,0);
    public bool BuildIgloo()
    {
        if((!automatic&&!CanInteract)||Busy||IglooCount>=4)return false;
        int index=IglooCount;Vector3 location=Slot(index);
        BeginJob("Building igloo "+(index+1),location+(transform.position-location).normalized*3.8f,location,
            ()=>CreateIgloo(index,HasWalls),8,model=>
            {
                igloos.Add(model);MoveSantaClear(location,2.3f);
            });
        return true;
    }
    public bool UpgradeCannon(int index)
    {
        if ((!automatic && !CanInteract) || Busy || index < 0 || index >= IglooCount || CannonLevel(index) >= FortCannon.MaxLevel)
            return false;
        var igloo = igloos[index];
        var gun = cannons[index];
        Vector3 point = igloo.transform.position;
        string label = $"Igloo {index + 1} cannon L{CannonLevel(index) + 1}";
        BeginJob(label, point + (transform.position - point).normalized * 3.8f, point,
            () => gun == null ? CreateCannon(igloo) : gun.BeginUpgrade(), 6, model =>
            {
                if (gun != null) { gun.FinishUpgrade(); return; }
                cannons[index] = model.GetComponent<FortCannon>();
                cannons[index].Activate();
                CannonCount++;
            });
        return true;
    }
    public bool BuildWalls()
    {
        if((!automatic&&!CanInteract)||Busy||IglooCount==0||HasWalls)return false;
        BeginJob("Building circular fort walls",transform.position+Quaternion.Euler(0,45,0)*Vector3.forward*4.4f,transform.position+Quaternion.Euler(0,45,0)*Vector3.forward*Radius,
            CreateWalls,12,model=>
            {
                HasWalls=true;
                var player=BaseBuildingGame.Instance.Player;
                Vector3 delta=Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up);
                if(Mathf.Abs(delta.magnitude-Radius)<.8f)TeleportSanta(transform.position+delta.normalized*(Radius-1.1f)+Vector3.up*.1f);
            },true);
        return true;
    }
    internal GameObject CreateIgloo(int index,bool removeWalls)
    {
        if(removeWalls)RemoveWallsAt(index);
        var igloo=Instantiate(kit.igloo,Slot(index),SlotRotation(index),transform);
        igloo.transform.localScale=Vector3.Scale(igloo.transform.localScale,new Vector3(1,IglooHeightScale,1));
        return igloo;
    }

    internal GameObject CreateCannon(GameObject igloo)
    {
        var cannon=Instantiate(kit.cannon,igloo.transform.TransformPoint(Vector3.up*3.02f),igloo.transform.rotation,igloo.transform);
        // Keep the cannon's original proportions on the raised roof.
        cannon.transform.localScale=Vector3.Scale(kit.cannon.transform.localScale,new Vector3(1,1/IglooHeightScale,1));
        return cannon;
    }

    internal GameObject CreateWalls()
    {
        var ring=new GameObject("Circular snow fort");ring.transform.SetParent(transform,false);
        for(int i=0;i<48;i++)
        {
            float angle=i*7.5f;
            if(Mathf.Abs(Mathf.DeltaAngle(angle,0))<22||Mathf.Abs(Mathf.DeltaAngle(angle,135))<15)continue;
            var wall=Instantiate(kit.wall,transform.position+Quaternion.Euler(0,angle,0)*Vector3.forward*Radius,
                Quaternion.Euler(0,angle,0),ring.transform);wall.name="Wall "+angle;wallSections.Add(wall);
        }
        for(int slot=1;slot<IglooCount;slot++)RemoveWallsAt(slot);
        return ring;
    }

    void RemoveWallsAt(int slot)
    {
        foreach(var wall in wallSections)
        {
            if(wall==null)continue;
            Vector3 d=wall.transform.position-transform.position;
            float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            if(Mathf.Abs(Mathf.DeltaAngle(angle,slot*90))<22){wall.SetActive(false);Destroy(wall);}
        }
    }
    void EnsureWorker()
    {
        if(Worker!=null)return;
        var elf=Instantiate(kit.elf,transform.position+new Vector3(1.5f,.1f,0),Quaternion.identity,transform);
        elf.name=siteName+" — Elf builder";Worker=elf.GetComponent<ElfBuilder>();
        // Allied units must not block a construction route when Santa stands on the site marker.
        Physics.IgnoreCollision(elf.GetComponent<CharacterController>(),BaseBuildingGame.Instance.Player.GetComponent<CharacterController>(),true);
    }
    void BeginJob(string label,Vector3 workPoint,Vector3 face,Func<GameObject> create,float duration,Action<GameObject> finish,bool walkPerimeter=false)
    {
        Busy=true;Progress=0;JobName=label;EnsureWorker();
        var model=create();model.name=label;var reveal=model.AddComponent<ConstructionReveal>();reveal.Begin();
        Worker.GoTo(transform.position+Vector3.up*.05f,face);StartCoroutine(Construct(reveal,duration,finish,workPoint,face,walkPerimeter));
    }
    IEnumerator Construct(ConstructionReveal reveal,float duration,Action<GameObject> finish,Vector3 workPoint,Vector3 face,bool walkPerimeter)
    {
        // Construction time begins when the elf reaches the site, so the animation matches the work.
        while(!Worker.Arrived)yield return null;
        Worker.GoTo(workPoint+Vector3.up*.05f,face);
        while(!Worker.Arrived)yield return null;
        Worker.SetWorking(true);
        float elapsed=0;int section=0;
        while(elapsed<duration)
        {
            elapsed+=Time.deltaTime;Progress=Mathf.Clamp01(elapsed/duration);reveal.Reveal(Progress);yield return null;
            if(walkPerimeter&&section<3&&Progress>=(section+1)*.25f)
            {
                // Return through the courtyard so later walls never route through completed igloos.
                Worker.GoTo(transform.position+Vector3.up*.05f,transform.position);
                while(!Worker.Arrived)yield return null;
                section++;float angle=new[]{45f,135f,225f,315f}[section];
                Vector3 radial=Quaternion.Euler(0,angle,0)*Vector3.forward;
                Worker.GoTo(transform.position+radial*4.4f+Vector3.up*.05f,transform.position+radial*Radius);
                while(!Worker.Arrived)yield return null;
                Worker.SetWorking(true);
            }
        }
        reveal.Reveal(1);Worker.SetWorking(false);finish(reveal.gameObject);Busy=false;Progress=1;JobName="Construction complete";
    }
    void MoveSantaClear(Vector3 center,float radius)
    {
        if(Vector3.ProjectOnPlane(BaseBuildingGame.Instance.Player.transform.position-center,Vector3.up).magnitude<radius)
            TeleportSanta(transform.position+Vector3.up*.1f);
    }
    void TeleportSanta(Vector3 point)
    {
        BaseBuildingGame.Instance.Player.Teleport(point);
    }
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Camera.main==null)return;Vector3 p=NorthPoleGui.WorldToScreenPoint(Camera.main,transform.position+Vector3.up*.6f);
        if(p.z<0||Vector3.Distance(Camera.main.transform.position,transform.position)>45)return;
        var style=new GUIStyle(GUI.skin.box){fontSize=14,alignment=TextAnchor.MiddleCenter};
        GUI.Box(new Rect(p.x-105,NorthPoleGui.Height-p.y,210,26),siteName+"  "+IglooCount+" / 4",style);
        if(Busy)GUI.Box(new Rect(p.x-105,NorthPoleGui.Height-p.y+27,210,25),JobName+"  "+Mathf.RoundToInt(Progress*100)+"%");
    }
}
