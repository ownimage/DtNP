// Verification helper, copied only into the scratch Editor folder.
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;

public static class TreeTypeChecks
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static void Require(bool ok, string why) { if (!ok) throw new Exception(why); Debug.Log("TREE_TYPE_OK " + why); }
    static void Call(object o, string n) => o.GetType().GetMethod(n, Flags).Invoke(o, null);
    static void Set(object o, string n, object value) => o.GetType().GetField(n, Flags).SetValue(o, value);
    public static void Check()
    {
        var source = Resources.Load<GameObject>(NorthPoleTreeType.Resource);
        Require(source != null && AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SnowPine.prefab") != null, "new tree and preserved original prefab");
        var filter = source.GetComponentInChildren<MeshFilter>(); var collision = source.GetComponentInChildren<MeshCollider>();
        Require(filter.sharedMesh.triangles.Length / 3 == 24709 && collision.sharedMesh.triangles.Length / 3 == 102, "trimmed tree surface and collision");
        Require(filter.sharedMesh.vertices.Where(v=>v.y < -.45f).All(v=>Mathf.Abs(v.x)<.08f && Mathf.Abs(v.z)<.08f), "white base removed from lower visual mesh");
        Require(collision.sharedMesh.vertices.Where(v=>v.y < -.45f).All(v=>Mathf.Abs(v.x)<.08f && Mathf.Abs(v.z)<.08f), "wide base removed from lower collision hull");
        var trees = UnityEngine.Object.FindObjectsByType<NorthPoleTreeType>();
        Require(trees.Length > 600, "central and outer forests switched: " + trees.Length);
        Require(trees.All(t => t.GetComponent<HarvestableTree>() != null), "all live trees registered for harvest");
        Require(!UnityEngine.Object.FindObjectsByType<MeshFilter>().Any(f => f.sharedMesh != null && f.sharedMesh.name == "Trunk"), "no original tree surface left visible");
        Require(trees.All(t => t.GetComponentsInChildren<Collider>().Length == 1 && t.GetComponentInChildren<MeshCollider>().sharedMesh == collision.sharedMesh), "all trees use trimmed hull without old branch boxes");
        var tree = trees.OrderByDescending(t => t.transform.position.sqrMagnitude).First().GetComponent<HarvestableTree>();
        var home = UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>(); var inventory = SnowmanEnemyGame.Instance.Player.GetComponent<SantaResources>();
        var scale = tree.transform.localScale; var rotation = tree.transform.localRotation; var reservation = tree.GroundReservation;
        int wood = inventory.Wood;
        Require(tree.Fell(inventory, tree.transform.position + Vector3.right * 3), "new tree accepts harvest");
        Require(inventory.Wood == wood + 10 && !tree.Fell(inventory, tree.transform.position), "single ten-wood reward");
        Require(!tree.GetComponentInChildren<Collider>().enabled && tree.GroundReservation == reservation, "felling disables collision and keeps reservation");
        Call(tree, "Update"); Require(tree.State == HarvestableTree.TreeState.Falling, "home pause freezes live fall");
        Call(home, "Resume");
        Set(tree, "animationAt", Time.time - 1); Call(tree, "Update");
        Require(tree.State == HarvestableTree.TreeState.Waiting && !tree.GetComponentInChildren<Renderer>().enabled, "fall hides new mesh");
        var stump = (GameObject)tree.GetType().GetField("stump", Flags).GetValue(tree);
        Require(stump.GetComponent<Renderer>().sharedMaterial == source.GetComponent<NorthPoleTreeType>().StumpMaterial, "brown bark stump retained");
        Set(tree, "cutAt", Time.time - 999); Call(tree, "Update");
        Require(tree.State == HarvestableTree.TreeState.Growing && tree.GetComponentInChildren<Renderer>().enabled, "new mesh regrows");
        Set(tree, "animationAt", Time.time - 3); Call(tree, "Update");
        Require(tree.CanHarvest && tree.GetComponentInChildren<Collider>().enabled && tree.transform.localScale == scale && Quaternion.Angle(tree.transform.localRotation, rotation) < .01f, "mature collision and pose restored");
        // Exercise the autonomous worker against actual replacement-tree hulls.
        var dwarf = DarkElfIndustry.Instance;
        var player = SnowmanEnemyGame.Instance.Player;
        var oldPosition = player.transform.position;
        player.Teleport(SnowmanEnemyGame.Ground(new Vector3(-180,0,-180)));
        int initialCuts = dwarf.TreesCut;
        for (int step = 0; step < 5000 && dwarf.TreesCut == initialCuts; step++) { dwarf.Tick(.05f); Physics.SyncTransforms(); }
        Require(dwarf.TreesCut > initialCuts && dwarf.Wood >= 10, "autonomous dwarf reaches and chops new tree");
        player.Teleport(oldPosition);
        Call(home, "OpenHome");
    }
}
