namespace OpenCampfire.Core.Options;

public class DiscordOptions
{
    public const string SectionName = "OpenCampfire:Discord";

    public required ulong ApplicationId { get; init; }
}