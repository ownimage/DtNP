using UnityEngine;
using UnityEngine.SceneManagement;

// Built before combat/base spawning; scene assets and their GUIDs stay intact.
public sealed class NorthPoleLandscape : MonoBehaviour
{
    public const float Size = 440f;
    public const int Cells = 220;
    Mesh groundMesh;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != "Snowfield" || !root.activeSelf) continue;
            var landscape = new GameObject("Expanded North Pole landscape");
            SceneManager.MoveGameObjectToScene(landscape, scene);
            landscape.AddComponent<NorthPoleLandscape>().Build(root, scene);
            landscape.AddComponent<NorthPolePixies>();
            break;
        }
    }

    // On the autonomous Santa's four-metre search grid, outside the original scene.
    public static readonly Vector2[] FortClearings =
    {
        new Vector2(-68, 0), new Vector2(-52, -76), new Vector2(76, 0),
        new Vector2(72, -76), new Vector2(-16, 84), new Vector2(76, 76)
    };

    static float RollingHeight(float x, float z)
    {
        // Flat central clearing contains all original actors, targets and forts.
        // Smooth transition avoids a ridge where it meets the rolling snowfields.
        float blend = Mathf.SmoothStep(0, 1, (new Vector2(x, z).magnitude - 32f) / 40f);
        return blend * (3f * Mathf.Sin(x / 45f) * Mathf.Sin(z / 50f)
            + 1.5f * Mathf.Sin((x + z) / 65f));
    }

    static float ClearingDistance(Vector2 point, out Vector2 nearest)
    {
        nearest = default;
        float best = float.PositiveInfinity;
        foreach (var plot in FortClearings)
        {
            float distance = (plot - point).sqrMagnitude;
            if (distance >= best) continue;
            nearest = plot;
            best = distance;
        }
        return Mathf.Sqrt(best);
    }

    public static float Height(float x, float z)
    {
        float distance = ClearingDistance(new Vector2(x, z), out var plot);
        // Include the outermost terrain triangles, then blend into the surrounding hills.
        float blend = (distance - BaseBuildingGame.FootprintRadius - 5) / 16;
        if (blend >= 1) return RollingHeight(x, z);
        return Mathf.SmoothStep(RollingHeight(plot.x, plot.y), RollingHeight(x, z), blend);
    }

    void Build(GameObject original, Scene scene)
    {
        NorthPoleTreeType.ReplaceOriginals(scene);
        var material = original.GetComponent<Renderer>().sharedMaterial;
        original.SetActive(false);
        int row = Cells + 1;
        var vertices = new Vector3[row * row];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[Cells * Cells * 6];
        for (int z = 0; z <= Cells; z++)
        for (int x = 0; x <= Cells; x++)
        {
            float px = -Size / 2 + x * Size / Cells;
            float pz = -Size / 2 + z * Size / Cells;
            vertices[z * row + x] = new Vector3(px, Height(px, pz), pz);
            uv[z * row + x] = new Vector2(px / 8f, pz / 8f);
            if (x == Cells || z == Cells) continue;
            int v = z * row + x, t = (z * Cells + x) * 6;
            triangles[t] = v; triangles[t + 1] = v + row; triangles[t + 2] = v + 1;
            triangles[t + 3] = v + 1; triangles[t + 4] = v + row; triangles[t + 5] = v + row + 1;
        }
        groundMesh = new Mesh { name = "Rolling snowfield 440m" };
        groundMesh.vertices = vertices; groundMesh.uv = uv; groundMesh.triangles = triangles;
        groundMesh.RecalculateNormals(); groundMesh.RecalculateBounds();
        gameObject.AddComponent<MeshFilter>().sharedMesh = groundMesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        gameObject.AddComponent<MeshCollider>().sharedMesh = groundMesh;

        // Replace the original 55m fence with a perimeter beyond the terrain edge.
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Level boundaries") root.SetActive(false);
        for (int i = 0; i < 4; i++)
        {
            var edge = new GameObject("Snowfield boundary");
            edge.transform.SetParent(transform, false);
            edge.transform.localPosition = i < 2
                ? new Vector3(i == 0 ? -Size / 2 : Size / 2, 4, 0)
                : new Vector3(0, 4, i == 2 ? -Size / 2 : Size / 2);
            edge.AddComponent<BoxCollider>().size = i < 2
                ? new Vector3(1, 24, Size + 2) : new Vector3(Size + 2, 24, 1);
        }

        // Copy the active second tree type; preserve the original source assets.
        GameObject pine = null;
        foreach (var root in scene.GetRootGameObjects())
            if (root.activeSelf && (root.name == "Snow Pine" || root.name.StartsWith("SnowPine"))) { pine = root; break; }
        if (pine != null)
        {
            var random = new System.Random(2412);
            for (int i = 0; i < 700; i++)
            {
                float x = (float)random.NextDouble() * (Size - 12) - (Size - 12) / 2;
                float z = (float)random.NextDouble() * (Size - 12) - (Size - 12) / 2;
                if (new Vector2(x, z).magnitude < 36) continue;
                // Consume the same random values so the rest of the forest stays put.
                float yaw = (float)random.NextDouble() * 360;
                float scale = .7f + (float)random.NextDouble() * .65f;
                if (ClearingDistance(new Vector2(x, z), out _) < BaseBuildingGame.FootprintRadius + 6) continue;
                var tree = Instantiate(pine, new Vector3(x, Height(x, z), z),
                    Quaternion.Euler(0, yaw, 0), transform);
                tree.name = "Snow Pine — outer forest";
                tree.transform.localScale = Vector3.one * scale;
                NorthPoleCombat.ImproveTree(tree);
                NorthPoleForestDetail.Configure(tree);
            }
        }
        Physics.SyncTransforms();
    }

    void OnDestroy() { if (groundMesh != null) Destroy(groundMesh); }
}
