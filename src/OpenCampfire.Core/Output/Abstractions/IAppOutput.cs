namespace OpenCampfire.Core.Output.Abstractions;

/// <summary>
/// The process-wide output surface: user-visible lines fanned out to every
/// registered destination. The static <see cref="Output.AppOutput"/> facade
/// implements this; hosts can also inject it through DI.
/// </summary>
public interface IAppOutput
{
    void WriteLine(string message);

    void WriteErrorLine(string message);
}