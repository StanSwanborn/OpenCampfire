namespace OpenCampfire.Contracts;

/// <summary>A single line from the OpenCampfire log file.</summary>
public sealed record OpenCampfireLogEntry(string Timestamp, string Severity, string Message);
