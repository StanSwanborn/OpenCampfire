using OpenCampfire.Core.Processes.Streaming;
using Microsoft.Extensions.Options;
using Discord.Social.CSharp.Sdk;
using OpenCampfire.Core.Options;
using OpenCampfire.Core.Abstractions.Interfaces;

public sealed class StreamingService : IStreamingService
{
    private readonly StreamingProcess _streamingProcess;
    private bool _disposed;

    public StreamingService(
        IOptions<NATOptions> natOptions,
        IOptions<StreamingOptions> streamingOptions,
        DiscordClient discordClient) =>
        _streamingProcess = new StreamingProcess(discordClient, natOptions.Value, streamingOptions.Value);

    public async Task StartStreamingAsync(CancellationToken cancellationToken = default) =>
        await _streamingProcess.Execute(cancellationToken).ConfigureAwait(false);

    public async Task StopStreamingAsync(CancellationToken cancellationToken = default) =>
        await _streamingProcess.StopAsync(cancellationToken).ConfigureAwait(false);

    public async Task DisposeAsync() => 
        this.Dispose();

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
    }
}