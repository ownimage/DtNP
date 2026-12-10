using UnityEngine;

// Progress-driven assembly for any intact building mesh. The fixed parent keeps
// work/output points and dust grounded while only the visual rises and turns.
public sealed class BuildingEmergence : MonoBehaviour
{
    public float Turns = 1;
    public float BurialDepth = .2f;
    public bool Complete { get; private set; }
    public float Progress { get; private set; }
    Transform visual;
    Vector3 restingPosition;
    Quaternion restingRotation;
    float height, radius;
    Collider[] solids;
    ParticleSystem dust;
    bool showreel;
    Material dustMaterial;
    Texture2D dustTexture;

    public void Begin(Transform model, bool useUnscaledTime = false)
    {
        showreel = useUnscaledTime;
        visual = model; restingPosition = model.localPosition; restingRotation = model.localRotation;
        var renderers = model.GetComponentsInChildren<Renderer>();
        var bounds = new Bounds(model.position, Vector3.zero);
        if (renderers.Length > 0) { bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds); }
        height = bounds.size.y; radius = new Vector2(bounds.extents.x, bounds.extents.z).magnitude + .25f;
        solids = model.GetComponentsInChildren<Collider>(); foreach (var c in solids) c.enabled = false;
        CreateDust(); Reveal(0);
    }
    public void Reveal(float value)
    {
        if (visual == null || Complete) return;
        Progress = Mathf.Clamp01(value);
        float t = Mathf.SmoothStep(0, 1, Progress);
        visual.localPosition = restingPosition - Vector3.up * (height + BurialDepth) * (1 - t);
        visual.localRotation = restingRotation * Quaternion.Euler(0, -360 * Turns * (1 - t), 0);
        if (Progress >= 1)
        {
            Complete = true; visual.localPosition = restingPosition; visual.localRotation = restingRotation;
            foreach (var c in solids) if (c != null) c.enabled = true;
            // Fade the remaining puffs rather than cutting the cloud off.
            dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
    void CreateDust()
    {
        var go = new GameObject("Swirling construction dust"); go.transform.SetParent(transform, false);
        dust = go.AddComponent<ParticleSystem>(); dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = dust.main; main.useUnscaledTime = showreel; main.loop = true; main.playOnAwake = false; main.maxParticles = 100;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.65f, 1.2f); main.startSize = new ParticleSystem.MinMaxCurve(.45f, .9f);
        main.startSpeed = .15f; main.startColor = new Color(.55f, .47f, .36f, .8f); main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = dust.emission; emission.rateOverTime = 55;
        var shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius * .95f; shape.radiusThickness = .3f;
        go.transform.localPosition = Vector3.up * .12f; shape.rotation = new Vector3(90, 0, 0);
        var velocity = dust.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.y = .6f; velocity.orbitalY = 2.4f; velocity.radial = .2f;
        var color = dust.colorOverLifetime; color.enabled = true;
        var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.85f, .15f), new GradientAlphaKey(0, 1) }); color.color = fade;
        // A Resources material retains the particle shader in standalone builds.
        var template = Resources.Load<Material>("Buildings/ConstructionDust");
        dustMaterial = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        dustMaterial.SetFloat("_Surface", 1); dustMaterial.SetFloat("_Blend", 0);
        dustMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        dustMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        dustMaterial.SetFloat("_ZWrite", 0); dustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); dustMaterial.renderQueue = 3000;
        dustTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        dustTexture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
        {
            float distance = new Vector2((x - 15.5f) / 15.5f, (y - 15.5f) / 15.5f).magnitude;
            float alpha = Mathf.Pow(Mathf.Clamp01(1 - distance), 1.4f);
            dustTexture.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        dustTexture.Apply(); dustMaterial.SetTexture("_BaseMap", dustTexture);
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = dustMaterial;
        dust.Play();
    }
    void Update()
    {
        if (dust == null || showreel) return;
        bool paused = SnowmanEnemyGame.Instance != null && SnowmanEnemyGame.Instance.EnemiesPaused;
        if (paused) { if (dust.isPlaying) dust.Pause(); }
        else if (dust.isPaused) dust.Play();
    }
    void OnDestroy() { if (dustMaterial != null) Destroy(dustMaterial); if (dustTexture != null) Destroy(dustTexture); }
}
