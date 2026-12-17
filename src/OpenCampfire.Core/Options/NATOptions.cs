namespace OpenCampfire.Core.Options;

public record NATOptions
{
    public const string SectionName = "OpenCampfire:NAT";

    public required IReadOnlyDictionary<string, string> NATServers { get; init; }
}