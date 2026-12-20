// Standalone .NET console check against a running isolated game host.
using System;
using System.IO;
using System.Net.Sockets;

static class NetworkVersionChecks
{
    public static int Main(string[] args)
    {
        try
        {
            using (var peer = new TcpClient("127.0.0.1", int.Parse(args[0])))
            {
                peer.ReceiveTimeout = 5000;
                byte[] hello;
                using (var stream = new MemoryStream())
                {
                    using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
                    { writer.Write((byte)1); writer.Write(1); writer.Write("A different game build"); }
                    hello = stream.ToArray();
                }
                var network = peer.GetStream(); var output = new BinaryWriter(network);
                output.Write(hello.Length); output.Write(hello); output.Flush();
                if (network.ReadByte() != -1) throw new Exception("Incompatible peer received game data instead of being rejected.");
            }
            Console.WriteLine("NETWORK_INCOMPATIBLE_PEER_REJECTED"); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
