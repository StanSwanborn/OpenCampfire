using OpenCampfire.Output;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using PipeWire.NET;
using PipeWire.NET.Media;
using PipeWire.NET.Portal;

namespace OpenCampfire.Core.Systems.Streaming.Runtimes;

[SupportedOSPlatform("linux")]
internal sealed class PipeWireCaptureRuntime
{
    public async Task RunSessionAsync(
        Func<LatestFrameBuffer, Guid, CancellationToken, Task> streamSessionAsync,
        CancellationToken cancellationToken)
    {
        // 1. Ask the portal to authorize a screen and return its PipeWire node.
        await using var portal = await ScreenCastPortal.ConnectAsync();

        var availableCursorModes = portal.AvailableCursorModes;
        var cursorMode = (availableCursorModes & ScreenCastCursorModes.Embedded) != 0
            ? ScreenCastCursorModes.Embedded
            : ScreenCastCursorModes.Hidden;

        if (cursorMode == ScreenCastCursorModes.Embedded)
            OpenCampfireOutput.WriteLine("Cursor mode: Embedded");
        else
            OpenCampfireOutput.WriteLine($"Embedded cursor unavailable. Using Hidden. Available modes: {availableCursorModes}");

        await using var session = await portal.StartAsync(new ScreenCastRequest
        {
            Sources = portal.AvailableSources,
            Multiple = false,
            CursorMode = cursorMode
        }, cancellationToken);

        if (session.Streams.Length == 0)
            throw new InvalidOperationException("The portal returned no capture streams.");

        Guid sessionId = Guid.NewGuid();
        OpenCampfireOutput.WriteLine($"Casting session: {sessionId}");
        OpenCampfireOutput.WriteLine($"Selected PipeWire node: {session.Streams[0].NodeId}");

        // 2. Connect to the portal-scoped PipeWire remote and capture its node.
        using SafeHandle remote = await session.OpenPipeWireRemoteAsync(cancellationToken);
        await using var context = new PipeWireContext();
        await context.StartOnFdAsync(remote, cancellationToken);

        var latest = new LatestFrameBuffer();
        await using var capture = new PipeWireVideoCapture(context, "OpenCampfire");
        capture.FrameReady += latest.OnFrame;
        capture.Connect(PipeWireTarget.Id(session.Streams[0].NodeId));

        using var sessionCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        Task streamTask = streamSessionAsync(latest, sessionId, sessionCancellation.Token);
        Task completedTask = await Task.WhenAny(streamTask, session.Closed);

        // 3. Keep the stream alive until either the portal or service closes it.
        if (completedTask == session.Closed)
        {
            await session.Closed;
            OpenCampfireOutput.WriteLine("Portal session closed.");
            await sessionCancellation.CancelAsync();

            try
            {
                await streamTask;
            }
            catch (OperationCanceledException) when (sessionCancellation.IsCancellationRequested)
            {
            }

            return;
        }

        await streamTask;
    }
}
