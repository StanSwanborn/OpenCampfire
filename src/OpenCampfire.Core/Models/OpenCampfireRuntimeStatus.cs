namespace OpenCampfire.Core.Models;

public enum DiscordConnectionState
{
    Disconnected,
    Connecting,
    Connected
}

public sealed record OpenCampfireRuntimeStatus(
    DiscordConnectionState ConnectionState,
    string? LastError)
{
    public bool IsConnected => ConnectionState == DiscordConnectionState.Connected;
}
