using System.IO;

public sealed partial class FortBaseSite
{
    int replicaIgloos, replicaCrew;
    internal void WriteReplica(BinaryWriter w)
    {
        w.Write(PlannedIgloos);w.Write(PlannedCannons);for(int i=0;i<4;i++)w.Write(plannedLevels[i]);
        w.Write(PlannedWalls);w.Write(PlannedHouse);w.Write(PlannedWorkshop);
        w.Write(HasHouse);w.Write(HasWorkshop);w.Write(HasWalls);w.Write(IglooCount);w.Write(CrewCount);w.Write(WorkingCount);
        w.Write(FactoryLevel);w.Write((byte)OutputRole);w.Write(Heating);w.Write(warmTime);w.Write(Progress);w.Write(JobName);
    }
    internal void ReadReplica(BinaryReader r)
    {
        siteName=name;PlannedIgloos=r.ReadInt32();PlannedCannons=r.ReadInt32();for(int i=0;i<4;i++)plannedLevels[i]=r.ReadInt32();
        PlannedWalls=r.ReadBoolean();PlannedHouse=r.ReadBoolean();PlannedWorkshop=r.ReadBoolean();
        HasHouse=r.ReadBoolean();HasWorkshop=r.ReadBoolean();HasWalls=r.ReadBoolean();replicaIgloos=r.ReadInt32();replicaCrew=r.ReadInt32();WorkingCount=r.ReadInt32();
        FactoryLevel=r.ReadInt32();outputRole=(HelperRole)r.ReadByte();heating=r.ReadBoolean();warmTime=r.ReadSingle();Progress=r.ReadSingle();JobName=r.ReadString();
    }
}
