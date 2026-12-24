namespace OpenCampfire.Output.Constants;

/// <summary>
/// Resolves the platform-default OpenCampfire state directory and log file.
/// Linux/macOS follow the XDG state dir convention; Windows uses %LOCALAPPDATA%.
/// </summary>
internal static class OutputPaths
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

            if(OperatingSystem.IsMacOS())
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(home, "Library", "Application Support", "OpenCampfire");
            }

            if(OperatingSystem.IsLinux())
            {
                string? xdgStateHome = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
                string stateRoot = string.IsNullOrEmpty(xdgStateHome)
                    ? Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                        ".local",
                        "state")
                    : xdgStateHome;

                return Path.Combine(stateRoot, "OpenCampfire");
            }

            throw new Exception($"Unsupported operating system: {Environment.OSVersion.Platform}");
        }
    }

    public static string LogFilePath => Path.Combine(StateDirectory, FileName);
}