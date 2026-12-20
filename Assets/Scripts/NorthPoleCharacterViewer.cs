using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

// A standalone set outside the gameplay camera's range.
internal sealed class NorthPoleCharacterViewer : System.IDisposable
{
    readonly GameObject stage;
    readonly Camera camera;
    readonly List<Mesh> bakedMeshes = new List<Mesh>();
    readonly RenderTexture portrait;
    readonly Vector3 center;
    readonly float framingDistance;
    readonly NorthPoleAttackShowreel attack;
    readonly NorthPoleBuildingShowreel building;
    readonly NorthPoleTreeShowreel tree;
    readonly NorthPoleFortShowreel fort;
    readonly NorthPoleStoneSpawnShowreel stoneSpawn;
    readonly NorthPoleChristmasShowreel christmas;
    Vector3 focus;
    CameraDrag drag;
    float yaw, pitch, zoom;
    public bool TouchOrbits { get; set; }
    bool portraitReady;

    public Texture Portrait => portraitReady ? portrait : null;

    public NorthPoleCharacterViewer(Transform actor, Transform pine, Material snow, int slot, GameObject attacker = null, GameObject buildingPrefab = null, bool treeShowreel = false, Transform dwarf = null, bool fortShowreel = false, bool stoneSpawnShowreel = false, bool christmasShowreel = false)
    {
        string subject = fortShowreel ? "Igloo Base" : treeShowreel ? "Tree harvesting" : (buildingPrefab ?? attacker)?.name ?? actor.name;
        stage = new GameObject(subject + " showreel set");
        stage.transform.position = fortShowreel ? new Vector3(0,0,-14) : new Vector3(2000 + slot * 160, 0, 0);

        Bounds bounds;
        if (fortShowreel)
        {
            var figure = new GameObject("Santa at the centre of the fort").transform;
            figure.SetParent(stage.transform, false);
            var santaBounds = CopyMeshes(actor, figure, true);
            figure.localPosition = Vector3.up * (stage.transform.position.y - santaBounds.min.y);
            fort = new NorthPoleFortShowreel(stage.transform, actor.GetComponent<SantaPlayer>(), figure);
            bounds = new Bounds(stage.transform.position + Vector3.up * 1.2f, new Vector3(29, 8, 29));
            fort.PreparePortrait();
        }
        else if (stoneSpawnShowreel)
        {
            stoneSpawn = new NorthPoleStoneSpawnShowreel(buildingPrefab, stage.transform);
            bounds = stoneSpawn.Bounds;
        }
        else if (christmasShowreel)
        {
            christmas = new NorthPoleChristmasShowreel(buildingPrefab, stage.transform);
            bounds = christmas.Bounds;
        }
        else if (buildingPrefab != null)
        {
            building = new NorthPoleBuildingShowreel(buildingPrefab, stage.transform);
            bounds = building.Bounds;
        }
        else if (treeShowreel)
        {
            tree = new NorthPoleTreeShowreel(stage.transform, pine, actor, dwarf, CopyMeshes);
            bounds = tree.Bounds;
        }
        else
        {
            var figure = new GameObject("Character").transform;
            figure.SetParent(stage.transform, false);
            bounds = CopyMeshes(actor, figure, true);
            figure.localPosition = Vector3.down * (bounds.min.y - stage.transform.position.y);
            bounds.center += figure.localPosition;
            if (attacker != null)
            {
                figure.localPosition += Vector3.right * (NorthPoleAttackShowreel.Separation * .5f);
                figure.localRotation = Quaternion.LookRotation(Vector3.left);
                bounds = new Bounds(stage.transform.position + Vector3.up * 1.35f,
                    new Vector3(NorthPoleAttackShowreel.Separation + 2.5f, 2.7f, 1.8f));
                attack = new NorthPoleAttackShowreel(attacker, stage.transform, figure);
            }
        }
        center = bounds.center;
        framingDistance = Mathf.Max(2, bounds.extents.magnitude / Mathf.Sin(20 * Mathf.Deg2Rad) * 1.08f);

        if (fort == null)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Snow";
            ground.transform.SetParent(stage.transform, false);
            ground.transform.localScale = Vector3.one * 12;
            var collider = ground.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            ground.GetComponent<MeshRenderer>().sharedMaterial = snow;

            if (pine != null)
            {
                for (int i = 0; i < 9; i++)
                {
                    var tree = new GameObject("Snow pine").transform;
                    tree.SetParent(stage.transform, false);
                    float angle = i * (360f / 9) + 12;
                    tree.localPosition = Quaternion.Euler(0, angle, 0) * (Vector3.forward * (12 + i % 3 * 2));
                    tree.localRotation = Quaternion.Euler(0, angle * 1.7f, 0);
                    tree.localScale = Vector3.one * (.65f + .12f * (i % 4));
                    CopyMeshes(pine, tree, false);
                }
            }
        }

