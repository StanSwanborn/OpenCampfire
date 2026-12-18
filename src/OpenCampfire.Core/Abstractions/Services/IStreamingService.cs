namespace OpenCampfire.Core.Abstractions.Services;

public interface IStreamingService : IDisposable
{
    Task StartStreamingAsync(CancellationToken cancellationToken = default);
    Task StopStreamingAsync(CancellationToken cancellationToken = default);
}