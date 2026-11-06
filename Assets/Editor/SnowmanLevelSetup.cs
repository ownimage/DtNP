using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
[InitializeOnLoad]
public static class SnowmanLevelSetup {
 const string Marker="Assets/Scenes/SnowmanLevel.ready.txt";
 static SnowmanLevelSetup(){EditorApplication.delayCall+=TryBuild;}
 static void TryBuild(){if(Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(Marker))return;if(EditorSceneManager.GetActiveScene().isDirty){Debug.Log("Snowman level ready to build: save your scene, then use Tools > Defend the North Pole > Build Snowman Level.");return;}Build();}
 static Material MakeMat(string name,Color c){string path="Assets/Art/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}mat.color=c;mat.SetFloat("_Smoothness",.15f);return mat;}
 static GameObject Shape(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());g.layer=2;return g;}
 [MenuItem("Tools/Defend the North Pole/Build Snowman Level")]
 public static void Build(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)return;
 EditorSceneManager.OpenScene("Assets/Scenes/NorthPole.unity");
 var old=GameObject.Find("Snowman Player");if(old!=null)Object.DestroyImmediate(old);
 var white=MakeMat("Snowman Snow",new Color(.94f,.98f,1));var coal=MakeMat("Snowman Coal",new Color(.035f,.045f,.065f));var orange=MakeMat("Carrot",new Color(1,.32f,.035f));var red=MakeMat("Scarf Red",new Color(.75f,.025f,.065f));var wood=MakeMat("Twig",new Color(.24f,.12f,.07f));
 var player=new GameObject("Snowman Player");player.layer=2;player.transform.position=new Vector3(0,.1f,-7);
 var visual=new GameObject("Cartoon Snowman");visual.transform.SetParent(player.transform,false);
 Shape(visual.transform,"Round snow body",PrimitiveType.Sphere,new Vector3(0,.65f,0),new Vector3(1.25f,1.3f,1.15f),white);
 Shape(visual.transform,"Head",PrimitiveType.Sphere,new Vector3(0,1.65f,0),Vector3.one*.86f,white);
 for(int i=-1;i<=1;i+=2){Shape(visual.transform,"Coal eye",PrimitiveType.Sphere,new Vector3(i*.17f,1.77f,.38f),Vector3.one*.11f,coal);var arm=Shape(visual.transform,"Twig arm",PrimitiveType.Cylinder,new Vector3(i*.82f,1.1f,0),new Vector3(.065f,.36f,.065f),wood);arm.transform.localRotation=Quaternion.Euler(0,0,i*65);}
 var nose=Shape(visual.transform,"Carrot nose",PrimitiveType.Capsule,new Vector3(0,1.63f,.5f),new Vector3(.13f,.22f,.13f),orange);nose.transform.localRotation=Quaternion.Euler(90,0,0);
 for(int i=0;i<5;i++){float a=(i-2)*.35f;Shape(visual.transform,"Smile",PrimitiveType.Sphere,new Vector3(Mathf.Sin(a)*.22f,1.5f-Mathf.Cos(a)*.09f,.38f),Vector3.one*.045f,coal);}
 for(int i=0;i<3;i++)Shape(visual.transform,"Button",PrimitiveType.Sphere,new Vector3(0,.45f+i*.25f,.56f),Vector3.one*.09f,coal);
 Shape(visual.transform,"Scarf collar",PrimitiveType.Cylinder,new Vector3(0,1.29f,0),new Vector3(.83f,.09f,.83f),red);
 var tail=Shape(visual.transform,"Scarf tail",PrimitiveType.Cube,new Vector3(.26f,1.02f,.51f),new Vector3(.18f,.48f,.09f),red);tail.transform.localRotation=Quaternion.Euler(0,0,-12);
 Shape(visual.transform,"Hat brim",PrimitiveType.Cylinder,new Vector3(0,2.04f,0),new Vector3(.98f,.045f,.98f),coal);Shape(visual.transform,"Top hat",PrimitiveType.Cylinder,new Vector3(0,2.25f,0),new Vector3(.61f,.21f,.61f),coal);Shape(visual.transform,"Hat ribbon",PrimitiveType.Cylinder,new Vector3(0,2.1f,0),new Vector3(.63f,.055f,.63f),red);
 var controller=player.AddComponent<CharacterController>();controller.center=new Vector3(0,1.12f,0);controller.height=2.24f;controller.radius=.48f;controller.stepOffset=.3f;player.AddComponent<SnowmanPlayer>().visual=visual.transform;
 PrefabUtility.SaveAsPrefabAsset(player,"Assets/Prefabs/SnowmanPlayer.prefab");
 var camera=Camera.main;camera.orthographic=false;camera.fieldOfView=55;camera.transform.position=player.transform.position+new Vector3(4,5,-8);camera.transform.LookAt(player.transform.position+Vector3.up*1.5f);camera.gameObject.AddComponent<SnowmanFollowCamera>().target=player.transform;
 var boundary=new GameObject("Level boundaries");for(int i=0;i<4;i++){var wall=new GameObject("Invisible boundary");wall.transform.parent=boundary.transform;wall.transform.position=i<2?new Vector3(i==0?-27:27,3,0):new Vector3(0,3,i==2?-27:27);wall.AddComponent<BoxCollider>().size=i<2?new Vector3(1,6,55):new Vector3(55,6,1);}
 EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Scenes/SnowmanExploration.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/SnowmanExploration.unity",true)};System.IO.File.WriteAllText(Marker,"Snowman exploration level generated.");AssetDatabase.Refresh();AssetDatabase.SaveAssets();Debug.Log("DTNP_SNOWMAN_LEVEL_COMPLETE");
 }
}
