using OpenCampfire.Core.Output.Abstractions;

namespace OpenCampfire.Core.Output;

/// <summary>
/// Fans each output line out to every registered destination.
/// </summary>
internal sealed class CompositeOutputWriter(params IOutputWriter[] writers) : IOutputWriter
{
    private readonly IReadOnlyList<IOutputWriter> _writers = writers;

    /// <summary>
    /// The registered destinations, in registration order.
    /// </summary>
    public IReadOnlyList<IOutputWriter> Writers => _writers;

    public void WriteLine(string message)
    {
        foreach (IOutputWriter writer in _writers)
            writer.WriteLine(message);
    }

    public void WriteErrorLine(string message)
    {
        foreach (IOutputWriter writer in _writers)
            writer.WriteErrorLine(message);
    }
}
