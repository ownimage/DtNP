using UnityEngine;
using UnityEngine.SceneManagement;
public static class NorthPoleCombat {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Initialize(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;Setup();}
 static void Loaded(Scene s,LoadSceneMode mode){Setup();}
 public static void ImproveTree(GameObject tree){if(tree.GetComponent<NorthPoleTreeType>()!=null)return;if(tree.transform.Find("Branch collisions")!=null)return;var root=new GameObject("Branch collisions");root.transform.SetParent(tree.transform,false);for(int i=0;i<3;i++){var box=new GameObject("Foliage collision "+i);box.transform.SetParent(root.transform,false);box.transform.localPosition=new Vector3(0,1.45f+i*1.05f,0);box.AddComponent<BoxCollider>().size=new Vector3(3.3f-i*.8f,1.3f,3.3f-i*.8f);}}
 static void Setup(){var santa=Object.FindAnyObjectByType<SantaPlayer>();if(santa==null||santa.GetComponent<SantaBazooka>()!=null)return;
 // Uniform actor scale keeps the supplied rig, launcher and muzzle calibrated together.
 santa.transform.localScale*=2.55f/2.24f;
 NorthPoleAudio.Ensure();
 if(Camera.main!=null){var rts=Camera.main.GetComponent<NorthPoleRtsCamera>();if(rts==null)rts=Camera.main.gameObject.AddComponent<NorthPoleRtsCamera>();rts.Configure(santa.transform);}
 foreach(var filter in Object.FindObjectsByType<MeshFilter>()){if(filter.sharedMesh!=null&&filter.sharedMesh.name=="Trunk")ImproveTree(filter.transform.parent.gameObject);}
 // Locate the existing branch meshes as well: initial mesh assets can have no name.
 foreach(var collider in Object.FindObjectsByType<CapsuleCollider>())if(collider.gameObject.name.Contains("Pine"))ImproveTree(collider.gameObject);
 santa.gameObject.AddComponent<SantaBazooka>().muzzle=BazookaVisual.Create(santa.transform);
 if(santa.GetComponent<SantaResources>()==null)santa.gameObject.AddComponent<SantaResources>();
 if(santa.GetComponent<SantaHarvesting>()==null)santa.gameObject.AddComponent<SantaHarvesting>();
 var all=Resources.FindObjectsOfTypeAll<SnowmanPlayer>();SnowmanPlayer template=null;foreach(var snowman in all)if(snowman.gameObject.scene.IsValid()){template=snowman;break;}if(template==null){Debug.LogError("Snowman template missing from scene");return;}
 var encounter=new GameObject("Snowman enemy encounter").AddComponent<SnowmanEnemyGame>();encounter.Initialize(santa,template);
 DarkElfIndustry.Begin(encounter);
 NorthPoleHome.Install(santa);
 new GameObject("Carrot snowman portals").AddComponent<TopHatSnowmanSpawns>().Initialize(encounter);
 Debug.Log("Combat ready: Santa, one starting helper and the Dark Elf; top hat factory snowmen require coal; carrot portals spawn independently.");
 }
}



