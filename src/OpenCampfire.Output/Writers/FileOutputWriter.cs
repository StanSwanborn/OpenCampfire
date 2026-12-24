using OpenCampfire.Output.Abstractions;
using OpenCampfire.Output.Constants;

namespace OpenCampfire.Output.Writers;

/// <summary>
/// Appends timestamped lines to the OpenCampfire log file in the platform
/// state directory. Safe for concurrent writers; write failures are swallowed
/// so logging can never take the program down.
/// </summary>
internal sealed class FileOutputWriter(string logPath) : IOutputWriter
{
    private readonly string _logPath = logPath;
    private readonly Lock _lock = new();

    public FileOutputWriter() : this(OutputPaths.LogFilePath) {}

    public string LogPath => _logPath;

    public void WriteLine(string message) => Append("INFO", message);

    public void WriteErrorLine(string message) => Append("ERROR", message);

    public void WriteWarningLine(string message) => Append("WARN", message);

    private void Append(string severity, string message)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
                File.AppendAllText(_logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {severity} {message}{Environment.NewLine}");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Last resort: at least surface the failure on the real console.
            Console.Error.WriteLine($"WARNING: Could not write log file '{_logPath}': {exception.Message}");
        }
    }
}