        var cameraObject = new GameObject("Showreel camera");
        cameraObject.transform.SetParent(stage.transform, false);
        camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.55f, .72f, .85f);
        camera.nearClipPlane = .05f;
        camera.farClipPlane = Mathf.Max(72, framingDistance * 4);
        camera.fieldOfView = 40;
        camera.depth = 20;
        camera.allowHDR = false;
        camera.useOcclusionCulling = false;
        portrait = new RenderTexture(480, 360, 24) { name = subject + " showreel portrait" };
        camera.targetTexture = portrait;
        ResetView();
        RenderPipelineManager.endCameraRendering += PortraitRendered;
    }

    Bounds CopyMeshes(Transform sourceRoot, Transform targetRoot, bool bakeSkin)
    {
        Bounds bounds = default;
        bool found = false;
        foreach (var source in sourceRoot.GetComponentsInChildren<Renderer>(!bakeSkin))
        {
            if (!source.enabled) continue;
            Mesh mesh;
            if (bakeSkin && source is SkinnedMeshRenderer skin && skin.sharedMesh != null)
            {
                mesh = new Mesh();
                skin.BakeMesh(mesh, false);
                // Imported figures can retain vertices outside their rendered submeshes.
                // Frame and ground the rendered surface.
                var vertices = mesh.vertices;
                Bounds renderedBounds = default;
                bool hasVertices = false;
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                {
                    foreach (int index in mesh.GetIndices(submesh))
                    {
                        if (hasVertices) renderedBounds.Encapsulate(vertices[index]);
                        else { renderedBounds = new Bounds(vertices[index], Vector3.zero); hasVertices = true; }
                    }
                }
                if (hasVertices) mesh.bounds = renderedBounds;
                bakedMeshes.Add(mesh);
            }
            else if (source is MeshRenderer && source.TryGetComponent<MeshFilter>(out var filter))
                mesh = filter.sharedMesh;
            else continue;
            if (mesh == null || mesh.vertexCount == 0) continue;

            var copy = new GameObject(source.name).transform;
            copy.SetParent(targetRoot, false);
            // Keep gameplay actors' world scale. Trees reuse their source-local size.
            copy.localPosition = bakeSkin
                ? Quaternion.Inverse(sourceRoot.rotation) * (source.transform.position - sourceRoot.position)
                : sourceRoot.InverseTransformPoint(source.transform.position);
            copy.localRotation = Quaternion.Inverse(sourceRoot.rotation) * source.transform.rotation;
            var scale = source.transform.lossyScale;
            var rootScale = sourceRoot.lossyScale;
            copy.localScale = bakeSkin ? scale
                : new Vector3(scale.x / rootScale.x, scale.y / rootScale.y, scale.z / rootScale.z);
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = copy.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            if (found) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; found = true; }
        }

        return found ? bounds : new Bounds(targetRoot.position + Vector3.up, Vector3.one * 2);
    }

    void PortraitRendered(ScriptableRenderContext context, Camera rendered)
    {
        if (rendered != camera || camera.targetTexture != portrait) return;
        portraitReady = true;
        RenderPipelineManager.endCameraRendering -= PortraitRendered;
    }

    public void FinishPortrait()
    {
        if (!portraitReady || camera.targetTexture != portrait || !camera.enabled) return;
        camera.enabled = false;
        fort?.Hide();
        stoneSpawn?.Hide();
        christmas?.Hide();
    }

    public void Open()
    {
        camera.targetTexture = null;
        camera.ResetAspect();
        attack?.Begin();
        building?.Restart();
        tree?.Restart();
        fort?.Restart();
        stoneSpawn?.Restart();
        christmas?.Restart();
        ResetView();
        camera.enabled = true;
    }

    public void Close()
    {
        attack?.Reset();
        if (portraitReady) christmas?.Hide();
        if (fort != null)
        {
            if (portraitReady) fort.Hide();
            else fort.PreparePortrait();
        }
        tree?.Restart();
        if (stoneSpawn != null)
        {
            if (portraitReady) stoneSpawn.Hide();
            else stoneSpawn.RestorePortrait();
        }
        if (building != null)
        {
            if (portraitReady) building.Hide();
            else building.RestorePortrait();
        }
        camera.enabled = !portraitReady;
        camera.targetTexture = portrait;
        ResetView();
    }

    void ResetView()
    {
        focus = ViewCenter;
        yaw = fort != null ? 165 : building != null ? 145 : attack == null ? 18 : 7;
        pitch = fort != null ? 49 : building != null ? 22 : stoneSpawn != null ? 14 : christmas != null && !christmas.Walking ? 22 : 10;
        zoom = 1;
        drag = default;
        PositionCamera();
    }

    float Distance => framingDistance * zoom / Mathf.Min(1, camera.aspect);
    Vector3 ViewCenter => center + (christmas?.Displacement ?? Vector3.zero);

    void PositionCamera()
    {
        var rotation = Quaternion.Euler(pitch, yaw + 180, 0);
        camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * Distance, rotation);
    }

    public bool CanRestart => building != null || tree != null || fort != null || stoneSpawn != null || christmas != null;
    public bool CanFreeze => christmas != null && christmas.IsPixie;
    public bool Frozen { get => christmas != null && christmas.Frozen; set { if (christmas != null) christmas.Frozen = value; } }
    public string Status => CanFreeze ? (Frozen ? "Pixie frozen" : "Pixie flying") : christmas != null && christmas.Walking ? "Following Gingerbread_man" : stoneSpawn?.Status ?? fort?.Status;
    public void DrawHealthBars() => fort?.DrawHealthBars(camera);
    public bool IsTreeShowreel => tree != null;
    public bool UsesDwarf => tree != null && tree.UsesDwarf;
    public bool CanUseDwarf => tree != null && tree.CanUseDwarf;

    public void SelectTreeCutter(bool evilDwarf) => tree?.SelectCutter(evilDwarf);

    public void Restart()
    {
        var previousCenter = ViewCenter;
        building?.Restart();
        tree?.Restart();
        fort?.Restart();
        stoneSpawn?.Restart();
        christmas?.Restart();
        focus += ViewCenter - previousCenter;
        PositionCamera();
    }

    public void ZoomBy(float factor) => zoom = Mathf.Clamp(zoom * factor, .2f, 2f);

    public void Recenter() => focus = ViewCenter;

    public void UpdateView()
    {
        attack?.Advance(Time.unscaledDeltaTime);
        building?.Advance(Time.unscaledDeltaTime);
        tree?.Advance(Time.unscaledDeltaTime);
        fort?.Advance(Time.unscaledDeltaTime);
        stoneSpawn?.Advance(Time.unscaledDeltaTime);
        AdvanceChristmas(Time.unscaledDeltaTime);
        if (NorthPoleInput.Pressed(Key.Home)) Recenter();
        float turn = (NorthPoleInput.Held(Key.E) ? 1 : 0) - (NorthPoleInput.Held(Key.Q) ? 1 : 0);
        yaw = Mathf.Repeat(yaw + turn * 60 * Time.unscaledDeltaTime, 360);

        bool overViewport = NorthPoleGui.Pointer.y > NorthPoleShowreels.ToolbarHeight && !NorthPoleUIInput.BlocksWorld;
        if (overViewport)
            ZoomBy(Mathf.Pow(.88f, NorthPoleInput.Scroll));

        if (drag.Read(!overViewport, TouchOrbits ? CameraDragMode.Orbit : CameraDragMode.Move, out var mode, out var delta))
        {
            if (mode == CameraDragMode.Zoom) ZoomBy(CameraDrag.ZoomFactor(delta));
            else if (mode == CameraDragMode.Orbit)
            {
                yaw = Mathf.Repeat(yaw + delta.x * .25f, 360);
                pitch = Mathf.Clamp(pitch - delta.y * .25f, 1, NorthPoleRtsCamera.MaximumPitch);
            }
            else
            {
                var plane = new Plane(Vector3.up, focus);
                Vector2 midpoint = new Vector2(Screen.width * .5f, Screen.height * .5f);
                Ray from = camera.ScreenPointToRay(midpoint);
                Ray to = camera.ScreenPointToRay(midpoint + delta);
                if (plane.Raycast(from, out float a) && plane.Raycast(to, out float b))
                    focus = ViewCenter + Vector3.ClampMagnitude(focus + from.GetPoint(a) - to.GetPoint(b) - ViewCenter, building != null || fort != null || stoneSpawn != null ? 8f : attack == null ? 2.5f : 5.5f);
            }
        }
        PositionCamera();
    }

    void AdvanceChristmas(float seconds)
    {
        var previousCenter = ViewCenter;
        christmas?.Advance(seconds);
        // Follow translation without overwriting the user's pan, orbit or zoom.
        focus += ViewCenter - previousCenter;
    }

    public void Dispose()
    {
        RenderPipelineManager.endCameraRendering -= PortraitRendered;
        fort?.Hide();
        if (stage != null)
        {
            stage.SetActive(false);
            Object.Destroy(stage);
        }
        Object.Destroy(portrait);
        tree?.Dispose();
        foreach (var mesh in bakedMeshes) Object.Destroy(mesh);
    }
}
