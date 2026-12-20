using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

// One reliable ordered connection is sufficient for this two-player prototype.
// Socket work never touches Unity objects. All gameplay runs on Unity's thread.
internal sealed class DirectConnection : IDisposable
{
    internal const int MaximumPacket = 32 * 1024 * 1024;
    const int QueueBudget = 64 * 1024 * 1024;
    readonly ConcurrentQueue<byte[]> incoming = new ConcurrentQueue<byte[]>();
    readonly ConcurrentQueue<byte[]> outgoing = new ConcurrentQueue<byte[]>();
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    TcpListener listener;
    TcpClient socket;
    volatile bool disposed, connected;
    int queuedIn, queuedOut;
    string error;
    public bool Connected => connected && !disposed;
    public string Error => error;
    public int PendingBytes => Volatile.Read(ref queuedOut);

    public static DirectConnection Listen(int port)
    {
        var connection = new DirectConnection();
        try
        {
            connection.listener = new TcpListener(IPAddress.Any, port);
            connection.listener.Start(1);
            connection.Run(() => connection.Attach(connection.listener.AcceptTcpClient()));
        }
        catch { connection.Dispose(); throw; }
        return connection;
    }

    public static DirectConnection Connect(string address, int port)
    {
        var connection = new DirectConnection();
        connection.Run(() =>
        {
            var client = new TcpClient();
            connection.socket = client;
            var attempt = client.BeginConnect(address, port, null, null);
            if (!attempt.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(10)))
                throw new IOException("Connection timed out. Check the address, port and host firewall.");
            client.EndConnect(attempt);
            connection.Attach(client);
        });
        return connection;
    }

    void Run(Action action)
    {
        new Thread(() =>
        {
            try { action(); }
            catch (EndOfStreamException) { Fail("The other player disconnected."); }
            catch (Exception failure) { Fail(failure.Message); }
        }) { IsBackground = true, Name = "DtNP direct connection" }.Start();
    }

    void Attach(TcpClient client)
    {
        if (disposed) { client.Close(); return; }
        socket = client;
        client.NoDelay = true;
        client.SendTimeout = 15000;
        client.ReceiveTimeout = 30000;
        listener?.Stop();
        connected = true;
        Run(WriteLoop);
        using (var reader = new BinaryReader(client.GetStream()))
            while (!disposed)
            {
                int length = reader.ReadInt32();
                if (length < 1 || length > MaximumPacket) throw new IOException("Invalid network packet size.");
                var bytes = reader.ReadBytes(length);
                if (bytes.Length != length) throw new EndOfStreamException("The other player disconnected.");
                if (Interlocked.Add(ref queuedIn, length) > QueueBudget) throw new IOException("Incoming network queue exceeded its limit.");
                incoming.Enqueue(bytes);
            }
    }

    void WriteLoop()
    {
        using (var writer = new BinaryWriter(socket.GetStream()))
            while (!disposed)
            {
                if (!outgoing.TryDequeue(out var bytes)) { wake.WaitOne(100); continue; }
                writer.Write(bytes.Length);
                writer.Write(bytes);
                writer.Flush();
                Interlocked.Add(ref queuedOut, -bytes.Length);
            }
    }

    public bool Send(byte[] bytes)
    {
        if (disposed || bytes == null || bytes.Length == 0 || bytes.Length > MaximumPacket) return false;
        if (Interlocked.Add(ref queuedOut, bytes.Length) > QueueBudget)
        { Fail("The connection is too slow to keep the match synchronised."); return false; }
        outgoing.Enqueue(bytes);
        wake.Set();
        return true;
    }

    public bool Receive(out byte[] bytes)
    {
        if (!incoming.TryDequeue(out bytes)) return false;
        Interlocked.Add(ref queuedIn, -bytes.Length);
        return true;
    }

    void Fail(string message)
    {
        if (!disposed) Interlocked.CompareExchange(ref error, message, null);
        Dispose();
    }

    public void Dispose()
    {
        disposed = true;
        connected = false;
        listener?.Stop();
        socket?.Close();
        wake.Set();
        // The event lives until the waiting worker has exited; closing it here races that worker.
    }
}
