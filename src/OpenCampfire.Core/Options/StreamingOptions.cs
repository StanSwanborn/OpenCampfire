namespace OpenCampfire.Core.Options;

public sealed class StreamingOptions
{
    public const string SectionName = "OpenCampfire:Streaming";

    public required string WatchBaseUrl { get; init; }
}
