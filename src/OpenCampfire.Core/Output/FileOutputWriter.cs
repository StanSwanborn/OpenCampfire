using OpenCampfire.Core.Output.Abstractions;

namespace OpenCampfire.Core.Output;

/// <summary>
/// Appends timestamped lines to the OpenCampfire log file in the platform
/// state directory. Safe for concurrent writers; write failures are swallowed
/// so logging can never take the program down.
/// </summary>
internal sealed class FileOutputWriter : IOutputWriter
{
    private readonly string _logPath;
    private readonly object _lock = new();

    public FileOutputWriter() : this(OutputPaths.LogFilePath)
    {
    }

    public FileOutputWriter(string logPath)
    {
        _logPath = logPath;
    }

    public string LogPath => _logPath;

    public void WriteLine(string message) => Append("INFO", message);

    public void WriteErrorLine(string message) => Append("ERROR", message);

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
