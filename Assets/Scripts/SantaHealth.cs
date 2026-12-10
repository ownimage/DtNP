using UnityEngine;

public sealed class SantaHealth : MonoBehaviour
{
    public float Health { get; private set; } = 100;
    public int HitsTaken { get; private set; }
    public float DisplayHealth { get; private set; } = 100;
    public bool Invulnerable => Time.time < protectedUntil;
    Vector3 start;
    float hitUntil,respawnUntil,protectedUntil;
    void Awake(){start=transform.position;}
    public void Damage(float amount)
    {
        if(amount<=0||Invulnerable)return;
        HitsTaken++;Health=Mathf.Max(0,Health-amount);hitUntil=Time.time+.2f;
        protectedUntil=Time.time+1; // A crowd cannot drain Santa instantly.
        if(Health>0)return;
        var controller=GetComponent<CharacterController>();controller.enabled=false;
        transform.position=start;controller.enabled=true;Health=100;DisplayHealth=100;
        respawnUntil=Time.time+3;protectedUntil=respawnUntil;
    }
    void Update(){DisplayHealth=Mathf.MoveTowards(DisplayHealth,Health,8*Time.deltaTime);}
    void OnGUI()
    {
        if (NorthPoleHome.IsPaused) return;
        using var guiScale=NorthPoleGui.Begin();
        if(Camera.main!=null)
        {
            Vector3 p=NorthPoleGui.WorldToScreenPoint(Camera.main,transform.position+Vector3.up*2.8f);
            if(p.z>0&&p.x>=0&&p.x<=NorthPoleGui.Width&&p.y>=0&&p.y<=NorthPoleGui.Height)
            {
                const float width=64;
                var oldColor=GUI.color;
                GUI.color=new Color(.08f,.1f,.14f);
                GUI.DrawTexture(new Rect(p.x-width/2,NorthPoleGui.Height-p.y,width,9),Texture2D.whiteTexture);
                GUI.color=Color.Lerp(new Color(.9f,.15f,.1f),new Color(.2f,.85f,.3f),DisplayHealth/100);
                GUI.DrawTexture(new Rect(p.x-width/2+1,NorthPoleGui.Height-p.y+1,(width-2)*Mathf.Clamp01(DisplayHealth/100),7),Texture2D.whiteTexture);
                GUI.color=oldColor;
            }
        }
        if(Time.time<respawnUntil)GUI.Box(new Rect(NorthPoleGui.Width/2-160,16,320,35),"Santa returned to the starting point.");
        if(Time.time<hitUntil){var old=GUI.color;GUI.color=new Color(1,.1f,.05f,.13f);GUI.DrawTexture(new Rect(0,0,NorthPoleGui.Width,NorthPoleGui.Height),Texture2D.whiteTexture);GUI.color=old;}
    }
}
