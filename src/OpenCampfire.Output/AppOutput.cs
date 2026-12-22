using System.Diagnostics;
using System.Reflection;
using OpenCampfire.Output.Abstractions;

namespace OpenCampfire.Output;

/// <summary>
/// Process-wide facade for OpenCampfire output. Every component routes its
/// user-visible lines through here, which fans them out to the console and
/// the log file. Hosts that don't register DI (e.g. standalone CLI) get a
/// console-only fallback automatically.
///
/// Lines are attributed to their source assembly, e.g.
/// <c>2026-12-19 13:34:24.258 INFO [OpenCampfire.CLI] &gt; ...</c>, so a
/// shared log file reveals where each message originated.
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

    /// <summary>
    /// Writes an info line attributed to the calling assembly.
    /// </summary>
    public static void WriteLine(string message) =>
        Writer.WriteLine(Format(ResolveCallingAssemblyName(), message));

    /// <summary>
    /// Writes an error line attributed to the calling assembly.
    /// </summary>
    public static void WriteErrorLine(string message) =>
        Writer.WriteErrorLine(Format(ResolveCallingAssemblyName(), message));

    /// <summary>
    /// Writes an info line attributed to an explicit source name instead of
    /// the calling assembly, e.g. <c>INFO [OpenCampfire.CLI] &gt; message</c>.
    /// Use this when writing on behalf of another component, or when the
    /// physical assembly name is not the desired label.
    /// </summary>
    public static void WriteLineFrom(string source, string message) =>
        Writer.WriteLine(Format(source, message));

    /// <summary>
    /// Writes an error line attributed to an explicit source name.
    /// </summary>
    public static void WriteErrorLineFrom(string source, string message) =>
        Writer.WriteErrorLine(Format(source, message));

    private static string Format(string source, string message) =>
        string.IsNullOrEmpty(source) ? message : $"[{source}] > {message}";

    private static string ResolveCallingAssemblyName()
    {
        try
        {
            // The first frame is this resolver in OpenCampfire.Output; take the
            // next one up so the attribution names the caller's assembly.
            foreach (StackFrame? frame in new StackTrace().GetFrames())
            {
                MethodBase? method = frame?.GetMethod();
                Assembly? assembly = method?.DeclaringType?.Assembly ?? method?.Module?.Assembly;
                if (assembly != typeof(AppOutput).Assembly)
                    return assembly?.GetName().Name ?? "unknown";
            }
            // Every frame belongs to this assembly; attribute to it by name.
            return Assembly.GetExecutingAssembly().GetName().Name ?? "unknown";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return "unknown";
        }
    }
}

/// <summary>
/// Instance adapter that exposes a fixed writer through the public
/// <see cref="IAppOutput"/> surface, for hosts that prefer DI injection over
/// the static facade. Writes through this instance are attributed to the
/// calling assembly; <see cref="ForAssembly"/> produces a view attributed to
/// a fixed source name.
/// </summary>
internal sealed class FacadeAppOutput : IAppOutput
{
    private readonly IOutputWriter _writer;
    private readonly string? _source;

    public FacadeAppOutput(IOutputWriter writer)
    {
        _writer = writer;
        _source = null;
    }

    private FacadeAppOutput(IOutputWriter writer, string source)
    {
        _writer = writer;
        _source = source;
    }

    public void WriteLine(string message) =>
        _writer.WriteLine(Format(_source, message));

    public void WriteErrorLine(string message) =>
        _writer.WriteErrorLine(Format(_source, message));

    public IAppOutput ForAssembly(string assemblyName) =>
        new FacadeAppOutput(_writer, assemblyName);

    private static string Format(string? source, string message) =>
        string.IsNullOrEmpty(source) ? message : $"[{source}] > {message}";
}