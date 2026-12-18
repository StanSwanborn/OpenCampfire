namespace OpenCampfire.Core.Constants;

/// <summary>
/// Central registry of all configuration keys used by OpenCampfire.
/// </summary>
public static class ConfigConstants
{
    // Sections
    public const string Discord = "OpenCampfire:Discord";
    public const string NAT = "OpenCampfire:NAT";
    public const string Streaming = "OpenCampfire:Streaming";

    // Discord
    public const string DiscordApplicationId = "OpenCampfire:Discord:ApplicationId";

    // NAT
    public const string NATServers = "OpenCampfire:NAT:NATServers";

    // Streaming
    public const string StreamingWatchBaseUrl = "OpenCampfire:Streaming:WatchBaseUrl";
}
