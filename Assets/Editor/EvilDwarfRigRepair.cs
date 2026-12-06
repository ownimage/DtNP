using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Authoring calibration for Source SHA-256 27fb3a16...e756403 only.
// Repairs the native derivative; never edits the supplied GLB or extracted data.
public static class EvilDwarfRigRepair
{
    public static readonly Vector3 ShaftAxis = new Vector3(-.056028f,.308888f,-.058847f).normalized;
    public static readonly Vector3 GripCentre = new Vector3(.2989f,.115f,.1187f);
    public static bool IsShield(Vector3 p)
    {
        var normal = new Vector3(-.66f,0,.75f).normalized;
        var tangent = new Vector3(.75f,0,.66f).normalized;
        var d=p-new Vector3(-.21f,-.015f,.09f);
        return Vector3.Dot(p,normal)>.14f &&
            Mathf.Pow(Vector3.Dot(d,tangent)/.25f,2)+Mathf.Pow(d.y/.25f,2)<1;
    }
    public static void Apply(SkinnedMeshRenderer skin)
    {
        var mesh=skin.sharedMesh;
        if(mesh.vertexCount!=33293 || mesh.triangles.Length!=93357 || skin.bones.Length!=22)
            throw new InvalidOperationException("Dwarf repair requires the approved replacement source mesh.");
        var baked=new Mesh();skin.BakeMesh(baked);
        var rest=baked.vertices;var restNormals=baked.normals;
        UnityEngine.Object.DestroyImmediate(baked);
        var vertices=new List<Vector3>(mesh.vertices);var normals=new List<Vector3>(mesh.normals);
        var uv=new List<Vector2>(mesh.uv);var weights=new List<BoneWeight>(mesh.boneWeights);
        var triangles=new List<int>(mesh.triangles);
        var binds=mesh.bindposes;
        Matrix4x4 ToBind(int bone)=>binds[bone].inverse*skin.bones[bone].worldToLocalMatrix*skin.transform.localToWorldMatrix;
        var left=ToBind(15);var right=ToBind(21);
        void Rigid(int i,Vector3 p,Vector3 n,int bone,Matrix4x4 matrix)
        {
            vertices[i]=matrix.MultiplyPoint3x4(p);normals[i]=matrix.MultiplyVector(n).normalized;
            weights[i]=new BoneWeight{boneIndex0=bone,weight0=1};
        }
        var bladeNormal=new Vector3(.440208f,-.080352f,-.894293f);
        float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(bladeNormal,ShaftAxis),Vector3.ProjectOnPlane(Vector3.left,ShaftAxis),ShaftAxis);
        var bladeTurn=Quaternion.AngleAxis(angle,ShaftAxis);
        var across=Vector3.ProjectOnPlane(Vector3.right,ShaftAxis).normalized;
        var front=Vector3.Cross(across,ShaftAxis).normalized;
        var gloveSamples=new List<int>();int shieldCount=0,axeCount=0;
        for(int i=0;i<rest.Length;i++)
        {
            var p=rest[i];var n=restNormals[i];
            if(IsShield(p)){Rigid(i,p,n,15,left);shieldCount++;}
            // Turn the metal head about its socket. The handle and closed grip
            // stay in their source pose; a short socket blend avoids a seam.
            if(p.y>.20f && weights[i].boneIndex0==21 && weights[i].weight0>.98f)
            {
                var socket=new Vector3(.269f,.28f,.087f);
                float socketBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.285f,p.y));
                float bladeBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.03f,Vector3.ProjectOnPlane(p-socket,ShaftAxis).magnitude));
                var turn=Quaternion.Slerp(Quaternion.identity,bladeTurn,Mathf.Max(socketBlend,bladeBlend));
                Rigid(i,socket+turn*(p-socket),turn*n,21,right);axeCount++;
            }
            var d=p-GripCentre;float along=Vector3.Dot(d,ShaftAxis),outward=Vector3.Dot(d,front),side=Vector3.Dot(d,across);
            // Recess the original three fused knuckles into the intact palm.
            // Their closed surface stays under four new closed curled fingers.
            if(along>-.065f && along<.063f && side>-.032f && side<.061f && outward>.016f && p.x>.265f)
            {
                gloveSamples.Add(i);
                float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.016f,.03f,outward));
                Rigid(i,p-front*((outward-.014f)*blend),n,21,right);
            }
        }
        if(shieldCount<3000 || axeCount<100 || gloveSamples.Count<50)
            throw new InvalidDataException($"Repair calibration failed: shield {shieldCount}, axe {axeCount}, glove {gloveSamples.Count}");
        // Four leather-gloved fingers curl around the original handle. Each has
        // a closed rounded section, distinct knuckle, and buried palm attachment.
        for(int finger=0;finger<4;finger++)
        {
            int start=vertices.Count;const int rings=9,sides=10;
            float level=.043f-finger*.027f, taper=finger==3?.85f:1;
            for(int ring=0;ring<rings;ring++)
            {
                float a=Mathf.Lerp(-155,25,ring/(rings-1f))*Mathf.Deg2Rad;
                var radial=across*Mathf.Cos(a)+front*Mathf.Sin(-a);
                var center=GripCentre+ShaftAxis*level+radial*.029f;
                for(int side=0;side<sides;side++)
                {
                    float theta=side*Mathf.PI*2/sides;
                    var normal=(ShaftAxis*Mathf.Cos(theta)+radial*Mathf.Sin(theta)).normalized;
                    var point=center+ShaftAxis*(Mathf.Cos(theta)*.012f*taper)+radial*(Mathf.Sin(theta)*.0115f*taper);
                    vertices.Add(right.MultiplyPoint3x4(point));normals.Add(right.MultiplyVector(normal).normalized);
                    // A continuous rectangle wholly inside the source leather
                    // island avoids interpolating across unrelated atlas islands.
                    uv.Add(new Vector2(Mathf.Lerp(.9555f,.961f,ring/(rings-1f)),Mathf.Lerp(.651f,.669f,side/(sides-1f))));
                    weights.Add(new BoneWeight{boneIndex0=21,weight0=1});
                }
            }
            for(int ring=0;ring<rings-1;ring++)for(int side=0;side<sides;side++)
            {
                int a=start+ring*sides+side,b=start+ring*sides+(side+1)%sides,c=b+sides,d=a+sides;
                triangles.AddRange(new[]{a,b,c,a,c,d});
            }
            // Cap both ends; the proximal cap is embedded in the original palm.
            for(int side=1;side<sides-1;side++)
            {
                triangles.AddRange(new[]{start,start+side+1,start+side});
                int end=start+(rings-1)*sides;triangles.AddRange(new[]{end,end+side,end+side+1});
            }
        }
        mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.boneWeights=weights.ToArray();mesh.SetTriangles(triangles,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
        Debug.Log($"DWARF_RIG_REPAIR: {shieldCount} rigid shield vertices; {axeCount} blade-corrected vertices, shaft turn {angle}; four closed fingers, thumb retained.");
    }
}
