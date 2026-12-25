namespace OpenCampfire.Contracts;

/// <summary>Reports the connection state and commands available to a local client.</summary>
public sealed record OpenCampfireStatusResponse(
    string ConnectionState,
    bool Connected,
    bool DiscordIntegrationEnabled,
    string? LastError,
    IReadOnlyList<string> AvailableCommands
);
