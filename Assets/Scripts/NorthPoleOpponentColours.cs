using UnityEngine;

// Original shaders/materials are retained. Blocks are screen-local and never replicated.
[DefaultExecutionOrder(30000)]
public sealed class NorthPoleOpponentColours : MonoBehaviour, INorthPoleLocalUI
{
    MaterialPropertyBlock block;
    Texture2D santa, dwarf, topHat, snowman;
    float nextScan;
    void Awake()
    {
        block=new MaterialPropertyBlock();
        santa=Resources.Load<Texture2D>("NorthPoleSantaOpponent");dwarf=Resources.Load<Texture2D>("NorthPoleDwarfOpponent");
        topHat=Resources.Load<Texture2D>("NorthPoleTopHatOpponent");snowman=Resources.Load<Texture2D>("NorthPoleSnowmanOpponent");
    }
    public static bool Mirror => NorthPoleNetwork.Active && NorthPoleNetwork.HostFaction==NorthPoleNetwork.ClientFaction;
    public static int Palette(NorthPoleTeam team, Component actor, Material material)
    {
        if(!Mirror || team==null || team.IsLocal)return 0;
        if(actor.GetComponentInParent<ElfBuilder>()!=null)return 2;
        if(actor.GetComponentInParent<SantaPlayer>()!=null)
        {
            string name=material.name.ToLowerInvariant();
            string texture=material.HasProperty("_BaseMap")?material.GetTexture("_BaseMap")?.name??"":"";
            return name.Contains("red") || name.Contains("crimson") || name.Contains("santaimported") || name.Contains("trousers") || name.Contains("fur") || name.Contains("beard") || name.Contains("cuffs") || texture.StartsWith("SantaImported") ? 1 : 0;
        }
        // Dynamically replicated snowmen have presentation nodes, without host AI/health components.
        if(actor.GetComponentInParent<SnowmanTarget>()!=null || material.name.StartsWith("TopHatSnowman") || material.name.StartsWith("SnowmanTextured"))return 4;
        if(actor.GetComponentInParent<DarkElfIndustry>()!=null)return 3;
        return 0;
    }
    void LateUpdate()
    {
        if(!Mirror || NorthPoleTeam.Local==null || Time.unscaledTime<nextScan)return;
        nextScan=Time.unscaledTime+.1f;
        foreach(var team in NorthPoleTeam.Players)
        {
            if(team==null)continue;
            foreach(var renderer in team.GetComponentsInChildren<Renderer>(true))
            {
                if(!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))continue;
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var material=materials[i];if(material==null || !material.HasProperty("_BaseColor"))continue;
                    int palette=Palette(team,renderer,material);
                    renderer.GetPropertyBlock(block,i);
                    var color=material.GetColor("_BaseColor");
                    var texture=material.HasProperty("_BaseMap")?material.GetTexture("_BaseMap"):null;
                    if(palette==1)
                    {
                        if(material.name.ToLowerInvariant().Contains("santaimported") || texture!=null && texture.name.StartsWith("SantaImported"))texture=santa;
                        else
                        {
                            string name=material.name.ToLowerInvariant();
                            bool trim=name.Contains("fur") || name.Contains("beard") || name.Contains("cuffs");
                            color=trim?new Color(.35f,.37f,.40f,color.a):new Color(.07f,.075f,.085f,color.a);
                        }
                    }
                    else if(palette==2)color=new Color(color.r*.23f,color.g*.23f,color.b*.23f,color.a);
                    else if(palette==3)texture=dwarf;
                    else if(palette==4)texture=material.name.Contains("TopHat")?topHat:snowman;
                    block.SetFloat("_TeamMode",palette);
                    block.SetColor("_BaseColor",color);
                    if(texture!=null)block.SetTexture("_BaseMap",texture);
                    renderer.SetPropertyBlock(block,i);
                }
            }
        }
    }
    void OnGUI()
    {
        if(!Mirror || NorthPoleNetwork.LocalFaction!=NorthPoleSide.Dwarf || NorthPoleHome.LocalInputBlocked || Camera.main==null || NorthPoleTeam.Remote?.Dwarf==null)return;
        using var scale=NorthPoleGui.Begin();
        var actor=NorthPoleTeam.Remote.Commander;
        var point=NorthPoleGui.WorldToScreenPoint(Camera.main,actor.position+Vector3.up*4.3f);
        if(point.z<=0)return;
        var old=GUI.color;
        var label=new Rect(point.x-74,NorthPoleGui.Height-point.y-16,148,32);
        GUI.color=new Color(.16f,.015f,.025f,.95f);GUI.DrawTexture(label,Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(label,"◆ OPPONENT",new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter});
        // A screen-local ground ring has no collider or replicated world object.
        for(int i=0;i<32;i++)
        {
            var a=NorthPoleGui.WorldToScreenPoint(Camera.main,actor.position+Quaternion.Euler(0,i*360f/32,0)*Vector3.forward*1.4f+Vector3.up*.05f);
            var b=NorthPoleGui.WorldToScreenPoint(Camera.main,actor.position+Quaternion.Euler(0,(i+1)*360f/32,0)*Vector3.forward*1.4f+Vector3.up*.05f);
            if(a.z<=0 || b.z<=0)continue;
            var start=new Vector2(a.x,NorthPoleGui.Height-a.y);var end=new Vector2(b.x,NorthPoleGui.Height-b.y);
            var matrix=GUI.matrix;
            GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(start.x,start.y,0),Quaternion.Euler(0,0,Mathf.Atan2(end.y-start.y,end.x-start.x)*Mathf.Rad2Deg),Vector3.one);
            GUI.color=new Color(1,.08f,.2f);GUI.DrawTexture(new Rect(0,-1.5f,Vector2.Distance(start,end),3),Texture2D.whiteTexture);GUI.matrix=matrix;
        }
        GUI.color=old;
    }
}
