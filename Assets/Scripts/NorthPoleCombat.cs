using UnityEngine;
using UnityEngine.SceneManagement;
public static class NorthPoleCombat {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Initialize(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Setup();}
 static void Loaded(Scene s,LoadSceneMode mode){Setup();}
 public static void ImproveTree(GameObject tree){if(tree.transform.Find("Branch collisions")!=null)return;var root=new GameObject("Branch collisions");root.transform.SetParent(tree.transform,false);for(int i=0;i<3;i++){var box=new GameObject("Foliage collision "+i);box.transform.SetParent(root.transform,false);box.transform.localPosition=new Vector3(0,1.45f+i*1.05f,0);box.AddComponent<BoxCollider>().size=new Vector3(3.3f-i*.8f,1.3f,3.3f-i*.8f);}}
 static void Setup(){var santa=Object.FindFirstObjectByType<SantaPlayer>();if(santa==null||santa.GetComponent<SantaBazooka>()!=null)return;
 foreach(var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){if(filter.sharedMesh!=null&&filter.sharedMesh.name=="Trunk")ImproveTree(filter.transform.parent.gameObject);}
 // Locate the existing branch meshes as well: initial mesh assets can have no name.
 foreach(var collider in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None))if(collider.gameObject.name.Contains("Pine"))ImproveTree(collider.gameObject);
 var weapon=new GameObject("Bazooka");weapon.transform.SetParent(santa.transform,false);weapon.transform.localPosition=new Vector3(.48f,1.25f,.22f);var barrel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);barrel.name="Bazooka barrel";barrel.transform.SetParent(weapon.transform,false);barrel.transform.localRotation=Quaternion.Euler(90,0,0);barrel.transform.localScale=new Vector3(.22f,.6f,.22f);Object.Destroy(barrel.GetComponent<Collider>());barrel.layer=2;var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=new Color(.075f,.09f,.12f);barrel.GetComponent<Renderer>().material=mat;
 var muzzle=new GameObject("Muzzle").transform;muzzle.SetParent(weapon.transform,false);muzzle.localPosition=Vector3.forward*.72f;santa.gameObject.AddComponent<SantaBazooka>().muzzle=muzzle;
 var all=Resources.FindObjectsOfTypeAll<SnowmanPlayer>();SnowmanPlayer template=null;foreach(var snowman in all)if(snowman.gameObject.scene.IsValid()){template=snowman;break;}if(template==null){Debug.LogError("Snowman template missing from scene");return;}
 var targets=new GameObject("Snowman targets");int count=0;for(int i=0;i<120&&count<14;i++){float angle=i*2.39996f;float radius=7+(i%5)*3;Vector3 point=new Vector3(Mathf.Cos(angle)*radius,.1f,Mathf.Sin(angle)*radius);if(Vector3.Distance(point,santa.transform.position)<5||Physics.CheckCapsule(point+Vector3.up*.7f,point+Vector3.up*1.8f,.7f,~(1<<2),QueryTriggerInteraction.Ignore))continue;var enemy=Object.Instantiate(template.gameObject,point,Quaternion.Euler(0,i*47,0),targets.transform);enemy.name="Snowman Target "+(++count);var movement=enemy.GetComponent<SnowmanPlayer>();movement.enabled=false;var cc=enemy.GetComponent<CharacterController>();if(cc!=null)cc.enabled=false;foreach(Transform part in enemy.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;var collider=enemy.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,1.2f,0);collider.height=2.4f;collider.radius=.62f;enemy.AddComponent<SnowmanTarget>();enemy.SetActive(true);}
 Debug.Log("Combat ready: "+count+" snowmen spawned");
 }
}

