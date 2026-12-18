using System.Collections.Generic;
using UnityEngine;

// Scene-owned flight and deposits; scaled time respects Home pause.
public sealed class NorthPolePixies : MonoBehaviour
{
    public int Count = 8;
    public float Speed = 5;
    public float DropsPerMinute = 3;
    sealed class Flyer
    {
        public NorthPolePixieFlight Flight;
        public Vector3 Target;
        public float Clock, Drop;
    }
    readonly List<Flyer> flyers = new List<Flyer>();
    readonly List<Vector3> deposits = new List<Vector3>();
    public IReadOnlyList<Vector3> Deposits => deposits;
    GameObject prefab;
    Material dustMaterial, clumpMaterial;
    Texture2D sparkleTexture;
    const int MaximumDeposits = 256;
    void Start()
    {
        prefab = Resources.Load<GameObject>("Christmas/Pixie");
        clumpMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        clumpMaterial.SetColor("_BaseColor", new Color(1,.65f,.015f));
        clumpMaterial.enableInstancing=true;
        clumpMaterial.EnableKeyword("_EMISSION");
        clumpMaterial.SetColor("_EmissionColor", new Color(3.5f,1.8f,.015f));
        dustMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        dustMaterial.SetColor("_BaseColor", new Color(3, 2.5f, .05f, 1));
        dustMaterial.SetFloat("_Surface", 1);
        dustMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        dustMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        dustMaterial.SetFloat("_ZWrite", 0);
        dustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dustMaterial.renderQueue = 3000;
        sparkleTexture = new Texture2D(32,32,TextureFormat.RGBA32,false);
        sparkleTexture.wrapMode = TextureWrapMode.Clamp;
        for(int y=0;y<32;y++) for(int x=0;x<32;x++)
        {
            float u=Mathf.Abs((x-15.5f)/15.5f), v=Mathf.Abs((y-15.5f)/15.5f);
            float core=Mathf.Clamp01(1-Mathf.Sqrt(u*u+v*v)*2);
            float star=Mathf.Pow(Mathf.Clamp01(1-Mathf.Min(u,v)*12),2)*Mathf.Pow(1-Mathf.Max(u,v),2);
            sparkleTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Max(core,star)));
        }
        sparkleTexture.Apply();
        dustMaterial.SetTexture("_BaseMap",sparkleTexture);
    }
    Vector3 NextDestination(Vector3 from)
    {
        Vector2 step = Random.insideUnitCircle.normalized * Random.Range(20f,50f);
        float x=Mathf.Clamp(from.x+step.x,-175,175), z=Mathf.Clamp(from.z+step.y,-175,175);
        return new Vector3(x,NorthPoleLandscape.Height(x,z)+Random.Range(7f,12f),z);
    }
    void Update()
    {
        if (prefab == null || Time.deltaTime <= 0) return;
        Count = Mathf.Clamp(Count,0,30);
        while (flyers.Count > Count)
        {
            int i = flyers.Count-1;
            Destroy(flyers[i].Flight.gameObject); flyers.RemoveAt(i);
        }
        while (flyers.Count < Count)
        {
            Vector2 start = Random.insideUnitCircle * 38;
            var position = new Vector3(start.x, NorthPoleLandscape.Height(start.x,start.y)+9,start.y);
            var actor = Instantiate(prefab,position,Quaternion.identity,transform);
            actor.name = "Roaming Pixie";
            foreach(var c in actor.GetComponentsInChildren<Collider>()) c.enabled=false;
            flyers.Add(new Flyer { Flight=actor.GetComponent<NorthPolePixieFlight>(), Target=NextDestination(position), Drop=Random.Range(.7f,.95f) });
        }
        foreach(var f in flyers)
        {
            f.Clock += Time.deltaTime;
            var t=f.Flight.transform;
            if(Vector3.Distance(t.position,f.Target)<1) f.Target=NextDestination(t.position);
            Vector3 direction=f.Target-t.position;
            if(direction.sqrMagnitude>.01f) t.rotation=Quaternion.Slerp(t.rotation,Quaternion.LookRotation(-direction),Time.deltaTime*2);
            t.position=Vector3.MoveTowards(t.position,f.Target,Mathf.Clamp(Speed,0,15)*Time.deltaTime);
            f.Flight.Sample(f.Clock);
            f.Drop += Time.deltaTime*Mathf.Clamp(DropsPerMinute,0,12)/60;
            if(f.Drop>=1) { f.Drop-=1; Deposit(t.position); }
        }
    }
    void Deposit(Vector3 position)
    {
        position.y=NorthPoleLandscape.Height(position.x,position.z)+.45f;
        // Nearby drops enrich an existing clump rather than adding unbounded effects.
        foreach(var p in deposits) if((p-position).sqrMagnitude<9) return;
        if(deposits.Count>=MaximumDeposits) return;
        deposits.Add(position);
        var go=new GameObject("Pixie dust clump");go.transform.SetParent(transform);go.transform.position=position;
        // Emissive grains give the deposit a persistent, readable centre even between sparkles.
        for(int i=0;i<7;i++)
        {
            var grain=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            grain.name="Glowing dust grain";grain.transform.SetParent(go.transform,false);
            float angle=i*Mathf.PI*2/7;
            var offset=new Vector3(Mathf.Cos(angle)*.48f,0,Mathf.Sin(angle)*.48f);
            grain.transform.position=position+offset;
            grain.transform.position=new Vector3(grain.transform.position.x,NorthPoleLandscape.Height(grain.transform.position.x,grain.transform.position.z)+.14f,grain.transform.position.z);
            grain.transform.localScale=new Vector3(.42f,.24f,.36f);
            Destroy(grain.GetComponent<Collider>());
            var r=grain.GetComponent<Renderer>();r.sharedMaterial=clumpMaterial;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        go.AddComponent<PixieDustClump>().Owner=this;
        var ps=go.AddComponent<ParticleSystem>();
        var main=ps.main;main.startLifetime=1.6f;main.startSpeed=.3f;main.startSize=new ParticleSystem.MinMaxCurve(.25f,.65f);
        main.startColor=new Color(1,.85f,.03f);main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var emission=ps.emission;emission.rateOverTime=12;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=1.05f;shape.scale=new Vector3(1,.3f,1);
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=dustMaterial;
        ps.Simulate(1.6f,true,true);ps.Play();
    }
    internal void RemoveDeposit(Vector3 position) => deposits.Remove(position);
    void OnDestroy() { if(dustMaterial!=null) Destroy(dustMaterial); if(clumpMaterial!=null) Destroy(clumpMaterial); if(sparkleTexture!=null) Destroy(sparkleTexture); }
}
