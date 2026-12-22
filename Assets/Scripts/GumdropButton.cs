using UnityEngine;

public sealed class GumdropButton : MonoBehaviour
{
    Vector3 heading;
    Transform owner;
    float age;
    static Material red, green, gold;
    public static void Fire(Vector3 origin, Vector3 aim, Transform source, int colour)
    {
        var shot = GameObject.CreatePrimitive(PrimitiveType.Sphere); shot.name = "Gumdrop button " + (colour+1);
        shot.transform.position = origin; shot.transform.localScale = new Vector3(.22f,.22f,.14f);
        var collider = shot.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
        if (red == null)
        {
            Material Make(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = c; return m; }
            red = Make(new Color(.9f,.1f,.15f)); green = Make(new Color(.1f,.9f,.3f)); gold = Make(new Color(1,.75f,.08f));
        }
        shot.GetComponent<Renderer>().sharedMaterial = colour == 0 ? red : colour == 1 ? green : gold;
        var bullet = shot.AddComponent<GumdropButton>(); bullet.heading = (aim-origin).normalized; bullet.owner = source;
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused || !NorthPoleMatch.CanChange) return;
        float distance = 20 * Time.deltaTime;
        RaycastHit? nearest = null;
        foreach (var hit in Physics.SphereCastAll(transform.position,.09f,heading,distance,~(1<<2),QueryTriggerInteraction.Ignore))
            if ((owner == null || !hit.transform.IsChildOf(owner)) && (!nearest.HasValue || hit.distance < nearest.Value.distance)) nearest = hit;
        if (nearest.HasValue)
        {
            var target = NorthPoleDamage.Target(nearest.Value.collider);
            if (NorthPoleDamage.Hostile(target,NorthPoleSide.Santa,owner)) ((INorthPoleDamageable)target).Damage(8);
            Destroy(gameObject); return;
        }
        transform.position += heading*distance; age += Time.deltaTime;
        if (age > 2) Destroy(gameObject);
    }
}
