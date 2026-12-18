using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit native authoring. Does not save scenes or edit build/package settings.
public static class ChristmasModelImport
{
    public const string Root = "Assets/ImportedChristmas/";
    [MenuItem("Tools/Defend the North Pole/Import Tree 02")]
    public static void BuildTree()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
        BuildModel("Tree_02");
        AssetDatabase.SaveAssets();
        Debug.Log("TREE_02_IMPORT_OK");
    }
    [MenuItem("Tools/Defend the North Pole/Import Christmas Models")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
        foreach (string name in new[] { "Gingerbread_house", "Gingerbread_man", "Santas_Workshop", "Tree_02" }) BuildModel(name);
        AssetDatabase.SaveAssets();
        Debug.Log("CHRISTMAS_IMPORT_ALL_OK");
    }

    static void BuildModel(string name)
    {
        string folder = Root + name;
        Directory.CreateDirectory("Assets/Resources/Christmas");
        AssetDatabase.Refresh();
        var root = new GameObject(name);
        try
        {
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/" + name + ".mat");
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, folder + "/" + name + ".mat"); }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Source/BaseColor.png"));
            material.color = Color.white;
            material.SetFloat("_Smoothness", .22f);
            // The GLB maps use glTF's G=roughness/B=metallic convention.
            if (name != "Gingerbread_man")
            {
                var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                raw.LoadImage(File.ReadAllBytes(folder + "/Source/Map_1.png"));
                var pixels = raw.GetPixels();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].b, 0, 0, 1 - pixels[i].g);
                raw.SetPixels(pixels); raw.Apply();
                string path = folder + "/MetallicSmoothness.png";
                File.WriteAllBytes(path, raw.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(raw);
                AssetDatabase.Refresh();
                var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.sRGBTexture = false; ti.SaveAndReimport();
                material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1); material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            EditorUtility.SetDirty(material);
            material.enableInstancing = true;
            Transform[] bones;
            using (var r = new BinaryReader(File.OpenRead(folder + "/Source/" + name + ".christmasdata")))
            {
                if (r.ReadInt32() != 0x584D4153) throw new InvalidDataException("Invalid Christmas model");
                int count = r.ReadInt32(), meshes = r.ReadInt32();
                bones = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    int parent = r.ReadInt32(), length = r.ReadInt32();
                    bones[i] = new GameObject(Encoding.UTF8.GetString(r.ReadBytes(length))).transform;
                    bones[i].SetParent(parent < 0 ? model : bones[parent], false);
                    var m = new Matrix4x4();
                    for (int row = 0; row < 4; row++) for (int col = 0; col < 4; col++) m[row, col] = r.ReadSingle();
                    bones[i].SetPositionAndRotation(m.GetColumn(3), m.rotation);
                }
                for (int i = 0; i < meshes; i++)
                {
                    var mesh = ReadMesh(r, folder + "/Surface" + i + ".asset", bones, model);
                    var part = new GameObject("Surface " + i); part.transform.SetParent(model, false);
                    if (count == 0) { part.AddComponent<MeshFilter>().sharedMesh = mesh; part.AddComponent<MeshRenderer>().sharedMaterial = material; }
                    else
                    {
                        var skin = part.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh; skin.sharedMaterial = material;
                        skin.bones = bones; skin.rootBone = model; skin.localBounds = mesh.bounds; skin.updateWhenOffscreen = true;
                    }
                }
            }
            var bounds = new Bounds(); bool found = false;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                Mesh surface = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
                var b = surface.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = renderer.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (found) bounds.Encapsulate(p); else { bounds = new Bounds(p, Vector3.zero); found = true; }
                }
            }
            // Source units are about one metre; use deliberate game-sized proportions.
            float height = bones.Length > 0 ? 2.2f : name == "Santas_Workshop" ? 8 : name == "Tree_02" ? 4.5f : 5;
            float scale = height / bounds.size.y;
            string collision = folder + "/Source/" + name + ".collisiondata";
            if (File.Exists(collision)) using (var r = new BinaryReader(File.OpenRead(collision)))
            {
                int count = r.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var part = new GameObject("Supplied collision " + i); part.transform.SetParent(model, false);
                    part.AddComponent<MeshCollider>().sharedMesh = ReadMesh(r, folder + "/Collision" + i + ".asset", Array.Empty<Transform>(), model);
                }
            }
            if (bones.Length > 0) MakeWalk(root, bones, folder);
            if (name == "Tree_02") root.AddComponent<NorthPoleTreeType>().StumpMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Bark.mat");
            // Both the gallery and the fort builder use this same centred silhouette.
            var proportions = name == "Gingerbread_man" ? new Vector3(.88f, 1, .95f) : Vector3.one;
            model.localScale = proportions * scale;
            model.localPosition = Vector3.Scale(new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z), model.localScale);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Christmas/" + name + ".prefab");
            Debug.Log("CHRISTMAS_MODEL_OK " + name + " height=" + height + " bones=" + bones.Length);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Mesh ReadMesh(BinaryReader r, string path, Transform[] bones, Transform model)
    {
        int count = r.ReadInt32(), indexCount = r.ReadInt32();
        var positions = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count]; var weights = new BoneWeight[count];
        for (int i = 0; i < count; i++)
        {
            positions[i] = V3(r); normals[i] = V3(r); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            weights[i] = new BoneWeight { boneIndex0 = r.ReadInt32(), boneIndex1 = r.ReadInt32(), boneIndex2 = r.ReadInt32(), boneIndex3 = r.ReadInt32(), weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
        }
        var indices = new int[indexCount]; for (int i = 0; i < indexCount; i++) indices[i] = r.ReadInt32();
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) }; AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32; mesh.vertices = positions; mesh.normals = normals; mesh.uv = uv; mesh.triangles = indices;
        if (bones.Length > 0)
        {
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * model.localToWorldMatrix;
            mesh.boneWeights = weights; mesh.bindposes = bind;
        }
        mesh.RecalculateBounds(); mesh.RecalculateTangents(); EditorUtility.SetDirty(mesh); return mesh;
    }
    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static void MakeWalk(GameObject actor, Transform[] bones, string folder)
    {
        string path = folder + "/GingerbreadWalk.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip { name = "Gingerbread Walk", frameRate = 30 }; AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        foreach (var bone in bones)
        {
            var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            for (int sample = 0; sample <= 60; sample++)
            {
                float phase = sample / 60f * Mathf.PI * 2, swing = Mathf.Sin(phase), angle = 0;
                string n = bone.name;
                if (n.EndsWith("LeftUpLeg")) angle = swing * 24;
                if (n.EndsWith("RightUpLeg")) angle = -swing * 24;
                if (n.EndsWith("LeftLeg")) angle = Mathf.Max(0, -swing) * 28;
                if (n.EndsWith("RightLeg")) angle = Mathf.Max(0, swing) * 28;
                // This source rig's ForeArm joints start at the shoulders.
                if (n.EndsWith("LeftForeArm")) angle = -swing * 28;
                if (n.EndsWith("RightForeArm")) angle = swing * 28;
                if (n.EndsWith("LeftHand")) angle = Mathf.Max(0, swing) * 6;
                if (n.EndsWith("RightHand")) angle = Mathf.Max(0, -swing) * 6;
                float lower = n.EndsWith("LeftForeArm") ? -40 : n.EndsWith("RightForeArm") ? 40 : 0;
                // Lower the source T-pose about the character's forward axis first,
                // then swing the hanging arm forward/back at its shoulder.
                var q = Quaternion.Inverse(bone.parent.rotation) * Quaternion.AngleAxis(angle, Vector3.right) *
                    Quaternion.AngleAxis(lower, Vector3.forward) * bone.rotation;
                for (int k = 0; k < 4; k++) curves[k].AddKey(sample / 60f, q[k]);
            }
            string binding = AnimationUtility.CalculateTransformPath(bone, actor.transform);
            for (int k = 0; k < 4; k++) clip.SetCurve(binding, typeof(Transform), "localRotation." + "xyzw"[k], curves[k]);
        }
        clip.EnsureQuaternionContinuity(); var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
        string controllerPath = folder + "/GingerbreadWalk.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        foreach (var state in machine.states) machine.RemoveState(state.state);
        var walk = machine.AddState("Walk"); walk.motion = clip; machine.defaultState = walk;
        var animator = actor.AddComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        EditorUtility.SetDirty(clip); EditorUtility.SetDirty(controller);
    }
}
