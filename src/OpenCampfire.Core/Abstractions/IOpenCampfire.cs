using OpenCampfire.Core.Models;

namespace OpenCampfire.Core.Abstractions;

public interface IOpenCampfire : IDisposable
{
    OpenCampfireRuntimeStatus Status { get; }
    bool IsDiscordIntegrationEnabled { get; }

    /// <summary>
    /// Attempts the Discord connection. Only allowed when the persistent
    /// [DISCORD] integration setting is enabled; otherwise throws
    /// <see cref="Exceptions.OpenCampfireNotConnectedException"/>.
    /// </summary>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the Discord callback loop. Idles cheaply while disconnected.
    /// </summary>
    Task RunCallbacksAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts streaming. When the Discord integration is enabled but the core
    /// is not connected, throws <see cref="Exceptions.OpenCampfireStreamChallengeException"/>
    /// so the client can offer the continue-anyways choice.
    /// </summary>
    Task StartStreamingAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves a pending stream-start challenge raised by
    /// <see cref="StartStreamingAsync"/>. Returns false when the supplied
    /// <paramref name="challengeId"/> does not match the pending challenge.
    /// </summary>
    bool ResolveStreamChallenge(string? challengeId, bool continueStreaming);

    Task StopStreamingAsync(CancellationToken cancellationToken = default);
}
