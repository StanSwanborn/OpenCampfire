using OpenCampfire.Core.Output.Abstractions;

namespace OpenCampfire.Core.Output;

/// <summary>
/// Writes output lines straight to the process console.
/// </summary>
internal sealed class ConsoleOutputWriter : IOutputWriter
{
    public void WriteLine(string message) => Console.WriteLine(message);

    public void WriteErrorLine(string message) => Console.Error.WriteLine(message);
}
