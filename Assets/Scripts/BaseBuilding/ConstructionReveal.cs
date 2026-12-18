using System;
using System.Linq;
using UnityEngine;

public sealed class ConstructionReveal : MonoBehaviour
{
    Renderer[] pieces;
    Vector3[] scales;
    Collider[] colliders;
    public float Progress { get; private set; }
    public bool Complete { get; private set; }
    bool wallRing;
    Vector3 finalScale;

    public void Begin(bool isWallRing = false)
    {
        wallRing = isWallRing;
        finalScale = transform.localScale;
        pieces=GetComponentsInChildren<Renderer>().OrderBy(r=>r.bounds.center.y).ToArray();
        scales=pieces.Select(r=>r.transform.localScale).ToArray();
        colliders=GetComponentsInChildren<Collider>();foreach(var c in colliders)c.enabled=false;
        foreach(var r in pieces)r.enabled=false;
    }
    public void Reveal(float value)
    {
        Progress=Mathf.Clamp01(value);
        if (wallRing)
        {
            // All segments share a ground-level pivot. Keep width and gate clearance fixed.
            float height = Mathf.SmoothStep(0, 1, Progress);
            transform.localScale = new Vector3(finalScale.x, finalScale.y * Mathf.Max(.0001f, height), finalScale.z);
            foreach (var piece in pieces) piece.enabled = Progress > 0;
        }
        else for(int i=0;i<pieces.Length;i++)
        {
            float amount=Mathf.Clamp01(Progress*(pieces.Length+1)-i);
            pieces[i].enabled=amount>0;
            pieces[i].transform.localScale=scales[i]*Mathf.Lerp(.12f,1,Mathf.SmoothStep(0,1,amount));
        }
        if(Progress>=1&&!Complete)
        {
            Complete=true;for(int i=0;i<pieces.Length;i++){pieces[i].enabled=true;pieces[i].transform.localScale=scales[i];}
            foreach(var c in colliders)c.enabled=true;
        }
    }
}
