using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The host sends changes to the presentation graph, never executable components.
// Clients reuse their scene/assets and render the host's transforms (including bones).
// This keeps the existing procedural buildings and animation on one simulation.
internal sealed class NorthPoleWorldSync : IDisposable
{
    sealed class Node
    {
        public int id;
        public Transform transform;
        public byte[] previous;
        public Vector3 fromPosition, position, fromScale, scale;
        public Quaternion fromRotation, rotation;
        public float received;
        public bool interpolating;
        public NorthPolePixieFlight pixie;
    }
    readonly NorthPoleNetworkAssets catalog;
    readonly Dictionary<Object, int> assetIds = new Dictionary<Object, int>();
    readonly Dictionary<int, Object> runtimeAssets = new Dictionary<int, Object>();
    readonly Dictionary<int, byte[]> previousAssets = new Dictionary<int, byte[]>();
    readonly List<byte[]> assetChanges = new List<byte[]>();
    readonly HashSet<int> visitedAssets = new HashSet<int>();
    readonly Dictionary<Transform, Node> hostNodes = new Dictionary<Transform, Node>();
    readonly Dictionary<int, Node> nodes = new Dictionary<int, Node>();
    readonly Dictionary<string, Transform> scenePaths = new Dictionary<string, Transform>();
    readonly HashSet<Transform> bound = new HashSet<Transform>();
    readonly List<Node> interpolating = new List<Node>();
    readonly MemoryStream stateStream = new MemoryStream(256);
    readonly BinaryWriter stateWriter;
    int nextNode = 1, nextAsset = -1;
    readonly bool client;
    public int NodeCount => nodes.Count;
    public int LastChangedNodes { get; private set; }
    public int LastPacketBytes { get; private set; }

    public NorthPoleWorldSync(NorthPoleNetworkAssets assets, bool isClient)
    {
        stateWriter = new BinaryWriter(stateStream, System.Text.Encoding.UTF8, true);
        catalog = assets;
        client = isClient;
        for (int i = 0; i < catalog.assets.Length; i++)
            if (catalog.assets[i] != null) assetIds[catalog.assets[i]] = i + 1;
        if (client)
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                Index(root.transform, Segment(root.transform));
    }

    static string Segment(Transform item)
    {
        int ordinal = 0;
        if (item.parent != null)
        {
            for (int i = 0; i < item.GetSiblingIndex(); i++)
                if (item.parent.GetChild(i).name == item.name) ordinal++;
        }
        else
        {
            foreach (var root in item.gameObject.scene.GetRootGameObjects())
            {
                if (root.transform == item) break;
                if (root.name == item.name) ordinal++;
            }
        }
        return item.name.Replace("%", "%25").Replace("/", "%2F") + "#" + ordinal;
    }
    static string Path(Transform item) => item.parent == null ? Segment(item) : Path(item.parent) + "/" + Segment(item);
    void Index(Transform item, string path)
    {
        scenePaths[path] = item;
        foreach (Transform child in item) Index(child, path + "/" + Segment(child));
    }
    static bool Excluded(Transform item) => item.name.Contains("showreel set") || item.name == "Building placement preview"
        || item.name == "Proposed base footprint" || item.name.StartsWith("Dwarf building", StringComparison.Ordinal)
        || item.name == "Dwarf foundation footprint";
    static bool WorldRoot(GameObject root) => root.GetComponentInChildren<Camera>(true) == null
        && root.GetComponentInChildren<Renderer>(true) != null && !Excluded(root.transform);
    static void Gather(Transform item, List<Transform> result)
    {
        if (Excluded(item)) return;
        result.Add(item);
        foreach (Transform child in item) Gather(child, result);
    }

    static T GetOrAdd<T>(Transform t) where T : Component => t.TryGetComponent<T>(out var component) ? component : t.gameObject.AddComponent<T>();

