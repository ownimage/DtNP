// Standalone .NET console checks; compile together with DirectConnection.cs.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

static class DirectConnectionChecks
{
    static void Check(bool value, string description) { if (!value) throw new Exception(description); Console.WriteLine("DIRECT_CHECK_OK " + description); }
    static void Wait(Func<bool> done)
    {
        var timer = Stopwatch.StartNew();
        while (!done()) { if (timer.Elapsed.TotalSeconds > 5) throw new TimeoutException(); Thread.Sleep(1); }
    }
    static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop(); return port;
    }
    public static int Main()
    {
        try
        {
            int port = FreePort();
            using (var host = DirectConnection.Listen(port))
            using (var client = DirectConnection.Connect("127.0.0.1", port))
            {
                Wait(() => host.Connected && client.Connected);
                for (int i = 0; i < 200; i++) Check(client.Send(BitConverter.GetBytes(i)), "enqueue " + i);
                for (int i = 0; i < 200; i++)
                {
                    byte[] bytes = null; Wait(() => host.Receive(out bytes));
                    Check(BitConverter.ToInt32(bytes, 0) == i, "reliable ordered packet " + i);
                }
                Check(host.Send(new byte[] { 7, 8, 9 }), "reverse-direction reply");
                byte[] reply = null; Wait(() => client.Receive(out reply)); Check(reply.Length == 3 && reply[2] == 9, "reply framing");
                client.Dispose(); Wait(() => host.Error != null); Check(!host.Connected, "peer disconnect detected");
            }
            using (var host = DirectConnection.Listen(port))
            using (var raw = new TcpClient())
            {
                raw.Connect(IPAddress.Loopback, port); Wait(() => host.Connected);
                using (var writer = new BinaryWriter(raw.GetStream())) { writer.Write(DirectConnection.MaximumPacket + 1); writer.Flush(); Wait(() => host.Error != null); }
                Check(host.Error.Contains("packet size"), "oversized frame rejected before allocation; port can be reused");
            }
            using (var host = DirectConnection.Listen(port))
            using (var raw = new TcpClient())
            {
                raw.Connect(IPAddress.Loopback, port); Wait(() => host.Connected);
                var writer = new BinaryWriter(raw.GetStream()); writer.Write(10); writer.Write(new byte[] { 1, 2 }); writer.Flush(); raw.Close();
                Wait(() => host.Error != null); Check(!host.Connected, "truncated frame closes connection");
            }
            using (var client = DirectConnection.Connect("127.0.0.1", port))
            { Wait(() => client.Error != null); Check(!client.Connected, "refused connection reports error"); }
            Console.WriteLine("DIRECT_CONNECTION_ALL_OK"); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
