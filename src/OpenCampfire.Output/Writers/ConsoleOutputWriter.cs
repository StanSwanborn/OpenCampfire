using OpenCampfire.Output.Abstractions;

namespace OpenCampfire.Output.Writers;

/// <summary>
/// Writes output lines straight to the process console.
/// </summary>
internal sealed class ConsoleOutputWriter : IOutputWriter
{
    public void WriteLine(string message) => Console.WriteLine(message);

    public void WriteErrorLine(string message) => Console.Error.WriteLine(message);

    public void WriteWarningLine(string message) => Console.WriteLine(message);
}