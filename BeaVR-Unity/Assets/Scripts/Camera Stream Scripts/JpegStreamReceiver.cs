using System;
using System.Diagnostics;
using System.Threading;
using NetMQ;
using NetMQ.Sockets;

public class JpegStreamReceiver
{
    private const int ReceiveHighWatermark = 2;
    private static readonly TimeSpan PollTimeout = TimeSpan.FromMilliseconds(100);

    public string Address { get; }

    private readonly string label;
    private Thread thread;
    private volatile bool running;

    private readonly object frameLock = new object();
    private byte[] latestFrame;
    private int latestSequence;
    private long lastFrameTimestamp;

    private int receivedFrames;
    private int skippedFrames;

    public JpegStreamReceiver(string address, string label)
    {
        Address = address;
        this.label = label;
    }

    public void Start()
    {
        if (running) return;
        running = true;
        thread = new Thread(ReceiveLoop) { IsBackground = true, Name = label };
        thread.Start();
    }

    public void Stop()
    {
        running = false;
        if (thread != null)
        {
            thread.Join(500);
            thread = null;
        }
    }

    public bool TryGetLatest(ref int lastSequence, out byte[] frame)
    {
        lock (frameLock)
        {
            if (latestFrame == null || latestSequence == lastSequence)
            {
                frame = null;
                return false;
            }
            lastSequence = latestSequence;
            frame = latestFrame;
            return true;
        }
    }

    public double SecondsSinceLastFrame
    {
        get
        {
            long ts = Interlocked.Read(ref lastFrameTimestamp);
            if (ts == 0) return double.PositiveInfinity;
            return (double)(Stopwatch.GetTimestamp() - ts) / Stopwatch.Frequency;
        }
    }

    public void TakeStats(out int received, out int skipped)
    {
        received = Interlocked.Exchange(ref receivedFrames, 0);
        skipped = Interlocked.Exchange(ref skippedFrames, 0);
    }

    private void ReceiveLoop()
    {
        SubscriberSocket socket = null;
        try
        {
            socket = new SubscriberSocket();
            socket.Options.ReceiveHighWatermark = ReceiveHighWatermark;
            socket.Options.Linger = TimeSpan.Zero;
            socket.Connect(Address);
            socket.Subscribe("");
            UnityEngine.Debug.Log($"{label}: connected to {Address}");

            while (running)
            {
                if (!TryReceiveLastPart(socket, PollTimeout, out byte[] frame))
                    continue;

                int skipped = 0;
                while (TryReceiveLastPart(socket, TimeSpan.Zero, out byte[] newer))
                {
                    frame = newer;
                    skipped++;
                }

                lock (frameLock)
                {
                    latestFrame = frame;
                    latestSequence++;
                }

                Interlocked.Exchange(ref lastFrameTimestamp, Stopwatch.GetTimestamp());
                Interlocked.Increment(ref receivedFrames);
                if (skipped > 0) Interlocked.Add(ref skippedFrames, skipped);
            }
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogError($"{label}: receive thread error - {e.Message}");
        }
        finally
        {
            if (socket != null)
            {
                try
                {
                    socket.Close();
                    socket.Dispose();
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError($"{label}: error closing socket - {e.Message}");
                }
            }
            UnityEngine.Debug.Log($"{label}: disconnected");
        }
    }

    private static bool TryReceiveLastPart(SubscriberSocket socket, TimeSpan timeout, out byte[] lastPart)
    {
        if (!socket.TryReceiveFrameBytes(timeout, out lastPart, out bool more))
            return false;

        while (more)
        {
            lastPart = socket.ReceiveFrameBytes(out more);
        }
        return true;
    }
}
