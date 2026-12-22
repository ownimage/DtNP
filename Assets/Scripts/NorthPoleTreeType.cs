using UnityEngine;
using UnityEngine.SceneManagement;

// Marks the second, supplied tree type. The original prefab and scenes stay intact.
public sealed class NorthPoleTreeType : MonoBehaviour
{
    public const string Resource = "Christmas/Tree_02";
    public Material StumpMaterial;

    public static void ReplaceOriginals(Scene scene)
    {
        var prefab = Resources.Load<GameObject>(Resource);
        if (prefab == null) { Debug.LogError("Second tree prefab missing: " + Resource); return; }
        foreach (var original in scene.GetRootGameObjects())
        {
            if (!original.name.Contains("Pine") || original.GetComponent<CapsuleCollider>() == null || original.GetComponent<NorthPoleTreeType>() != null) continue;
            var tree = Object.Instantiate(prefab, original.transform.position, original.transform.rotation);
            SceneManager.MoveGameObjectToScene(tree, scene);
            tree.name = original.name;
            tree.transform.localScale = original.transform.localScale;
            NorthPoleForestDetail.Configure(tree);
            tree.SetActive(original.activeSelf);
            original.SetActive(false);
            Object.Destroy(original);
        }
    }
}
