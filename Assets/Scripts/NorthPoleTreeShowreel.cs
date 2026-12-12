using System;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed class NorthPoleTreeShowreel : IDisposable
{
    readonly HarvestableTree tree;
    readonly Transform santa, dwarf, axe;
    readonly AnimationClip dwarfWork, dwarfIdle;
    readonly Material axeWood, axeSteel;
    float untilChop, chopTime;
    bool cutting, useDwarf;
    static readonly Quaternion SantaFacing = Quaternion.LookRotation(Vector3.right);

    public Bounds Bounds { get; }
    public bool UsesDwarf => useDwarf;

    public NorthPoleTreeShowreel(Transform stage, Transform pine, Transform santaSource,
        Transform dwarfSource, Func<Transform,Transform,bool,Bounds> copyMeshes)
    {
        var treeRoot = new GameObject("Showreel pine").transform;
        treeRoot.SetParent(stage, false);
        Bounds = copyMeshes(pine, treeRoot, false);
        if(pine.TryGetComponent<NorthPoleTreeType>(out var sourceType))
            treeRoot.gameObject.AddComponent<NorthPoleTreeType>().StumpMaterial=sourceType.StumpMaterial;
        tree = treeRoot.gameObject.AddComponent<HarvestableTree>();
        tree.ConfigureShowreel();

        santa = new GameObject("Santa cutter").transform;
        santa.SetParent(stage, false);
        var santaBounds = copyMeshes(santaSource, santa, true);
        santa.localPosition = new Vector3(-1.62f, stage.position.y - santaBounds.min.y, 0);
        santa.localRotation = SantaFacing;

        axe = new GameObject("Santa's showreel axe").transform;
        axe.SetParent(santa, false);
        axe.localPosition = new Vector3(.55f, 1.38f, .62f);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        axeWood = new Material(shader) { color = new Color(.33f, .17f, .075f) };
        axeSteel = new Material(shader) { color = new Color(.57f, .64f, .7f) };
        AxePart("Handle", new Vector3(0,.39f,0), new Vector3(.074f,.85f,.074f), axeWood);
        AxePart("Steel head", new Vector3(0,.77f,.08f), new Vector3(.12f,.27f,.3f), axeSteel);

        if (dwarfSource != null)
        {
            var rig = dwarfSource.Find("Imported rig");
            var animator = dwarfSource.GetComponent<Animator>();
            if (rig != null && animator != null && animator.runtimeAnimatorController != null)
            {
                dwarf = new GameObject("Evil Dwarf cutter").transform;
                dwarf.SetParent(stage, false);
                dwarf.localPosition = Vector3.left * 2.35f;
                dwarf.localRotation = SantaFacing * Quaternion.Euler(0,-18,0);
                dwarf.localScale = dwarfSource.lossyScale;
                var copy = Object.Instantiate(rig, dwarf, false);
                copy.name = rig.name;
                foreach (var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>())
                    skin.updateWhenOffscreen = true;
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                {
                    if (clip.name == "DarkElfBuildMine") dwarfWork = clip;
                    else if (clip.name == "DarkElfIdle") dwarfIdle = clip;
                }
                dwarf.gameObject.SetActive(false);
            }
        }

        var framing = Bounds;
        framing.Encapsulate(stage.position + new Vector3(-2.9f, 0, 0));
        framing.Encapsulate(stage.position + new Vector3(framing.size.y * 1.05f, 1, 0));
        Bounds = framing;
    }

    void AxePart(string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(axe, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    public bool CanUseDwarf => dwarf != null;

    public void SelectCutter(bool evilDwarf)
    {
        if (evilDwarf && !CanUseDwarf) return;
        useDwarf = evilDwarf;
        santa.gameObject.SetActive(!useDwarf);
        if (dwarf != null) dwarf.gameObject.SetActive(useDwarf);
        Restart();
    }

    public void Restart()
    {
        tree.ResetShowreel();
        cutting = false;
        chopTime = 0;
        untilChop = .85f;
        PoseCutter(false);
    }

    public void Advance(float dt)
    {
        if (!tree.CanHarvest) return;
        if (!cutting)
        {
            untilChop -= dt;
            if (untilChop > 0) return;
            cutting = true;
        }
        chopTime += dt;
        PoseCutter(true);
        float duration = useDwarf ? DarkElfIndustry.ChopSeconds : SantaHarvesting.ChopSeconds;
        if (chopTime < duration) return;
        tree.Fell(useDwarf ? dwarf.position : santa.position);
        cutting = false;
        chopTime = 0;
        untilChop = .85f;
        PoseCutter(false);
    }

    void PoseCutter(bool chopping)
    {
        if (useDwarf)
        {
            var clip = chopping ? dwarfWork : dwarfIdle;
            if (clip != null) clip.SampleAnimation(dwarf.gameObject, Mathf.Repeat(chopTime, clip.length));
            return;
        }
        // Santa's combat rig has no chop clip. Stage a body lean and axe swing.
        float swing = chopping ? Mathf.Cos(chopTime * 3 * Mathf.PI / SantaHarvesting.ChopSeconds * 2) : 0;
        axe.localRotation = Quaternion.Euler(32 + swing * 69, 0, 0);
        santa.localRotation = SantaFacing * Quaternion.Euler(swing * 8, 0, 0);
    }

    public void Dispose()
    {
        Object.Destroy(axeWood);
        Object.Destroy(axeSteel);
    }
}
