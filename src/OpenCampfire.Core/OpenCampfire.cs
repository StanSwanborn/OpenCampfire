using OpenCampfire.Core.Abstractions.Services;
using OpenCampfire.Core.Abstractions;
using OpenCampfire.Core.Abstractions.Stores;
using OpenCampfire.Core.Constants;
using OpenCampfire.Core.Exceptions;
using OpenCampfire.Core.Models;

namespace OpenCampfire.Core;

/// <summary>
/// Coordinates the core services exposed by OpenCampfire.
/// </summary>
public sealed class OpenCampfire(
    Func<IDiscordService> discordServiceFactory,
    Func<IStreamingService> streamingServiceFactory,
    IDiscordProcessDetector discordProcessDetector,
    IAppConfigStore appConfigStore,
    OpenCampfireStreamChallengeTracker challengeTracker) : IOpenCampfire
{
    /// <summary>
    /// How long the idle callback loop waits between polls when the app is
    /// running without a Discord connection. The app is idle by design: it may
    /// run for days without ever connecting, so this must stay cheap.
    /// </summary>
    private static readonly TimeSpan IdlePollInterval = TimeSpan.FromSeconds(5);

    private readonly Func<IDiscordService> _discordServiceFactory = discordServiceFactory;
    private readonly Func<IStreamingService> _streamingServiceFactory = streamingServiceFactory;
    private readonly IDiscordProcessDetector _discordProcessDetector = discordProcessDetector;
    private readonly IAppConfigStore _appConfigStore = appConfigStore;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IDiscordService? _discordService;
    private IStreamingService? _streamingService;
    private OpenCampfireRuntimeStatus _status = new(DiscordConnectionState.Disconnected, null);

    public OpenCampfireRuntimeStatus Status => Volatile.Read(ref _status);

    /// <summary>
    /// Reads the persistent per-install Discord integration setting
    /// ([DISCORD] integration in OpenCampfire.config next to the executable).
    /// Defaults to enabled when the setting has never been written.
    /// </summary>
    public bool IsDiscordIntegrationEnabled =>
        _appConfigStore.GetBool(ConfigConstants.DiscordIntegration, defaultValue: true);

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (!IsDiscordIntegrationEnabled)
            throw new OpenCampfireNotConnectedException();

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
                // Idle: the app may run for days without Discord; just poll.
                try
                {
                    await Task.Delay(IdlePollInterval, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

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

    public async Task StartStreamingAsync(CancellationToken cancellationToken = default)
    {
        // The persistent [DISCORD] integration setting is the only gate:
        //   * disabled  -> never connect, stream straight away;
        //   * enabled   -> Discord must be connected, otherwise the client is
        //                  challenged to confirm "continue without Discord".
        if (!IsDiscordIntegrationEnabled)
        {
            await GetStreamingService().StartStreamingAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        if (!Status.IsConnected)
        {
            // One connect attempt per stream start; a failure raises the
            // challenge instead of blocking forever.
            try
            {
                await ConnectAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                string challengeId = challengeTracker.Begin();
                throw new OpenCampfireStreamChallengeException(
                    "Discord could not be reached. The client must confirm whether the stream should continue without Discord.",
                    exception)
                {
                    ChallengeId = challengeId
                };
            }
        }

        await GetStreamingService().StartStreamingAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Resolves a pending stream-start challenge. When the client chooses to
    /// cancel, any active stream is stopped. Returns false when the supplied
    /// <paramref name="challengeId"/> does not match the pending challenge.
    /// </summary>
    public bool ResolveStreamChallenge(string? challengeId, bool continueStreaming)
    {
        if (!challengeTracker.Resolve(challengeId))
            return false;

        if (!continueStreaming)
            StopStreamingAsync(CancellationToken.None);

        return true;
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