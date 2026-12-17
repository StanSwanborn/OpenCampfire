using OpenCampfire.Core.Abstractions.Interfaces;
using OpenCampfire.Core.Exceptions;

namespace OpenCampfire.Core;

/// <summary>
/// Coordinates the core services exposed by OpenCampfire.
/// </summary>
public sealed class OpenCampfire : IOpenCampfire
{
    private readonly Func<IDiscordService> _discordServiceFactory;
    private readonly Func<IStreamingService> _streamingServiceFactory;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IDiscordService? _discordService;
    private IStreamingService? _streamingService;
    private OpenCampfireRuntimeStatus _status = new(DiscordConnectionState.Disconnected, null);

    public OpenCampfire(
        Func<IDiscordService> discordServiceFactory,
        Func<IStreamingService> streamingServiceFactory)
    {
        _discordServiceFactory = discordServiceFactory;
        _streamingServiceFactory = streamingServiceFactory;
    }

    public OpenCampfireRuntimeStatus Status => Volatile.Read(ref _status);

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await _connectionLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (Status.IsConnected)
                return;

            SetStatus(DiscordConnectionState.Connecting, null);

            try
            {
                IDiscordService discordService = GetDiscordService();
                await discordService.AuthorizeAsync().ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                await discordService.ConnectToDiscordAsync().ConfigureAwait(false);
                SetStatus(DiscordConnectionState.Connected, null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                SetStatus(DiscordConnectionState.Disconnected, null);
                throw;
            }
            catch (Exception exception)
            {
                SetStatus(DiscordConnectionState.Disconnected, exception.Message);
                throw new OpenCampfireConnectionException(
                    "Discord authorization or connection failed.",
                    exception);
            }
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task RunCallbacksAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            if (!Status.IsConnected)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken).ConfigureAwait(false);
                continue;
            }

            try
            {
                await GetDiscordService().RunCallbacksAsync().ConfigureAwait(false);
                await Task.Delay(TimeSpan.FromMilliseconds(10), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                SetStatus(DiscordConnectionState.Disconnected, exception.Message);
            }
        }
    }

    public Task StartStreamingAsync(CancellationToken cancellationToken = default)
    {
        if (!Status.IsConnected)
            throw new OpenCampfireNotConnectedException();

        return GetStreamingService().StartStreamingAsync(cancellationToken);
    }

    public Task StopStreamingAsync(CancellationToken cancellationToken = default) =>
        GetStreamingService().StopStreamingAsync(cancellationToken);

    public void Dispose()
    {
        _connectionLock.Dispose();
    }

    private void SetStatus(DiscordConnectionState state, string? error)
    {
        Volatile.Write(ref _status, new OpenCampfireRuntimeStatus(state, error));
    }

    private IDiscordService GetDiscordService() =>
        _discordService ??= _discordServiceFactory();

    private IStreamingService GetStreamingService() =>
        _streamingService ??= _streamingServiceFactory();
}