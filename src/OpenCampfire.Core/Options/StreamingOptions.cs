using OpenCampfire.Core.Constants;

namespace OpenCampfire.Core.Options;

public sealed class StreamingOptions
{
    public const string SectionName = ConfigConstants.Streaming;

    public required string WatchBaseUrl { get; init; }
}
