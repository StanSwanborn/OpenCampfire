namespace OpenCampfire.Core.Output.Abstractions;

/// <summary>
/// A single destination for OpenCampfire output lines (console, log file, ...).
/// </summary>
internal interface IOutputWriter
{
    void WriteLine(string message);

    void WriteErrorLine(string message);
}