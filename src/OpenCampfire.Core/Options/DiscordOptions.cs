using OpenCampfire.Core.Constants;

namespace OpenCampfire.Core.Options;

internal class DiscordOptions
{
    public const string SectionName = ConfigConstants.Discord;

    public required ulong ApplicationId { get; init; }
}