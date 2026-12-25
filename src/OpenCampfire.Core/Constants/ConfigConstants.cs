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

    /// <summary>
    /// The persistent per-install Discord integration setting, stored in the
    /// INI-style OpenCampfire.config next to the executable as:
    /// [DISCORD]
    /// integration = true
    /// </summary>
    public const string DiscordIntegration = "DISCORD:integration";

    // NAT
    public const string NATServers = "OpenCampfire:NAT:NATServers";

    // Streaming
    public const string StreamingWatchBaseUrl = "OpenCampfire:Streaming:WatchBaseUrl";
}
