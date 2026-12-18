namespace OpenCampfire.Core.Abstractions.Services;

public interface IDiscordService : IDisposable
{
    Task AuthorizeAsync();
    Task ConnectToDiscordAsync();
    Task RunCallbacksAsync();
    Task DisposeAsync();
}