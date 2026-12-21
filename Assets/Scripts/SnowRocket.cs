using UnityEngine;
public class SnowRocket : MonoBehaviour {
 Vector3 direction;Transform owner;float life;bool exploded;NorthPoleAudio.Shot kind;
 public void Launch(Vector3 d,Transform source,NorthPoleAudio.Shot shotType=NorthPoleAudio.Shot.Bazooka){direction=d.normalized;owner=source;kind=shotType;}
 void Update(){if (NorthPoleHome.IsPaused) return; float distance=22*Time.deltaTime;Vector3 origin=transform.position;if(Physics.SphereCast(origin,.12f,direction,out var hit,distance,~(1<<2),QueryTriggerInteraction.Ignore)){Explode(hit.point);return;}transform.position+=direction*distance;life+=Time.deltaTime;if(life>4)Destroy(gameObject);}
 void Explode(Vector3 position){if(exploded)return;exploded=true;NorthPoleAudio.PlayImpact(kind,position);NorthPoleDamage.Splash(position,1.6f,40,NorthPoleSide.Santa,owner);
 var flash=GameObject.CreatePrimitive(PrimitiveType.Sphere);flash.name="Rocket impact";flash.transform.position=position;flash.transform.localScale=Vector3.one*.7f;Destroy(flash.GetComponent<Collider>());flash.GetComponent<Renderer>().sharedMaterial=GetComponent<Renderer>().sharedMaterial;Destroy(flash,.12f);Destroy(gameObject);}
}


