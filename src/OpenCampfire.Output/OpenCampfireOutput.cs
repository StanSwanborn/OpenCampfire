using OpenCampfire.Output.Abstractions;
using OpenCampfire.Output.Writers;
using System.Diagnostics;
using System.Reflection;

namespace OpenCampfire.Output;

public static class OpenCampfireOutput
{
    // ============= OUTPUT WRITER REGISTRATION =============
    private static readonly List<IOutputWriter> _writers =
    [
        new ConsoleOutputWriter(),  // We should always also output to the console, even if a log file is registered.
        new FileOutputWriter()      // This is the default log file in the platform state directory.
    ];

    // Paths of the log files the registered writers append to. Empty for
    // console-only setups.
    public static IReadOnlyList<string> LogFilePaths =>
        [.. _writers.OfType<FileOutputWriter>().Select(writer => writer.LogPath)];

    // ============= OUTPUT WRITE API OPERATIONS =============
    // The attribution is resolved eagerly, in the caller's frame, before the
    // message is fanned out. Resolving it inside a lambda (e.g. List.ForEach)
    // would attribute the line to the lambda's declaring assembly instead.
    public static void WriteLine(string message)
    {
        string line = Format(ResolveCallingAssemblyName(), "INFO", message);
        foreach (IOutputWriter writer in _writers)
            writer.WriteLine(line);
    }

    public static void WriteErrorLine(string message)
    {
        string line = Format(ResolveCallingAssemblyName(), "ERROR", message);
        foreach (IOutputWriter writer in _writers)
            writer.WriteErrorLine(line);
    }

    public static void WriteWarningLine(string message)
    {
        string line = Format(ResolveCallingAssemblyName(), "WARN", message);
        foreach (IOutputWriter writer in _writers)
            writer.WriteWarningLine(line);
    }

    // ============= PRIVATE IMPLEMENTATION DETAILS =============
    private static string Format(string assemblyName, string severity, string message) =>
        $"[{assemblyName}] {severity}: {message}";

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
                if (assembly != typeof(OpenCampfireOutput).Assembly)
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