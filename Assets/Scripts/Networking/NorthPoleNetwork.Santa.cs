using System.IO;
using UnityEngine;

public sealed partial class NorthPoleNetwork
{
    bool santaPending;
    float nextRemoteShot;
    public static void RequestShot(Vector3 point)
    {
        if (IsClient && InMatch && LocalFaction == NorthPoleSide.Santa && !NorthPoleMatch.Finished && Time.unscaledTime >= instance.nextRemoteShot)
        { instance.nextRemoteShot=Time.unscaledTime+.1f; instance.Send(Message.SantaShot,w=>NorthPoleWorldSync.Vector(w,point)); }
    }
    public static bool RequestPlan(FortBaseSite site, Vector3 point, int igloos, int cannons, bool walls, int[] levels, bool house, bool workshop)
    {
        if (!IsClient || !InMatch || LocalFaction != NorthPoleSide.Santa || instance.santaPending || NorthPoleMatch.Finished) return false;
        instance.santaPending=true;
        instance.Send(Message.SantaPlan,w=>{
            w.Write(site!=null?instance.world.NetworkId(site.transform):0);NorthPoleWorldSync.Vector(w,point);
            w.Write(igloos);w.Write(cannons);w.Write(walls);w.Write(house);w.Write(workshop);
            for(int i=0;i<4;i++)w.Write(levels!=null&&i<levels.Length?levels[i]:1);
        });
        return false;
    }
    public static void RequestSantaAction(Component entity, byte action, int value)
    {
        if (!IsClient || !InMatch || LocalFaction!=NorthPoleSide.Santa || instance.santaPending || NorthPoleMatch.Finished) return;
        int id=instance.world.NetworkId(entity.transform);if(id==0)return;
        instance.santaPending=true;
        instance.Send(Message.SantaAction,w=>{w.Write(id);w.Write(action);w.Write(value);});
    }
    bool ReceiveSanta(Message message, BinaryReader r)
    {
        if(message==Message.SantaReply && IsClient && running)
        {
            bool accepted=r.ReadBoolean();string text=r.ReadString();santaPending=false;
            NorthPoleTeam.Local.Bases?.NetworkReply(accepted,text);return true;
        }
        if(message!=Message.SantaShot && message!=Message.SantaPlan && message!=Message.SantaAction)return false;
        if(!IsHost || !running || clientFaction!=NorthPoleSide.Santa)throw new InvalidDataException("Invalid Santa command owner.");
        var team=NorthPoleTeam.Players[1];
        if(message==Message.SantaShot)
        {
            var point=NorthPoleWorldSync.Vector(r);
            if(!Finite(point))throw new InvalidDataException("Invalid aim point.");
            if(Vector3.Distance(team.Commander.position,point)>120)return true;
            if(!NorthPoleMatch.Finished && team.Santa.GetComponent<SantaHealth>().Health>0)team.Santa.GetComponent<SantaBazooka>().RequestShot(point);
            return true;
        }
        bool success=false;string reason="Command unavailable.";
        int targetId=r.ReadInt32();
        var target=world.TransformForNetwork(targetId);
        bool allowed=NorthPoleMatch.CanChange && team.Santa.GetComponent<SantaHealth>().Health>0 && Time.unscaledTime>=lastBuild+.1f;
        if(message==Message.SantaPlan)
        {
            Vector3 point=NorthPoleWorldSync.Vector(r);int igloos=r.ReadInt32(),cannons=r.ReadInt32();
            bool walls=r.ReadBoolean(),house=r.ReadBoolean(),workshop=r.ReadBoolean();
            var levels=new int[4];for(int i=0;i<4;i++)levels[i]=r.ReadInt32();
            if(!Finite(point)||!FortBaseSite.ValidPlan(igloos,cannons,levels))throw new InvalidDataException("Invalid base plan.");
            if(allowed)
            {
                lastBuild=Time.unscaledTime;
                if(targetId==0)success=team.Bases.CreateBase(point,igloos,cannons,walls,levels,house,workshop)!=null;
                else if(NorthPoleTeam.Of(target)==team && target.TryGetComponent<FortBaseSite>(out var site))success=site.SetPlan(igloos,cannons,walls,levels,house,workshop);
                reason=success?"Plan confirmed.":"Plan rejected: check resources and clear ground.";
            }
        }
        else
        {
            byte action=r.ReadByte();int value=r.ReadInt32();
            if(allowed && target!=null && NorthPoleTeam.Of(target)==team)
            {
                lastBuild=Time.unscaledTime;
                if(action==1 && value>=0 && value<=4 && target.TryGetComponent<ElfBuilder>(out var helper)){helper.SetRole((HelperRole)value);success=true;}
                if(target.TryGetComponent<FortBaseSite>(out var site) && site.HasHouse)
                {
                    if(action==2 && value>=0 && value<=4){site.OutputRole=(HelperRole)value;success=true;}
                    if(action==3 && (value==0||value==1)){site.Heating=value==1;success=true;}
                    if(action==4)success=site.UpgradeFactory();
                }
                reason=success?"Command confirmed.":"Command rejected: check ownership and resources.";
            }
        }
        Send(Message.SantaReply,w=>{w.Write(success);w.Write(reason);});return true;
    }
}
