using UnityEngine;

// Imported models have no live gameplay role. Only the open viewer advances them.
internal sealed class NorthPoleChristmasShowreel
{
    readonly GameObject model;
    readonly AnimationClip walk;
    float elapsed;
    public Bounds Bounds { get; }
    public bool Walking => walk != null;
    public Vector3 Displacement => model.transform.localPosition;

    public NorthPoleChristmasShowreel(GameObject prefab, Transform stage)
    {
        model = Object.Instantiate(prefab, stage, false);
        model.transform.localRotation = Quaternion.Euler(0, 180, 0);
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var animator in model.GetComponentsInChildren<Animator>(true))
        {
            if (animator.runtimeAnimatorController != null)
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                    if (clip.name == "GingerbreadWalk") walk = clip;
            animator.enabled = false;
        }
        foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        Bounds bounds = default; bool found = false;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            Mesh surface = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
            var b = surface.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = renderer.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (found) bounds.Encapsulate(p); else { bounds = new Bounds(p, Vector3.zero); found = true; }
            }
        }
        Bounds = bounds;
        Restart();
    }

    public void Restart()
    {
        elapsed = 0;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0, 180, 0);
        model.SetActive(true);
        walk?.SampleAnimation(model, 0);
    }
    public void Hide() => model.SetActive(false);
    public void Advance(float seconds)
    {
        if (walk == null) return;
        elapsed += Mathf.Clamp(seconds, 0, .1f);
        walk.SampleAnimation(model, Mathf.Repeat(elapsed, walk.length));
        // A continuous level route stays inside the isolated snowy clearing.
        const float radius = 4, speed = .75f;
        float angle = elapsed * speed / radius;
        model.transform.localPosition = new Vector3(radius * (Mathf.Cos(angle) - 1), 0, radius * Mathf.Sin(angle));
        var direction = new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle));
        model.transform.localRotation = Quaternion.LookRotation(-direction);
    }
}
