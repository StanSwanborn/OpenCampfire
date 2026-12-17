using OpenCampfire.Core.Abstractions.Interfaces;
using OpenCampfire.Core.Exceptions;

namespace OpenCampfire.App.Services;

public sealed class OpenCampfireWorker(
    IOpenCampfire openCampfire,
    ILogger<OpenCampfireWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await openCampfire.ConnectAsync(stoppingToken);
        }
        catch (OpenCampfireConnectionException exception)
        {
            logger.LogWarning(
                exception,
                "Initial Discord connection failed. OpenCampfire remains available for a retry.");
        }

        await openCampfire.RunCallbacksAsync(stoppingToken);
    }
}
