using System.Collections.Generic;
using UnityEngine;

// The only weapon visual. Kept separate from the skinned character so aiming stays independent.
public sealed class BazookaVisual : MonoBehaviour
{
    readonly List<Object> owned = new List<Object>();

    static void Release(Object item)
    {
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }

    Material MakeMaterial(string label, Color color, float metallic = 0)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = label;
        material.color = color;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", .32f);
        owned.Add(material);
        return material;
    }

    void Shape(string label, PrimitiveType type, Vector3 position, Vector3 scale,
        Quaternion rotation, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = label;
        part.layer = 2;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localRotation = rotation;
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Release(collider);
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    void Tube(Material material)
    {
        // Closed cross section with an open bore, rather than a solid cylinder end cap.
        var profile = new Vector2[] {
            new Vector2(-.58f,.17f), new Vector2(-.50f,.17f),
            new Vector2(-.43f,.115f), new Vector2(.49f,.115f),
            new Vector2(.56f,.155f), new Vector2(.65f,.155f),
            new Vector2(.65f,.095f), new Vector2(.50f,.075f),
            new Vector2(-.44f,.075f), new Vector2(-.58f,.115f),
            new Vector2(-.58f,.17f)
        };
        const int sides = 32;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int ring = 0; ring < profile.Length; ring++)
        {
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                vertices.Add(new Vector3(Mathf.Cos(a) * profile[ring].y,
                    Mathf.Sin(a) * profile[ring].y, profile[ring].x));
                if (ring == 0 || i == sides) continue;
                int n = ring * (sides + 1) + i;
                triangles.Add(n); triangles.Add(n - sides - 1); triangles.Add(n + 1);
                triangles.Add(n + 1); triangles.Add(n - sides - 1); triangles.Add(n - sides);
            }
        }
        var mesh = new Mesh { name = "Hollow bazooka barrel" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        owned.Add(mesh);
        var tube = new GameObject("Hollow barrel");
        tube.layer = 2;
        tube.transform.SetParent(transform, false);
        tube.AddComponent<MeshFilter>().sharedMesh = mesh;
        tube.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    public static Transform Create(Transform player)
    {
        var supplied = player.GetComponent<SantaImportedVisual>();
        if (supplied != null) return supplied.CreateWeapon();
        var root = new GameObject("Bazooka");
        root.layer = 2;
        root.transform.SetParent(player, false);
        root.transform.localPosition = new Vector3(.455f, 1.655f, .29f);
        var visual = root.AddComponent<BazookaVisual>();
        var metal = visual.MakeMaterial("Bazooka charcoal", new Color(.065f,.075f,.10f), .35f);
        var brass = visual.MakeMaterial("Bazooka brass", new Color(.72f,.47f,.14f), .55f);
        var grip = visual.MakeMaterial("Bazooka grip", new Color(.14f,.075f,.05f));
        visual.Tube(metal);
        var alongBarrel = Quaternion.Euler(90, 0, 0);
        visual.Shape("Muzzle brass band", PrimitiveType.Cylinder, new Vector3(0,0,.46f),
            new Vector3(.27f,.035f,.27f), alongBarrel, brass);
        visual.Shape("Rear brass band", PrimitiveType.Cylinder, new Vector3(0,0,-.39f),
            new Vector3(.26f,.03f,.26f), alongBarrel, brass);
        visual.Shape("Receiver", PrimitiveType.Cube, new Vector3(0,-.075f,.13f),
            new Vector3(.19f,.16f,.32f), Quaternion.identity, metal);
        visual.Shape("Shoulder rest", PrimitiveType.Cube, new Vector3(-.15f,-.145f,-.175f),
            new Vector3(.35f,.08f,.23f), Quaternion.identity, grip);
        visual.Shape("Grip", PrimitiveType.Capsule, new Vector3(0,-.30f,.12f),
            new Vector3(.105f,.165f,.12f), Quaternion.Euler(-15,0,0), grip);
        visual.Shape("Angled fore-end grip", PrimitiveType.Capsule, new Vector3(-.17f,-.13f,.49f),
            new Vector3(.095f,.20f,.105f), Quaternion.Euler(0,0,-60), grip);
        visual.Shape("Sight", PrimitiveType.Cube, new Vector3(0,.14f,.28f),
            new Vector3(.04f,.10f,.05f), Quaternion.identity, brass);
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(root.transform, false);
        muzzle.localPosition = Vector3.forward * .74f;
        var pose = player.GetComponent<SantaWeaponPose>();
        if (pose == null) pose = player.gameObject.AddComponent<SantaWeaponPose>();
        pose.Initialize(root.transform);
        pose.ApplyPose();
        return muzzle;
    }

    void OnDestroy()
    {
        foreach (var item in owned) if (item != null) Release(item);
    }
}
