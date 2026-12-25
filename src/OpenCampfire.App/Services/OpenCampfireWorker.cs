using OpenCampfire.Core.Abstractions;
namespace OpenCampfire.App.Services;

/// <summary>
/// Keeps the OpenCampfire core's callback loop alive for the lifetime of the
/// host. By design the app is idle: it never connects to Discord on startup
/// and never retries in the background. A Discord connection is attempted
/// when a stream starts (see the control API's stream-start challenge), so
/// this worker only drives the core's callback loop while connected.
/// </summary>
public sealed class OpenCampfireWorker(
    IOpenCampfire openCampfire,
    ILogger<OpenCampfireWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        RunCallbacksAsync(stoppingToken);

    private async Task RunCallbacksAsync(CancellationToken stoppingToken)
    {
        try
        {
            await openCampfire.RunCallbacksAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("OpenCampfire worker is shutting down.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "OpenCampfire callback loop stopped unexpectedly.");
        }
    }
}
