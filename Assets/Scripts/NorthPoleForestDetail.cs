using UnityEngine;

// Each screen chooses its own forest detail, including network clients.
public static class NorthPoleForestDetail
{
    public static void Configure(GameObject tree)
    {
        if(tree.GetComponent<LODGroup>()!=null)return;
        var reduced=Resources.Load<Mesh>("NorthPoleTreeReduced");
        if(reduced==null)return;
        var filter=tree.GetComponentInChildren<MeshFilter>();
        if(filter==null)return;
        var full=filter.GetComponent<MeshRenderer>();
        if(full==null)return;
        var child=new GameObject("Distant tree detail");child.transform.SetParent(filter.transform,false);
        child.AddComponent<MeshFilter>().sharedMesh=reduced;
        var renderer=child.AddComponent<MeshRenderer>();renderer.sharedMaterials=full.sharedMaterials;
        renderer.shadowCastingMode=full.shadowCastingMode;renderer.receiveShadows=full.receiveShadows;
        var group=tree.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.18f,new Renderer[]{full}),new LOD(.008f,new Renderer[]{renderer})});
        group.RecalculateBounds();
    }
}
