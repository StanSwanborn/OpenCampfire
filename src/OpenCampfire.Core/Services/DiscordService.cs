using OpenCampfire.Output;
using OpenCampfire.Core.Abstractions.Services;
using OpenCampfire.Core.Abstractions.Stores;
using OpenCampfire.Core.Processes.Discord;
using Discord.Social.CSharp.Sdk.Logging;
using Microsoft.Extensions.Options;
using Discord.Social.CSharp.Sdk;
using OpenCampfire.Core.Options;

namespace OpenCampfire.Core.Services;

internal sealed class DiscordService : IDiscordService
{
    private readonly DiscordClient _discordClient;
    private readonly AuthorizeProcess _authorizeProcess;
    private bool _disposed;

    public DiscordService(IOptions<DiscordOptions> discordOptions, DiscordClient discordClient, IAuthorizationTokenStore tokenStore)
    {
        _discordClient      = discordClient;
        _authorizeProcess   = new AuthorizeProcess(discordClient, discordOptions.Value, tokenStore);

        _discordClient.SetApplicationId(discordOptions.Value.ApplicationId);

        _discordClient.AddLogCallback((message, severity) =>
            OpenCampfireOutput.WriteLine($"[{severity}] {message}"), LoggingSeverity.Info
        );

        _discordClient.SetStatusChangedCallback((status, error, errorDetail) =>
            OpenCampfireOutput.WriteLine($"Status changed: {status}, Error: {error}, Detail: {errorDetail}")
        );
    }

    public async Task AuthorizeAsync() => 
        await _authorizeProcess.Execute().ConfigureAwait(false);

    public async Task ConnectToDiscordAsync() => 
        _discordClient.Connect();

    public async Task RunCallbacksAsync() => 
        _discordClient.RunCallBacks();

    public async Task DisposeAsync() => 
        this.Dispose();

    public void Dispose()
    {
        if (_disposed)
            return;

        _discordClient.Dispose();
        _disposed = true;
    }
}