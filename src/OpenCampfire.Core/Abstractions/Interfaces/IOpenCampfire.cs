namespace OpenCampfire.Core.Abstractions.Interfaces;

public interface IOpenCampfire : IDisposable
{
    OpenCampfireRuntimeStatus Status { get; }
    Task ConnectAsync(CancellationToken cancellationToken = default);
    Task RunCallbacksAsync(CancellationToken cancellationToken);
    Task StartStreamingAsync(CancellationToken cancellationToken = default);
    Task StopStreamingAsync(CancellationToken cancellationToken = default);
}