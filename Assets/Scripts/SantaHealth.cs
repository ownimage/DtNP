using UnityEngine;

public sealed class SantaHealth : MonoBehaviour
{
    public float Health { get; private set; } = 100;
    public int HitsTaken { get; private set; }
    Vector3 start;
    float hitUntil,respawnUntil;
    void Awake(){start=transform.position;}
    public void Damage(float amount)
    {
        if(amount<=0)return;
        HitsTaken++;Health=Mathf.Max(0,Health-amount);hitUntil=Time.time+.2f;
        if(Health>0)return;
        var controller=GetComponent<CharacterController>();controller.enabled=false;
        transform.position=start;controller.enabled=true;Health=100;respawnUntil=Time.time+3;
    }
    void OnGUI()
    {
        GUI.Box(new Rect(Mathf.Max(16,Screen.width-250),16,234,48),"SANTA HEALTH  "+Health.ToString("F0")+" / 100\nDodge the flying carrot noses!");
        if(Time.time<respawnUntil)GUI.Box(new Rect(Screen.width/2-160,16,320,35),"Santa returned to the starting point.");
        if(Time.time<hitUntil){var old=GUI.color;GUI.color=new Color(1,.1f,.05f,.13f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;}
    }
}
