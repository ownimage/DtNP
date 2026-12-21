using UnityEngine;
public class SnowmanTarget : MonoBehaviour, INorthPoleDamageable {
 public NorthPoleSide Side=>NorthPoleSide.Dwarf; public bool IsDead=>dead;
 public float maximumHealth=100; float health; bool dead;
 public float HealthFraction=>maximumHealth>0?health/maximumHealth:0;
 void Awake(){health=maximumHealth;}
 public void Damage(float amount){if(!NorthPoleMatch.CanChange||dead||amount<=0||float.IsNaN(amount))return;health=Mathf.Max(0,health-amount);if(health<=0){dead=true;var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);puff.name="Snow puff";puff.transform.position=transform.position+Vector3.up;puff.transform.localScale=Vector3.one*1.5f;Destroy(puff.GetComponent<Collider>());Destroy(puff,.15f);Destroy(gameObject);}}
 internal static Color HealthBarColor(float fraction) => Color.Lerp(new Color(.9f,.15f,.1f),new Color(.2f,.85f,.3f),fraction);
 void OnGUI(){
        if (NorthPoleHome.LocalInputBlocked) return;
        using var guiScale=NorthPoleGui.Begin();if(dead||Camera.main==null)return;Vector3 p=NorthPoleGui.WorldToScreenPoint(Camera.main,transform.position+Vector3.up*2.8f);if(p.z<=0||p.x<0||p.x>NorthPoleGui.Width||p.y<0||p.y>NorthPoleGui.Height)return;float w=64;var old=GUI.color;GUI.color=new Color(.08f,.1f,.14f);GUI.DrawTexture(new Rect(p.x-w/2,NorthPoleGui.Height-p.y,w,9),Texture2D.whiteTexture);GUI.color=HealthBarColor(health/maximumHealth);GUI.DrawTexture(new Rect(p.x-w/2+1,NorthPoleGui.Height-p.y+1,(w-2)*health/maximumHealth,7),Texture2D.whiteTexture);GUI.color=old;}
}
