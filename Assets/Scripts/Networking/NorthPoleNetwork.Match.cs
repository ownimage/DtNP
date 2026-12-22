using System.IO;
using UnityEngine;

public sealed partial class NorthPoleNetwork
{
    bool hostRematch, clientRematch;
    public static bool RematchRequested => Active && (IsHost ? instance.hostRematch : instance.clientRematch);
    public static void RequestAxe() { if (IsClient && InMatch && !NorthPoleMatch.Finished) instance.Send(Message.Axe); }
    public static void BroadcastResult(NorthPoleMatch.Outcome result, string reason)
    {
        if (!IsHost || !InMatch) return;
        instance.SendWorld();
        instance.Send(Message.Result,w=>{w.Write((byte)result);w.Write(reason);});
    }
    public static void Surrender()
    {
        if (!InMatch || NorthPoleMatch.Finished) return;
        if (IsHost) NorthPoleMatch.Surrender(HostFaction,0);
        else instance.Send(Message.Surrender);
    }
    public static void VoteRematch()
    {
        if (!InMatch || !NorthPoleMatch.Finished || RematchRequested) return;
        if (IsHost) { instance.hostRematch = true; instance.TryRematch(); }
        else { instance.clientRematch = true; instance.Send(Message.RematchVote); }
    }
    void TryRematch()
    {
        if (!hostRematch || !clientRematch) return;
        Send(Message.Rematch); ReloadMatch();
    }
    void ReloadMatch()
    {
        world?.Dispose(); world = null;
        running = loaded = prepared = remoteReady = initialSent = initialReceived = false;
        hostRematch = clientRematch = buildPending = false;
        santaPending=remoteJump=false;
        remoteMovement = Vector3.zero; remoteRunning = remoteChopping = false;
        began = lastPacket = Time.unscaledTime; lastInput = -100;
        answeredQuery = -1; nextSnapshot = nextInput = 0;
        NorthPoleHome.BeginNetworkLevel(LocalFaction == NorthPoleSide.Dwarf,levelPath);
    }
    bool ReceiveMatch(Message message, BinaryReader r)
    {
        if (ReceiveSanta(message,r)) return true;
        if (message == Message.Result && role == Role.Client && running)
        {
            var result = (NorthPoleMatch.Outcome)r.ReadByte(); string reason = r.ReadString();
            if (result < NorthPoleMatch.Outcome.Santa || result > NorthPoleMatch.Outcome.Client || reason.Length > 256)
                throw new InvalidDataException("Invalid match result.");
            NorthPoleMatch.Finish(result,reason); return true;
        }
        if (message == Message.Axe && role == Role.Host && running)
        { if (!NorthPoleMatch.Finished) NorthPoleTeam.Players[1]?.Dwarf?.GetComponent<DwarfAxe>()?.TryAttack(); return true; }
        if (message == Message.Surrender && role == Role.Host && running)
        { NorthPoleMatch.Surrender(ClientFaction,1); return true; }
        if (message == Message.RematchVote && role == Role.Host && running && NorthPoleMatch.Finished)
        { clientRematch = true; TryRematch(); return true; }
        if (message == Message.Rematch && role == Role.Client && running && NorthPoleMatch.Finished && clientRematch)
        { ReloadMatch(); return true; }
        return false;
    }
    public static void ReturnHome()
    {
        if (Active) instance.CloseSession("Returned home.");
        NorthPoleHome.ReturnFromNetwork();
    }
    void CloseSession(string reason)
    {
        LastMessage = reason; running = false; connection?.Dispose(); world?.Dispose();
        Application.runInBackground = previousRunInBackground; instance = null; Destroy(gameObject);
    }
}
