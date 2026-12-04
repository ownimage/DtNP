using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Explicit import into the existing Santa prefab; no scene or controller generation.
public static class SantaImportedMesh
{
    public const string Root = "Assets/Characters/Santa/Imported";
    public const string PrefabPath = "Assets/Characters/Santa/FatherChristmas.prefab";
    const string Source = Root + "/Source";

    [MenuItem("Tools/Defend the North Pole/Import Supplied Santa Mesh")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play before importing Imported Santa.");
        AssetDatabase.Refresh();
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var oldRig = root.GetComponentInChildren<Animator>();
        var oldRenderer = oldRig.GetComponentInChildren<SkinnedMeshRenderer>();
        try
        {
            var visual = new GameObject("Imported Santa rig").transform;
            visual.SetParent(root.transform, false);
            using (var r = new BinaryReader(File.OpenRead(Source + "/SantaImported.rigdata")))
            {
                if (r.ReadInt32() != 0x44574152) throw new InvalidDataException("Invalid Imported Santa rig data");
                int count = r.ReadInt32(), indexCount = r.ReadInt32(), nodeCount = r.ReadInt32(), jointCount = r.ReadInt32(), meshNode = r.ReadInt32();
                var vertices = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count]; var weights = new BoneWeight[count];
                var indices = new int[indexCount];
                for (int i = 0; i < count; i++)
                {
                    vertices[i] = V3(r); normals[i] = V3(r); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    weights[i] = new BoneWeight { boneIndex0 = r.ReadInt32(), boneIndex1 = r.ReadInt32(), boneIndex2 = r.ReadInt32(), boneIndex3 = r.ReadInt32(),
                        weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
                }
                for (int i = 0; i < indexCount; i++) indices[i] = r.ReadInt32();
                var nodes = new Transform[nodeCount]; var parents = new int[nodeCount];
                for (int i = 0; i < nodeCount; i++)
                {
                    parents[i] = r.ReadInt32(); int length = r.ReadInt32();
                    nodes[i] = new GameObject(Encoding.UTF8.GetString(r.ReadBytes(length))).transform;
                    nodes[i].SetParent(visual, false);
                    nodes[i].localPosition = V3(r);
                    nodes[i].localRotation = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    nodes[i].localScale = V3(r);
                }
                for (int i = 0; i < nodeCount; i++)
                    if (parents[i] >= 0) nodes[i].SetParent(nodes[parents[i]], false);
                var bones = new Transform[jointCount]; var binds = new Matrix4x4[jointCount];
                for (int i = 0; i < jointCount; i++)
                {
                    bones[i] = nodes[r.ReadInt32()];
                    var matrix = new Matrix4x4();
                    for (int c = 0; c < 4; c++) for (int row = 0; row < 4; row++) matrix[row, c] = r.ReadSingle();
                    binds[i] = matrix;
                }
                if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing rig data");
                PreserveUpperPose(vertices, weights);
                BuildAnimationRig(nodes, bones, binds, vertices, normals, weights);
                string meshPath = Root + "/SantaImportedMesh.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null) { mesh = new Mesh { name = "Imported Santa skinned mesh" }; AssetDatabase.CreateAsset(mesh, meshPath); }
                mesh.Clear(); mesh.indexFormat = IndexFormat.UInt32;
                // The supplied trousers are only modeled where visible in the fixed pose.
                // Replace that occluded, incomplete interval with closed animated clothing.
                indices=Enumerable.Range(0,indices.Length/3).Where(t=> {
                    float y=(vertices[indices[t*3]].y+vertices[indices[t*3+1]].y+vertices[indices[t*3+2]].y)/3;
                    return y>=-.30f || y<=-.43f;
                }).SelectMany(t=>new[]{indices[t*3],indices[t*3+1],indices[t*3+2]}).ToArray();
                mesh.vertices = vertices; mesh.normals = normals; mesh.uv = uv; mesh.triangles = indices;
                mesh.boneWeights = weights; mesh.bindposes = binds; mesh.RecalculateTangents(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                var renderer = nodes[meshNode].gameObject.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh; renderer.bones = bones; renderer.rootBone = nodes[meshNode].parent;
                renderer.quality = SkinQuality.Bone4; renderer.updateWhenOffscreen = true;
                renderer.sharedMaterial = BuildMaterial();
                // Bake normalization into the geometry and skeleton so the Animator root stays identity.
                var baked = new Mesh(); renderer.BakeMesh(baked); baked.RecalculateBounds();
                Bounds bounds = baked.bounds;
                if (bounds.size.y <= 0) throw new InvalidDataException("Empty skinned bounds");
                float scale = 2.24f / bounds.size.y;
                var sourceHips = sourcePositions["mixamorig:Hips"];
                var offset = new Vector3(-sourceHips.x, -bounds.min.y, -sourceHips.z) * scale;
                var normalized = nodes.ToDictionary(t=>t,t=>t.position*scale+offset);
                foreach(var t in nodes.OrderBy(t=>Depth(t))) {
                    t.position=normalized[t];t.rotation=Quaternion.identity;t.localScale=Vector3.one;
                }
                vertices=vertices.Select(v=>v*scale+offset).ToArray();
                mesh.vertices=vertices;mesh.bindposes=bones.Select(t=>t.worldToLocalMatrix).ToArray();
                mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                renderer.localBounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*.35f);
                var map = HumanMap(nodes);
                var avatar = AvatarBuilder.BuildHumanAvatar(visual.gameObject, new HumanDescription {
                    human = map.Select(x => new HumanBone { humanName = HumanTrait.BoneName[(int)x.Key], boneName = x.Value.name, limit = new HumanLimit { useDefaultValues = true } }).ToArray(),
                    skeleton = visual.GetComponentsInChildren<Transform>().Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray(),
                    upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f
                });
                if (!avatar.isValid || !avatar.isHuman) throw new InvalidDataException("Imported Santa humanoid validation failed");
                avatar.name = "SantaImportedAvatar";
                string avatarPath = Root + "/SantaImportedAvatar.asset";
                var savedAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath);
                if (savedAvatar == null) { AssetDatabase.CreateAsset(avatar, avatarPath); savedAvatar=avatar; }
                else { EditorUtility.CopySerialized(avatar,savedAvatar); UnityEngine.Object.DestroyImmediate(avatar); EditorUtility.SetDirty(savedAvatar); }
                // Keep the existing Animator/renderer object and prefab component IDs referenced by scenes.
                var animatorObject = oldRig.gameObject;
                foreach (Transform child in animatorObject.transform.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
                foreach (Transform child in visual.Cast<Transform>().ToArray()) child.SetParent(animatorObject.transform, false);
                animatorObject.transform.localPosition=visual.localPosition;
                animatorObject.transform.localRotation=Quaternion.identity;
                animatorObject.transform.localScale=visual.localScale;
                oldRenderer.sharedMesh=mesh;oldRenderer.bones=bones;oldRenderer.rootBone=map[HumanBodyBones.Hips];
                oldRenderer.sharedMaterials=renderer.sharedMaterials;oldRenderer.localBounds=renderer.localBounds;
                oldRenderer.quality=SkinQuality.Bone4;oldRenderer.updateWhenOffscreen=false;
                oldRig.avatar=savedAvatar;oldRig.applyRootMotion=false;
                BuildLowerClothing(oldRig.transform,bones,map);
                var supplied=root.GetComponent<SantaImportedVisual>();if(supplied==null)supplied=root.AddComponent<SantaImportedVisual>();
                supplied.torso=map[HumanBodyBones.Chest];supplied.visualRoot=oldRig.transform;
                Vector3 gunStart=new Vector3(.1988874f,.3532877f,.1375018f)*scale+offset;
                Vector3 gunEnd=new Vector3(.2419297f,.3945008f,.3296035f)*scale+offset;
                supplied.barrelOrigin=supplied.torso.InverseTransformPoint(gunStart);
                supplied.barrelDirection=(gunEnd-gunStart).normalized;supplied.barrelLength=Vector3.Distance(gunStart,gunEnd);
                supplied.leftPalm=supplied.torso.InverseTransformPoint(sourcePositions["mixamorig:LeftHand"]*scale+offset);
                supplied.rightPalm=supplied.torso.InverseTransformPoint(sourcePositions["mixamorig:RightHand"]*scale+offset);
                UnityEngine.Object.DestroyImmediate(renderer);
                UnityEngine.Object.DestroyImmediate(visual.gameObject);
                UnityEngine.Object.DestroyImmediate(baked);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"SANTA_MESH_IMPORT_COMPLETE: {count} vertices, {indices.Length / 3} triangles, {jointCount} joints, 2.24m tall, humanoid, existing controller retained.");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [MenuItem("Tools/Defend the North Pole/Repair Santa Lower Clothing")]
    public static void RepairLowerClothing()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var animator=root.GetComponentInChildren<Animator>();
            var source=animator.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name!="Retargeted lower clothing");
            var map=new Dictionary<HumanBodyBones,Transform>();
            foreach(var id in new[]{HumanBodyBones.Hips,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot})
                map[id]=animator.GetBoneTransform(id);
            BuildLowerClothing(animator.transform,source.bones,map);
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);AssetDatabase.SaveAssets();
            Debug.Log("SANTA_LOWER_REPAIR_COMPLETE: closed trousers/cuffs fitted to the actual boot collars, foot-weighted ankle overlap; source mesh/avatar/controller preserved.");
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }

    static void BuildLowerClothing(Transform parent,Transform[] bones,Dictionary<HumanBodyBones,Transform> map)
    {
        var source=parent.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name!="Retargeted lower clothing");
        var sourceMesh=source.sharedMesh;
        var positions=sourceMesh.vertices;var weights=sourceMesh.boneWeights;
        var used=sourceMesh.triangles.Distinct().ToArray();
        var v=new List<Vector3>();var uv=new List<Vector2>();var bw=new List<BoneWeight>();
        var pants=new List<int>();var cuffs=new List<int>();const int sides=24;
        foreach(bool left in new[]{true,false})
        {
            var upper=map[left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg];
            var lower=map[left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg];
            var foot=map[left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot];
            int hi=Array.IndexOf(bones,map[HumanBodyBones.Hips]),th=Array.IndexOf(bones,upper),sh=Array.IndexOf(bones,lower),ft=Array.IndexOf(bones,foot);
            // Fit geometry in the source mesh's bind coordinates. The neutralized
            // Humanoid joints are not the centres of the supplied boot surfaces.
            var boot=used.Where(i=>weights[i].boneIndex0==ft&&weights[i].weight0>.999f).Select(i=>positions[i]).ToArray();
            if(boot.Length==0)throw new InvalidDataException("Missing source boot");
            float bootTop=boot.Max(p=>p.y);
            var collar=boot.Where(p=>p.y>bootTop-.055f).ToArray();
            var bounds=new Bounds(collar[0],Vector3.zero);foreach(var point in collar)bounds.Encapsulate(point);
            float x=bounds.center.x,z=bounds.center.z;
            float ankleRadius=Mathf.Max(.115f,Mathf.Max(bounds.extents.x,bounds.extents.z)+.012f);
            Debug.Log($"SANTA_BOOT_FIT {(left?"left":"right")}: top={bootTop:F4}, center=({x:F4},{z:F4}), radius={ankleRadius:F4}");
            float top=Mathf.Max(.92f,upper.position.y+.03f),bottom=bootTop-.04f;
            Action<float[],float[],bool> surface=(heights,radii,cuff)=>
            {
                int start=v.Count;
                for(int r=0;r<heights.Length;r++)for(int a=0;a<=sides;a++)
                {
                    float angle=a*Mathf.PI*2/sides;
                    float ripple=cuff?1+.025f*Mathf.Sin(angle*7+r):1;
                    float legT=cuff?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(top,bottom,heights[r]));
                    float centerX=Mathf.Lerp(upper.position.x,x,legT);
                    v.Add(new Vector3(centerX+Mathf.Cos(angle)*radii[r]*ripple,heights[r],z+Mathf.Sin(angle)*radii[r]*ripple));
                    uv.Add(new Vector2(a/(float)sides,r/(float)(heights.Length-1)));
                    if(cuff)bw.Add(new BoneWeight{boneIndex0=ft,weight0=1});
                    else
                    {
                        float knee=Mathf.SmoothStep(0,1,Mathf.InverseLerp(lower.position.y+.13f,lower.position.y-.13f,heights[r]));
                        float hip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(upper.position.y-.04f,upper.position.y+.12f,heights[r]));
                        float ankle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(bootTop+.23f,bootTop+.10f,heights[r]));
                        bw.Add(new BoneWeight{boneIndex0=hi,weight0=hip*(1-ankle),boneIndex1=th,weight1=(1-hip)*(1-knee)*(1-ankle),boneIndex2=sh,weight2=(1-hip)*knee*(1-ankle),boneIndex3=ft,weight3=ankle});
                    }
                }
                var triangles=cuff?cuffs:pants;
                for(int r=0;r<heights.Length-1;r++)for(int a=0;a<sides;a++)
                {
                    int q=start+r*(sides+1)+a;triangles.AddRange(new[]{q,q+1,q+sides+1,q+1,q+sides+2,q+sides+1});
                }
                // Close both ends, including the hidden portions under coat/boots.
                for(int end=0;end<2;end++)
                {
                    int ring=start+(end==0?0:heights.Length-1)*(sides+1),center=v.Count;
                    v.Add(new Vector3(!cuff&&end==0?upper.position.x:x,heights[end==0?0:heights.Length-1],z));uv.Add(new Vector2(.5f,.5f));bw.Add(bw[ring]);
                    for(int a=0;a<sides;a++)if(end==0)triangles.AddRange(new[]{center,ring+a+1,ring+a});else triangles.AddRange(new[]{center,ring+a,ring+a+1});
                }
            };
            var heights=new float[13];var radii=new float[13];
            for(int i=0;i<13;i++){float t=i/12f;heights[i]=Mathf.Lerp(top,bottom,t);radii[i]=Mathf.Lerp(.11f,ankleRadius*.94f,t)+Mathf.Sin(t*Mathf.PI)*.018f;}
            surface(heights,radii,false);
            surface(new[]{bootTop+.13f,bootTop+.11f,bootTop+.05f,bootTop-.025f},new[]{ankleRadius,ankleRadius*1.09f,ankleRadius*1.09f,ankleRadius},true);
        }
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/SantaLowerClothing.asset");if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Root+"/SantaLowerClothing.asset");}
        mesh.Clear();mesh.name="Closed fitted Santa trousers and cuffs";mesh.vertices=v.ToArray();mesh.uv=uv.ToArray();mesh.boneWeights=bw.ToArray();
        mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*parent.localToWorldMatrix).ToArray();mesh.subMeshCount=2;mesh.SetTriangles(pants,0);mesh.SetTriangles(cuffs,1);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var materials=new Material[2];
        for(int i=0;i<2;i++)
        {
            string path=Root+(i==0?"/SantaTrousers.mat":"/SantaCuffs.mat");var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=i==0?new Color(.28f,.006f,.014f):new Color(.8f,.8f,.78f);m.SetFloat("_Smoothness",.22f);
            m.SetFloat("_Surface",0);m.SetFloat("_AlphaClip",0);m.SetFloat("_SrcBlend",1);m.SetFloat("_DstBlend",0);m.SetFloat("_ZWrite",1);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHATEST_ON");m.renderQueue=-1;EditorUtility.SetDirty(m);materials[i]=m;
        }
        var existing=parent.Find("Retargeted lower clothing");var go=existing!=null?existing.gameObject:new GameObject("Retargeted lower clothing");
        go.transform.SetParent(parent,false);go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        var renderer=go.GetComponent<SkinnedMeshRenderer>();if(renderer==null)renderer=go.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=map[HumanBodyBones.Hips];renderer.sharedMaterials=materials;
        renderer.quality=SkinQuality.Bone4;renderer.localBounds=new Bounds(new Vector3(0,.55f,0),new Vector3(2,2,2));
    }

    static Dictionary<string,Vector3> sourcePositions;
    static void PreserveUpperPose(Vector3[] vertices,BoneWeight[] weights) {
        for(int i=0;i<vertices.Length;i++) {
            if(vertices[i].y>-.35f) {weights[i]=new BoneWeight {boneIndex0=10,weight0=1};continue;}
            weights[i]=new BoneWeight {boneIndex0=vertices[i].x<0?3:7,weight0=1};
        }
    }

    static Dictionary<HumanBodyBones,Transform> HumanMap(Transform[] nodes)
    {
        string[] pairs = {"Hips=Hips","Spine=Spine","Chest=Spine1","UpperChest=Spine2","Neck=Neck","Head=Head",
          "LeftShoulder=LeftShoulder","LeftUpperArm=LeftArm","LeftLowerArm=LeftForeArm","LeftHand=LeftHand",
          "RightShoulder=RightShoulder","RightUpperArm=RightArm","RightLowerArm=RightForeArm","RightHand=RightHand",
          "LeftUpperLeg=LeftUpLeg","LeftLowerLeg=LeftLeg","LeftFoot=LeftFoot","LeftToes=LeftToeBase",
          "RightUpperLeg=RightUpLeg","RightLowerLeg=RightLeg","RightFoot=RightFoot","RightToes=RightToeBase"};
        return pairs.ToDictionary(p => (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones),p.Split('=')[0]), p => nodes.Single(t=>t.name=="mixamorig:"+p.Split('=')[1]));
    }

    static void BuildAnimationRig(Transform[] nodes, Transform[] bones, Matrix4x4[] binds, Vector3[] vertices, Vector3[] normals, BoneWeight[] weights)
    {
        sourcePositions=nodes.ToDictionary(t=>t.name,t=>t.position);
        var map=HumanMap(nodes);
        var source=nodes.ToDictionary(t=>t,t=>t.localToWorldMatrix);
        var target=nodes.ToDictionary(t=>t,t=>t.position);
        var delta=nodes.ToDictionary(t=>t,t=>Quaternion.identity);
        foreach(var pair in map) target[pair.Value]=new Vector3(0,pair.Value.position.y,0);
        foreach(string side in new[]{"Left","Right"}) {
            float sign=side=="Left"?-1:1;
            Func<string,Transform> get=n=>map[(HumanBodyBones)Enum.Parse(typeof(HumanBodyBones),side+n)];
            var shoulder=get("Shoulder");var arm=get("UpperArm");var fore=get("LowerArm");var hand=get("Hand");
            float y=arm.position.y;
            target[shoulder]=new Vector3(sign*Mathf.Abs(shoulder.position.x),y,0);
            target[arm]=new Vector3(sign*Mathf.Abs(arm.position.x),y,0);
            target[fore]=target[arm]+Vector3.right*sign*Vector3.Distance(arm.position,fore.position);
            target[hand]=target[fore]+Vector3.right*sign*Vector3.Distance(fore.position,hand.position);
            var thigh=get("UpperLeg");var shin=get("LowerLeg");var foot=get("Foot");var toe=get("Toes");
            target[thigh]=new Vector3(sign*Mathf.Abs(thigh.position.x),thigh.position.y,0);
            target[shin]=target[thigh]+Vector3.down*Vector3.Distance(thigh.position,shin.position);
            target[foot]=target[shin]+Vector3.down*Vector3.Distance(shin.position,foot.position);
            target[toe]=target[foot]+Vector3.forward*Vector3.Distance(foot.position,toe.position);
            foreach(var chain in new[]{new[]{arm,fore,hand},new[]{thigh,shin,foot,toe}})
                for(int i=0;i<chain.Length-1;i++) delta[chain[i]]=Quaternion.FromToRotation(chain[i+1].position-chain[i].position,target[chain[i+1]]-target[chain[i]]);
            delta[hand]=delta[fore];delta[toe]=delta[foot];
            foreach(var t in nodes.Where(t=>t.IsChildOf(hand)&&t!=hand)) {
                target[t]=target[hand]+delta[hand]*(t.position-hand.position);delta[t]=delta[hand];
            }
        }
        // Preserve the supplied pose/geometry. Only the invisible animation skeleton
        // is neutralized; the upper mesh is rigid on Chest and the legs retain skinning.
        using(var input=new BinaryReader(File.OpenRead(Source+"/SantaImported.restpose")))
            for(int i=0;i<vertices.Length;i++)vertices[i]=V3(input);
        // Set world transforms in hierarchy order, without changing child targets.
        foreach(var t in nodes.OrderBy(t=>Depth(t))) {t.position=target[t];t.rotation=Quaternion.identity;t.localScale=Vector3.one;}
        for(int i=0;i<bones.Length;i++)binds[i]=bones[i].worldToLocalMatrix;
    }
    static int Depth(Transform t){int n=0;while(t.parent!=null){n++;t=t.parent;}return n;}

    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static Material BuildMaterial()
    {
        var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!raw.LoadImage(File.ReadAllBytes(Source + "/SantaImported-MetallicRoughness.png"))) throw new InvalidDataException("Missing metallic/roughness image");
        var packed = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true, true);
        var pixels = raw.GetPixels();
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].b, 0, 0, 1 - pixels[i].g);
        packed.SetPixels(pixels); packed.Apply();
        string texturePath = Root + "/SantaImported-MetallicSmoothness.png";
        File.WriteAllBytes(texturePath, packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(raw); UnityEngine.Object.DestroyImmediate(packed); AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.sRGBTexture = false; importer.SaveAndReimport();
        string path = Root + "/SantaImported.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.shader = Shader.Find("Universal Render Pipeline/Lit"); material.color = Color.white;
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "/SantaImported-BaseColor.png"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1);
        material.EnableKeyword("_METALLICSPECGLOSSMAP"); material.enableInstancing = true;
        EditorUtility.SetDirty(material); return material;
    }
}
