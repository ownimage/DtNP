using System.IO;

public sealed partial class ElfBuilder
{
    internal void WriteReplica(BinaryWriter w) { w.Write((byte)Role);w.Write((byte)RequestedRole);w.Write(Level);w.Write(Health); }
    internal void ReadReplica(BinaryReader r) { Role=(HelperRole)r.ReadByte();RequestedRole=(HelperRole)r.ReadByte();Level=r.ReadInt32();Health=r.ReadSingle(); }
}
