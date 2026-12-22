
using System.Collections.Concurrent;
using System.Buffers.Binary;
using System.Net.WebSockets;
using System.Net.Sockets;
using System.Text.Json;
using System.Text;
using System.Net;

namespace OpenCampfire.Localhost.Modules;

/// <summary>
/// The browser-facing web app: the /ws WebSocket hub, the /stream/watch viewer
/// endpoint, and the worker that relays frames from the streaming process.
/// </summary>
public static class OpenCampfireWebAppModule
{
    public static IServiceCollection AddOpenCampfireWebApp(this IServiceCollection services)
    {
        services.AddSingleton<WebSocketHub>();
        services.AddSingleton<StreamState>();
        services.AddHostedService<WatchStreamWorker>();
        return services;
    }

    public static void MapOpenCampfireWebApp(this WebApplication app)
    {
        app.UseWebSockets();

        app.MapGet(
            "/stream/watch",
            (IWebHostEnvironment environment) =>
            {
                var watchFile = environment.WebRootFileProvider.GetFileInfo("stream/watch.html");

                return watchFile.Exists
                    ? Results.Stream(watchFile.CreateReadStream(), "text/html")
                    : Results.NotFound();
            })
            .WithName("WatchStream")
            .WithSummary("View the live stream")
            .WithDescription("Serves the live stream viewer page.");

        app.MapGet(
            "/ws",
            async (HttpContext context, WebSocketHub hub, StreamState state) =>
            {
                if (!context.WebSockets.IsWebSocketRequest)
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    return;
                }

                using var socket = await context.WebSockets.AcceptWebSocketAsync();
                var peer = new WebSocketPeer(socket);
                hub.Add(peer);

                try
                {
                    await peer.SendJsonAsync(new
                    {
                        type = "status",
                        state = state.GetSnapshot()
                    }, context.RequestAborted);

                    await hub.LogAsync("Browser connected.");

                    var buffer = new byte[1024];

                    while (socket.State == WebSocketState.Open &&
                           !context.RequestAborted.IsCancellationRequested)
                    {
                        var result = await socket.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            context.RequestAborted);

                        if (result.MessageType == WebSocketMessageType.Close)
                            break;
                    }
                }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
                catch (WebSocketException) { }
                finally
                {
                    hub.Remove(peer);
                    await hub.LogAsync("Browser disconnected.");
                }
            });
    }
}

internal sealed class WatchStreamWorker(WebSocketHub hub, StreamState state, ILogger<WatchStreamWorker> logger) : BackgroundService
{
    private const int HeaderSize = 45;
    private const int MaxIncompleteFrames = 3;
    private const int MaxFrameBytes = 50_000_000;
    private const string Topic = "screenshare/desktop-1";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string serverHost = Environment.GetEnvironmentVariable("NSC_SERVER_HOST") ?? "127.0.0.1";
        int serverPort = int.TryParse(Environment.GetEnvironmentVariable("NSC_SERVER_PORT"), out var port)
            ? port
            : 5000;

