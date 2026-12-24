using OpenCampfire.Output;
using OpenCampfire.Core.Systems.Streaming.Services;
using Discord.Social.CSharp.Sdk.RichPresence;
using OpenCampfire.Core.Adapters;
using Discord.Social.CSharp.Sdk;
using OpenCampfire.Core.Options;
using OpenCampfire.Core.Helpers;

namespace OpenCampfire.Core.Processes.Streaming;

internal sealed class StreamingProcess(DiscordClient discordClient, NATOptions natOptions, StreamingOptions streamingOptions)
{
    private readonly NATAdapter natAdapter = new(natOptions);
    private LinuxStreamingService? _linuxStreamingService;

    public async Task Execute(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        OpenCampfireOutput.WriteLine("Streaming process started...");

        // Construct public IP with ticket (p2p connection)
        var publicIp = await natAdapter.GetPublicEndpointAsync(cancellationToken).ConfigureAwait(false);
        var ticket = TicketHelper.CreateBase64TicketString(publicIp);

        if(OperatingSystem.IsLinux())
        {
            _linuxStreamingService = new LinuxStreamingService();
            await _linuxStreamingService.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            OpenCampfireOutput.WriteErrorLine("Streaming is currently only supported on Linux with the XDG ScreenCast portal.");
        }

        // TODO: Start a stream (capture current screen)
        // TODO: Start a local web server to serve the stream (localhost)
        // TODO: Make the stream accessible via the public IP and ticket (p2p connection)

        // Discord update
        var activity = new Activity();
        activity.SetType(ActivityType.Playing);
        activity.SetState("Currently testing OpenCampfire");
        activity.SetDetails("Testing OpenCampfire");

        var button = new ActivityButton();
        button.SetLabel("Start Watching");
        button.SetURL(
            $"{streamingOptions.WatchBaseUrl.TrimEnd('/')}/stream/watch?ticket={Uri.EscapeDataString(ticket)}");

        activity.AddButton(button);

        discordClient.UpdateRichPresence(activity, (_) => {});
        // /Discord update
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_linuxStreamingService is not null)
            await _linuxStreamingService.StopAsync(cancellationToken).ConfigureAwait(false);
    }
}