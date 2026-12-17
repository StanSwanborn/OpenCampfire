namespace OpenCampfire.Core.Abstractions.Interfaces;

public interface IStreamingService : IDisposable
{
    Task StartStreamingAsync(CancellationToken cancellationToken = default);
    Task StopStreamingAsync(CancellationToken cancellationToken = default);
}