        var serverAddress = (await Dns.GetHostAddressesAsync(serverHost, stoppingToken))
            .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork)
            ?? throw new InvalidOperationException($"Could not resolve IPv4 address for {serverHost}.");

        var server = new IPEndPoint(serverAddress, serverPort);
        using var udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.ReceiveBufferSize = 8 * 1024 * 1024;
        using var shutdown = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

        logger.LogInformation("Watch stream worker started. UDP target: {Server}; topic: {Topic}", server, Topic);
        await hub.LogAsync($"WebClient started. UDP target: {server}");

        Task[] tasks =
        {
            SendSubscriptionsAsync(udp, server, Topic, shutdown.Token),
            ReceiveFramesAsync(udp, hub, state, shutdown.Token),
            MonitorConnectionAsync(state, hub, shutdown.Token)
        };

        try
        {
            await Task.WhenAny(tasks);
        }
        finally
        {
            await shutdown.CancelAsync();

            try
            {
                await Task.WhenAll(tasks);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }

            await hub.LogAsync("WebClient stopped.");
        }
    }

    private static async Task SendSubscriptionsAsync(
        UdpClient udp,
        IPEndPoint server,
        string topic,
        CancellationToken cancellationToken)
    {
        byte[] subscribe = new byte[5 + Encoding.UTF8.GetByteCount(topic)];

        subscribe[0] = (byte)'N';
        subscribe[1] = (byte)'S';
        subscribe[2] = (byte)'C';
        subscribe[3] = (byte)'1';
        subscribe[4] = 1;

        Encoding.UTF8.GetBytes(topic, subscribe.AsSpan(5));

        while (!cancellationToken.IsCancellationRequested)
        {
            await udp.SendAsync(subscribe, server, cancellationToken);
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }
    }

    private static async Task ReceiveFramesAsync(
        UdpClient udp,
        WebSocketHub hub,
        StreamState state,
        CancellationToken cancellationToken)
    {
        var incomplete = new Dictionary<long, FrameAssembly>();
        Guid? currentSessionId = null;
        long lastCompletedFrame = -1;

        await hub.LogAsync("Listening for UDP frames.");

        while (!cancellationToken.IsCancellationRequested)
        {
            var packet = await udp.ReceiveAsync(cancellationToken);
            byte[] data = packet.Buffer;

            if (data.Length <= HeaderSize ||
                data[0] != (byte)'N' ||
                data[1] != (byte)'S' ||
                data[2] != (byte)'C' ||
                data[3] != (byte)'1' ||
                data[4] != 2)
                continue;

            long frameId = BinaryPrimitives.ReadInt64BigEndian(data.AsSpan(5, 8));
            var sessionId = new Guid(data.AsSpan(13, 16));

            int chunkIndex = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(29, 2));
            int chunkCount = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(31, 2));
            int width = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(33, 4));
            int height = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(37, 4));
            int totalLength = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(41, 4));

            if (chunkCount <= 0 ||
                chunkIndex >= chunkCount ||
                width <= 0 ||
                height <= 0 ||
                totalLength <= 0 ||
                totalLength > MaxFrameBytes)
                continue;

            if (currentSessionId != sessionId)
            {
                currentSessionId = sessionId;
                lastCompletedFrame = -1;
                incomplete.Clear();

                await hub.LogAsync($"New casting session: {sessionId}");
            }

            if (frameId <= lastCompletedFrame)
                continue;

            if (!incomplete.TryGetValue(frameId, out var assembly))
            {
                assembly = new FrameAssembly(chunkCount, width, height, totalLength);
                incomplete.Add(frameId, assembly);
            }

            if (!assembly.IsCompatible(chunkCount, width, height, totalLength))
            {
                incomplete.Remove(frameId);
                continue;
            }

            bool complete;

            try
            {
                complete = assembly.Add(chunkIndex, data.AsSpan(HeaderSize).ToArray());
            }
            catch (InvalidDataException)
            {
                incomplete.Remove(frameId);
                continue;
            }

            if (complete)
            {
                byte[] jpeg;

                try
                {
                    jpeg = assembly.Combine();
                }
                catch (InvalidDataException)
                {
                    incomplete.Remove(frameId);
                    continue;
                }

                incomplete.Remove(frameId);
                lastCompletedFrame = frameId;

                foreach (long oldId in incomplete.Keys.Where(id => id < frameId).ToArray())
                    incomplete.Remove(oldId);

                var snapshot = state.MarkFrame(sessionId, frameId, width, height);

                if (snapshot.NewConnection)
                    await hub.LogAsync("Stream connected.");

                await hub.BroadcastJsonAsync(new
                {
                    type = "status",
                    state = snapshot.State
                });

                await hub.BroadcastBinaryAsync(jpeg);
            }

            while (incomplete.Count > MaxIncompleteFrames)
                incomplete.Remove(incomplete.Keys.Min());
        }
    }

    private static async Task MonitorConnectionAsync(
        StreamState state,
        WebSocketHub hub,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(500, cancellationToken);

            var snapshot = state.CheckConnectionTimeout(TimeSpan.FromSeconds(2));

            if (snapshot.Disconnected)
            {
                await hub.LogAsync("Stream disconnected. Waiting for frames...");
                await hub.BroadcastJsonAsync(new
                {
                    type = "status",
                    state = snapshot.State
                });
            }
        }
    }
}

internal sealed class FrameAssembly(
    int chunks,
    int width,
    int height,
    int totalLength)
{
    private readonly byte[]?[] parts = new byte[chunks][];
    private int received;
    private int receivedBytes;

    public bool IsCompatible(int count, int w, int h, int length) =>
        count == chunks &&
        w == width &&
        h == height &&
        length == totalLength;

    public bool Add(int index, byte[] payload)
    {
        if (parts[index] is not null)
            return false;

        if (receivedBytes + payload.Length > totalLength)
            throw new InvalidDataException("Frame payload exceeds expected length.");

        parts[index] = payload;
        received++;
        receivedBytes += payload.Length;

        return received == chunks;
    }

    public byte[] Combine()
    {
        if (received != chunks || receivedBytes != totalLength)
            throw new InvalidDataException("Incomplete frame.");

        var result = new byte[totalLength];
        int offset = 0;

        foreach (var part in parts)
        {
            if (part is null)
                throw new InvalidDataException("Missing chunk.");

            part.CopyTo(result, offset);
            offset += part.Length;
        }

        return result;
    }
}

