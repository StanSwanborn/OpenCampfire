namespace OpenCampfire.Core.Systems.Streaming.Abstractions;

public interface IStreamingService
{
    /// <summary>
    /// Starts the streaming service.
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops the streaming service.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);
}