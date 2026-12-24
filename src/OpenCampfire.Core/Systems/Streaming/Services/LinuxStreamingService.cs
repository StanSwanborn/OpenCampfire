using OpenCampfire.Output;
using System.Diagnostics;
using System.Runtime.Versioning;
using OpenCampfire.Core.Exceptions.Systems;
using OpenCampfire.Core.Systems.Streaming.Abstractions;
using OpenCampfire.Core.Systems.Streaming.Abstractions.Entities;
using OpenCampfire.Core.Systems.Streaming.Helpers;
using OpenCampfire.Core.Systems.Streaming.Runtimes;
using PipeWire.NET.Media;

namespace OpenCampfire.Core.Systems.Streaming.Services;

internal sealed class LinuxStreamingService : IStreamingService
{
    private const int TargetFramesPerSecond = 30;
    private const int JpegQuality = 85;
    private const int UdpPort = 5000;
    private const int MaxFrameBytes = 50_000_000;
    private const string Topic = "screenshare/desktop-1";

    private readonly SemaphoreSlim lifecycleLock = new(1, 1);
    private readonly PipeWireCaptureRuntime captureRuntime;
    private CancellationTokenSource? shutdown;
    private Task? runTask;

    public LinuxStreamingService()
    {
        if (!OperatingSystem.IsLinux())
            throw new UnsupportedOSException(
                $"The {nameof(LinuxStreamingService)} requires Linux with the XDG ScreenCast portal.");

        captureRuntime = new PipeWireCaptureRuntime();
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsLinux())
            throw new UnsupportedOSException(
                $"The {nameof(LinuxStreamingService)} requires Linux with the XDG ScreenCast portal.");

        await lifecycleLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (runTask is { IsCompleted: false })
                return;

            await StopCurrentRunAsync().ConfigureAwait(false);

            // Bind the publisher before opening the screen picker so subscribers can join immediately.
            var publisher = new UdpStreamRuntime(UdpPort, Topic);
            shutdown = new CancellationTokenSource();
            runTask = RunAsync(publisher, shutdown.Token);
        }
        finally
        {
            lifecycleLock.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await lifecycleLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await StopCurrentRunAsync().ConfigureAwait(false);
        }
        finally
        {
            lifecycleLock.Release();
        }
    }

    private async Task StopCurrentRunAsync()
    {
        if (shutdown is null || runTask is null)
            return;

        await shutdown.CancelAsync();

        try
        {
            await runTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
        }
        finally
        {
            shutdown.Dispose();
            shutdown = null;
            runTask = null;
        }
    }

    [SupportedOSPlatform("linux")]
    private async Task RunAsync(UdpStreamRuntime publisher, CancellationToken cancellationToken)
    {
        await using (publisher.ConfigureAwait(false))
        {
            OpenCampfireOutput.WriteLine("Starting Linux streaming service...");

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    OpenCampfireOutput.WriteLine("Opening desktop screen-share picker...");

                    await captureRuntime.RunSessionAsync(
                        (latest, sessionId, sessionToken) =>
                            StreamFramesAsync(latest, publisher, sessionId, sessionToken),
                        cancellationToken).ConfigureAwait(false);

                    if (!cancellationToken.IsCancellationRequested)
                        OpenCampfireOutput.WriteLine("Screen sharing ended. Returning to the picker...");
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    OpenCampfireOutput.WriteErrorLine($"Capture session error: {exception}");

                    if (!cancellationToken.IsCancellationRequested)
                        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
                }
            }

            OpenCampfireOutput.WriteLine("Linux streaming service stopped.");
        }
    }

    private static async Task StreamFramesAsync(
        LatestFrameBuffer latest,
        UdpStreamRuntime publisher,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        OpenCampfireOutput.WriteLine("Waiting for the first captured frame...");
        CapturedFrame first = await latest.FirstFrame.Task.WaitAsync(
            TimeSpan.FromSeconds(20),
            cancellationToken).ConfigureAwait(false);

        OpenCampfireOutput.WriteLine($"Capture: {first.Width}x{first.Height}, {first.Format}, stride {first.Stride}");

        VideoRegion crop = FrameCropHelper.DetermineCrop(first);
        OpenCampfireOutput.WriteLine($"Fixed crop: {crop.X},{crop.Y} {crop.Width}x{crop.Height}");
        OpenCampfireOutput.WriteLine($"Post-processing: JPEG quality {JpegQuality}");

        long frameId = 0;
        long sentFrames = 0;
        long droppedFrames = 0;
        var clock = Stopwatch.StartNew();
        TimeSpan nextFrameAt = TimeSpan.Zero;
        TimeSpan frameInterval = TimeSpan.FromSeconds(1d / TargetFramesPerSecond);

        while (!cancellationToken.IsCancellationRequested)
        {
            TimeSpan wait = nextFrameAt - clock.Elapsed;
            if (wait > TimeSpan.Zero)
                await Task.Delay(wait, cancellationToken).ConfigureAwait(false);

            nextFrameAt += frameInterval;

            CapturedFrame? frame = latest.GetLatest();
            if (frame is null)
                continue;

            if (frame.Width != first.Width ||
                frame.Height != first.Height ||
                frame.Format != first.Format)
            {
                droppedFrames++;
                continue;
            }

            ProcessedFrame processed = await JpegFrameEncoder.EncodeAsync(
                frame,
                crop,
                JpegQuality,
                cancellationToken).ConfigureAwait(false);

            if (processed.Data.Length > MaxFrameBytes)
                throw new InvalidOperationException(
                    $"Encoded frame is too large ({processed.Data.Length:N0} bytes).");

            int subscriberCount = await publisher.PublishAsync(
                processed,
                frameId + 1,
                sessionId,
                cancellationToken).ConfigureAwait(false);

            if (subscriberCount > 0)
            {
                frameId++;
                sentFrames++;
            }

            if (sentFrames > 0 && sentFrames % (TargetFramesPerSecond * 10) == 0)
            {
                OpenCampfireOutput.WriteLine(
                    $"Frames sent: {sentFrames:N0}; dropped/skipped: {droppedFrames:N0}; " +
                    $"subscribers: {subscriberCount}");
            }
        }
    }
}