    static byte[] Bytes(Action<BinaryWriter> write)
    {
        using (var stream = new MemoryStream())
        {
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) write(writer);
            return stream.ToArray();
        }
    }
    static bool Equal(byte[] a, byte[] b)
    {
        if (a == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
    internal static int Count(BinaryReader reader, int limit)
    {
        int count = reader.ReadInt32();
        if (count < 0 || count > limit) throw new InvalidDataException("Network collection exceeds its limit.");
        return count;
    }
    internal static void Vector(BinaryWriter writer, Vector3 v) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }
    internal static Vector3 Vector(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    static void Rotation(BinaryWriter writer, Quaternion q) { writer.Write(q.x); writer.Write(q.y); writer.Write(q.z); writer.Write(q.w); }
    static Quaternion Rotation(BinaryReader r) => new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    static void ColorValue(BinaryWriter writer, Color c) { writer.Write(c.r); writer.Write(c.g); writer.Write(c.b); writer.Write(c.a); }
    static Color ColorValue(BinaryReader r) => new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    int Id(Transform transform) => transform != null && hostNodes.TryGetValue(transform, out var node) ? node.id : 0;
    Object Asset(int id)
    {
        if (id == 0) return null;
        if (id > 0)
        {
            if (id > catalog.assets.Length) throw new InvalidDataException("Unknown shared asset.");
            return catalog.assets[id - 1];
        }
        if (!runtimeAssets.TryGetValue(id, out var asset)) throw new InvalidDataException("Unknown runtime asset.");
        return asset;
    }

    int AssetId(Object asset)
    {
        if (asset == null) return 0;
        if (!assetIds.TryGetValue(asset, out int id))
        {
            id = nextAsset--;
            assetIds.Add(asset, id);
            runtimeAssets.Add(id, asset);
        }
        if (id > 0 || !visitedAssets.Add(id)) return id;
        // Runtime materials can change colour/emission while their object stays alive.
        if (previousAssets.ContainsKey(id) && !(asset is Material)) return id;
        byte[] definition = Bytes(w =>
        {
            w.Write(id);
            if (asset is Mesh mesh) { w.Write((byte)1); WriteMesh(w, mesh); }
            else if (asset is Material material) { w.Write((byte)2); WriteMaterial(w, material); }
            else if (asset is Texture2D texture)
            {
                w.Write((byte)3);
                if (!texture.isReadable || texture.width > 2048 || texture.height > 2048)
                    throw new InvalidOperationException("A network texture is missing from the shared asset catalog: " + texture.name);
                var png = texture.EncodeToPNG();
                w.Write(png.Length); w.Write(png);
            }
            else throw new InvalidOperationException("Unsupported network asset: " + asset.name);
        });
        if (!previousAssets.TryGetValue(id, out var previous) || !Equal(previous, definition))
        { previousAssets[id] = definition; assetChanges.Add(definition); }
        return id;
    }

    static readonly string[] Colors = { "_BaseColor", "_Color", "_EmissionColor" };
    static readonly string[] Floats = { "_Metallic", "_Smoothness", "_Surface", "_Blend", "_SrcBlend", "_DstBlend", "_ZWrite", "_AlphaClip", "_Cutoff", "_Cull" };
    static readonly string[] Textures = { "_BaseMap", "_MainTex", "_MetallicGlossMap", "_BumpMap", "_EmissionMap" };
    void WriteMaterial(BinaryWriter w, Material material)
    {
        w.Write(material.shader.name); w.Write(material.name); w.Write(material.renderQueue);
        var keywords = material.shaderKeywords; w.Write(keywords.Length);
        foreach (var keyword in keywords) w.Write(keyword);
        foreach (var property in Colors) { w.Write(material.HasProperty(property)); if (material.HasProperty(property)) ColorValue(w, material.GetColor(property)); }
        foreach (var property in Floats) { w.Write(material.HasProperty(property)); if (material.HasProperty(property)) w.Write(material.GetFloat(property)); }
        foreach (var property in Textures)
        {
            w.Write(material.HasProperty(property));
            if (!material.HasProperty(property)) continue;
            w.Write(AssetId(material.GetTexture(property)));
            Vector(w, material.GetTextureScale(property)); Vector(w, material.GetTextureOffset(property));
        }
    }
    void ReadMaterial(BinaryReader r, int id)
    {
        string shader = r.ReadString(), name = r.ReadString();
        if (!runtimeAssets.TryGetValue(id, out var asset))
        {
            var found = Shader.Find(shader) ?? Shader.Find("Universal Render Pipeline/Lit");
            asset = new Material(found) { name = name };
            runtimeAssets.Add(id, asset);
        }
        var material = (Material)asset;
        material.renderQueue = r.ReadInt32();
        var keywords = new string[Count(r, 128)]; for (int i = 0; i < keywords.Length; i++) keywords[i] = r.ReadString();
        material.shaderKeywords = keywords;
        foreach (var property in Colors) if (r.ReadBoolean()) { var value = ColorValue(r); if (material.HasProperty(property)) material.SetColor(property, value); }
        foreach (var property in Floats) if (r.ReadBoolean()) { float value = r.ReadSingle(); if (material.HasProperty(property)) material.SetFloat(property, value); }
        foreach (var property in Textures)
            if (r.ReadBoolean())
            {
                var texture = Asset(r.ReadInt32()) as Texture;
                Vector2 scale = Vector(r), offset = Vector(r);
                if (!material.HasProperty(property)) continue;
                material.SetTexture(property, texture); material.SetTextureScale(property, scale); material.SetTextureOffset(property, offset);
            }
        material.enableInstancing = true;
    }
    static void WriteMesh(BinaryWriter w, Mesh mesh)
    {
        if (!mesh.isReadable) throw new InvalidOperationException("Network mesh missing from shared assets: " + mesh.name);
        w.Write(mesh.name);
        var vertices = mesh.vertices; w.Write(vertices.Length); foreach (var vertex in vertices) Vector(w, vertex);
        var normals = mesh.normals; w.Write(normals.Length); foreach (var normal in normals) Vector(w, normal);
        var uv = mesh.uv; w.Write(uv.Length); foreach (var point in uv) { w.Write(point.x); w.Write(point.y); }
        var colors = mesh.colors; w.Write(colors.Length); foreach (var color in colors) ColorValue(w, color);
        var weights = mesh.boneWeights; w.Write(weights.Length);
        foreach (var b in weights)
        { w.Write(b.boneIndex0); w.Write(b.boneIndex1); w.Write(b.boneIndex2); w.Write(b.boneIndex3); w.Write(b.weight0); w.Write(b.weight1); w.Write(b.weight2); w.Write(b.weight3); }
        var poses = mesh.bindposes; w.Write(poses.Length);
        foreach (var pose in poses) for (int i = 0; i < 16; i++) w.Write(pose[i]);
        w.Write(mesh.subMeshCount);
        for (int i = 0; i < mesh.subMeshCount; i++)
        { w.Write((int)mesh.GetTopology(i)); var indices = mesh.GetIndices(i); w.Write(indices.Length); foreach (var index in indices) w.Write(index); }
    }
    static Mesh ReadMesh(BinaryReader r)
    {
        var mesh = new Mesh { name = r.ReadString(), indexFormat = IndexFormat.UInt32 };
        var vertices = new Vector3[Count(r, 300000)]; for (int i = 0; i < vertices.Length; i++) vertices[i] = Vector(r); mesh.vertices = vertices;
        var normals = new Vector3[Count(r, 300000)]; for (int i = 0; i < normals.Length; i++) normals[i] = Vector(r); if (normals.Length != 0) mesh.normals = normals;
        var uv = new Vector2[Count(r, 300000)]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); if (uv.Length != 0) mesh.uv = uv;
        var colors = new Color[Count(r, 300000)]; for (int i = 0; i < colors.Length; i++) colors[i] = ColorValue(r); if (colors.Length != 0) mesh.colors = colors;
        var weights = new BoneWeight[Count(r, 300000)];
        for (int i = 0; i < weights.Length; i++) weights[i] = new BoneWeight { boneIndex0 = r.ReadInt32(), boneIndex1 = r.ReadInt32(), boneIndex2 = r.ReadInt32(), boneIndex3 = r.ReadInt32(), weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
        if (weights.Length != 0) mesh.boneWeights = weights;
        var poses = new Matrix4x4[Count(r, 1024)]; for (int j = 0; j < poses.Length; j++) for (int i = 0; i < 16; i++) poses[j][i] = r.ReadSingle(); mesh.bindposes = poses;
        mesh.subMeshCount = Count(r, 1024);
        for (int i = 0; i < mesh.subMeshCount; i++)
        { var topology = (MeshTopology)r.ReadInt32(); var indices = new int[Count(r, 2000000)]; for (int j = 0; j < indices.Length; j++) indices[j] = r.ReadInt32(); mesh.SetIndices(indices, topology, i); }
        mesh.RecalculateBounds();
        return mesh;
    }

    byte[] Definition(Node node)
    {
        return Bytes(w =>
        {
            var t = node.transform;
            w.Write(node.id); w.Write(Id(t.parent)); w.Write(Path(t)); w.Write(t.name); w.Write(t.gameObject.layer);
            var renderer = t.GetComponent<Renderer>();
            byte kind = renderer is SkinnedMeshRenderer ? (byte)2 : renderer is MeshRenderer ? (byte)1 : renderer is ParticleSystemRenderer ? (byte)3 : renderer is LineRenderer ? (byte)4 : (byte)0;
            w.Write(kind);
            if (kind == 1) w.Write(AssetId(t.GetComponent<MeshFilter>()?.sharedMesh));
            if (kind == 2)
            {
                var skin = (SkinnedMeshRenderer)renderer;
                w.Write(AssetId(skin.sharedMesh)); w.Write(Id(skin.rootBone));
                var bones = skin.bones; w.Write(bones.Length); foreach (var bone in bones) w.Write(Id(bone));
                Vector(w, skin.localBounds.center); Vector(w, skin.localBounds.size);
            }
            if (kind == 3)
            {
                var ps = t.GetComponent<ParticleSystem>(); var main = ps.main;
                w.Write(main.startLifetime.constantMax); w.Write(main.startSpeed.constantMax); w.Write(main.startSize.constantMax);
                ColorValue(w, main.startColor.color); w.Write(Mathf.Min(128, main.maxParticles)); w.Write(ps.emission.rateOverTime.constantMax);
            }
            if (kind != 0) { w.Write((byte)renderer.shadowCastingMode); w.Write(renderer.receiveShadows); }
        });
    }

    byte[] State(Node node)
    {
        stateStream.Position = 0; stateStream.SetLength(0);
        var w = stateWriter;
        {
            var t = node.transform;
            w.Write(node.id); w.Write(Id(t.parent));
            NorthPoleReplica.Write(t,w);
            Vector(w, t.localPosition); Rotation(w, t.localRotation); Vector(w, t.localScale); w.Write(t.gameObject.activeSelf);
            var renderer = t.GetComponent<Renderer>();
            w.Write(renderer != null);
            if (renderer != null)
            {
                w.Write(renderer.enabled);
                var materials = renderer.sharedMaterials; w.Write(materials.Length);
                foreach (var material in materials) w.Write(AssetId(material));
            }
            var colliders = t.GetComponents<Collider>(); w.Write(colliders.Length);
            foreach (var collider in colliders) w.Write(collider.enabled);
            var line = renderer as LineRenderer;
            w.Write(line != null);
            if (line != null)
            {
                w.Write(line.useWorldSpace); w.Write(line.loop); w.Write(line.widthMultiplier);
                ColorValue(w, line.startColor); ColorValue(w, line.endColor);
                w.Write(line.positionCount); for (int i = 0; i < line.positionCount; i++) Vector(w, line.GetPosition(i));
            }
        }
        int length = (int)stateStream.Length;
        var buffer = stateStream.GetBuffer();
        bool same = node.previous != null && node.previous.Length == length;
        for (int i = 0; same && i < length; i++) same = node.previous[i] == buffer[i];
        return same ? node.previous : stateStream.ToArray();
    }

    public void Capture(BinaryWriter writer)
    {
        long start = writer.BaseStream.Position;
        assetChanges.Clear(); visitedAssets.Clear();
        var transforms = new List<Transform>();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) if (WorldRoot(root)) Gather(root.transform, transforms);
        var added = new List<Node>(); var present = new HashSet<int>();
        foreach (var transform in transforms)
        {
            if (!hostNodes.TryGetValue(transform, out var node))
            {
                node = new Node { id = nextNode++, transform = transform };
                hostNodes[transform] = node; nodes[node.id] = node; added.Add(node);
            }
            present.Add(node.id);
        }
        var definitions = added.Select(Definition).ToList();
        var changes = new List<byte[]>();
        foreach (var transform in transforms)
        {
            var node = hostNodes[transform]; var state = State(node);
            if (ReferenceEquals(node.previous, state)) continue;
            node.previous = state; changes.Add(state);
        }
        var removed = nodes.Keys.Where(id => !present.Contains(id)).ToArray();
        writer.Write(assetChanges.Count); foreach (var definition in assetChanges) writer.Write(definition);
        writer.Write(definitions.Count); foreach (var definition in definitions) writer.Write(definition);
        writer.Write(changes.Count); foreach (var state in changes) writer.Write(state);
        writer.Write(removed.Length);
        foreach (var id in removed)
        { writer.Write(id); hostNodes.Remove(nodes[id].transform); nodes.Remove(id); }
        LastChangedNodes = changes.Count;
        LastPacketBytes = (int)(writer.BaseStream.Position - start);
    }

    internal int NetworkId(Transform t) { if(!client)return Id(t);foreach(var pair in nodes)if(pair.Value.transform==t)return pair.Key;return 0; }
    internal Transform TransformForNetwork(int id) => TransformById(id);
    Transform TransformById(int id) => id != 0 && nodes.TryGetValue(id, out var node) ? node.transform : null;
    public void Apply(BinaryReader r)
    {
        for (int i = 0, count = Count(r, 20000); i < count; i++)
        {
            int id = r.ReadInt32(); byte kind = r.ReadByte();
            if (id >= 0) throw new InvalidDataException("Invalid runtime asset identifier.");
            if (kind == 1) runtimeAssets.Add(id, ReadMesh(r));
            else if (kind == 2) ReadMaterial(r, id);
            else if (kind == 3)
            {
                int length = Count(r, 16 * 1024 * 1024); var bytes = r.ReadBytes(length);
                var texture = new Texture2D(2, 2); if (!texture.LoadImage(bytes)) throw new InvalidDataException("Invalid texture.");
                runtimeAssets.Add(id, texture);
            }
            else throw new InvalidDataException("Invalid network asset kind.");
        }
        var skins = new List<Action>();
        for (int i = 0, count = Count(r, 100000); i < count; i++)
        {
            int id = r.ReadInt32(), parent = r.ReadInt32(); string path = r.ReadString(), name = r.ReadString(); int layer = r.ReadInt32();
            if (nodes.ContainsKey(id) || nodes.Count >= 100000) throw new InvalidDataException("Invalid world node.");
            if (!scenePaths.TryGetValue(path, out var t) || t == null || !bound.Add(t))
            { t = new GameObject(name).transform; bound.Add(t); }
            t.SetParent(TransformById(parent), false); t.gameObject.layer = Mathf.Clamp(layer, 0, 31);
            var node = new Node { id = id, transform = t }; nodes.Add(id, node);
            if (name == "Roaming Pixie") node.pixie = GetOrAdd<NorthPolePixieFlight>(t);
            byte kind = r.ReadByte(); Renderer renderer = null;
            if (kind == 1)
            {
                var filter = GetOrAdd<MeshFilter>(t); filter.sharedMesh = Asset(r.ReadInt32()) as Mesh;
                renderer = GetOrAdd<MeshRenderer>(t);
            }
            else if (kind == 2)
            {
                var skin = GetOrAdd<SkinnedMeshRenderer>(t);
                skin.sharedMesh = Asset(r.ReadInt32()) as Mesh; int root = r.ReadInt32();
                var boneIds = new int[Count(r, 1024)]; for (int j = 0; j < boneIds.Length; j++) boneIds[j] = r.ReadInt32();
                skin.localBounds = new Bounds(Vector(r), Vector(r)); skin.updateWhenOffscreen = true;
                skins.Add(() => { skin.rootBone = TransformById(root); skin.bones = boneIds.Select(TransformById).ToArray(); });
                renderer = skin;
            }
            else if (kind == 3)
            {
                var ps = GetOrAdd<ParticleSystem>(t); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.startLifetime = r.ReadSingle(); main.startSpeed = r.ReadSingle(); main.startSize = r.ReadSingle(); main.startColor = ColorValue(r); main.maxParticles = Count(r, 128);
                var emission = ps.emission; emission.rateOverTime = r.ReadSingle(); ps.Play(); renderer = t.GetComponent<ParticleSystemRenderer>();
            }
            else if (kind == 4) renderer = GetOrAdd<LineRenderer>(t);
            else if (kind != 0) throw new InvalidDataException("Invalid renderer kind.");
            if (renderer != null) { renderer.shadowCastingMode = (ShadowCastingMode)r.ReadByte(); renderer.receiveShadows = r.ReadBoolean(); }
        }
        foreach (var resolve in skins) resolve();
        for (int i = 0, count = Count(r, 100000); i < count; i++)
        {
            int id = r.ReadInt32(), parent = r.ReadInt32();
            if (!nodes.TryGetValue(id, out var node) || node.transform == null) throw new InvalidDataException("Unknown world node.");
            var t = node.transform;
            t.SetParent(TransformById(parent), false);
            NorthPoleReplica.Read(t,r);
            bool first = node.previous == null;
            node.fromPosition = t.localPosition; node.fromRotation = t.localRotation; node.fromScale = t.localScale;
            node.position = Vector(r); node.rotation = Rotation(r); node.scale = Vector(r); node.received = Time.unscaledTime;
            if (first) { t.localPosition = node.position; t.localRotation = node.rotation; t.localScale = node.scale; node.previous = Array.Empty<byte>(); }
            if (node.pixie != null) node.pixie.ApplyReplicaPose(node.position, node.rotation, node.scale);
            else if (!first && !node.interpolating && (t.localPosition != node.position || t.localRotation != node.rotation || t.localScale != node.scale))
            { node.interpolating = true; interpolating.Add(node); }
            t.gameObject.SetActive(r.ReadBoolean());
            if (r.ReadBoolean())
            {
                bool enabled = r.ReadBoolean(); var materials = new Material[Count(r, 128)];
                for (int j = 0; j < materials.Length; j++) materials[j] = Asset(r.ReadInt32()) as Material;
                var renderer = t.GetComponent<Renderer>();
                if (renderer != null) { renderer.enabled = enabled; renderer.sharedMaterials = materials; }
            }
            var colliders = t.GetComponents<Collider>();
            for (int j = 0, n = Count(r, 128); j < n; j++)
            {
                bool enabled = r.ReadBoolean();
                if (j < colliders.Length && !(colliders[j] is CharacterController)) colliders[j].enabled = enabled;
            }
            if (r.ReadBoolean())
            {
                var line = t.GetComponent<LineRenderer>(); bool world = r.ReadBoolean(), loop = r.ReadBoolean(); float width = r.ReadSingle();
                var startColor = ColorValue(r); var endColor = ColorValue(r); var positions = new Vector3[Count(r, 4096)];
                for (int j = 0; j < positions.Length; j++) positions[j] = Vector(r);
                if (line != null) { line.useWorldSpace = world; line.loop = loop; line.widthMultiplier = width; line.startColor = startColor; line.endColor = endColor; line.positionCount = positions.Length; line.SetPositions(positions); }
            }
        }
        for (int i = 0, count = Count(r, 100000); i < count; i++)
        {
            int id = r.ReadInt32(); if (!nodes.TryGetValue(id, out var node)) continue;
            if (node.transform != null) Object.Destroy(node.transform.gameObject); nodes.Remove(id);
        }
    }

    // A packet can arrive on every rendered frame when GPU-bound. Include the
    // frame step so receiving a new pose cannot reset movement to zero forever.
    internal static float InterpolationFraction(float elapsed, float frameSeconds) =>
        Mathf.Clamp01((Mathf.Max(0, elapsed) + Mathf.Max(0, frameSeconds)) * 15);

    public void Interpolate() => Interpolate(Time.unscaledDeltaTime);
    internal void Interpolate(float frameSeconds)
    {
        for (int i = interpolating.Count - 1; i >= 0; i--)
        {
            var node = interpolating[i];
            if (node.transform == null) { node.interpolating = false; interpolating.RemoveAt(i); continue; }
            float fraction = InterpolationFraction(Time.unscaledTime - node.received, frameSeconds);
            node.transform.localPosition = Vector3.Lerp(node.fromPosition, node.position, fraction);
            node.transform.localRotation = Quaternion.Slerp(node.fromRotation, node.rotation, fraction);
            node.transform.localScale = Vector3.Lerp(node.fromScale, node.scale, fraction);
            if (fraction >= 1) { node.interpolating = false; interpolating.RemoveAt(i); }
        }
    }
    public void Dispose()
    {
        if (client) foreach (var asset in runtimeAssets.Values) if (asset != null) Object.Destroy(asset);
        stateWriter.Dispose(); stateStream.Dispose();
        interpolating.Clear(); nodes.Clear(); hostNodes.Clear(); runtimeAssets.Clear();
    }
}
