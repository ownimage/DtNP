using UnityEngine;

public sealed class SantaHarvesting : MonoBehaviour
{
    public const float Reach=4.5f;
    public const float ChopSeconds=2.5f;
    public HarvestableTree Target { get; private set; }
    public float Progress { get; private set; }
    SantaResources inventory;
    SantaPlayer player;
    float nextSearch;
    internal void ApplyNetwork(float progress) { if(NorthPoleNetwork.IsClient) Progress=progress; }
    void Start()
    {
        inventory=GetComponent<SantaResources>();player=GetComponent<SantaPlayer>();
        // Start runs after scene-load clearings disable trees. Never regrow those clearings.
        foreach(var trunk in FindObjectsByType<CapsuleCollider>())
            if(trunk.name.Contains("Pine")&&trunk.GetComponent<HarvestableTree>()==null)
                trunk.gameObject.AddComponent<HarvestableTree>();
        foreach(var tree in FindObjectsByType<NorthPoleTreeType>())
            if(tree.GetComponent<HarvestableTree>()==null)tree.gameObject.AddComponent<HarvestableTree>();
    }
    public bool CanReach(HarvestableTree tree)
    {
        if(tree==null||!tree.CanHarvest||Vector3.ProjectOnPlane(tree.transform.position-transform.position,Vector3.up).magnitude>Reach)return false;
        Vector3 origin=transform.position+Vector3.up*1.1f,delta=tree.transform.position+Vector3.up-origin;
        return !Physics.Raycast(origin,delta.normalized,out var hit,delta.magnitude,~(1<<2),QueryTriggerInteraction.Ignore)||hit.transform.IsChildOf(tree.transform);
    }
    public bool Chop(HarvestableTree tree) => CanReach(tree)&&tree.Fell(inventory,transform.position);
    void Update()
    {
        if (NorthPoleHome.IsPaused || !NorthPoleNetwork.Active && NorthPoleHome.PlayingEvilDwarf) return;
        if(Time.time>=nextSearch||(Target!=null&&!CanReach(Target)))
        {
            nextSearch=Time.time+.25f;HarvestableTree nearest=null;float best=Reach*Reach;
            foreach(var tree in HarvestableTree.Trees)
            {
                if(tree==null||!tree.CanHarvest)continue;
                float d=Vector3.ProjectOnPlane(tree.transform.position-transform.position,Vector3.up).sqrMagnitude;
                if(d<best&&CanReach(tree)){best=d;nearest=tree;}
            }
            if(nearest!=Target)Progress=0;Target=nearest;
        }
        if(Target==null||!(NorthPoleTeam.RemoteActor(this) ? NorthPoleNetwork.DwarfChopping : NorthPoleInput.WorkHeld)||player.IsMoving||!GetComponent<CharacterController>().isGrounded){Progress=0;return;}
        Progress+=Time.deltaTime/ChopSeconds;
        if(Progress>=1){Chop(Target);Progress=0;Target=null;}
    }
    void OnGUI()
    {
        if ((NorthPoleHome.LocalInputBlocked || NorthPoleHome.PlayingEvilDwarf)) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Target==null||!Target.CanHarvest)return;
        float x=NorthPoleGui.Width/2-150,y=NorthPoleGui.Height-80;
        GUI.Box(new Rect(x,y,300,54),"Hold Work / R to chop  •  +10 wood");
        var old=GUI.color;GUI.color=new Color(.65f,.4f,.16f);
        GUI.DrawTexture(new Rect(x+10,y+31,280*Mathf.Clamp01(Progress),12),Texture2D.whiteTexture);GUI.color=old;
    }
}
