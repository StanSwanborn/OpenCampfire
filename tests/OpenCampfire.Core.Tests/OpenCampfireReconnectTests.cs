using OpenCampfire.Core.Abstractions.Services;
using OpenCampfire.Core.Abstractions.Stores;
using OpenCampfire.Core.Exceptions;
using OpenCampfire.Core.Models;
using OpenCampfire.Core.Stores;
using Xunit;

namespace OpenCampfire.Core.Tests;

/// <summary>
/// Covers the idle-by-design core: Discord is only touched when the persistent
/// [DISCORD] integration setting is enabled, and stream starts surface a
/// challenge when the connection fails.
/// </summary>
public sealed class OpenCampfireReconnectTests
{
    [Fact]
    public async Task ConnectAsync_ThrowsNotConnected_WhenIntegrationIsDisabled()
    {
        FakeDiscordService discordService = new();
        FakeDiscordProcessDetector detector = new(running: true);
        var configStore = new TestAppConfigStore();
        configStore.SetValue("DISCORD:integration", "false");

        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService, detector, configStore);

        await Assert.ThrowsAsync<OpenCampfireNotConnectedException>(
            () => openCampfire.ConnectAsync(CancellationToken.None));

        Assert.False(openCampfire.IsDiscordIntegrationEnabled);
        Assert.Equal(DiscordConnectionState.Disconnected, openCampfire.Status.ConnectionState);
    }

    [Fact]
    public async Task ConnectAsync_Succeeds_WhenIntegrationIsEnabled()
    {
        FakeDiscordService discordService = new();
        FakeDiscordProcessDetector detector = new(running: false);
        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService, detector, new TestAppConfigStore());

        await openCampfire.ConnectAsync(CancellationToken.None);

        Assert.True(openCampfire.Status.IsConnected);
    }

    [Fact]
    public async Task ConnectAsync_ThrowsConnectionException_WhenAuthorizationFails()
    {
        FakeDiscordService discordService = new(failAuthorization: true);
        FakeDiscordProcessDetector detector = new(running: false);
        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService, detector, new TestAppConfigStore());

        await Assert.ThrowsAsync<OpenCampfireConnectionException>(
            () => openCampfire.ConnectAsync(CancellationToken.None));

        Assert.Equal(DiscordConnectionState.Disconnected, openCampfire.Status.ConnectionState);
    }

    [Fact]
    public async Task StartStreamingAsync_StreamsImmediately_WhenIntegrationIsDisabled()
    {
        FakeDiscordService discordService = new();
        FakeStreamingService streamingService = new();
        var configStore = new TestAppConfigStore();
        configStore.SetValue("DISCORD:integration", "false");

        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService,
            new FakeDiscordProcessDetector(running: false),
            configStore,
            streamingService);

        await openCampfire.StartStreamingAsync(CancellationToken.None);

        Assert.Equal(1, streamingService.StartCount);
        Assert.False(openCampfire.Status.IsConnected);
    }

    [Fact]
    public async Task StartStreamingAsync_ConnectsAtStreamStart_WhenIntegrationIsEnabled()
    {
        FakeDiscordService discordService = new();
        FakeStreamingService streamingService = new();
        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService,
            new FakeDiscordProcessDetector(running: false),
            new TestAppConfigStore(),
            streamingService);

        await openCampfire.StartStreamingAsync(CancellationToken.None);

        // The connection is attempted at stream start, not before.
        Assert.True(openCampfire.Status.IsConnected);
        Assert.Equal(1, streamingService.StartCount);
    }

    [Fact]
    public async Task StartStreamingAsync_RaisesChallenge_WhenConnectFails()
    {
        FakeDiscordService discordService = new(failAuthorization: true);
        FakeStreamingService streamingService = new();
        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService,
            new FakeDiscordProcessDetector(running: false),
            new TestAppConfigStore(),
            streamingService);

        OpenCampfireStreamChallengeException challenge = await Assert.ThrowsAsync<
            OpenCampfireStreamChallengeException>(
                () => openCampfire.StartStreamingAsync(CancellationToken.None));

        Assert.NotEmpty(challenge.ChallengeId);
        Assert.Equal(0, streamingService.StartCount);

        // Confirming the challenge resolves it; a stale id is rejected.
        Assert.True(openCampfire.ResolveStreamChallenge(challenge.ChallengeId, continueStreaming: false));
        Assert.False(openCampfire.ResolveStreamChallenge(challenge.ChallengeId, continueStreaming: false));
    }

    [Fact]
    public void RunCallbacksAsync_IdlesWhileDisconnected()
    {
        FakeDiscordService discordService = new();
        FakeDiscordProcessDetector detector = new(running: true);
        using OpenCampfire openCampfire = CreateOpenCampfire(
            discordService, detector, new TestAppConfigStore());

        using CancellationTokenSource cts = new(TimeSpan.FromMilliseconds(200));

        // The loop must not throw and must never touch Discord while the app
        // is idle and disconnected; it ends cleanly on cancellation.
        var task = openCampfire.RunCallbacksAsync(cts.Token);
        bool completed = task.Wait(TimeSpan.FromSeconds(5));

        Assert.True(completed, "RunCallbacksAsync did not stop after cancellation.");
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal(DiscordConnectionState.Disconnected, openCampfire.Status.ConnectionState);
    }

    [Fact]
    public void FileAppConfigStore_RoundTripsValues()
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            var store = new FileAppConfigStore(path);
            Assert.True(store.GetBool("DISCORD:integration", defaultValue: true));

            store.SetValue("DISCORD:integration", "false");
            Assert.Equal("false", store.GetValue("DISCORD:integration"));

            var reopened = new FileAppConfigStore(path);
            Assert.False(reopened.GetBool("DISCORD:integration", defaultValue: true));
            Assert.Equal("false", reopened.GetValue("DISCORD:integration"));
            Assert.Equal("fallback", reopened.GetValue("MISSING:setting", "fallback"));

            Assert.Contains("[DISCORD]", File.ReadAllText(path));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private static OpenCampfire CreateOpenCampfire(
        FakeDiscordService discordService,
        FakeDiscordProcessDetector detector,
        IAppConfigStore configStore,
        FakeStreamingService? streamingService = null) =>
        new(
            () => discordService,
            () => streamingService ?? new FakeStreamingService(),
            detector,
            configStore,
            new OpenCampfireStreamChallengeTracker());

    private sealed class FakeDiscordProcessDetector(bool running) : IDiscordProcessDetector
    {
#pragma warning disable CS0618 // The detector is kept for a future persistent Discord integration.
        public bool IsDiscordRunning() => running;
#pragma warning restore CS0618
    }

    private sealed class FakeDiscordService(bool failAuthorization = false) : IDiscordService
    {
        public Task AuthorizeAsync() =>
            failAuthorization
                ? throw new InvalidOperationException("Discord authorization failed.")
                : Task.CompletedTask;

        public Task ConnectToDiscordAsync() => Task.CompletedTask;

        public Task RunCallbacksAsync() => Task.CompletedTask;

        public Task DisposeAsync() => Task.CompletedTask;

        public void Dispose() { }
    }

    private sealed class FakeStreamingService : IStreamingService
    {
        public int StartCount { get; private set; }
        public int StopCount { get; private set; }

        public Task StartStreamingAsync(CancellationToken cancellationToken = default)
        {
            StartCount++;
            return Task.CompletedTask;
        }

        public Task StopStreamingAsync(CancellationToken cancellationToken = default)
        {
            StopCount++;
            return Task.CompletedTask;
        }

        public void Dispose() { }
    }

    private sealed class TestAppConfigStore : IAppConfigStore
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

        public string? GetValue(string key, string? defaultValue = null) =>
            _values.TryGetValue(key, out string? value) ? value : defaultValue;

        public bool GetBool(string key, bool defaultValue) =>
            GetValue(key) is string value
                ? value.Equals("true", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("1", StringComparison.OrdinalIgnoreCase)
                    || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
                : defaultValue;

        public void SetValue(string key, string value) => _values[key] = value;

        public IReadOnlyDictionary<string, string> GetAll() =>
            new Dictionary<string, string>(_values, StringComparer.OrdinalIgnoreCase);
    }
}
