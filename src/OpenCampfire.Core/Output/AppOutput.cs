using OpenCampfire.Core.Output.Abstractions;

namespace OpenCampfire.Core.Output;

/// <summary>
/// Process-wide facade for OpenCampfire output. Every component routes its
/// user-visible lines through here, which fans them out to the console and
/// the log file. Hosts that don't register DI (e.g. standalone CLI) get a
/// console-only fallback automatically.
/// </summary>
public static class AppOutput
{
    private static volatile IOutputWriter? _writer;

    /// <summary>
    /// The active writer, or a console-only fallback when DI never configured
    /// one.
    /// </summary>
    private static IOutputWriter Writer => _writer ??= new ConsoleOutputWriter();

    /// <summary>
    /// Pins the writer for the whole process. Called by DI registration.
    /// </summary>
    internal static void Initialize(IOutputWriter writer) => _writer = writer;

    /// <summary>
    /// Path of the log file the active writer appends to, when it writes to a
    /// file at all. Returns null for console-only setups.
    /// </summary>
    public static string? LogFilePath =>
        (_writer as CompositeOutputWriter)?.Writers
            .OfType<FileOutputWriter>().FirstOrDefault()?.LogPath
        ?? (_writer as FileOutputWriter)?.LogPath;

    public static void WriteLine(string message) => Writer.WriteLine(message);

    public static void WriteErrorLine(string message) => Writer.WriteErrorLine(message);
}

/// <summary>
/// Instance adapter that exposes a fixed writer through the public
/// <see cref="IAppOutput"/> surface, for hosts that prefer DI injection over
/// the static facade.
/// </summary>
internal sealed class FacadeAppOutput(IOutputWriter writer) : IAppOutput
{
    public void WriteLine(string message) => writer.WriteLine(message);

    public void WriteErrorLine(string message) => writer.WriteErrorLine(message);
}