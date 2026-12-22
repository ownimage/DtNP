using System.IO;
using UnityEngine;

// Only presentation and UI data travel to the client. Replica components stay disabled.
internal static class NorthPoleReplica
{
    internal static void Write(Transform t, BinaryWriter w)
    {
        var helper=t.GetComponent<ElfBuilder>();var site=t.GetComponent<FortBaseSite>();
        w.Write(helper!=null?(byte)1:site!=null?(byte)2:(byte)0);
        if(helper!=null)helper.WriteReplica(w);
        if(site!=null)site.WriteReplica(w);
    }
    internal static void Read(Transform t, BinaryReader r)
    {
        byte kind=r.ReadByte();
        if(kind==1)
        {
            var helper=t.GetComponent<ElfBuilder>()??t.gameObject.AddComponent<ElfBuilder>();helper.enabled=false;helper.ReadReplica(r);
            var body=t.GetComponent<CharacterController>();body.enabled=false;
            var pick=t.GetComponent<CapsuleCollider>()??t.gameObject.AddComponent<CapsuleCollider>();pick.radius=.5f;pick.height=2;pick.center=Vector3.up;
        }
        else if(kind==2)
        {
            var site=t.GetComponent<FortBaseSite>()??t.gameObject.AddComponent<FortBaseSite>();site.enabled=false;site.ReadReplica(r);
            var pick=t.GetComponent<BoxCollider>()??t.gameObject.AddComponent<BoxCollider>();pick.size=new Vector3(12,.5f,12);pick.center=Vector3.up*.2f;
        }
        else if(kind!=0)throw new InvalidDataException("Invalid gameplay replica.");
    }
}
