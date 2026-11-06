using UnityEngine;
using UnityEngine.SceneManagement;
public static class NorthPoleCombat {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Initialize(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Setup();}
 static void Loaded(Scene s,LoadSceneMode mode){Setup();}
 public static void ImproveTree(GameObject tree){if(tree.transform.Find("Branch collisions")!=null)return;var root=new GameObject("Branch collisions");root.transform.SetParent(tree.transform,false);for(int i=0;i<3;i++){var box=new GameObject("Foliage collision "+i);box.transform.SetParent(root.transform,false);box.transform.localPosition=new Vector3(0,1.45f+i*1.05f,0);box.AddComponent<BoxCollider>().size=new Vector3(3.3f-i*.8f,1.3f,3.3f-i*.8f);}}
 static void Setup(){var santa=Object.FindAnyObjectByType<SantaPlayer>();if(santa==null||santa.GetComponent<SantaBazooka>()!=null)return;
 foreach(var filter in Object.FindObjectsByType<MeshFilter>()){if(filter.sharedMesh!=null&&filter.sharedMesh.name=="Trunk")ImproveTree(filter.transform.parent.gameObject);}
 // Locate the existing branch meshes as well: initial mesh assets can have no name.
 foreach(var collider in Object.FindObjectsByType<CapsuleCollider>())if(collider.gameObject.name.Contains("Pine"))ImproveTree(collider.gameObject);
 santa.gameObject.AddComponent<SantaBazooka>().muzzle=BazookaVisual.Create(santa.transform);
 var all=Resources.FindObjectsOfTypeAll<SnowmanPlayer>();SnowmanPlayer template=null;foreach(var snowman in all)if(snowman.gameObject.scene.IsValid()){template=snowman;break;}if(template==null){Debug.LogError("Snowman template missing from scene");return;}
 var targets=new GameObject("Snowman targets");int count=0;for(int i=0;i<120&&count<14;i++){float angle=i*2.39996f;float radius=7+(i%5)*3;Vector3 point=new Vector3(Mathf.Cos(angle)*radius,.1f,Mathf.Sin(angle)*radius);if(Vector3.Distance(point,santa.transform.position)<5||Physics.CheckCapsule(point+Vector3.up*.7f,point+Vector3.up*1.8f,.7f,~(1<<2),QueryTriggerInteraction.Ignore))continue;var enemy=Object.Instantiate(template.gameObject,point,Quaternion.Euler(0,i*47,0),targets.transform);enemy.name="Snowman Target "+(++count);var movement=enemy.GetComponent<SnowmanPlayer>();movement.enabled=false;var cc=enemy.GetComponent<CharacterController>();if(cc!=null)cc.enabled=false;foreach(Transform part in enemy.GetComponentsInChildren<Transform>(true))part.gameObject.layer=0;var collider=enemy.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,1.2f,0);collider.height=2.4f;collider.radius=.62f;enemy.AddComponent<SnowmanTarget>();enemy.SetActive(true);}
 Debug.Log("Combat ready: "+count+" snowmen spawned");
 }
}



