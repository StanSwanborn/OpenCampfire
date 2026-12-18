using OpenCampfire.Core.Constants;

namespace OpenCampfire.Core.Options;

public record NATOptions
{
    public const string SectionName = ConfigConstants.NAT;

    public required IReadOnlyDictionary<string, string> NATServers { get; init; }
}