internal sealed class StreamState
{
    private readonly object gate = new();
    private readonly Queue<DateTime> frameTimes = new();

    private bool connected;
    private Guid? sessionId;
    private int width;
    private int height;
    private double fps;
    private long frameCount;
    private DateTime lastFrameAt;

    public (object State, bool NewConnection) MarkFrame(
        Guid newSessionId,
        long frameId,
        int newWidth,
        int newHeight)
    {
        lock (gate)
        {
            bool newConnection = !connected;

            connected = true;
            sessionId = newSessionId;
            width = newWidth;
            height = newHeight;
            lastFrameAt = DateTime.UtcNow;
            frameCount++;

            frameTimes.Enqueue(lastFrameAt);

            while (frameTimes.Count > 0 &&
                   lastFrameAt - frameTimes.Peek() > TimeSpan.FromSeconds(1))
                frameTimes.Dequeue();

            fps = frameTimes.Count;

            return (CreateSnapshot(), newConnection);
        }
    }

    public (object State, bool Disconnected) CheckConnectionTimeout(
        TimeSpan timeout)
    {
        lock (gate)
        {
            bool disconnected = connected &&
                DateTime.UtcNow - lastFrameAt > timeout;

            if (disconnected)
            {
                connected = false;
                fps = 0;
                frameTimes.Clear();
            }

            return (CreateSnapshot(), disconnected);
        }
    }

    public object GetSnapshot()
    {
        lock (gate)
            return CreateSnapshot();
    }

    private object CreateSnapshot() => new
    {
        connected,
        resolution = width > 0 && height > 0 ? $"{width}x{height}" : "--",
        width,
        height,
        framerate = Math.Round(fps, 1),
        frameCount,
        sessionId = sessionId?.ToString() ?? "--",
        lastFrameAt = lastFrameAt == default
            ? null
            : lastFrameAt.ToString("O")
    };
}

internal sealed class WebSocketHub(ILogger<WebSocketHub> logger)
{
    private readonly ConcurrentDictionary<Guid, WebSocketPeer> peers = new();

    public void Add(WebSocketPeer peer) =>
        peers.TryAdd(peer.Id, peer);

    public void Remove(WebSocketPeer peer) =>
        peers.TryRemove(peer.Id, out _);

    public async Task LogAsync(string message)
    {
        await BroadcastJsonAsync(new
        {
            type = "log",
            message,
            timestamp = DateTime.Now.ToString("HH:mm:ss")
        });

        logger.LogInformation("{Message}", message);
    }

    public async Task BroadcastJsonAsync(object value)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        await BroadcastAsync(bytes, WebSocketMessageType.Text);
    }

    public async Task BroadcastBinaryAsync(byte[] bytes) =>
        await BroadcastAsync(bytes, WebSocketMessageType.Binary);

    private async Task BroadcastAsync(
        byte[] bytes,
        WebSocketMessageType messageType)
    {
        var tasks = peers.Values.Select(async peer =>
        {
            try
            {
                await peer.SendAsync(bytes, messageType);
            }
            catch (WebSocketException exception)
            {
                Remove(peer);
                logger.LogDebug(exception, "Removing a disconnected WebSocket peer.");
            }
        });

        await Task.WhenAll(tasks);
    }
}

internal sealed class WebSocketPeer(WebSocket socket)
{
    private readonly SemaphoreSlim sendLock = new(1, 1);

    public Guid Id { get; } = Guid.NewGuid();

    public async Task SendJsonAsync(object value, CancellationToken cancellationToken)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        await SendAsync(bytes, WebSocketMessageType.Text, cancellationToken);
    }

    public async Task SendAsync(
        byte[] bytes,
        WebSocketMessageType messageType,
        CancellationToken cancellationToken = default)
    {
        await sendLock.WaitAsync(cancellationToken);

        try
        {
            if (socket.State == WebSocketState.Open)
            {
                await socket.SendAsync(
                    bytes.AsMemory(),
                    messageType,
                    true,
                    cancellationToken);
            }
        }
        finally
        {
            sendLock.Release();
        }
    }
}
