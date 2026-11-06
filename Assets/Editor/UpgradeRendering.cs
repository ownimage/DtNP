using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
[InitializeOnLoad] public static class UpgradeRendering {
 static UpgradeRendering(){ if(GraphicsSettings.defaultRenderPipeline==null) EditorApplication.delayCall += Run; }
 [MenuItem("Tools/Defend the North Pole/Apply URP")]
 public static void Run() {
 var pipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
 if(pipeline==null)throw new System.Exception("URP asset missing");
 GraphicsSettings.defaultRenderPipeline=pipeline;
 for(int i=0;i<QualitySettings.names.Length;i++){QualitySettings.SetQualityLevel(i);QualitySettings.renderPipeline=pipeline;}
 foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Art"})) {var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)); var c=m.color;m.shader=Shader.Find("Universal Render Pipeline/Lit");m.SetColor("_BaseColor",c);EditorUtility.SetDirty(m);}
 AssetDatabase.SaveAssets();Debug.Log("DTNP_URP_COMPLETE");
 }
}

