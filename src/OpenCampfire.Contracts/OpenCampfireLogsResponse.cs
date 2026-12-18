namespace OpenCampfire.Contracts;

/// <summary>The latest log entries and the location of the log file.</summary>
public sealed record OpenCampfireLogsResponse(
    string LogPath,
    bool Exists,
    long TotalLines,
    IReadOnlyList<OpenCampfireLogEntry> Entries
);
