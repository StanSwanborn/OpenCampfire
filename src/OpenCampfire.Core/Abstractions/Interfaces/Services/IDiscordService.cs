namespace OpenCampfire.Core.Abstractions.Interfaces;

public interface IDiscordService : IDisposable
{
    Task AuthorizeAsync();
    Task ConnectToDiscordAsync();
    Task RunCallbacksAsync();
    Task DisposeAsync();
}