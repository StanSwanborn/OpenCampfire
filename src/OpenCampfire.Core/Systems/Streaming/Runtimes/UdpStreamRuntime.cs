using OpenCampfire.Output;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;

namespace OpenCampfire.Core.Systems.Streaming.Runtimes;

internal sealed class UdpStreamRuntime : IAsyncDisposable
{
    private const int HeaderSize = 45;
    private const int MaxDatagramBytes = 1200;

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly UdpClient udp;
    private readonly string topic;
    private readonly CancellationTokenSource shutdown = new();
    private readonly HashSet<IPEndPoint> subscribers = [];
    private readonly object subscribersLock = new();
    private readonly Task subscriptionTask;

    public UdpStreamRuntime(int port, string topic)
    {
        this.topic = topic;

        udp = new UdpClient(port);
        udp.Client.ReceiveBufferSize = 4 * 1024 * 1024;
        udp.Client.SendBufferSize = 4 * 1024 * 1024;

        subscriptionTask = ReceiveSubscriptionsAsync(shutdown.Token);
        OpenCampfireOutput.WriteLine($"UDP stream listening on 0.0.0.0:{port}; topic: {topic}");
    }

    public async Task<int> PublishAsync(
        ProcessedFrame frame,
        long frameId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        if (subscriptionTask.IsFaulted)
            await subscriptionTask;

        IPEndPoint[] destinations;
        lock (subscribersLock)
            destinations = subscribers.ToArray();

        if (destinations.Length == 0)
            return 0;

        int payloadLimit = MaxDatagramBytes - HeaderSize;
        int chunkCount = (frame.Data.Length + payloadLimit - 1) / payloadLimit;

        if (chunkCount > ushort.MaxValue)
            throw new InvalidOperationException($"Encoded frame is too large ({frame.Data.Length:N0} bytes).");

        for (int chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
        {
            int offset = chunkIndex * payloadLimit;
            int length = Math.Min(payloadLimit, frame.Data.Length - offset);
            byte[] datagram = new byte[HeaderSize + length];

            datagram[0] = (byte)'N';
            datagram[1] = (byte)'S';
            datagram[2] = (byte)'C';
            datagram[3] = (byte)'1';
            datagram[4] = 2;

            BinaryPrimitives.WriteInt64BigEndian(datagram.AsSpan(5, 8), frameId);
            sessionId.TryWriteBytes(datagram.AsSpan(13, 16));
            BinaryPrimitives.WriteUInt16BigEndian(datagram.AsSpan(29, 2), (ushort)chunkIndex);
            BinaryPrimitives.WriteUInt16BigEndian(datagram.AsSpan(31, 2), (ushort)chunkCount);
            BinaryPrimitives.WriteInt32BigEndian(datagram.AsSpan(33, 4), frame.Width);
            BinaryPrimitives.WriteInt32BigEndian(datagram.AsSpan(37, 4), frame.Height);
            BinaryPrimitives.WriteInt32BigEndian(datagram.AsSpan(41, 4), frame.Data.Length);

            frame.Data.AsSpan(offset, length).CopyTo(datagram.AsSpan(HeaderSize));

            foreach (IPEndPoint destination in destinations)
            {
                try
                {
                    await udp.SendAsync(datagram, destination, cancellationToken);
                }
                catch (SocketException exception)
                {
                    lock (subscribersLock)
                        subscribers.Remove(destination);

                    OpenCampfireOutput.WriteErrorLine(
                        $"Removing unreachable stream subscriber {destination}: {exception.Message}");
                }
            }
        }

        return destinations.Length;
    }

    public async ValueTask DisposeAsync()
    {
        await shutdown.CancelAsync();

        try
        {
            await subscriptionTask;
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
        }
        finally
        {
            udp.Dispose();
            shutdown.Dispose();
        }
    }

    private async Task ReceiveSubscriptionsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            UdpReceiveResult packet = await udp.ReceiveAsync(cancellationToken);
            byte[] data = packet.Buffer;

            if (data.Length < 5 ||
                data[0] != (byte)'N' ||
                data[1] != (byte)'S' ||
                data[2] != (byte)'C' ||
                data[3] != (byte)'1' ||
                data[4] != 1)
                continue;

            string receivedTopic;
            try
            {
                receivedTopic = StrictUtf8.GetString(data, 5, data.Length - 5);
            }
            catch (DecoderFallbackException)
            {
                continue;
            }

            if (!string.Equals(receivedTopic, topic, StringComparison.Ordinal))
                continue;

            bool added;
            lock (subscribersLock)
                added = subscribers.Add(packet.RemoteEndPoint);

            if (added)
                OpenCampfireOutput.WriteLine($"Subscriber joined: {packet.RemoteEndPoint}");
        }
    }
}
