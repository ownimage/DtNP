using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
public static class NorthPoleSetup {
 static Material Mat(string name, Color c) { var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color=c; AssetDatabase.CreateAsset(m,"Assets/Art/"+name+".mat"); return m; }
 static Mesh Cone(float radius,float height,int sides) { var v=new System.Collections.Generic.List<Vector3>(); var t=new System.Collections.Generic.List<int>(); for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides; int n=v.Count; v.Add(new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));v.Add(new Vector3(0,height,0));v.Add(new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius));t.Add(n);t.Add(n+1);t.Add(n+2); n=v.Count;v.Add(Vector3.zero);v.Add(new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));v.Add(new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius));t.Add(n);t.Add(n+1);t.Add(n+2);}var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh; }
 static void Part(GameObject parent,string name,Mesh mesh,Material mat,Vector3 p){var g=new GameObject(name);g.transform.SetParent(parent.transform);g.transform.localPosition=p;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;}
 public static void Build(){
 System.IO.Directory.CreateDirectory("Assets/Art");System.IO.Directory.CreateDirectory("Assets/Prefabs");System.IO.Directory.CreateDirectory("Assets/Scenes");
 var snow=Mat("Snow",new Color(.86f,.94f,1));var green=Mat("Pine",new Color(.055f,.25f,.19f));var bark=Mat("Bark",new Color(.29f,.16f,.10f));
 var tree=new GameObject("Snow Pine");
 var trunk=Cone(.24f,2,7);AssetDatabase.CreateAsset(trunk,"Assets/Art/Trunk.asset");Part(tree,"Trunk",trunk,bark,Vector3.zero);
 for(int i=0;i<3;i++){float r=1.65f-i*.4f,h=2.1f-i*.25f,y=.8f+i*1.05f;var foliage=Cone(r,h,7);AssetDatabase.CreateAsset(foliage,"Assets/Art/Branches"+i+".asset");Part(tree,"Branches "+i,foliage,green,new Vector3(0,y,0));var cap=Cone(r*.88f,h*.88f,7);AssetDatabase.CreateAsset(cap,"Assets/Art/Snowcap"+i+".asset");Part(tree,"Snow "+i,cap,snow,new Vector3(0,y+h*.16f,0));}
 var collider=tree.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,2.1f,0);collider.height=4.2f;collider.radius=.7f;
 var prefab=PrefabUtility.SaveAsPrefabAsset(tree,"Assets/Prefabs/SnowPine.prefab");Object.DestroyImmediate(tree);
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Snowfield";ground.transform.localScale=new Vector3(55,.5f,55);ground.transform.position=new Vector3(0,-.25f,0);ground.GetComponent<Renderer>().sharedMaterial=snow;
 Random.InitState(24);for(int i=0;i<65;i++){float x=Random.Range(-24f,24f),z=Random.Range(-24f,24f);if(Mathf.Abs(x)<7 && Mathf.Abs(z)<9)continue;var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab);g.transform.position=new Vector3(x,0,z);g.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);g.transform.localScale=Vector3.one*Random.Range(.7f,1.35f);}
 var hero=(GameObject)PrefabUtility.InstantiatePrefab(prefab);hero.name="Showcase Pine";hero.transform.position=Vector3.zero;hero.transform.localScale=Vector3.one*1.5f;
 var light=new GameObject("Winter Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(40,-35,0);
 RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.52f,.63f,.78f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.66f,.79f,.88f);RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=55;RenderSettings.fogEndDistance=115;
 var cam=new GameObject("RTS Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.position=new Vector3(22,26,-28);cam.transform.LookAt(new Vector3(0,1,0));cam.orthographic=true;cam.orthographicSize=20;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;cam.gameObject.AddComponent<AudioListener>();
 PlayerSettings.companyName="DtNP";PlayerSettings.productName="Defend the North Pole";
 EditorSceneManager.SaveScene(scene,"Assets/Scenes/NorthPole.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/NorthPole.unity",true)};AssetDatabase.SaveAssets();Debug.Log("DTNP_SETUP_COMPLETE");
 }
}

