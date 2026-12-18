namespace OpenCampfire.Core.Output;

/// <summary>
/// Resolves the platform-default OpenCampfire state directory and log file.
/// Linux/macOS follow the XDG state dir convention; Windows uses %LOCALAPPDATA%.
/// </summary>
public static class OutputPaths
{
    public const string FileName = "opencampfire.log";

    public static string StateDirectory
    {
        get
        {
            if (OperatingSystem.IsWindows())
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(localAppData, "OpenCampfire");
            }

            string? xdgStateHome = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
            string stateRoot = string.IsNullOrEmpty(xdgStateHome)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".local",
                    "state")
                : xdgStateHome;

            return Path.Combine(stateRoot, "OpenCampfire");
        }
    }

    public static string LogFilePath => Path.Combine(StateDirectory, FileName);

    /// <summary>
    /// Ensures the state directory exists and returns it.
    /// </summary>
    public static string EnsureStateDirectory()
    {
        Directory.CreateDirectory(StateDirectory);
        return StateDirectory;
    }
}
